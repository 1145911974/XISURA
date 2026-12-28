using System.Reflection;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;
using Jiaolong.Hardware.Mechrevo.Wmi;
using Jiaolong.Service.Home;

namespace Jiaolong.Service.Tests;

public sealed partial class MiProviderLifecycleTests
{
    private static CommandResult NativeCooling(WindowsHomeHardwareProvider provider, bool enabled) =>
        (CommandResult)typeof(WindowsHomeHardwareProvider).GetMethod("ExecuteStrongCoolingLocked", Private)!
            .Invoke(provider, [new SetStrongCoolingCommand(Guid.NewGuid(), enabled), CancellationToken.None])!;

    [TestMethod]
    public async Task Native_cooling_both_directions_use_firmware_wal_without_ec_or_temperature_dependencies()
    {
        foreach (byte original in new byte[] { 0, 1 })
        {
            using var fixture = await FirmwareFixture.Create(original, (_, _, _) => throw new AssertFailedException("Native boost must not open EC."));
            fixture.Bus.BeforeWrite = () =>
            {
                var pending = new ControlExecutionJournal(fixture.Root).ReadAsync(CancellationToken.None).GetAwaiter().GetResult().FanFirmwareRecovery!;
                Assert.AreEqual(original, pending.OriginalBefore);
                Assert.IsNull(pending.Observed);
            };
            Assert.AreEqual(CommandState.Applied, NativeCooling(fixture.Provider, original == 0).State);
            Assert.AreEqual((byte)(1 - original), fixture.Bus.Value);
            Assert.AreEqual(original, (await fixture.Journal.ReadAsync(CancellationToken.None)).FanFirmwareRecovery!.OriginalBefore);
            fixture.Restore();
            Assert.AreEqual(original, fixture.Bus.Value);
            Assert.AreEqual(2, fixture.Bus.Writes);
            Assert.IsTrue(ControlExecutionJournal.FanFirmwareComplete((await fixture.Journal.ReadAsync(CancellationToken.None)).FanFirmwareRecovery!));
        }
    }

    [TestMethod]
    public async Task Native_cooling_reopens_both_original_values_and_restores_without_mapping_checkpoint()
    {
        foreach (byte original in new byte[] { 0, 1 })
        {
            using var fixture = await FirmwareFixture.Create(original, (_, _, _) => throw new AssertFailedException("Native recovery must not open EC."));
            Assert.AreEqual(CommandState.Applied, NativeCooling(fixture.Provider, original == 0).State);
            var store = new ClientControlSessionStore(fixture.Root);
            await store.WriteAsync((await store.ReadAsync(CancellationToken.None))! with { Phase = ClientControlSessionPhase.Closing },
                CancellationToken.None, requireExisting: true);
            var reopenedJournal = new ControlExecutionJournal(fixture.Root);
            using var reopened = new WindowsHomeHardwareProvider(reopenedJournal, (_, _, _) => throw new AssertFailedException("EC open"), () => false);
            foreach (string name in new[] { "identity", "compatibilityDecision", "miInterface" })
            {
                var field = typeof(WindowsHomeHardwareProvider).GetField(name, Private)!;
                field.SetValue(reopened, field.GetValue(fixture.Provider));
            }
            var operation = (await reopenedJournal.ReadAsync(CancellationToken.None)).Unresolved.Single().OperationId;
            using var admission = reopenedJournal.BindFanRecovery(new(operation, fixture.Scope));
            Assert.AreEqual(CommandState.Applied, (await reopened.RecoverSessionFanAsync(operation, fixture.Scope, CancellationToken.None)).State);
            Assert.AreEqual(original, fixture.Bus.Value);
            var saved = await reopenedJournal.ReadAsync(CancellationToken.None);
            Assert.IsNull(saved.FanEcRecovery);
            Assert.IsTrue(ControlExecutionJournal.FanFirmwareComplete(saved.FanFirmwareRecovery!));
        }
    }

    [TestMethod]
    public async Task Native_cooling_unknown_readback_and_external_state_keep_recovery_evidence_without_overwrite()
    {
        using var fixture = await FirmwareFixture.Create(0, (_, _, _) => throw new AssertFailedException("EC open"));
        fixture.Bus.FailReadAfterWrite = true;
        Assert.AreEqual(CommandState.RecoveryRequired, NativeCooling(fixture.Provider, true).State);
        Assert.IsNull((await fixture.Journal.ReadAsync(CancellationToken.None)).FanFirmwareRecovery!.Observed);
        fixture.Bus.FailReadAfterWrite = fixture.Bus.ReadUnavailable = false;
        fixture.Bus.Value = 2;
        int writes = fixture.Bus.Writes;
        Assert.ThrowsExactly<IOException>(() => fixture.Restore());
        Assert.AreEqual(writes, fixture.Bus.Writes);
        fixture.Bus.Value = 1;
        fixture.Restore();
        Assert.AreEqual((byte)0, fixture.Bus.Value);
    }

    [TestMethod]
    public async Task Native_cooling_keep_detaches_software_ownership_without_reverting_firmware_on_dispose()
    {
        using var fixture = await FirmwareFixture.Create(0, (_, _, _) => throw new AssertFailedException("EC open"));
        Assert.AreEqual(CommandState.Applied, NativeCooling(fixture.Provider, true).State);
        int writes = fixture.Bus.Writes;
        await fixture.Provider.RetainClientNativeCoolingAsync(CancellationToken.None);
        fixture.Provider.Dispose();
        Assert.AreEqual((byte)1, fixture.Bus.Value);
        Assert.AreEqual(writes, fixture.Bus.Writes);
        Assert.IsNull(typeof(WindowsHomeHardwareProvider).GetField("fanPreviousStrongCooling", Private)!.GetValue(fixture.Provider));
        Assert.IsNull(typeof(WindowsHomeHardwareProvider).GetField("fanTimer", Private)!.GetValue(fixture.Provider));
    }

    [TestMethod]
    public async Task Retain_client_native_cooling_rejects_active_ec_fan_plan()
    {
        var ports = new BldingLifecycleTests.PortBus();
        ports.Registers[0x1060] = 0x80;
        using var fixture = await FirmwareFixture.Create(0, (allowed, readAllowed, writer) => ports.Create(writer, allowed, readAllowed));
        var transport = (BldingFanEcTransport)InvokeMappingProvider(fixture.Provider, "CreateFanTransport")!;
        typeof(WindowsHomeHardwareProvider).GetField("fanTransport", Private)!.SetValue(fixture.Provider, transport);
        typeof(WindowsHomeHardwareProvider).GetField("activeFanPlan", Private)!.SetValue(fixture.Provider,
            new FanControlPlan([new(40, 20), new(80, 90)]) { Strategy = "Fixed", FixedRpm = 3000 });
        await Assert.ThrowsExactlyAsync<InvalidDataException>(() => fixture.Provider.RetainClientNativeCoolingAsync(CancellationToken.None));
    }

    [TestMethod]
    public async Task Native_cooling_toggle_on_and_off_marks_firmware_checkpoint_complete_without_extra_restore_write()
    {
        using var fixture = await FirmwareFixture.Create(0, (_, _, _) => throw new AssertFailedException("Native boost must not open EC."));
        Assert.AreEqual(CommandState.Applied, NativeCooling(fixture.Provider, true).State);
        Assert.IsFalse(ControlExecutionJournal.FanFirmwareComplete((await fixture.Journal.ReadAsync(CancellationToken.None)).FanFirmwareRecovery!));

        Assert.AreEqual(CommandState.Applied, NativeCooling(fixture.Provider, false).State);
        var settled = (await fixture.Journal.ReadAsync(CancellationToken.None)).FanFirmwareRecovery!;
        Assert.IsTrue(ControlExecutionJournal.FanFirmwareComplete(settled));
        Assert.AreEqual(2, fixture.Bus.Writes);

        fixture.Restore();
        Assert.AreEqual(2, fixture.Bus.Writes);

        Assert.AreEqual(CommandState.Applied, NativeCooling(fixture.Provider, true).State);
        Assert.IsFalse(ControlExecutionJournal.FanFirmwareComplete((await fixture.Journal.ReadAsync(CancellationToken.None)).FanFirmwareRecovery!));
    }

    [TestMethod]
    public async Task V39_strong_cooling_drives_ec_max_targets_and_cleanly_releases_both_ec_and_firmware_on_off()
    {
        var ports = new BldingLifecycleTests.PortBus { WriteOnlyMapping = true, ConsumeFanRequests = true, MappingGatesTargets = true };
        ports.Registers[0x2000] = 0x55;
        ports.Registers[0x2001] = 0x70;
        ports.Registers[0x2002] = 0x02;
        ports.Registers[0x1060] = 0x00;
        using var fixture = await FirmwareFixture.Create(0,
            (allowed, readAllowed, writer) => ports.Create(writer, allowed, readAllowed, allowWriteOnlyMapping: true),
            biosVersion: "MRID6_23_P_V39");

        var readStrongState = typeof(WindowsHomeHardwareProvider).GetMethod("ReadStrongCoolingStateLocked", Private)!;

        var onResult = NativeCooling(fixture.Provider, true);
        Assert.AreEqual(CommandState.Applied, onResult.State);
        Assert.AreEqual((byte)0, fixture.Bus.Value);
        Assert.AreEqual((byte)68, ports.Registers[0xC83C]);
        Assert.AreEqual((byte)68, ports.Registers[0xC83D]);
        Assert.AreEqual(true, (bool?)readStrongState.Invoke(fixture.Provider, [false]));

        var idempotent = NativeCooling(fixture.Provider, true);
        Assert.AreEqual(CommandState.Applied, idempotent.State);
        Assert.AreEqual(HardwareMutation.NoMutation, idempotent.Mutation);
        Assert.AreEqual((byte)0, fixture.Bus.Value);
        Assert.AreEqual((byte)68, ports.Registers[0xC83C]);
        Assert.AreEqual((byte)68, ports.Registers[0xC83D]);

        var offResult = NativeCooling(fixture.Provider, false);
        Assert.AreEqual(CommandState.Applied, offResult.State);
        Assert.AreEqual((byte)0, fixture.Bus.Value);
        Assert.AreEqual((byte)0, ports.Registers[0xC83C]);
        Assert.AreEqual((byte)0, ports.Registers[0xC83D]);
        Assert.AreEqual(false, (bool?)readStrongState.Invoke(fixture.Provider, [false]));
        Assert.IsNotNull(typeof(WindowsHomeHardwareProvider).GetField("fanTransport", Private)!.GetValue(fixture.Provider));

        Thread.Sleep(25);
        var observedAfterUtc = DateTimeOffset.UtcNow;
        var executeFan = typeof(WindowsHomeHardwareProvider).GetMethod("ExecuteFanLocked", Private)!;
        var releaseResult = (CommandResult)executeFan.Invoke(fixture.Provider,
            [new ReleaseFanControlCommand(Guid.NewGuid(), ReleaseReason.SessionEnded), CancellationToken.None])!;
        Assert.AreEqual(CommandState.Applied, releaseResult.State);
        Assert.IsNull(typeof(WindowsHomeHardwareProvider).GetField("fanTransport", Private)!.GetValue(fixture.Provider));

        var refreshed = (FanEcMappingState?)typeof(WindowsHomeHardwareProvider).GetMethod("ReadFanEcMappingLocked", Private)!
            .Invoke(fixture.Provider, null);
        Assert.IsNotNull(refreshed);
        Assert.IsTrue(refreshed.Restored);
        Assert.IsTrue(refreshed.TargetReleaseVerified);
        Assert.IsTrue(refreshed.CapturedAtUtc >= observedAfterUtc);

        var saved = await fixture.Journal.ReadAsync(CancellationToken.None);
        Assert.IsTrue(saved.FanEcRecovery!.Checkpoint.Released);
        Assert.IsTrue(saved.FanEcRecovery.Checkpoint.MappingLease!.Restored);
        Assert.IsNull(saved.FanFirmwareRecovery);
    }

    [TestMethod]
    public async Task V39_strong_cooling_on_off_on_reacquires_fresh_ec_lease_and_rolls_back_on_ec_failure()
    {
        var ports = new BldingLifecycleTests.PortBus { WriteOnlyMapping = true, ConsumeFanRequests = true, MappingGatesTargets = true };
        ports.Registers[0x2000] = 0x55;
        ports.Registers[0x2001] = 0x70;
        ports.Registers[0x2002] = 0x02;
        ports.Registers[0x1060] = 0x00;
        using var fixture = await FirmwareFixture.Create(0,
            (allowed, readAllowed, writer) => ports.Create(writer, allowed, readAllowed, allowWriteOnlyMapping: true),
            biosVersion: "MRID6_23_P_V39");

        Assert.AreEqual(CommandState.Applied, NativeCooling(fixture.Provider, true).State);
        Assert.AreEqual(CommandState.Applied, NativeCooling(fixture.Provider, false).State);
        Assert.AreEqual(CommandState.Applied, NativeCooling(fixture.Provider, true).State);
        Assert.AreEqual((byte)0, fixture.Bus.Value);
        Assert.AreEqual((byte)68, ports.Registers[0xC83C]);
        Assert.AreEqual((byte)68, ports.Registers[0xC83D]);
        Assert.AreEqual(CommandState.Applied, NativeCooling(fixture.Provider, false).State);
        Assert.AreEqual((byte)0, fixture.Bus.Value);
        Assert.AreEqual((byte)0, ports.Registers[0xC83C]);
        Assert.AreEqual((byte)0, ports.Registers[0xC83D]);

        var executeFan = typeof(WindowsHomeHardwareProvider).GetMethod("ExecuteFanLocked", Private)!;
        var sessionEndFirst = (CommandResult)executeFan.Invoke(fixture.Provider,
            [new ReleaseFanControlCommand(Guid.NewGuid(), ReleaseReason.SessionEnded), CancellationToken.None])!;
        Assert.AreEqual(CommandState.Applied, sessionEndFirst.State);
        Assert.IsNull(typeof(WindowsHomeHardwareProvider).GetField("fanTransport", Private)!.GetValue(fixture.Provider));
        var completed = await fixture.Journal.ReadAsync(CancellationToken.None);
        Assert.IsTrue(completed.FanEcRecovery!.Checkpoint.MappingLease!.Restored);

        // Fail EC target write while ON and verify rollback unwinds targets/WMI 20 flag, then SessionEnded restores mapping.
        ports.IgnoreValueWrite = (address, value) => address == 0xC83D && value != 0;
        var failed = NativeCooling(fixture.Provider, true);
        Assert.AreEqual(CommandState.Rejected, failed.State);
        Assert.AreEqual((byte)0, fixture.Bus.Value);
        Assert.AreEqual((byte)0, ports.Registers[0xC83C]);
        Assert.AreEqual((byte)0, ports.Registers[0xC83D]);
        var readStrongState = typeof(WindowsHomeHardwareProvider).GetMethod("ReadStrongCoolingStateLocked", Private)!;
        Assert.AreEqual(false, (bool?)readStrongState.Invoke(fixture.Provider, [false]));

        var sessionEndRollback = (CommandResult)executeFan.Invoke(fixture.Provider,
            [new ReleaseFanControlCommand(Guid.NewGuid(), ReleaseReason.SessionEnded), CancellationToken.None])!;
        Assert.AreEqual(CommandState.Applied, sessionEndRollback.State);
        Assert.AreEqual((byte)0x00, ports.LatchedMapping);
        Assert.IsNull(typeof(WindowsHomeHardwareProvider).GetField("fanTransport", Private)!.GetValue(fixture.Provider));
        var rolledBack = await fixture.Journal.ReadAsync(CancellationToken.None);
        Assert.IsTrue(rolledBack.FanEcRecovery!.Checkpoint.Released || rolledBack.FanEcRecovery.Checkpoint.Unchanged);
        Assert.IsTrue(rolledBack.FanEcRecovery.Checkpoint.MappingLease!.Restored);

        // Baseline WMI 20 == 1 must be cleared 1 -> 0 while EC boost is active and restored to 1 on SessionEnded.
        var baselineOnePorts = new BldingLifecycleTests.PortBus { WriteOnlyMapping = true, ConsumeFanRequests = true, MappingGatesTargets = true };
        baselineOnePorts.Registers[0x2000] = 0x55;
        baselineOnePorts.Registers[0x2001] = 0x70;
        baselineOnePorts.Registers[0x2002] = 0x02;
        baselineOnePorts.Registers[0x1060] = 0x00;
        using var baselineOne = await FirmwareFixture.Create(1,
            (allowed, readAllowed, writer) => baselineOnePorts.Create(writer, allowed, readAllowed, allowWriteOnlyMapping: true),
            biosVersion: "MRID6_23_P_V39");
        Assert.AreEqual(CommandState.Applied, NativeCooling(baselineOne.Provider, true).State);
        Assert.AreEqual((byte)0, baselineOne.Bus.Value);
        Assert.AreEqual((byte)68, baselineOnePorts.Registers[0xC83C]);
        Assert.AreEqual((byte)68, baselineOnePorts.Registers[0xC83D]);
        var endBaselineOne = (CommandResult)executeFan.Invoke(baselineOne.Provider,
            [new ReleaseFanControlCommand(Guid.NewGuid(), ReleaseReason.SessionEnded), CancellationToken.None])!;
        Assert.AreEqual(CommandState.Applied, endBaselineOne.State);
        Assert.AreEqual((byte)1, baselineOne.Bus.Value);
        var savedBaselineOne = await baselineOne.Journal.ReadAsync(CancellationToken.None);
        Assert.IsTrue(ControlExecutionJournal.FanFirmwareComplete(savedBaselineOne.FanFirmwareRecovery!));
    }

    [TestMethod]
    public async Task V39_strong_cooling_baseline_one_avoids_redundant_wmi_bounce_on_off()
    {
        var ports = new BldingLifecycleTests.PortBus { WriteOnlyMapping = true, ConsumeFanRequests = true, MappingGatesTargets = true };
        ports.Registers[0x2000] = 0x55;
        ports.Registers[0x2001] = 0x70;
        ports.Registers[0x2002] = 0x02;
        ports.Registers[0x1060] = 0x00;
        using var fixture = await FirmwareFixture.Create(1,
            (allowed, readAllowed, writer) => ports.Create(writer, allowed, readAllowed, allowWriteOnlyMapping: true),
            biosVersion: "MRID6_23_P_V39");

        Assert.AreEqual(CommandState.Applied, NativeCooling(fixture.Provider, true).State);
        Assert.AreEqual(1, fixture.Bus.Writes, "Turning ON should only clear WMI 20 from 1 -> 0 once.");
        Assert.AreEqual((byte)0, fixture.Bus.Value);
        Assert.AreEqual((byte)68, ports.Registers[0xC83C]);
        Assert.AreEqual((byte)68, ports.Registers[0xC83D]);

        Assert.AreEqual(CommandState.Applied, NativeCooling(fixture.Provider, false).State);
        Assert.AreEqual(1, fixture.Bus.Writes, "Turning OFF must not bounce WMI 20 back to 1 then back to 0.");
        Assert.AreEqual((byte)0, fixture.Bus.Value);
        Assert.AreEqual((byte)0, ports.Registers[0xC83C]);
        Assert.AreEqual((byte)0, ports.Registers[0xC83D]);

        var executeFan = typeof(WindowsHomeHardwareProvider).GetMethod("ExecuteFanLocked", Private)!;
        var sessionEnd = (CommandResult)executeFan.Invoke(fixture.Provider,
            [new ReleaseFanControlCommand(Guid.NewGuid(), ReleaseReason.SessionEnded), CancellationToken.None])!;
        Assert.AreEqual(CommandState.Applied, sessionEnd.State);
        Assert.AreEqual(2, fixture.Bus.Writes, "Only SessionEnded should restore baseline WMI 20 = 1.");
        Assert.AreEqual((byte)1, fixture.Bus.Value);
    }

    [TestMethod]
    public async Task V39_strong_cooling_reports_false_at_startup_even_when_firmware_flag_is_one_and_engages_ec_on_first_enable()
    {
        var ports = new BldingLifecycleTests.PortBus { WriteOnlyMapping = true, ConsumeFanRequests = true, MappingGatesTargets = true };
        ports.Registers[0x2000] = 0x55;
        ports.Registers[0x2001] = 0x70;
        ports.Registers[0x2002] = 0x02;
        ports.Registers[0x1060] = 0x00;
        using var fixture = await FirmwareFixture.Create(1,
            (allowed, readAllowed, writer) => ports.Create(writer, allowed, readAllowed, allowWriteOnlyMapping: true),
            seed: async f =>
            {
                var sessionPath = Path.Combine(f.Root, "client-control-session.json");
                var node = System.Text.Json.Nodes.JsonNode.Parse(await File.ReadAllTextAsync(sessionPath))!;
                node["baseline"]!["strongCooling"] = false;
                node["baseline"]!["strongCoolingFirmwareFlag"] = true;
                await File.WriteAllTextAsync(sessionPath, node.ToJsonString());
            },
            biosVersion: "MRID6_23_P_V39");

        var readStrongState = typeof(WindowsHomeHardwareProvider).GetMethod("ReadStrongCoolingStateLocked", Private)!;
        Assert.AreEqual(false, (bool?)readStrongState.Invoke(fixture.Provider, [true]));

        var onResult = NativeCooling(fixture.Provider, true);
        Assert.AreEqual(CommandState.Applied, onResult.State);
        Assert.AreEqual((byte)0, fixture.Bus.Value);
        Assert.AreEqual((byte)68, ports.Registers[0xC83C]);
        Assert.AreEqual((byte)68, ports.Registers[0xC83D]);
        Assert.AreEqual(true, (bool?)readStrongState.Invoke(fixture.Provider, [false]));
        Assert.AreEqual((byte)1, (await fixture.Journal.ReadAsync(CancellationToken.None)).FanFirmwareRecovery!.OriginalBefore);

        var offResult = NativeCooling(fixture.Provider, false);
        Assert.AreEqual(CommandState.Applied, offResult.State);
        Assert.AreEqual((byte)0, ports.Registers[0xC83C]);
        Assert.AreEqual((byte)0, ports.Registers[0xC83D]);
        Assert.AreEqual(false, (bool?)readStrongState.Invoke(fixture.Provider, [false]));

        var executeFan = typeof(WindowsHomeHardwareProvider).GetMethod("ExecuteFanLocked", Private)!;
        var sessionEnd = (CommandResult)executeFan.Invoke(fixture.Provider,
            [new ReleaseFanControlCommand(Guid.NewGuid(), ReleaseReason.SessionEnded), CancellationToken.None])!;
        Assert.AreEqual(CommandState.Applied, sessionEnd.State);
        Assert.AreEqual((byte)1, fixture.Bus.Value);
        Assert.IsTrue(ControlExecutionJournal.FanFirmwareComplete((await fixture.Journal.ReadAsync(CancellationToken.None)).FanFirmwareRecovery!));
        Assert.AreEqual(false, (bool?)readStrongState.Invoke(fixture.Provider, [true]));
    }

    [TestMethod]
    public void Legacy_v153_strong_cooling_upgrade_matches_only_when_firmware_flag_is_unchanged_and_ec_is_off()
    {
        var expectedTrue = SettingRequest.Set(true);
        var observedFalse = SettingRequest.Set(false);

        Assert.IsTrue(HomeServiceRuntime.LegacyStrongCoolingMatches(
            expectedTrue, observedFalse, hasStrongCoolingWrite: false,
            baselineFirmwareFlag: null, actualStrongCooling: false, actualFirmwareFlag: true));

        Assert.IsFalse(HomeServiceRuntime.LegacyStrongCoolingMatches(
            expectedTrue, observedFalse, hasStrongCoolingWrite: false,
            baselineFirmwareFlag: null, actualStrongCooling: false, actualFirmwareFlag: false));

        Assert.IsFalse(HomeServiceRuntime.LegacyStrongCoolingMatches(
            expectedTrue, observedFalse, hasStrongCoolingWrite: true,
            baselineFirmwareFlag: null, actualStrongCooling: false, actualFirmwareFlag: true));

        Assert.IsFalse(HomeServiceRuntime.LegacyStrongCoolingMatches(
            expectedTrue, observedFalse, hasStrongCoolingWrite: false,
            baselineFirmwareFlag: true, actualStrongCooling: false, actualFirmwareFlag: true));
    }
}
