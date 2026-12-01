using System.Reflection;
using System.Text.Json;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;
using Jiaolong.Hardware.Abstractions.Compatibility;
using Jiaolong.Service.Home;

namespace Jiaolong.Service.Tests;

public sealed partial class ClientSessionExitRecoveryTests
{
    [TestMethod]
    [DataRow("none")]
    [DataRow("revision")]
    [DataRow("cancel")]
    public async Task Mode_follow_voltage_lock_presets_deduplicate_change_and_restore_first_original(string interruption)
    {
        using var fixture = new Fixture();
        using var cancellation = new CancellationTokenSource();
        Action? afterProviderWrite = null;
        fixture.Provider.SetExternalMode(PerformanceMode.Balanced);
        fixture.Provider.CapabilitySupportState = DeviceSupportState.Ready;
        byte[] original = new byte[780];
        BitConverter.GetBytes(780u | 1u << 16).CopyTo(original, 0);
        BitConverter.GetBytes(1u).CopyTo(original, 8);
        BitConverter.GetBytes(6u).CopyTo(original, 12);
        BitConverter.GetBytes(3u).CopyTo(original, 20);
        BitConverter.GetBytes(825_000u).CopyTo(original, 28);
        original[4] = 71; original[16] = 92; original[779] = 113;
        byte[] hardware = original.ToArray();
        int setters = 0;
        var adapter = new GpuAdapterIdentity(0x28E010DE, 1, 1, 1, 1, 1);
        using var physical = new WindowsHomeHardwareProvider(() => new NvapiVfInterop(fn => (_, bytes) =>
        {
            if (fn == 0xE440B867) hardware.CopyTo(bytes, 0);
            else if (fn == 0x39442CFB) { setters++; bytes.CopyTo(hardware, 0); }
            else Assert.Fail($"Unexpected NVAPI {fn:X8}; absolute voltage must not require V/F reads.");
            return 0;
        }, () => [(nint)1], adapterIdentityReader: _ => adapter), () => true, _ => 45, fixture.Journal);
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        typeof(WindowsHomeHardwareProvider).GetField("identity", flags)!.SetValue(physical, fixture.Provider.Identity);
        typeof(WindowsHomeHardwareProvider).GetField("compatibilityDecision", flags)!.SetValue(physical,
            new CompatibilityDecision(CompatibilityMode.Writable, new([new("gpuVfCurve", CapabilityState.Available, null)]), null, []));
        fixture.Provider.VoltageLockExecute = async (command, token) =>
        {
            var result = await physical.ExecuteAsync(command, token);
            if (command is SetGpuVoltageLockCommand { Millivolts: 875 }) afterProviderWrite?.Invoke();
            return result;
        };
        fixture.Provider.VoltageLockRecover = physical.RecoverPendingGpuVoltageLockAsync;
        fixture.Provider.VoltageLockRollback = physical.RollbackFailedGpuVoltageLockAsync;
        fixture.Provider.VoltageLockPromotion = physical.PromotePendingGpuVoltageLockAsync;
        fixture.Provider.VoltageLockSettlement = physical.SettlePendingGpuVoltageLockAsync;
        fixture.Provider.VoltageLockVerifyTarget = physical.VerifyAppliedGpuVoltageLockTargetAsync;
        var store = new AdaptiveAutomationStateStore();
        typeof(AdaptiveAutomationStateStore).GetField("loaded", flags)!.SetValue(store, true);
        typeof(AdaptiveAutomationStateStore).GetField("configurationOwnerSid", flags)!.SetValue(store, fixture.Owner.UserSid);
        var key = PresetKey.Create(ControlModeId.Gaming, 1);
        typeof(AdaptiveAutomationStateStore).GetField("configuration", flags)!.SetValue(store,
            new AdaptiveAutomationConfiguration(true, AdaptiveAutomationStrategyId.BalancedAdaptive,
                new(40, 35, 8, true, 85, 90, 30, 20, 15, 120, 20, 25, true, 85, 85, 15, 30, 2, false, 300, []), new(key, key, key, key, key), []));
        var bridge = new AdaptiveAutomationHardwareProvider(fixture.Provider, store);
        var runtime = new HomeServiceRuntime(bridge, journal: fixture.Journal, requireClientSessions: true,
            readBootTime: ReadRestartBoot, readPowerContinuity: ReadRestartPower);
        var begun = await runtime.BeginClientControlSessionAsync(Guid.NewGuid(), fixture.Owner, CancellationToken.None);
        Assert.AreEqual(CommandState.Applied, begun.State);
        var handle = begun.ClientSession!;
        Assert.AreEqual(CommandState.Applied, (await runtime.ConfigureClientSessionExitAsync(Guid.NewGuid(),
            new(handle.SessionId, null), fixture.Owner, CancellationToken.None)).State);
        long catalogRevision = 0;
        PagePresetEnvelope? publishedPage = null;
        async Task Publish(int target, long revision)
        {
            var page = new PagePresetEnvelope(PagePresetEnvelope.CurrentSchemaVersion, ControlPageId.Gpu, key, "voltage lock",
                JsonSerializer.SerializeToElement(new { coreFrequencyLimitMhz = (int?)null, resetCoreFrequencyLimit = false,
                    memoryOffsetKhz = (int?)null, coreOffsetKhz = (int?)null, vfOffsetsKhz = (int[]?)null,
                    VoltageLockMillivoltsSetting = target }), DateTimeOffset.UtcNow)
            { Revision = revision, Settings = new() { ["voltageLockMillivoltsSetting"] = SettingRequest.Set(target) } };
            publishedPage = page;
            var published = await runtime.ExecuteAsync(new PublishPresetCatalogCommand(Guid.NewGuid(), catalogRevision, [page])
                { ClientSessionId = handle.SessionId }, CancellationToken.None, fixture.Owner.ConnectionId, fixture.Owner.UserSid, fixture.Owner);
            Assert.AreEqual(CommandState.Applied, published.State, JsonSerializer.Serialize(published.Error));
            catalogRevision++;
        }
        Task<CommandResult> Apply(long revision)
        {
            var id = Guid.NewGuid();
            return runtime.ExecuteAsync(new ApplyControlRequestCommand(id,
                new(id, 0, ControlOrigin.ModeFollow, key.Mode, PerformanceMode.Balanced,
                    [new(ControlPageId.Gpu, true, key, revision)])) { ClientSessionId = handle.SessionId },
                cancellation.Token, fixture.Owner.ConnectionId, fixture.Owner.UserSid, fixture.Owner);
        }
        await Publish(850, 1);
        var first = await Apply(1);
        Assert.AreEqual(CommandState.Applied, first.State, JsonSerializer.Serialize(first.Error));
        Assert.AreEqual(1, setters);
        Assert.AreEqual(850_000u, BitConverter.ToUInt32(hardware, 28));
        var repeated = await Apply(1);
        Assert.AreEqual(CommandState.Applied, repeated.State, JsonSerializer.Serialize(repeated.Error));
        Assert.AreEqual(1, setters, "Same target must not call the setter again.");
        await Publish(875, 2);
        byte[] beforeTrial = hardware.ToArray();
        var prior = (await new ControlExecutionJournal(fixture.Root).ReadAsync(CancellationToken.None)).AppliedGpuVoltageLock;
        if (interruption != "none") afterProviderWrite = () =>
        {
            afterProviderWrite = null;
            if (interruption == "cancel") cancellation.Cancel();
            else
            {
                var changedPage = publishedPage! with { Revision = 3 };
                var publication = runtime.Execution.Catalog.Publish(new PublishPresetCatalogCommand(Guid.NewGuid(), catalogRevision, [changedPage]), fixture.Owner.UserSid);
                Assert.AreEqual(CommandState.Applied, publication.State);
            }
        };
        var changed = await Apply(2);
        if (interruption != "none")
        {
            Assert.AreNotEqual(CommandState.Applied, changed.State);
            Assert.AreEqual(3, setters, "An interrupted adjustment must immediately restore the previous target.");
            CollectionAssert.AreEqual(beforeTrial, hardware);
            var rolledBack = await new ControlExecutionJournal(fixture.Root).ReadAsync(CancellationToken.None);
            Assert.AreEqual(0, rolledBack.Unresolved.Length);
            Assert.IsNotNull(rolledBack.AppliedGpuVoltageLock);
            Assert.AreEqual(prior!.OperationId, rolledBack.AppliedGpuVoltageLock.OperationId);
            CollectionAssert.AreEqual(prior.GpuVoltageLock!.Target, rolledBack.AppliedGpuVoltageLock.GpuVoltageLock!.Target);
            var exit = await runtime.EndClientControlSessionAsync(Guid.NewGuid(), handle.SessionId, fixture.Owner, CancellationToken.None);
            Assert.AreEqual(CommandState.Applied, exit.State, JsonSerializer.Serialize(exit.Error));
            CollectionAssert.AreEqual(original, hardware);
            return;
        }
        Assert.AreEqual(CommandState.Applied, changed.State, JsonSerializer.Serialize(changed.Error));
        Assert.AreEqual(2, setters);
        Assert.AreEqual(875_000u, BitConverter.ToUInt32(hardware, 28));
        var applied = await new ControlExecutionJournal(fixture.Root).ReadAsync(CancellationToken.None);
        Assert.AreEqual(0, applied.Unresolved.Length);
        CollectionAssert.AreEqual(original, applied.AppliedGpuVoltageLock!.GpuVoltageLock!.Original);
        Assert.AreNotEqual(CommandState.Applied, (await Apply(1)).State);
        Assert.AreEqual(2, setters, "Stale preset revision cannot write.");
        var ended = await runtime.EndClientControlSessionAsync(Guid.NewGuid(), handle.SessionId, fixture.Owner, CancellationToken.None);
        Assert.AreEqual(CommandState.Applied, ended.State, JsonSerializer.Serialize(ended.Error));
        Assert.AreEqual(3, setters);
        CollectionAssert.AreEqual(original, hardware);
        var completed = await new ControlExecutionJournal(fixture.Root).ReadAsync(CancellationToken.None);
        Assert.IsNull(completed.AppliedGpuVoltageLock);
        Assert.AreEqual(0, completed.Unresolved.Length);
    }
}
