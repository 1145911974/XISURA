using System.Text.Json;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;
using Jiaolong.Service.Home;
using Jiaolong.Service.Storage;

namespace Jiaolong.Service.Tests;

[TestClass]
public sealed class FanBiosUpgradeRecoveryTests
{
    private static readonly HardwareIdentity V35Identity = new("MRID6-23", "MRID6_23_P_V35", "AMD Ryzen 7 7745HX with Radeon Graphics", "NVIDIA GeForce RTX 4070 Laptop GPU");
    private static readonly HardwareIdentity V39Identity = new("MRID6-23", "MRID6_23_P_V39", "AMD Ryzen 7 7745HX with Radeon Graphics", "NVIDIA GeForce RTX 4070 Laptop GPU");
    private static readonly string OwnerSid = "S-1-5-21-1000-2000-3000-500";
    private static readonly string MachineGuid = "11111111-1111-1111-1111-111111111111";
    private static readonly string FirmwareUuid = "22222222-2222-2222-2222-222222222222";

    private static ClientControlSessionSnapshot CreateSession(
        Guid serviceSessionId,
        Guid sessionId,
        long epoch,
        int processId,
        HardwareIdentity identity,
        ClientControlSessionPhase phase)
    {
        string key = DeviceRecoveryKey.Create(MachineGuid, FirmwareUuid, identity)!;
        var lighting = new KeyboardLightingPlan("Static", 100)
        {
            Red = 255,
            Green = 128,
            Blue = 0,
            BrightnessLevel = 3,
            LogoEnabled = true
        };
        var baseline = new ClientControlBaseline(PerformanceMode.Balanced, null, null, lighting, false, null);
        return new ClientControlSessionSnapshot(
            1, serviceSessionId,
            new ClientControlSessionHandle(sessionId, epoch, key, DateTimeOffset.UtcNow.AddMinutes(-5)),
            OwnerSid, 1, processId, DateTime.UtcNow.AddMinutes(-5).ToFileTimeUtc(),
            identity, baseline)
        {
            Phase = phase,
            BootStartedAtUtc = DateTimeOffset.UtcNow.AddHours(-1),
            PowerContinuity = new PowerContinuityEvidence(1, 1)
        };
    }

    [TestMethod]
    public void SameHardwarePlatform_matches_across_bios_versions_and_rejects_different_hardware()
    {
        Assert.IsTrue(ControlExecutionJournal.SameHardwarePlatform(V35Identity, V39Identity));
        Assert.IsFalse(ControlExecutionJournal.SameHardwarePlatform(V35Identity, V39Identity with { BoardProduct = "MRID6-24" }));
        Assert.IsFalse(ControlExecutionJournal.SameHardwarePlatform(V35Identity, V39Identity with { CpuModel = "AMD Ryzen 9 7945HX" }));
        Assert.IsFalse(ControlExecutionJournal.SameHardwarePlatform(V35Identity, V39Identity with { GpuName = "NVIDIA GeForce RTX 4060 Laptop GPU" }));
        Assert.IsFalse(ControlExecutionJournal.SameHardwarePlatform(V35Identity, null));
    }

    [TestMethod]
    public async Task CreateFanEcCheckpointWriterAsync_accepts_completed_archive_from_prior_bios()
    {
        string root = Path.Combine(Path.GetTempPath(), "XisuraFanBiosUpgradeTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var serviceSessionId = Guid.NewGuid();
            var priorSessionId = Guid.NewGuid();
            var currentSessionId = Guid.NewGuid();
            long priorEpoch = 100;
            long currentEpoch = 200;

            var archivedSession = CreateSession(serviceSessionId, priorSessionId, priorEpoch, 1001, V35Identity, ClientControlSessionPhase.Completed);
            var archivedRecovery = JsonSerializer.SerializeToElement(new
            {
                sessionId = priorSessionId,
                gpuRecoveryReady = true,
                steps = new[] { new { status = "Verified" } }
            });
            var priorScope = new FanEcRecoveryScope(serviceSessionId, priorEpoch, priorSessionId, OwnerSid, V35Identity);
            var priorEc = new FanEcRecoverySnapshot(
                priorScope,
                new FanEcRecoveryCheckpoint([], [], [], false)
                {
                    Unchanged = true,
                    MappingLease = new FanEcMappingLease(0, 0, [], false, true) { TargetWritesStarted = false }
                });
            await new AtomicJsonStore(Path.Combine(root, "completed-client-sessions"), priorSessionId.ToString("N") + ".json")
                .WriteAsync(new { Session = archivedSession, Recovery = archivedRecovery, FanEcRecovery = priorEc }, CancellationToken.None);

            var currentSession = CreateSession(serviceSessionId, currentSessionId, currentEpoch, 2002, V39Identity, ClientControlSessionPhase.Active);
            await new ClientControlSessionStore(root).WriteAsync(currentSession, CancellationToken.None);
            var opId = Guid.NewGuid();
            string[] fanKeys = ["fan.strategy", "fan.maximumRpm", "fan.fixedRpm", "fan.cpu", "fan.gpu", "fan.strongCooling"];
            var fields = fanKeys.ToDictionary(k => k, _ => new FieldExecutionState(opId, ControlOrigin.ManualLive, null, null, ApplyState.Unknown) { ClientSessionId = currentSessionId });
            var execState = new ControlExecutionState(1, currentEpoch, 1, ControlModeId.Office, PerformanceMode.Quiet, [], fields)
            { NativeModeApplyState = ApplyState.Confirmed };
            var recoveryScope = new ControlJournalRecoveryScope(
                serviceSessionId,
                fanKeys.ToDictionary(k => k, _ => new ControlFieldRecoveryScope(OwnerSid, currentEpoch, null, 1)),
                null, 0, null);
            var snapshot = new ControlJournalSnapshot(1, V39Identity, PerformanceMode.Quiet, execState, [])
            {
                CurrentOwnerSid = OwnerSid,
                RecoveryScope = recoveryScope,
                FanEcRecovery = priorEc
            };
            await new AtomicJsonStore(root, "control-execution.json").WriteAsync(snapshot, CancellationToken.None);

            var journal = new ControlExecutionJournal(root);
            var writer = await journal.CreateFanEcCheckpointWriterAsync(V39Identity, CancellationToken.None);
            Assert.IsNotNull(writer);
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
        }
    }

    [TestMethod]
    public void IsUnwrittenFailedFanRecovery_detects_failed_fan_command_without_current_session_ec_record()
    {
        var serviceSessionId = Guid.NewGuid();
        var priorSessionId = Guid.NewGuid();
        var currentSessionId = Guid.NewGuid();
        var currentSession = CreateSession(serviceSessionId, currentSessionId, 200, 2002, V39Identity, ClientControlSessionPhase.Active);

        var opId = Guid.NewGuid();
        var failedState = new ControlExecutionState(
            1, 200, 1, ControlModeId.Office, PerformanceMode.Quiet,
            [new PageApplyResult(ControlPageId.Fan, null, 0, ApplyState.Failed, [], [], [], "HardwareWriteFailed")],
            [])
        { NativeModeApplyState = ApplyState.Confirmed };
        var pending = new UnresolvedControlOperation(opId, DateTimeOffset.UtcNow, V39Identity, failedState)
        { OwnerSid = OwnerSid, CommandKind = nameof(SetFanControlCommand) };
        var priorEc = new FanEcRecoverySnapshot(
            new FanEcRecoveryScope(serviceSessionId, 100, priorSessionId, OwnerSid, V35Identity),
            new FanEcRecoveryCheckpoint([], [], [], false)
            {
                Unchanged = true,
                MappingLease = new FanEcMappingLease(0, 0, [], false, true) { TargetWritesStarted = false }
            });
        var snapshot = new ControlJournalSnapshot(1, V39Identity, PerformanceMode.Quiet, failedState, [pending])
        {
            CurrentOwnerSid = OwnerSid,
            RecoveryScope = new ControlJournalRecoveryScope(serviceSessionId, new(), null, 0, null),
            FanEcRecovery = priorEc
        };

        Assert.IsTrue(ControlExecutionJournal.IsUnwrittenFailedFanRecovery(currentSession, snapshot));

        var currentEc = priorEc with { Scope = new FanEcRecoveryScope(serviceSessionId, 200, currentSessionId, OwnerSid, V39Identity) };
        Assert.IsFalse(ControlExecutionJournal.IsUnwrittenFailedFanRecovery(currentSession, snapshot with { FanEcRecovery = currentEc }));
    }

    [TestMethod]
    public void IsUnwrittenFailedFanRecovery_accepts_two_entry_shutdown_release_shape_and_normalizes_journal()
    {
        var serviceSessionId = Guid.NewGuid();
        var priorSessionId = Guid.NewGuid();
        var currentSessionId = Guid.NewGuid();
        var currentSession = CreateSession(serviceSessionId, currentSessionId, 200, 2002, V39Identity, ClientControlSessionPhase.Closing);

        var setOp = Guid.NewGuid();
        var releaseOp = Guid.NewGuid();
        var curveField = new FieldExecutionState(Guid.NewGuid(), ControlOrigin.ManualLive,
            SettingRequest.Set(10), SettingRequest.Set(-50), ApplyState.Confirmed)
        { ClientSessionId = currentSessionId };
        var fanField = new FieldExecutionState(setOp, ControlOrigin.ManualLive, null, null, ApplyState.Unknown)
        { ClientSessionId = currentSessionId };
        var fields = new Dictionary<string, FieldExecutionState>
        {
            ["performance.negativeCurveOptimizer"] = curveField,
            ["fan.strategy"] = fanField,
            ["fan.maximumRpm"] = fanField,
            ["fan.fixedRpm"] = fanField,
            ["fan.cpu"] = fanField,
            ["fan.gpu"] = fanField,
            ["fan.strongCooling"] = fanField
        };

        var setFanState = new ControlExecutionState(
            1, 200, 1, ControlModeId.Office, PerformanceMode.Quiet,
            [new PageApplyResult(ControlPageId.Fan, null, 0, ApplyState.Failed, [], [], [], "HardwareWriteFailed")],
            fields)
        { NativeModeApplyState = ApplyState.Confirmed };
        var releaseFanState = new ControlExecutionState(
            8, 201, 0, ControlModeId.Office, PerformanceMode.Quiet,
            [new PageApplyResult(ControlPageId.Fan, null, 0, ApplyState.Unknown, [], [], [], "RollbackFailed")],
            fields)
        { NativeModeApplyState = ApplyState.Confirmed };

        var pendingSet = new UnresolvedControlOperation(setOp, DateTimeOffset.UtcNow, V39Identity, setFanState)
        { OwnerSid = OwnerSid, CommandKind = nameof(SetFanControlCommand) };
        var pendingRelease = new UnresolvedControlOperation(releaseOp, DateTimeOffset.UtcNow, V39Identity, releaseFanState)
        { OwnerSid = "service", CommandKind = nameof(ReleaseFanControlCommand) };

        var priorEc = new FanEcRecoverySnapshot(
            new FanEcRecoveryScope(serviceSessionId, 100, priorSessionId, OwnerSid, V35Identity),
            new FanEcRecoveryCheckpoint([], [], [], false)
            {
                Unchanged = true,
                MappingLease = new FanEcMappingLease(0, 0, [], false, true) { TargetWritesStarted = false }
            });
        var snapshot = new ControlJournalSnapshot(1, V39Identity, PerformanceMode.Quiet, releaseFanState, [pendingSet, pendingRelease])
        {
            CurrentOwnerSid = OwnerSid,
            RecoveryScope = new ControlJournalRecoveryScope(
                serviceSessionId,
                fields.Keys.ToDictionary(k => k, _ => new ControlFieldRecoveryScope(OwnerSid, 200, null, 1)),
                null, 0, null),
            FanEcRecovery = priorEc
        };

        Assert.IsTrue(ControlExecutionJournal.IsUnwrittenFailedFanRecovery(currentSession, snapshot));
        var normalized = ControlExecutionJournal.NormalizeUnwrittenFailedFanJournal(currentSession, snapshot);
        Assert.AreEqual(200L, normalized.Current!.HardwareEpoch);
        Assert.IsTrue(normalized.Unresolved.All(u => u.OwnerSid == OwnerSid && u.State.HardwareEpoch == 200L));
    }

    [TestMethod]
    public void IsActiveShutdownDeferredFanRelease_detects_active_session_interrupted_by_shutdown_release()
    {
        var serviceSessionId = Guid.NewGuid();
        var currentSessionId = Guid.NewGuid();
        var currentSession = CreateSession(serviceSessionId, currentSessionId, 200, 2002, V39Identity, ClientControlSessionPhase.Active);

        var opId = Guid.NewGuid();
        var fanField = new FieldExecutionState(opId, ControlOrigin.ManualLive, SettingRequest.Set("Auto"), SettingRequest.Set("Auto"), ApplyState.SubmittedUnverified)
        { ClientSessionId = currentSessionId };
        var fields = new Dictionary<string, FieldExecutionState>
        {
            ["fan.strategy"] = fanField,
            ["fan.cpu"] = fanField with { Baseline = null, LastWritten = null }
        };

        var releaseFanState = new ControlExecutionState(
            12, 201, 0, ControlModeId.Gaming, PerformanceMode.Balanced,
            [new PageApplyResult(ControlPageId.Fan, null, 0, ApplyState.Unknown, [], [], [], "RollbackFailed")],
            fields)
        { NativeModeApplyState = ApplyState.Confirmed };

        var pendingRelease = new UnresolvedControlOperation(Guid.NewGuid(), DateTimeOffset.UtcNow, V39Identity, releaseFanState)
        { OwnerSid = "service", CommandKind = nameof(ReleaseFanControlCommand) };

        var ecScope = new FanEcRecoveryScope(serviceSessionId, 200, currentSessionId, OwnerSid, V39Identity);
        var currentEc = new FanEcRecoverySnapshot(
            ecScope,
            new FanEcRecoveryCheckpoint(
                new Dictionary<ushort, byte> { [0x1060] = 128, [0x0B20] = 0, [0xC83C] = 0, [0xC83D] = 0 },
                new Dictionary<ushort, byte> { [0x1060] = 128, [0x0B20] = 0, [0xC83C] = 0, [0xC83D] = 0 },
                [],
                false)
            {
                MappingLease = new FanEcMappingLease(0, 128, [], true, false) { TargetWritesStarted = true }
            });

        var snapshot = new ControlJournalSnapshot(1, V39Identity, PerformanceMode.Balanced, releaseFanState, [pendingRelease])
        {
            CurrentOwnerSid = "service",
            RecoveryScope = new ControlJournalRecoveryScope(
                serviceSessionId,
                fields.Keys.ToDictionary(k => k, _ => new ControlFieldRecoveryScope(OwnerSid, 200, null, 12)),
                null, 0, null),
            FanEcRecovery = currentEc
        };

        Assert.IsTrue(ControlExecutionJournal.IsActiveShutdownDeferredFanRelease(currentSession, snapshot));

        var wrongEpoch = snapshot with { Current = releaseFanState with { HardwareEpoch = 200 } };
        Assert.IsFalse(ControlExecutionJournal.IsActiveShutdownDeferredFanRelease(currentSession, wrongEpoch));

        var otherSessionEc = currentEc with { Scope = ecScope with { ClientSessionId = Guid.NewGuid() } };
        Assert.IsFalse(ControlExecutionJournal.IsActiveShutdownDeferredFanRelease(currentSession, snapshot with { FanEcRecovery = otherSessionEc }));
    }

    [TestMethod]
    public void IsActiveShutdownDeferredFanRelease_detects_closing_session_with_end_and_shutdown_release()
    {
        var serviceSessionId = Guid.NewGuid();
        var currentSessionId = Guid.NewGuid();
        var endOpId = Guid.NewGuid();
        var closingSession = CreateSession(serviceSessionId, currentSessionId, 200, 2002, V39Identity, ClientControlSessionPhase.Closing);

        var strongField = new FieldExecutionState(endOpId, ControlOrigin.ManualLive,
            SettingRequest.Set(false), SettingRequest.Set(false), ApplyState.Confirmed)
        { ClientSessionId = currentSessionId };
        var fields = new Dictionary<string, FieldExecutionState> { ["fan.strongCooling"] = strongField };

        var endState = new ControlExecutionState(
            2, 200, 0, ControlModeId.Gaming, PerformanceMode.Balanced, [], fields)
        { NativeModeApplyState = ApplyState.Confirmed };
        var releaseFanState = endState with
        {
            Generation = 3,
            HardwareEpoch = 201,
            Pages = [new PageApplyResult(ControlPageId.Fan, null, 0, ApplyState.Unknown, [], [], [], "RollbackFailed")]
        };

        var pendingEnd = new UnresolvedControlOperation(endOpId, DateTimeOffset.UtcNow, V39Identity, endState)
        { OwnerSid = OwnerSid, CommandKind = "EndClientControlSession" };
        var pendingRelease = new UnresolvedControlOperation(Guid.NewGuid(), DateTimeOffset.UtcNow, V39Identity, releaseFanState)
        { OwnerSid = "service", CommandKind = nameof(ReleaseFanControlCommand) };

        var ecScope = new FanEcRecoveryScope(serviceSessionId, 200, currentSessionId, OwnerSid, V39Identity);
        var currentEc = new FanEcRecoverySnapshot(
            ecScope,
            new FanEcRecoveryCheckpoint(
                new Dictionary<ushort, byte> { [0x1060] = 128, [0x0B20] = 32, [0xC83C] = 0, [0xC83D] = 0 },
                new Dictionary<ushort, byte> { [0x1060] = 0, [0x0B20] = 0, [0xC83C] = 0, [0xC83D] = 0 },
                [],
                true)
            {
                MappingLease = new FanEcMappingLease(0, 0, [], true, true) { TargetWritesStarted = true }
            });

        var snapshot = new ControlJournalSnapshot(1, V39Identity, PerformanceMode.Balanced, releaseFanState, [pendingEnd, pendingRelease])
        {
            CurrentOwnerSid = "service",
            RecoveryScope = new ControlJournalRecoveryScope(
                serviceSessionId,
                fields.Keys.ToDictionary(k => k, _ => new ControlFieldRecoveryScope(OwnerSid, 200, null, 2)),
                null, 0, null),
            FanEcRecovery = currentEc
        };

        Assert.IsTrue(ControlExecutionJournal.IsActiveShutdownDeferredFanRelease(closingSession, snapshot));

        var activeWithEnd = CreateSession(serviceSessionId, currentSessionId, 200, 2002, V39Identity, ClientControlSessionPhase.Active);
        Assert.IsFalse(ControlExecutionJournal.IsActiveShutdownDeferredFanRelease(activeWithEnd, snapshot));

        var nonEmptyEndPages = pendingEnd with
        {
            State = endState with { Pages = [new PageApplyResult(ControlPageId.Fan, null, 0, ApplyState.Confirmed, [], [], [], null)] }
        };
        Assert.IsFalse(ControlExecutionJournal.IsActiveShutdownDeferredFanRelease(closingSession,
            snapshot with { Unresolved = [nonEmptyEndPages, pendingRelease] }));

        var wrongEpoch = snapshot with { Current = releaseFanState with { HardwareEpoch = 200 } };
        Assert.IsFalse(ControlExecutionJournal.IsActiveShutdownDeferredFanRelease(closingSession, wrongEpoch));
    }
}
