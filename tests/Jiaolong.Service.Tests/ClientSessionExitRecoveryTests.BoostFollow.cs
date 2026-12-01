using System.Reflection;
using System.Text.Json;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;
using Jiaolong.Hardware.Abstractions.Compatibility;
using Jiaolong.Service.Home;
using Jiaolong.Service.Storage;
using Microsoft.Extensions.Logging.Abstractions;

namespace Jiaolong.Service.Tests;

public sealed partial class ClientSessionExitRecoveryTests
{
    [TestMethod]
    [DataRow(false, false, false, "automatic", "none")]
    [DataRow(true, false, false, "automatic", "none")]
    [DataRow(true, true, false, "automatic", "none")]
    [DataRow(false, false, true, "automatic", "none")]
    [DataRow(false, false, true, "modeFollow", "none")]
    [DataRow(false, false, true, "worker", "none")]
    [DataRow(false, false, true, "modeFollow", "revision")]
    [DataRow(false, false, true, "worker", "revision")]
    [DataRow(false, false, true, "modeFollow", "cancel")]
    [DataRow(false, false, true, "worker", "cancel")]
    [DataRow(false, false, true, "modeFollow", "exit")]
    [DataRow(false, false, true, "worker", "exit")]
    public async Task Published_automatic_boost_presets_use_real_provider_deduplicate_and_restore_first_original(bool loseReply, bool compensationSucceeds, bool mixed, string route, string interruption)
    {
        bool modeFollow = route == "modeFollow", workerRoute = route == "worker";
        using var fixture = new Fixture();
        using var submissionCancellation = new CancellationTokenSource();
        bool interruptionReached = false;
        fixture.Provider.SetExternalMode(PerformanceMode.Balanced);
        fixture.Provider.CapabilitySupportState = DeviceSupportState.Ready;
        byte[] original = new byte[40];
        BitConverter.GetBytes(40u | 1u << 16).CopyTo(original, 0);
        BitConverter.GetBytes(17u).CopyTo(original, 4);
        original[12] = 91;
        byte[] hardware = original.ToArray();
        int setters = 0;
        bool failing = false;
        var adapter = new GpuAdapterIdentity(0x28E010DE, 1, 1, 1, 1, 1);
        using var physical = new WindowsHomeHardwareProvider(() => new NvapiVfInterop(fn => (_, bytes) =>
        {
            if (fn == 0x9DF23CA1) hardware.CopyTo(bytes, 0);
            else if (fn == 0xB9306D9B)
            {
                setters++;
                bool targetWrite = BitConverter.ToUInt32(bytes, 4) == 25;
                // Failure rows distinguish a lost target reply from a successful physical compensation.
                if (!failing || targetWrite || compensationSucceeds) bytes.CopyTo(hardware, 0);
                if (failing && (targetWrite || !compensationSucceeds)) return -1;
            }
            else if (fn != 1350257497u) Assert.Fail($"Unexpected NVAPI {fn:X8}");
            return 0;
        }, () => [(nint)1], adapterIdentityReader: _ => adapter), () => true, _ => 45, fixture.Journal);
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        typeof(WindowsHomeHardwareProvider).GetField("identity", flags)!.SetValue(physical, fixture.Provider.Identity);
        typeof(WindowsHomeHardwareProvider).GetField("compatibilityDecision", flags)!.SetValue(physical,
            new CompatibilityDecision(CompatibilityMode.Writable, new([new("gpuVfCurve", CapabilityState.Available, null),
                new("gpuVoltageBoost", CapabilityState.Available, null)]), null, []));
        fixture.Provider.BoostExecute = physical.ExecuteAsync;
        fixture.Provider.BoostRecover = physical.RecoverPendingGpuAsync;
        fixture.Provider.BoostReconcile = physical.ReconcileGpuRecoveryAsync;
        fixture.Provider.BoostSettlement = ((IHomeHardwareProvider)physical).SettlePendingGpuVoltageBoostAsync;
        fixture.Provider.BoostPromotion = physical.PromotePendingGpuVoltageBoostAsync;
        fixture.Provider.BoostVerifyTarget = physical.VerifyAppliedGpuVoltageBoostTargetAsync;
        fixture.Provider.BoostReadPercent = () => BitConverter.ToUInt32(hardware, 4);
        if (interruption != "none")
        {
            fixture.Provider.JournalEveryGpuStep = true;
            fixture.Provider.RecoverOnRequest = true;
            fixture.Provider.BoostRecover = async (id, token) =>
            {
                var pending = (await fixture.Journal.ReadAsync(token)).Unresolved.Single(item => item.OperationId == id);
                if (pending.GpuVoltageBoost is not null) return await physical.RecoverPendingGpuAsync(id, token);
                // Ordinary memory writes use the fixture's existing real WAL contract and recovery implementation.
                var boostRecovery = fixture.Provider.BoostRecover;
                fixture.Provider.BoostRecover = null;
                try { return await fixture.Provider.RecoverPendingGpuAsync(id, token); }
                finally { fixture.Provider.BoostRecover = boostRecovery; }
            };
            fixture.Provider.BoostReconcile = async token =>
            {
                if ((await fixture.Journal.ReadAsync(token)).Unresolved.Any(item => item.GpuVoltageBoost is not null))
                    return await physical.ReconcileGpuRecoveryAsync(token);
                var boostReconcile = fixture.Provider.BoostReconcile;
                fixture.Provider.BoostReconcile = null;
                try { return await fixture.Provider.ReconcileGpuRecoveryAsync(token); }
                finally { fixture.Provider.BoostReconcile = boostReconcile; }
            };
        }
        var store = new AdaptiveAutomationStateStore();
        typeof(AdaptiveAutomationStateStore).GetField("loaded", flags)!.SetValue(store, true);
        if (workerRoute) typeof(AdaptiveAutomationStateStore).GetField("jsonStore", flags)!.SetValue(store,
            new AtomicJsonStore(fixture.Root, "adaptive-automation.json"));
        typeof(AdaptiveAutomationStateStore).GetField("configurationOwnerSid", flags)!.SetValue(store, fixture.Owner.UserSid);
        var key = PresetKey.Create(ControlModeId.Gaming, 1);
        typeof(AdaptiveAutomationStateStore).GetField("configuration", flags)!.SetValue(store,
            new AdaptiveAutomationConfiguration(true, AdaptiveAutomationStrategyId.BalancedAdaptive,
                new(40, 35, 8, true, 85, 90, 30, 20, 15, 120, 20, 25, true, 85, 85, 15, 30, 2, false, 300, []), new(key, key, key, key, key), []));
        var bridge = new AdaptiveAutomationHardwareProvider(fixture.Provider, store);
        var runtime = new HomeServiceRuntime(bridge, journal: fixture.Journal, requireClientSessions: true,
            readBootTime: ReadRestartBoot, readPowerContinuity: ReadRestartPower);
        var begun = await runtime.BeginClientControlSessionAsync(Guid.NewGuid(), fixture.Owner, CancellationToken.None);
        var handle = begun.ClientSession!;
        Assert.AreEqual(PerformanceMode.Balanced, (await new ClientControlSessionStore(fixture.Root).ReadAsync(CancellationToken.None))!.Baseline.PerformanceMode,
            "The restore assertion must use the real mode captured before any automatic request");
        Assert.AreEqual(CommandState.Applied, (await runtime.ConfigureClientSessionExitAsync(Guid.NewGuid(),
            new(handle.SessionId, null), fixture.Owner, CancellationToken.None)).State);
        long catalogRevision = 0;
        PagePresetEnvelope? publishedPage = null;
        var clock = new IdleWorkerClock(DateTimeOffset.UtcNow);
        using var worker = workerRoute ? new AdaptiveAutomationWorker(store, runtime, bridge,
            NullLogger<AdaptiveAutomationWorker>.Instance, clock) : null;
        async Task Publish(uint? target, long revision)
        {
            var page = new PagePresetEnvelope(PagePresetEnvelope.CurrentSchemaVersion, ControlPageId.Gpu, key, "boost",
                JsonSerializer.SerializeToElement(new { coreFrequencyLimitMhz = (int?)null, resetCoreFrequencyLimit = false,
                    memoryOffsetKhz = mixed && target is not null ? 1000 : (int?)null, coreOffsetKhz = (int?)null, vfOffsetsKhz = (int[]?)null,
                    VoltageBoostPercent = 99u, VoltageBoostPercentSetting = target }), DateTimeOffset.UtcNow)
            { Revision = revision, Settings = target is uint value
                ? new() { ["voltageBoostPercentSetting"] = SettingRequest.Set(value), ["voltageBoostPercent"] = SettingRequest.Set(99),
                    ["memoryOffsetKhz"] = mixed ? SettingRequest.Set(1000) : SettingRequest.Keep }
                : new() { ["voltageBoostPercent"] = SettingRequest.Set(99) } };
            publishedPage = page;
            if (workerRoute)
            {
                var configuration = (await store.ReadAsync(CancellationToken.None)).Configuration!;
                await store.SetConfigurationAsync(configuration with { Presets = [new(key, PerformanceMode.Balanced, null)
                    { Pages = [page], Selections = [new(ControlPageId.Gpu, true, key, revision)] }] },
                    CancellationToken.None, intent: AutomationConfigurationIntent.Update, ownerSid: fixture.Owner.UserSid);
                return;
            }
            var result = await runtime.ExecuteAsync(new PublishPresetCatalogCommand(Guid.NewGuid(), catalogRevision, [page])
                { ClientSessionId = modeFollow ? handle.SessionId : null }, CancellationToken.None,
                modeFollow ? fixture.Owner.ConnectionId : default,
                modeFollow ? fixture.Owner.UserSid : HomeServiceRuntime.AutomaticCatalogOwner(fixture.Owner.UserSid),
                modeFollow ? fixture.Owner : null);
            Assert.AreEqual(CommandState.Applied, result.State);
            catalogRevision++;
        }
        async Task<CommandResult> Apply(long revision)
        {
            if (workerRoute)
            {
                int beforeDecisions = store.ReadDecisions().Count(item => item.OperationId is not null);
                for (int iteration = 0; iteration < 35; iteration++)
                {
                    clock.Now = clock.Now.AddSeconds(1);
                    fixture.Provider.TelemetryOverride = new(clock.Now, "fake", 60, 50, 8, 0)
                        { CpuUsagePercent = 3, GpuUsagePercent = 0, AcPowerConnected = true, BatteryPercent = 95, BatterySaver = false };
                    var tick = typeof(AdaptiveAutomationWorker).GetMethod("TickAsync", flags)!;
                    await bridge.RunAutomationCycleAsync(ct => (Task)tick.Invoke(worker, [ct])!, submissionCancellation.Token);
                    if (interruptionReached) break;
                }
                if (interruption != "none")
                {
                    var interruptedDecision = store.ReadDecisions().Last(item => item.OperationId is not null);
                    var interruptedRequest = new ApplyControlRequestCommand(interruptedDecision.OperationId!.Value,
                        new(interruptedDecision.OperationId.Value, 0, ControlOrigin.Adaptive, key.Mode, PerformanceMode.Balanced,
                            [new(ControlPageId.Gpu, true, key, revision)]));
                    var interruptedResult = runtime.Execution.FindOperation(interruptedRequest, fixture.Owner.UserSid);
                    Assert.IsNotNull(interruptedResult);
                    return await interruptedResult;
                }
                var home = await runtime.GetHomeStateAsync(CancellationToken.None);
                var execution = home.Controls.ExecutionState;
                Assert.IsNotNull(execution, JsonSerializer.Serialize(await store.ReadAsync(CancellationToken.None)));
                Assert.AreEqual(revision, execution.Pages.Single().Revision, "Worker must publish and submit the configured GPU preset revision");
                var decisions = store.ReadDecisions();
                Assert.IsTrue(decisions.Any(item => item.OperationId is not null && item.Pages?.Any(page =>
                    page.Page == ControlPageId.Gpu && page.Revision == revision) == true));
                Assert.IsTrue(decisions.Count(item => item.OperationId is not null) <= beforeDecisions + 1,
                    "Stable worker ticks must not resubmit the same target");
                var decision = decisions.Last(item => item.OperationId is not null && item.Pages?.Any(page =>
                    page.Page == ControlPageId.Gpu && page.Revision == revision) == true);
                var workerRequest = new ApplyControlRequestCommand(decision.OperationId!.Value,
                    new(decision.OperationId.Value, 0, ControlOrigin.Adaptive, key.Mode, PerformanceMode.Balanced,
                        [new(ControlPageId.Gpu, true, key, revision)]));
                var actualResult = runtime.Execution.FindOperation(workerRequest, fixture.Owner.UserSid);
                Assert.IsNotNull(actualResult, "Use the worker's real admitted result, never infer success from a synthetic reply");
                return await actualResult;
            }
            var id = Guid.NewGuid();
            var request = new ApplyControlRequestCommand(id,
                new(id, 0, modeFollow ? ControlOrigin.ModeFollow : ControlOrigin.Adaptive, key.Mode,
                    mixed && !modeFollow && revision >= 2 ? PerformanceMode.Turbo : PerformanceMode.Balanced,
                    [new(ControlPageId.Gpu, true, key, revision)])) { ClientSessionId = modeFollow ? handle.SessionId : null };
            return modeFollow ? await runtime.ExecuteAsync(request, submissionCancellation.Token,
                    fixture.Owner.ConnectionId, fixture.Owner.UserSid, fixture.Owner)
                : await bridge.ExecuteAutomaticCommandAsync(runtime, request, submissionCancellation.Token);
        }
        await Publish(null, 1);
        Assert.AreEqual(ApplyState.Confirmed, (await Apply(1)).ExecutionState!.Pages.Single().State);
        Assert.AreEqual(0, setters, "Historical VoltageBoostPercent must never activate a write");
        await Publish(23, 2);
        if (interruption != "none")
        {
            bool interrupted = false;
            Task<CommandResult>? racingExit = null;
            fixture.Provider.ReadBaselineOverride = controls =>
            {
                if (interrupted || controls.GpuVf?.MemoryOffsetKhz != 1000) return controls;
                interrupted = true;
                interruptionReached = true;
                if (interruption == "cancel") submissionCancellation.Cancel();
                else if (interruption == "exit")
                    racingExit = runtime.EndClientControlSessionAsync(Guid.NewGuid(), handle.SessionId, fixture.Owner, CancellationToken.None);
                else if (workerRoute)
                {
                    var configuration = store.ReadAsync(CancellationToken.None).GetAwaiter().GetResult().Configuration!;
                    store.SetConfigurationAsync(configuration with { Enabled = false }, CancellationToken.None,
                        intent: AutomationConfigurationIntent.Update, ownerSid: fixture.Owner.UserSid).GetAwaiter().GetResult();
                }
                else
                {
                    var changed = publishedPage! with { Revision = 3 };
                    var publication = runtime.Execution.Catalog.Publish(new PublishPresetCatalogCommand(Guid.NewGuid(), catalogRevision, [changed]), fixture.Owner.UserSid);
                    Assert.AreEqual(CommandState.Applied, publication.State);
                }
                return controls;
            };
            try { await Apply(2); }
            catch (OperationCanceledException) when (submissionCancellation.IsCancellationRequested) { }
            fixture.Provider.ReadBaselineOverride = null;
            Assert.IsTrue(interrupted, "The actual request must reach the physically applied memory prefix before interruption.");
            if (interruption != "exit")
            {
                Assert.AreEqual(0, setters, "An interrupted prefix must not dispatch the stale Boost target.");
                CollectionAssert.AreEqual(original, hardware);
            }
            var completedExit = racingExit is null
                ? await runtime.EndClientControlSessionAsync(Guid.NewGuid(), handle.SessionId, fixture.Owner, CancellationToken.None)
                : await racingExit;
            Assert.AreEqual(CommandState.Applied, completedExit.State, JsonSerializer.Serialize(completedExit));
            Assert.AreEqual(0, fixture.Provider.Gpu.MemoryOffsetKhz, "Exit must recover the already-applied prefix.");
            CollectionAssert.AreEqual(original, hardware);
            var settled = await new ControlExecutionJournal(fixture.Root).ReadAsync(CancellationToken.None);
            Assert.AreEqual(0, settled.Unresolved.Length);
            Assert.IsNull(settled.AppliedGpuVoltageBoost);
            int settersAfterExit = setters;
            var afterExitId = Guid.NewGuid();
            var rejectedAfterExit = await runtime.ExecuteAsync(new ApplyControlRequestCommand(afterExitId,
                new(afterExitId, 0, ControlOrigin.ModeFollow, key.Mode, PerformanceMode.Balanced,
                    [new(ControlPageId.Gpu, true, key, 2)])) { ClientSessionId = handle.SessionId },
                CancellationToken.None, fixture.Owner.ConnectionId, fixture.Owner.UserSid, fixture.Owner);
            Assert.AreNotEqual(CommandState.Applied, rejectedAfterExit.State);
            if (workerRoute)
            {
                clock.Now = clock.Now.AddSeconds(1);
                var tick = typeof(AdaptiveAutomationWorker).GetMethod("TickAsync", flags)!;
                await bridge.RunAutomationCycleAsync(ct => (Task)tick.Invoke(worker, [ct])!, CancellationToken.None);
            }
            Assert.AreEqual(settersAfterExit, setters, "A completed exit must reject subsequent writes.");
            return;
        }
        var applied = await Apply(2);
        Assert.AreEqual(ApplyState.Confirmed, applied.ExecutionState!.Pages.Single().State);
        Assert.AreEqual(23u, BitConverter.ToUInt32(hardware, 4));
        Assert.AreEqual(1, setters);
        if (mixed)
        {
            Assert.AreEqual(1000, fixture.Provider.Gpu.MemoryOffsetKhz, "The same request must actually apply its memory target before Boost");
            Assert.AreEqual(modeFollow || workerRoute ? PerformanceMode.Balanced : PerformanceMode.Turbo,
                (await fixture.Provider.ReadControlsAsync(CancellationToken.None)).PerformanceMode);
        }
        var owned = await fixture.Journal.ReadAsync(CancellationToken.None);
        if (mixed)
        {
            var memoryOwner = owned.Current!.Fields["gpu.memoryOffsetKhz"];
            Assert.AreEqual(handle.SessionId, memoryOwner.ClientSessionId);
            Assert.AreEqual(0, memoryOwner.Baseline!.Value!.Value.GetInt32(), "Prefix checkpoint must durably retain the exact original memory value");
            Assert.AreEqual(1000, memoryOwner.LastWritten!.Value!.Value.GetInt32());
            Assert.AreEqual(ApplyState.Confirmed, memoryOwner.WriteState);
            if (!modeFollow && !workerRoute) Assert.AreEqual(handle.SessionId, owned.Current.NativeModeOwnerClientSessionId);
        }
        CollectionAssert.AreEqual(original, owned.AppliedGpuVoltageBoost!.Original);
        Assert.AreEqual(0, owned.Unresolved.Length);
        await Apply(2);
        Assert.AreEqual(1, setters, "Same revision and real target must not resend Boost");
        await Publish(25, 3);
        failing = loseReply;
        var changed = await Apply(3);
        if (compensationSucceeds) CollectionAssert.AreEqual(original, hardware, "Successful compensation must restore the entire original snapshot");
        else Assert.AreEqual(25u, BitConverter.ToUInt32(hardware, 4));
        var pending = await fixture.Journal.ReadAsync(CancellationToken.None);
        if (loseReply)
        {
            Assert.AreEqual(CommandState.RecoveryRequired, changed.State);
            Assert.AreNotEqual(ApplyState.Confirmed, changed.ExecutionState!.Pages.Single().State);
            var unresolved = pending.Unresolved.Single();
            Assert.IsNotNull(unresolved.GpuVoltageBoost);
            Assert.IsTrue(JsonElement.DeepEquals(JsonSerializer.SerializeToElement(pending.Current), JsonSerializer.SerializeToElement(unresolved.State)),
                "Parent request must preserve the exact recovery Current proof after a lost setter reply");
        }
        else
        {
            Assert.AreEqual(ApplyState.Confirmed, changed.ExecutionState!.Pages.Single().State);
            CollectionAssert.AreEqual(original, pending.AppliedGpuVoltageBoost!.Original);
        }
        int beforeStale = setters;
        if (!workerRoute) Assert.AreNotEqual(CommandState.Applied, (await Apply(2)).State);
        Assert.AreEqual(beforeStale, setters);
        failing = false;
        var exit = await runtime.EndClientControlSessionAsync(Guid.NewGuid(), handle.SessionId, fixture.Owner, CancellationToken.None);
        Assert.AreEqual(CommandState.Applied, exit.State);
        CollectionAssert.AreEqual(original, hardware);
        if (mixed)
        {
            Assert.AreEqual(0, fixture.Provider.Gpu.MemoryOffsetKhz, "Boost must preserve the earlier memory restoration ownership");
            Assert.AreEqual(PerformanceMode.Balanced, (await fixture.Provider.ReadControlsAsync(CancellationToken.None)).PerformanceMode);
        }
        Assert.AreEqual(0, (await fixture.Journal.ReadAsync(CancellationToken.None)).Unresolved.Length);
    }
}
