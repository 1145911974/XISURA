using System.Reflection;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;
using Jiaolong.Hardware.Abstractions.Compatibility;
using Jiaolong.Service.Home;

namespace Jiaolong.Service.Tests;

public sealed partial class ClientSessionExitRecoveryTests
{
    [TestMethod]
    [DataRow(true, false, false, false, false, "restore")]
    [DataRow(false, true, false, false, false, "restore")]
    [DataRow(false, true, true, false, false, "restore")]
    [DataRow(false, true, true, true, false, "restore")]
    [DataRow(false, true, true, false, true, "restore")]
    [DataRow(false, true, true, true, true, "restore")]
    [DataRow(false, true, false, false, false, "keep")]
    [DataRow(false, true, false, false, false, "keepExternal")]
    [DataRow(false, true, false, false, false, "keepCompletedExternal")]
    public async Task Manual_boost_real_runtime_bridge_provider_composes_or_retains_failure_and_exit_restores_exact_original(bool lostReply, bool compose, bool pendingLighting, bool failExit, bool restart, string exitChoice)
    {
        using var fixture = new Fixture(readBootTime: ReadRestartBoot, readPowerContinuity: ReadRestartPower);
        byte[] original = new byte[40]; BitConverter.GetBytes(40u | 1u << 16).CopyTo(original, 0);
        BitConverter.GetBytes(17u).CopyTo(original, 4); original[12] = 91;
        byte[] hardware = original.ToArray();
        int setters = 0;
        bool fail = lostReply;
        var adapter = new GpuAdapterIdentity(0x28E010DE, 1, 1, 1, 1, 1);
        WindowsHomeHardwareProvider CreatePhysical(ControlExecutionJournal journal)
        {
        var provider = new WindowsHomeHardwareProvider(() => new NvapiVfInterop(fn => (_, bytes) =>
        {
            if (fn == 0x9DF23CA1) hardware.CopyTo(bytes, 0);
            else if (fn == 0xB9306D9B)
            {
                setters++;
                if (!fail || BitConverter.ToUInt32(bytes, 4) == 23) bytes.CopyTo(hardware, 0);
                if (fail) return -1;
            }
            else if (fn != 1350257497u) Assert.Fail($"Unexpected NVAPI {fn:X8}");
            return 0;
        }, () => [(nint)1], adapterIdentityReader: _ => adapter), () => true, _ => 45, journal);
        const BindingFlags providerFlags = BindingFlags.Instance | BindingFlags.NonPublic;
        typeof(WindowsHomeHardwareProvider).GetField("identity", providerFlags)!.SetValue(provider, new HardwareIdentity("board", "bios", "cpu", "gpu"));
        typeof(WindowsHomeHardwareProvider).GetField("compatibilityDecision", providerFlags)!.SetValue(provider,
            new CompatibilityDecision(CompatibilityMode.Writable, new([new("gpuVfCurve", CapabilityState.Available, null),
                new("gpuVoltageBoost", CapabilityState.Available, null)]), null, []));
        return provider;
        }
        void WireBoost(WindowsHomeHardwareProvider provider)
        {
            fixture.Provider.BoostExecute = provider.ExecuteAsync;
            fixture.Provider.BoostRecover = provider.RecoverPendingGpuAsync;
            fixture.Provider.BoostReconcile = provider.ReconcileGpuRecoveryAsync;
            fixture.Provider.BoostSettlement = ((IHomeHardwareProvider)provider).SettlePendingGpuVoltageBoostAsync;
            fixture.Provider.BoostPromotion = provider.PromotePendingGpuVoltageBoostAsync;
            fixture.Provider.BoostVerifyTarget = provider.VerifyAppliedGpuVoltageBoostTargetAsync;
        }
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        using var physical = CreatePhysical(fixture.Journal);
        WireBoost(physical);
        IHomeHardwareProvider bridge = new AdaptiveAutomationHardwareProvider(fixture.Provider, new AdaptiveAutomationStateStore());
        var runtime = new HomeServiceRuntime(bridge, journal: fixture.Journal, requireClientSessions: true,
            readBootTime: ReadRestartBoot, readPowerContinuity: ReadRestartPower);
        var begun = await runtime.BeginClientControlSessionAsync(Guid.NewGuid(), fixture.Owner, CancellationToken.None);
        Assert.AreEqual(CommandState.Applied, begun.State);
        var handle = begun.ClientSession!;
        Assert.AreEqual(CommandState.Applied, (await runtime.ConfigureClientSessionExitAsync(Guid.NewGuid(),
            new(handle.SessionId, null), fixture.Owner, CancellationToken.None)).State);
        async Task<CommandResult> Submit(uint expected, uint target) => await runtime.ExecuteAsync(
            new SetGpuVoltageBoostCommand(Guid.NewGuid(), expected, target, true) { ClientSessionId = handle.SessionId },
            CancellationToken.None, fixture.Owner.ConnectionId, fixture.Owner.UserSid, fixture.Owner);
        var result = await Submit(17, 23);
        Assert.AreEqual("GpuVoltageBoostExitDecisionPending", result.RestorationStatus);
        Assert.AreEqual(lostReply ? CommandState.RecoveryRequired : CommandState.Applied, result.State,
            result.Error?.Details.GetValueOrDefault("reason"));
        Assert.IsTrue(setters > 0, "Actual Windows provider must reach only injected NVAPI.");
        Assert.AreEqual(23u, BitConverter.ToUInt32(hardware, 4));
        if (compose)
        {
            Assert.AreEqual(0, (await new ControlExecutionJournal(fixture.Root).ReadAsync(CancellationToken.None)).Unresolved.Length,
                "A physically verified successful Boost must be session-owned applied state, not a global pending block.");
            int firstWrites = setters;
            var repeated = await Submit(23, 25);
            Assert.AreEqual(CommandState.Applied, repeated.State);
            Assert.AreEqual(firstWrites + 1, setters);
            Assert.AreEqual(25u, BitConverter.ToUInt32(hardware, 4));
            foreach (HardwareCommand other in new HardwareCommand[] {
                new SetStrongCoolingCommand(Guid.NewGuid(), true),
                new SetKeyboardLightingCommand(Guid.NewGuid(), Fixture.OriginalLight with { Red = 100 }) })
            {
                // This fake has no durable fan checkpoint; restart rows exercise the lighting proof instead.
                if (restart && other is SetStrongCoolingCommand) continue;
                var applied = await runtime.ExecuteAsync(other with { ClientSessionId = handle.SessionId }, CancellationToken.None,
                    fixture.Owner.ConnectionId, fixture.Owner.UserSid, fixture.Owner);
                Assert.AreEqual(CommandState.Applied, applied.State, "Boost cannot prevent unrelated managed writes: " + other.GetType().Name);
            }
            Assert.IsTrue(fixture.Provider.WriteCount > 0, "Other pages must actually reach their fake hardware.");
            Assert.AreEqual(0, (await new ControlExecutionJournal(fixture.Root).ReadAsync(CancellationToken.None)).Unresolved.Length);
            if (pendingLighting)
            {
                var beforeLight = fixture.Provider.Light;
                fixture.Provider.FailNextLightingWrite = true;
                fixture.Provider.LightingWriteFault = target => target with { Red = beforeLight.Red, BrightnessLevel = beforeLight.BrightnessLevel };
                var pending = await runtime.ExecuteAsync(new SetKeyboardLightingCommand(Guid.NewGuid(), beforeLight with
                    { Red = 17, Green = 34, Blue = 51, BrightnessLevel = 2, Speed = 2, LogoEnabled = false })
                    { ClientSessionId = handle.SessionId }, CancellationToken.None,
                    fixture.Owner.ConnectionId, fixture.Owner.UserSid, fixture.Owner);
                Assert.AreEqual(CommandState.RecoveryRequired, pending.State);
                fixture.Provider.LightingWriteFault = null;
                var combined = await new ControlExecutionJournal(fixture.Root).ReadAsync(CancellationToken.None);
                Assert.IsNotNull(combined.AppliedGpuVoltageBoost);
                Assert.AreEqual(1, combined.Unresolved.Length);
                var lightingPending = combined.Unresolved.Single();
                Assert.IsNull(lightingPending.GpuVoltageBoost);
                Assert.AreEqual(ControlPageId.Lighting, lightingPending.State.Pages.Single().Page);
                Assert.AreEqual(ApplyState.Unknown, lightingPending.State.Pages.Single().State,
                    "Ordinary failed writes must still persist their final recovery state beside applied Boost");
            }
            var restartJournal = restart ? new ControlExecutionJournal(fixture.Root) : null;
            using var restartedPhysical = restart ? CreatePhysical(restartJournal!) : null;
            if (restart)
            {
                var oldServiceSession = runtime.SessionId;
                physical.Dispose();
                WireBoost(restartedPhysical!);
                fixture.BindGpuJournal(restartJournal!);
                fixture.BindModeJournal(restartJournal!);
                runtime = new HomeServiceRuntime(new AdaptiveAutomationHardwareProvider(fixture.Provider, new AdaptiveAutomationStateStore()),
                    journal: restartJournal, requireClientSessions: true, readBootTime: ReadRestartBoot, readPowerContinuity: ReadRestartPower);
                Assert.AreNotEqual(oldServiceSession, runtime.SessionId);
            }
            async Task<CommandResult> Exit() => restart
                ? (await runtime.RestorePriorClientSessionAsync(new ProcessProbe(fixture.Owner) { State = ClientProcessState.Exited }, CancellationToken.None))!
                : await runtime.EndClientControlSessionAsync(Guid.NewGuid(), handle.SessionId, fixture.Owner, CancellationToken.None);
            int beforeExit = setters;
            if (exitChoice is "keep" or "keepExternal" or "keepCompletedExternal")
            {
                byte[] appliedRaw = hardware.ToArray();
                if (exitChoice == "keepExternal") hardware[12] ^= 1;
                var kept = await runtime.EndClientControlSessionAsync(Guid.NewGuid(), handle.SessionId, fixture.Owner, CancellationToken.None, keepChanges: true);
                Assert.AreEqual(beforeExit, setters, "Keep verifies target raw but must not issue a setter or restore.");
                var journal = await new ControlExecutionJournal(fixture.Root).ReadAsync(CancellationToken.None);
                if (exitChoice == "keepExternal")
                {
                    Assert.AreEqual(CommandState.RecoveryRequired, kept.State);
                    Assert.IsNotNull(journal.AppliedGpuVoltageBoost, "A changed reserved byte cannot discard applied ownership.");
                    CollectionAssert.AreEqual(original, journal.AppliedGpuVoltageBoost.Original);
                    return;
                }
                Assert.AreEqual(CommandState.Applied, kept.State, kept.Error?.Details.GetValueOrDefault("reason"));
                CollectionAssert.AreEqual(appliedRaw, hardware);
                Assert.AreEqual(0, journal.Unresolved.Length);
                Assert.IsNull(journal.AppliedGpuVoltageBoost, "Completed Keep must transfer full proof before permitting another capture.");
                if (exitChoice == "keepCompletedExternal")
                {
                    hardware[12] ^= 1;
                    BitConverter.GetBytes(31u).CopyTo(hardware, 4);
                }
                byte[] expectedAfterKeep = hardware.ToArray();
                var next = await runtime.BeginClientControlSessionAsync(Guid.NewGuid(), fixture.Owner, CancellationToken.None);
                Assert.AreEqual(CommandState.Applied, next.State);
                Assert.AreEqual(beforeExit, setters);
                CollectionAssert.AreEqual(expectedAfterKeep, hardware, "Completed Keep released authority; new capture cannot require or overwrite old target.");
                string archivePath = Path.Combine(fixture.Root, "completed-client-sessions", handle.SessionId.ToString("N") + ".json");
                var archive = System.Text.Json.Nodes.JsonNode.Parse(await File.ReadAllTextAsync(archivePath))!;
                Assert.IsNotNull(archive["gpuVoltageBoostRetained"], "The completed archive must retain exact original/target ownership proof.");
                return;
            }
            fail = failExit;
            var restored = await Exit();
            if (failExit)
            {
                Assert.AreEqual(CommandState.RecoveryRequired, restored.State);
                var retained = await new ControlExecutionJournal(fixture.Root).ReadAsync(CancellationToken.None);
                Assert.IsNotNull(retained.AppliedGpuVoltageBoost);
                Assert.IsNotNull(retained.Unresolved.Single().GpuVoltageBoost,
                    "Other pending recovery must finish before a failed Boost restore remains under its original scope. " +
                    System.Text.Json.JsonSerializer.Serialize(restored));
                CollectionAssert.AreEqual(original, retained.Unresolved.Single().GpuVoltageBoost!.Original);
                Assert.AreEqual(ClientControlSessionPhase.Closing,
                    ((ClientControlSessionSnapshot)typeof(HomeServiceRuntime).GetField("activeClientSession", flags)!.GetValue(runtime)!).Phase);
                Assert.AreEqual(25u, BitConverter.ToUInt32(hardware, 4));
                fail = false;
                beforeExit = setters;
                restored = await Exit();
            }
            Assert.AreEqual(CommandState.Applied, restored.State, System.Text.Json.JsonSerializer.Serialize(restored));
            CollectionAssert.AreEqual(original, hardware, "Repeated adjustment retains the first pre-session raw buffer.");
            Assert.AreEqual(beforeExit + 1, setters);
            Assert.IsFalse((await fixture.Provider.ReadControlsAsync(CancellationToken.None)).StrongCooling == true);
            Assert.AreEqual(Fixture.OriginalLight, fixture.Provider.Light);
            Assert.AreEqual(0, (await new ControlExecutionJournal(fixture.Root).ReadAsync(CancellationToken.None)).Unresolved.Length);
            Assert.IsNull((await new ControlExecutionJournal(fixture.Root).ReadAsync(CancellationToken.None)).AppliedGpuVoltageBoost);
            return;
        }
        var wal = (await new ControlExecutionJournal(fixture.Root).ReadAsync(CancellationToken.None)).Unresolved.Single().GpuVoltageBoost!;
        Assert.IsNotNull(wal); CollectionAssert.AreEqual(original, wal.Original);
        Assert.AreEqual(handle.SessionId, wal.ClientSessionId);
        int written = setters;
        Assert.AreNotEqual(CommandState.Applied, (await Submit(23, 25)).State);
        Assert.AreEqual(written, setters, "Candidate explicitly blocks repeat adjustment.");
        int otherWrites = fixture.Provider.WriteCount;
        var baseline = await fixture.Provider.ReadControlsAsync(CancellationToken.None);
        foreach (HardwareCommand other in new HardwareCommand[] {
            new SetStrongCoolingCommand(Guid.NewGuid(), true),
            new SetKeyboardLightingCommand(Guid.NewGuid(), Fixture.OriginalLight),
            new SetCpuTuningCommand(Guid.NewGuid(), new(null, null, null, null, null, null, Fixture.Scheme, null), true) })
        {
            var refused = await runtime.ExecuteAsync(other with { ClientSessionId = handle.SessionId }, CancellationToken.None,
                fixture.Owner.ConnectionId, fixture.Owner.UserSid, fixture.Owner);
            Assert.AreEqual(HardwareMutation.NoMutation, refused.Mutation);
            Assert.AreEqual("gpuVoltageBoostCandidateAllWritesPausedUntilExit", refused.Error?.Details.GetValueOrDefault("reason"));
        }
        Assert.AreEqual(otherWrites, fixture.Provider.WriteCount);
        var beforeKeep = await new ControlExecutionJournal(fixture.Root).ReadAsync(CancellationToken.None);
        var keep = await runtime.EndClientControlSessionAsync(Guid.NewGuid(), handle.SessionId, fixture.Owner, CancellationToken.None, keepChanges: true);
        Assert.AreNotEqual(CommandState.Applied, keep.State);
        Assert.AreEqual("gpuVoltageBoostCandidateKeepUnsupported", keep.Error?.Details.GetValueOrDefault("reason"));
        Assert.AreEqual(written, setters, "Rejected keep cannot send restore or clear original evidence.");
        Assert.AreEqual(0, (int)typeof(HomeServiceRuntime).GetField("clientSessionClosing", flags)!.GetValue(runtime)!, "Keep refusal precedes freeze/cancellation.");
        Assert.AreEqual(ClientControlSessionPhase.Active,
            ((ClientControlSessionSnapshot)typeof(HomeServiceRuntime).GetField("activeClientSession", flags)!.GetValue(runtime)!).Phase);
        Assert.IsTrue(System.Text.Json.JsonElement.DeepEquals(System.Text.Json.JsonSerializer.SerializeToElement(beforeKeep),
            System.Text.Json.JsonSerializer.SerializeToElement(await new ControlExecutionJournal(fixture.Root).ReadAsync(CancellationToken.None))));
        Assert.AreEqual(baseline.StrongCooling, (await fixture.Provider.ReadControlsAsync(CancellationToken.None)).StrongCooling);
        Assert.AreEqual(otherWrites, fixture.Provider.WriteCount);
        Assert.IsNotNull((await new ControlExecutionJournal(fixture.Root).ReadAsync(CancellationToken.None)).Unresolved.Single().GpuVoltageBoost);
        fail = false;
        var exit = await runtime.EndClientControlSessionAsync(Guid.NewGuid(), handle.SessionId, fixture.Owner, CancellationToken.None);
        Assert.AreEqual(CommandState.Applied, exit.State, exit.Error?.Details.GetValueOrDefault("clientSessionExit"));
        CollectionAssert.AreEqual(original, hardware);
        Assert.AreEqual(written + 1, setters, "Exit restores original once; it must not replay the target.");
        Assert.AreEqual(0, (await new ControlExecutionJournal(fixture.Root).ReadAsync(CancellationToken.None)).Unresolved.Length);
    }
}
