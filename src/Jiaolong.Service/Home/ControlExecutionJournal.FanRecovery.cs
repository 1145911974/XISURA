using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Jiaolong.Service.Home;

public sealed record FanEcRecoveryCheckpoint(Dictionary<ushort, byte> Baseline, Dictionary<ushort, byte> Expected,
    Dictionary<ushort, byte[]> Pending, bool Released)
{
    public bool Unchanged { get; init; }
    public FanEcMappingLease? MappingLease { get; init; }
}
public sealed record FanEcMappingLease([property: JsonRequired] byte Original, [property: JsonRequired] byte Expected,
    [property: JsonRequired] byte[] Pending, [property: JsonRequired] bool TargetsCaptured, [property: JsonRequired] bool Restored)
{
    [JsonRequired] public bool TargetWritesStarted { get; init; }
}
public sealed record FanEcRecoveryScope(Guid ServiceSessionId, long HardwareEpoch, Guid ClientSessionId,
    string OwnerSid, HardwareIdentity Identity);
public sealed record FanEcRecoverySnapshot(FanEcRecoveryScope Scope, FanEcRecoveryCheckpoint Checkpoint);

public sealed partial class ControlExecutionJournal
{
    internal static bool SameHardwarePlatform(HardwareIdentity? left, HardwareIdentity? right) =>
        left is not null && right is not null &&
        !string.IsNullOrWhiteSpace(left.BoardProduct) && !string.IsNullOrWhiteSpace(left.CpuModel) && !string.IsNullOrWhiteSpace(left.GpuName) &&
        string.Equals(left.BoardProduct.Trim(), right.BoardProduct.Trim(), StringComparison.OrdinalIgnoreCase) &&
        string.Equals(left.CpuModel.Trim(), right.CpuModel.Trim(), StringComparison.OrdinalIgnoreCase) &&
        string.Equals(left.GpuName.Trim(), right.GpuName.Trim(), StringComparison.OrdinalIgnoreCase);

    internal static bool IsUnwrittenFailedFanRecovery(ClientControlSessionSnapshot capture, ControlJournalSnapshot saved)
    {
        if (capture.Baseline.ActiveFanControlPlan is not null || capture.Baseline.StrongCooling != false ||
            saved.RecoveryScope?.FanOwnerClientSessionId is not null ||
            saved.FanEcRecovery is { } ec && (ec.Scope.ClientSessionId == capture.Handle.SessionId ||
                !SameHardwarePlatform(ec.Scope.Identity, capture.Identity) || !FanCheckpointComplete(ec.Checkpoint)) ||
            saved.FanFirmwareRecovery is { } firmware && (firmware.Scope.ClientSessionId == capture.Handle.SessionId ||
                !SameHardwarePlatform(firmware.Scope.Identity, capture.Identity) || !FanFirmwareComplete(firmware)))
            return false;

        bool MatchesSetFan(UnresolvedControlOperation item) =>
            item.CommandKind == nameof(SetFanControlCommand) &&
            item.OwnerSid == capture.OwnerSid &&
            item.Identity == capture.Identity &&
            item.State.HardwareEpoch == capture.Handle.HardwareEpoch &&
            item.State.Pages is [{ Page: ControlPageId.Fan, State: ApplyState.Failed, ErrorCode: "HardwareWriteFailed" }];

        if (saved.Unresolved is [var single])
            return MatchesSetFan(single);

        if (saved.Unresolved is not [var first, var second] || capture.Handle.HardwareEpoch >= long.MaxValue)
            return false;

        UnresolvedControlOperation? setFan = MatchesSetFan(first) ? first : MatchesSetFan(second) ? second : null;
        if (setFan is null)
            return false;

        var shutdownRelease = ReferenceEquals(setFan, first) ? second : first;
        var setFanFields = JsonSerializer.SerializeToElement(setFan.State.Fields);
        return shutdownRelease.CommandKind == nameof(ReleaseFanControlCommand) &&
            shutdownRelease.OwnerSid == "service" &&
            shutdownRelease.Identity == capture.Identity &&
            shutdownRelease.State.HardwareEpoch == capture.Handle.HardwareEpoch + 1 &&
            shutdownRelease.State.Pages is [{ Page: ControlPageId.Fan, State: ApplyState.Unknown, ErrorCode: "RollbackFailed" }] &&
            shutdownRelease.GpuRecovery is null &&
            shutdownRelease.GpuAttempt is null &&
            shutdownRelease.GpuVoltageBoost is null &&
            shutdownRelease.GpuVoltageLock is null &&
            shutdownRelease.NativeModeAttempt is null &&
            shutdownRelease.State.PendingStep is null &&
            shutdownRelease.State.CpuWriteBatch is null &&
            shutdownRelease.State.WindowsWriteProofHash is null &&
            shutdownRelease.State.NativeModeOwnerClientSessionId is null &&
            shutdownRelease.State.WindowsScopeSessionId is null &&
            shutdownRelease.State.NativeModeApplyState == ApplyState.Confirmed &&
            JsonElement.DeepEquals(JsonSerializer.SerializeToElement(shutdownRelease.State.Fields), setFanFields) &&
            saved.Current is not null &&
            saved.Current.HardwareEpoch == capture.Handle.HardwareEpoch + 1 &&
            JsonElement.DeepEquals(JsonSerializer.SerializeToElement(saved.Current.Fields), setFanFields);
    }

    internal static ControlJournalSnapshot NormalizeUnwrittenFailedFanJournal(ClientControlSessionSnapshot session, ControlJournalSnapshot saved) =>
        saved with
        {
            Current = saved.Current is null ? null : saved.Current with { HardwareEpoch = session.Handle.HardwareEpoch },
            Unresolved = saved.Unresolved.Select(item => item.CommandKind == nameof(ReleaseFanControlCommand) && item.OwnerSid == "service"
                ? item with { OwnerSid = session.OwnerSid, State = item.State with { HardwareEpoch = session.Handle.HardwareEpoch } }
                : item).ToArray()
        };

    internal static bool IsActiveShutdownDeferredFanRelease(ClientControlSessionSnapshot capture, ControlJournalSnapshot saved)
    {
        if (capture.Phase is not (ClientControlSessionPhase.Active or ClientControlSessionPhase.Closing) ||
            capture.Handle.HardwareEpoch >= long.MaxValue || saved.Identity != capture.Identity ||
            saved.Current is not { } current || current.HardwareEpoch != capture.Handle.HardwareEpoch + 1 ||
            current.Pages is not [{ Page: ControlPageId.Fan, State: ApplyState.Unknown, ErrorCode: "RollbackFailed" }] ||
            current.PendingStep is not null || current.CpuWriteBatch is not null || current.WindowsWriteProofHash is not null ||
            current.Fields is not { Count: > 0 } ||
            !current.Fields.Keys.Any(k => k.StartsWith("fan.", StringComparison.OrdinalIgnoreCase)) ||
            current.Fields.Values.Any(f => f is null || f.ClientSessionId != capture.Handle.SessionId) ||
            current.NativeModeOwnerClientSessionId is not null && current.NativeModeOwnerClientSessionId != capture.Handle.SessionId ||
            current.WindowsScopeSessionId is not null && current.WindowsScopeSessionId != capture.Handle.SessionId ||
            !IsShutdownDeferredFanUnresolved(capture, current, saved.Unresolved) ||
            saved.RecoveryScope is not { } recoveryScope ||
            recoveryScope.ServiceSessionId != capture.ServiceSessionId ||
            recoveryScope.Fields.Count != current.Fields.Count ||
            recoveryScope.Fields.Any(pair => !current.Fields.ContainsKey(pair.Key) ||
                !(pair.Value.OwnerSid == capture.OwnerSid || pair.Value.OwnerSid == HomeServiceRuntime.AutomaticCatalogOwner(capture.OwnerSid)) ||
                pair.Value.HardwareEpoch != capture.Handle.HardwareEpoch) ||
            current.NativeModeOwnerClientSessionId is not null && recoveryScope.NativeModeEpoch != capture.Handle.HardwareEpoch ||
            recoveryScope.FanOwnerClientSessionId is not null && recoveryScope.FanOwnerClientSessionId != capture.Handle.SessionId)
            return false;

        var fanScope = new FanEcRecoveryScope(capture.ServiceSessionId, capture.Handle.HardwareEpoch,
            capture.Handle.SessionId, capture.OwnerSid, capture.Identity);
        return saved.FanEcRecovery?.Scope == fanScope || IsFanFirmwareOnlyRecovery(capture, saved);
    }

    private static bool IsShutdownDeferredFanUnresolved(
        ClientControlSessionSnapshot capture,
        ControlExecutionState current,
        UnresolvedControlOperation[] unresolved)
    {
        bool IsShutdownRelease(UnresolvedControlOperation item) =>
            item.CommandKind == nameof(ReleaseFanControlCommand) &&
            item.OwnerSid == "service" &&
            item.Identity == capture.Identity &&
            item.GpuRecovery is null && item.GpuAttempt is null &&
            item.GpuVoltageBoost is null && item.GpuVoltageLock is null && item.NativeModeAttempt is null &&
            JsonElement.DeepEquals(JsonSerializer.SerializeToElement(item.State), JsonSerializer.SerializeToElement(current));

        if (unresolved is [var single])
            return IsShutdownRelease(single);

        if (unresolved is not [var first, var second])
            return false;

        UnresolvedControlOperation? release = IsShutdownRelease(first) ? first : IsShutdownRelease(second) ? second : null;
        if (release is null) return false;
        var priorFan = ReferenceEquals(release, first) ? second : first;
        bool validPriorFan =
            (priorFan.CommandKind is nameof(SetFanControlCommand) or nameof(SetStrongCoolingCommand) &&
             priorFan.State.Pages is [{ Page: ControlPageId.Fan, State: ApplyState.Unknown or ApplyState.Failed, ErrorCode: "RollbackFailed" or "HardwareWriteFailed" }]) ||
            (capture.Phase == ClientControlSessionPhase.Closing &&
             priorFan.CommandKind == "EndClientControlSession" &&
             priorFan.State.Pages is [] or [{ Page: ControlPageId.Fan, State: ApplyState.SubmittedUnverified, ErrorCode: null }]);
        return validPriorFan &&
            priorFan.OwnerSid == capture.OwnerSid &&
            priorFan.Identity == capture.Identity &&
            priorFan.GpuRecovery is null && priorFan.GpuAttempt is null &&
            priorFan.GpuVoltageBoost is null && priorFan.GpuVoltageLock is null && priorFan.NativeModeAttempt is null &&
            priorFan.State.HardwareEpoch == capture.Handle.HardwareEpoch &&
            priorFan.State.PendingStep is null && priorFan.State.CpuWriteBatch is null && priorFan.State.WindowsWriteProofHash is null &&
            priorFan.State.WindowsScopeSessionId is null &&
            priorFan.State.Fields is not null &&
            priorFan.State.Fields.Values.All(field => field is not null && field.ClientSessionId == capture.Handle.SessionId);
    }

    private static bool IsActiveShutdownDeferredFanReleaseForScope(ControlJournalSnapshot saved, FanEcRecoveryScope scope) =>
        scope.HardwareEpoch < long.MaxValue &&
        saved.Current?.HardwareEpoch == scope.HardwareEpoch + 1 &&
        saved.Unresolved is [var pending] &&
        pending.CommandKind == nameof(ReleaseFanControlCommand) &&
        pending.OwnerSid == "service" &&
        pending.Identity == scope.Identity &&
        pending.State.HardwareEpoch == scope.HardwareEpoch + 1 &&
        pending.State.Pages is [{ Page: ControlPageId.Fan, State: ApplyState.Unknown, ErrorCode: "RollbackFailed" }] &&
        saved.FanEcRecovery?.Scope == scope;

    internal static bool IsFanFirmwareOnlyRecovery(ClientControlSessionSnapshot capture, ControlJournalSnapshot saved) =>
        (capture.Baseline.StrongCoolingFirmwareFlag ?? capture.Baseline.StrongCooling) is bool original && (saved.FanEcRecovery is null ||
            saved.FanEcRecovery.Scope.ClientSessionId != capture.Handle.SessionId &&
            SameHardwarePlatform(saved.FanEcRecovery.Scope.Identity, capture.Identity) && FanCheckpointComplete(saved.FanEcRecovery.Checkpoint)) &&
        saved.FanFirmwareRecovery is { } firmware && firmware.OriginalBefore == (original ? 1 : 0) && firmware.Scope ==
            new FanEcRecoveryScope(capture.ServiceSessionId, capture.Handle.HardwareEpoch, capture.Handle.SessionId, capture.OwnerSid, capture.Identity);

    internal async Task RecordFanEcCheckpointAsync(FanEcRecoveryScope scope, FanEcRecoveryCheckpoint checkpoint, CancellationToken token)
    {
        var record = new FanEcRecoverySnapshot(scope, checkpoint);
        if (!ValidFanEcRecovery(record)) throw new InvalidDataException("fanEcCheckpointInvalid");
        await gate.WaitAsync(token);
        try
        {
            var saved = await LoadAsync(token);
            var fresh = await new ControlExecutionJournal(RootDirectory).ReadAsync(token);
            if (!JsonElement.DeepEquals(JsonSerializer.SerializeToElement(saved), JsonSerializer.SerializeToElement(fresh)))
                throw new InvalidDataException("fanEcJournalChangedOrMissing");
            var fields = saved.Current?.Fields.Where(pair => pair.Key.StartsWith("fan.", StringComparison.OrdinalIgnoreCase)).ToArray();
            if (saved.Identity != scope.Identity ||
                saved.Current?.HardwareEpoch != scope.HardwareEpoch && !IsActiveShutdownDeferredFanReleaseForScope(saved, scope) ||
                saved.RecoveryScope?.ServiceSessionId != scope.ServiceSessionId || fields is not { Length: > 0 } ||
                fields.Any(pair => pair.Value.ClientSessionId != scope.ClientSessionId ||
                    !saved.RecoveryScope.Fields.TryGetValue(pair.Key, out var owner) || owner.OwnerSid != scope.OwnerSid ||
                    owner.HardwareEpoch != scope.HardwareEpoch))
                throw new InvalidDataException("fanEcCheckpointAuthorityMismatch");
            if (saved.FanEcRecovery is { } prior)
            {
                if (prior.Scope != scope)
                {
                    if (!SameHardwarePlatform(prior.Scope.Identity, scope.Identity)) throw new InvalidDataException("fanEcDeviceChanged");
                    await VerifyArchivedFanEcAsync(prior, token);
                }
                else if (!SameFanCheckpointBaseline(prior.Checkpoint, checkpoint) &&
                         !CanStartFreshMappingReacquisition(prior.Checkpoint, checkpoint))
                    throw new InvalidDataException("fanEcBaselineChanged");
            }
            var next = Clone(saved with { FanEcRecovery = record });
            await WriteSnapshotAsync(next, token);
            snapshot = next;
        }
        finally { gate.Release(); }
    }

    private static bool ValidFanEcRecovery(FanEcRecoverySnapshot record)
    {
        if (record.Scope is not { ServiceSessionId: var service, HardwareEpoch: > 0, ClientSessionId: var client, Identity: not null } scope ||
            service == Guid.Empty || client == Guid.Empty || string.IsNullOrWhiteSpace(scope.OwnerSid) ||
            !ValidFanCheckpoint(record.Checkpoint))
            return false;
        return true;
    }

    internal static bool ValidFanCheckpoint(FanEcRecoveryCheckpoint? checkpoint)
    {
        if (checkpoint is not { Baseline: not null, Expected: not null, Pending: not null }) return false;
        if (checkpoint.MappingLease is { } mapping)
        {
            if ((mapping.Original & 0x80) != 0 || mapping.Pending is not { Length: <= 2 } ||
                mapping.Pending.Distinct().Count() != mapping.Pending.Length ||
                mapping.Pending.Any(value => (value & 0x7F) != (mapping.Expected & 0x7F)) ||
                mapping.Pending.Length > 0 && !mapping.Pending.Contains(mapping.Expected) ||
                mapping.Restored && (mapping.Pending.Length != 0 || (mapping.Expected & 0x80) != (mapping.Original & 0x80)) ||
                checkpoint.Released && checkpoint.Unchanged)
                return false;
            if (!mapping.TargetsCaptured)
                return checkpoint.Baseline.Count == 0 && checkpoint.Expected.Count == 0 && checkpoint.Pending.Count == 0 &&
                    !mapping.TargetWritesStarted && !checkpoint.Released && checkpoint.Unchanged == mapping.Restored;
            if (!checkpoint.Baseline.TryGetValue(0x1060, out byte baselineMapping) || (baselineMapping & 0x80) == 0 ||
                !checkpoint.Expected.TryGetValue(0x1060, out byte expectedMapping) || expectedMapping != mapping.Expected ||
                checkpoint.Pending.ContainsKey(0x1060) || (checkpoint.Released || checkpoint.Unchanged) != mapping.Restored)
                return false;
            ushort[] targets = [0x0B20, 0xC83C, 0xC83D];
            if (targets.Any(key => !checkpoint.Baseline.ContainsKey(key) || !checkpoint.Expected.ContainsKey(key))) return false;
            if (!mapping.TargetWritesStarted && (checkpoint.Released || checkpoint.Pending.Count != 0 || targets.Any(key =>
                    (checkpoint.Expected[key] & FanOwnedMask(key)) != (checkpoint.Baseline[key] & FanOwnedMask(key)))) ||
                mapping.TargetWritesStarted && checkpoint.Unchanged)
                return false;
            // Once mapping restoration starts, no target write or unconfirmed release may remain.
            if ((mapping.Pending.Length > 0 || (mapping.Expected & 0x80) == 0) &&
                (checkpoint.Pending.Count != 0 || mapping.Pending.Length > 0 && (mapping.Expected & 0x80) != 0 ||
                 mapping.TargetWritesStarted && !FanTargetsReleased(checkpoint.Expected)))
                return false;
        }
        ushort[] keys = [0x1060, 0x0B20, 0xC83C, 0xC83D];
        if (checkpoint.Baseline.Count != 4 || checkpoint.Expected.Count != 4 ||
            keys.Any(key => !checkpoint.Baseline.ContainsKey(key) || !checkpoint.Expected.ContainsKey(key)) ||
            checkpoint.Pending.Any(pair => !keys.Contains(pair.Key) || pair.Value is not { Length: > 0 and <= 256 } ||
                pair.Value.Distinct().Count() != pair.Value.Length || !pair.Value.Contains(checkpoint.Expected[pair.Key])))
            return false;
        if (checkpoint.Unchanged)
            return !checkpoint.Released && checkpoint.Pending.Count == 0 && keys.All(key =>
                (checkpoint.Expected[key] & FanOwnedMask(key)) ==
                ((key == 0x1060 ? checkpoint.MappingLease?.Original ?? checkpoint.Baseline[key] : checkpoint.Baseline[key]) & FanOwnedMask(key)));
        return !checkpoint.Released || checkpoint.Pending.Count == 0 && FanTargetsReleased(checkpoint.Expected) &&
            (checkpoint.Expected[0x1060] & 0x80) == ((checkpoint.MappingLease?.Original ?? checkpoint.Baseline[0x1060]) & 0x80);
    }

    private static bool SameFanCheckpointBaseline(FanEcRecoveryCheckpoint prior, FanEcRecoveryCheckpoint next, bool allowPromotion = true)
    {
        if (prior.MappingLease is { } before)
        {
            if (next.MappingLease is not { } after || before.Original != after.Original ||
                before.TargetWritesStarted && !after.TargetWritesStarted ||
                !allowPromotion && before.TargetWritesStarted != after.TargetWritesStarted) return false;
            if (before.TargetsCaptured != after.TargetsCaptured)
                return allowPromotion && !before.TargetsCaptured && after.TargetsCaptured && !before.Restored &&
                    !after.TargetWritesStarted && before.Pending.Length == 0 && (before.Expected & 0x80) != 0 && after.Pending.Length == 0 &&
                    next.Baseline.TryGetValue(0x1060, out byte mapping) && mapping == before.Expected && after.Expected == mapping;
        }
        else if (next.MappingLease is not null) return false;
        return JsonElement.DeepEquals(JsonSerializer.SerializeToElement(prior.Baseline), JsonSerializer.SerializeToElement(next.Baseline));
    }

    internal static bool CanStartFreshMappingReacquisition(FanEcRecoveryCheckpoint prior, FanEcRecoveryCheckpoint next) =>
        FanCheckpointComplete(prior) &&
        prior.MappingLease is { Restored: true } before &&
        next.MappingLease is { TargetsCaptured: false, TargetWritesStarted: false, Restored: false, Pending.Length: 0 } after &&
        (after.Original & 0x80) == (before.Original & 0x80) &&
        after.Expected == after.Original &&
        !next.Released && !next.Unchanged &&
        next.Baseline.Count == 0 && next.Expected.Count == 0 && next.Pending.Count == 0;

    private static int FanOwnedMask(ushort address) => address == 0x1060 ? 0x80 : address == 0x0B20 ? 0x0A : 0xFF;
    private static bool FanTargetsReleased(Dictionary<ushort, byte> values) =>
        values[0xC83C] == 0 && values[0xC83D] == 0 && (values[0x0B20] & 0x0A) == 0;
}
