using Jiaolong.Contracts.Models;
using System.Text.Json;

namespace Jiaolong.Service.Home;

public sealed record GpuVoltageLockRecovery(Guid SessionId, Guid ClientSessionId, long HardwareEpoch,
    string OwnerSid, Guid StepId, HardwareIdentity Identity, GpuAdapterIdentity Adapter,
    int Millivolts, byte[] Original, byte[] Target)
{
    public byte[]? PreviousTarget { get; init; }
}
public sealed record GpuVoltageLockSettlement(UnresolvedControlOperation OriginalOperation, DateTimeOffset SettledAtUtc);

public sealed partial class ControlExecutionJournal
{
    internal static bool ValidAppliedGpuVoltageLock(UnresolvedControlOperation operation) =>
        operation.OperationId != Guid.Empty && operation.State is { Pages: not null, Fields: not null } state &&
        state.Pages.All(page => page is not null) && state.Fields.Values.All(field => field is not null) &&
        operation.GpuVoltageLock is { } recovery && ValidGpuVoltageLock(recovery, operation);

    internal async Task PromotePendingGpuVoltageLockAppliedAsync(GpuOperation operation, Guid client, Action verifyTarget, CancellationToken token)
    {
        await gate.WaitAsync(token);
        try
        {
            var saved = await new ControlExecutionJournal(RootDirectory).ReadAsync(token);
            var pending = CheckGpuAdmission(saved, operation);
            if (saved.Unresolved.Length != 1 || saved.AppliedGpuVoltageBoost is not null ||
                !ValidAppliedGpuVoltageLock(pending) || pending.GpuVoltageLock!.ClientSessionId != client || client == Guid.Empty ||
                pending.GpuVoltageLock.SessionId != operation.SessionId)
                throw new InvalidDataException("gpuVoltageLockAppliedScopeInvalid");
            if (saved.AppliedGpuVoltageLock?.GpuVoltageLock is { } applied &&
                (!SameVoltageLockOwner(applied, pending.GpuVoltageLock) || pending.GpuVoltageLock.PreviousTarget is null ||
                !applied.Original.SequenceEqual(pending.GpuVoltageLock.Original) || !applied.Target.SequenceEqual(pending.GpuVoltageLock.PreviousTarget)))
                throw new InvalidDataException("gpuVoltageLockAppliedScopeInvalid");
            verifyTarget();
            if (!JsonElement.DeepEquals(JsonSerializer.SerializeToElement(saved),
                JsonSerializer.SerializeToElement(await new ControlExecutionJournal(RootDirectory).ReadAsync(token))))
                throw new InvalidDataException("gpuVoltageLockJournalChanged");
            var next = Clone(saved with { Unresolved = [], AppliedGpuVoltageLock = pending });
            await WriteSnapshotAsync(next, token);
            snapshot = next;
        }
        finally { gate.Release(); }
    }

    internal async Task PrepareAppliedGpuVoltageLockRestoreAsync(ClientControlSessionSnapshot session, CancellationToken token)
    {
        await gate.WaitAsync(token);
        try
        {
            var saved = await new ControlExecutionJournal(RootDirectory).ReadAsync(token);
            if (saved.AppliedGpuVoltageLock is not { } applied) return;
            var recovery = applied.GpuVoltageLock!;
            if (!ValidAppliedGpuVoltageLock(applied) || saved.Unresolved.Length != 0 || saved.AppliedGpuVoltageBoost is not null ||
                saved.Current is not { } state || saved.Identity != session.Identity || saved.CurrentOwnerSid != session.OwnerSid ||
                recovery.ClientSessionId != session.Handle.SessionId || recovery.SessionId != session.ServiceSessionId ||
                recovery.OwnerSid != session.OwnerSid || recovery.Identity != session.Identity ||
                recovery.HardwareEpoch != session.Handle.HardwareEpoch || state.HardwareEpoch != recovery.HardwareEpoch ||
                state.PendingStep is not null || state.NativeModeApplyState == ApplyState.Unknown ||
                state.Pages.Any(page => page.State is ApplyState.Unknown or ApplyState.Pending) ||
                state.Fields.Values.Any(field => field.WriteState == ApplyState.Unknown))
                throw new InvalidDataException("gpuVoltageLockAppliedScopeInvalid");
            var pending = applied with { State = state };
            if (!ValidAppliedGpuVoltageLock(pending)) throw new InvalidDataException("gpuVoltageLockAppliedScopeInvalid");
            var next = Clone(saved with { Unresolved = [pending] });
            await WriteSnapshotAsync(next, token);
            snapshot = next;
        }
        finally { gate.Release(); }
    }

    private static bool ValidVoltageLockSettlements(ControlJournalSnapshot saved) =>
        saved.GpuVoltageLockSettlements is { Length: <= 128 } receipts &&
        receipts.All(item => item is not null && item.SettledAtUtc != default && item.OriginalOperation is { } operation &&
            operation.GpuVoltageLock is { } recovery && ValidGpuVoltageLock(recovery, operation) &&
            !saved.Unresolved.Any(pending => pending.OperationId == operation.OperationId)) &&
        receipts.Select(item => item.OriginalOperation.OperationId).Distinct().Count() == receipts.Length;

    private static bool ValidGpuVoltageLock(GpuVoltageLockRecovery recovery, UnresolvedControlOperation operation)
    {
        if (recovery.SessionId == Guid.Empty || recovery.ClientSessionId == Guid.Empty || recovery.HardwareEpoch <= 0 ||
            recovery.HardwareEpoch != operation.State.HardwareEpoch || recovery.StepId != operation.OperationId ||
            string.IsNullOrWhiteSpace(recovery.OwnerSid) || recovery.OwnerSid.Length > 256 || recovery.OwnerSid != operation.OwnerSid ||
            recovery.Identity is null || recovery.Identity != operation.Identity || !ValidGpuAdapter(recovery.Adapter) ||
            operation.CommandKind != nameof(Jiaolong.Contracts.Commands.SetGpuVoltageLockCommand) || operation.GpuVoltageBoost is not null ||
            operation.GpuRecovery is not null || operation.GpuAttempt is not null || operation.NativeModeAttempt is not null ||
            recovery.Millivolts is < 300 or > 1300 || recovery.Original is not { Length: 780 } ||
            recovery.Target is not { Length: 780 }) return false;
        try
        {
            var before = new NvapiVfInterop.VoltageLockV1Snapshot(recovery.Original);
            if (!NvapiVfInterop.CreateVoltageLockV1Target(before, checked((uint)recovery.Millivolts * 1000)).Raw.SequenceEqual(recovery.Target)) return false;
            if (recovery.PreviousTarget is null) return true;
            if (recovery.PreviousTarget.Length != 780) return false;
            int count = checked((int)BitConverter.ToUInt32(recovery.Original, 8));
            int entry = Enumerable.Range(0, count).Select(index => 12 + index * 24)
                .Single(index => BitConverter.ToUInt32(recovery.Original, index) == 6);
            uint priorMicrovolts = BitConverter.ToUInt32(recovery.PreviousTarget, entry + 16);
            return priorMicrovolts is >= 300_000 and <= 1_300_000 && priorMicrovolts % 1000 == 0 &&
                NvapiVfInterop.CreateVoltageLockV1Target(before, priorMicrovolts).Raw.SequenceEqual(recovery.PreviousTarget);
        }
        catch (Exception error) when (error is ArgumentException or InvalidDataException or OverflowException or InvalidOperationException) { return false; }
    }

    private static bool SameVoltageLockOwner(GpuVoltageLockRecovery left, GpuVoltageLockRecovery right) =>
        left.ClientSessionId == right.ClientSessionId && left.SessionId == right.SessionId && left.HardwareEpoch == right.HardwareEpoch &&
        left.OwnerSid == right.OwnerSid && left.Identity == right.Identity && left.Adapter == right.Adapter;

    internal async Task RecordGpuVoltageLockAsync(GpuOperation operation, GpuVoltageLockRecovery recovery, CancellationToken token)
    {
        await gate.WaitAsync(token);
        try
        {
            var saved = await LoadAsync(token);
            var disk = await new ControlExecutionJournal(RootDirectory).ReadAsync(token);
            if (!JsonElement.DeepEquals(JsonSerializer.SerializeToElement(saved), JsonSerializer.SerializeToElement(disk)))
                throw new InvalidDataException("gpuVoltageLockJournalChanged");
            var pending = CheckGpuAdmission(saved, operation);
            if (saved.AppliedGpuVoltageBoost is not null ||
                pending.GpuVoltageLock is not null || pending.GpuVoltageBoost is not null ||
                pending.GpuRecovery is not null || pending.GpuAttempt is not null || pending.NativeModeAttempt is not null ||
                recovery.SessionId != operation.SessionId || !ValidGpuVoltageLock(recovery, pending))
                throw new InvalidDataException("gpuVoltageLockRecoveryConflict");
            if (saved.AppliedGpuVoltageLock?.GpuVoltageLock is { } applied)
            {
                if (!SameVoltageLockOwner(applied, recovery) || !applied.Target.SequenceEqual(recovery.Original))
                    throw new InvalidDataException("gpuVoltageLockAppliedStateChanged");
                recovery = recovery with { Original = applied.Original.ToArray(), PreviousTarget = applied.Target.ToArray() };
                if (!ValidGpuVoltageLock(recovery, pending)) throw new InvalidDataException("gpuVoltageLockRecoveryConflict");
            }
            var next = Clone(saved with { Unresolved = saved.Unresolved.Select(item => item.OperationId == operation.OperationId
                ? item with { GpuVoltageLock = recovery } : item).ToArray() });
            await WriteSnapshotAsync(next, token);
            snapshot = next;
        }
        finally { gate.Release(); }
    }

    internal async Task<GpuVoltageLockRecovery> ReadGpuVoltageLockAsync(GpuOperation operation, CancellationToken token)
    {
        var saved = await new ControlExecutionJournal(RootDirectory).ReadAsync(token);
        var recovery = CheckGpuAdmission(saved, operation).GpuVoltageLock ?? throw new InvalidDataException("gpuVoltageLockRecoveryMissing");
        if (recovery.SessionId != operation.SessionId || recovery.HardwareEpoch != operation.HardwareEpoch || recovery.OwnerSid != operation.OwnerSid)
            throw new InvalidDataException("gpuVoltageLockRecoveryScopeChanged");
        return recovery;
    }

    internal async Task<GpuVoltageLockRecovery> ReadGpuVoltageLockForSettlementAsync(GpuOperation operation, CancellationToken token)
    {
        var saved = await new ControlExecutionJournal(RootDirectory).ReadAsync(token);
        var record = saved.Unresolved.SingleOrDefault(item => item.OperationId == operation.OperationId)?.GpuVoltageLock ??
            saved.GpuVoltageLockSettlements.SingleOrDefault(item => item.OriginalOperation.OperationId == operation.OperationId)?.OriginalOperation.GpuVoltageLock;
        if (record is null || record.SessionId != operation.SessionId || record.HardwareEpoch != operation.HardwareEpoch || record.OwnerSid != operation.OwnerSid)
            throw new InvalidDataException("gpuVoltageLockRecoveryScopeChanged");
        return record;
    }

    internal async Task SettleFailedGpuVoltageLockAdjustmentAsync(GpuOperation operation,
        ControlJournalSnapshot expected, Action verifyPrevious, CancellationToken token)
    {
        await gate.WaitAsync(token);
        try
        {
            var saved = await new ControlExecutionJournal(RootDirectory).ReadAsync(token);
            if (!JsonElement.DeepEquals(JsonSerializer.SerializeToElement(expected), JsonSerializer.SerializeToElement(saved)))
                throw new InvalidDataException("gpuVoltageLockJournalChanged");
            var pending = CheckGpuAdmission(saved, operation);
            var recovery = pending.GpuVoltageLock ?? throw new InvalidDataException("gpuVoltageLockRecoveryMissing");
            if (!ValidGpuVoltageLock(recovery, pending)) throw new InvalidDataException("gpuVoltageLockRecoveryConflict");
            var applied = saved.AppliedGpuVoltageLock?.GpuVoltageLock;
            if (recovery.PreviousTarget is null ? applied is not null :
                applied is null || !SameVoltageLockOwner(applied, recovery) ||
                !applied.Original.SequenceEqual(recovery.Original) || !applied.Target.SequenceEqual(recovery.PreviousTarget))
                throw new InvalidDataException("gpuVoltageLockAppliedScopeInvalid");
            verifyPrevious();
            var unchanged = await new ControlExecutionJournal(RootDirectory).ReadAsync(token);
            if (!JsonElement.DeepEquals(JsonSerializer.SerializeToElement(saved), JsonSerializer.SerializeToElement(unchanged)))
                throw new InvalidDataException("gpuVoltageLockJournalChanged");
            var next = Clone(saved with { Unresolved = saved.Unresolved.Where(item => item.OperationId != operation.OperationId).ToArray() });
            await WriteSnapshotAsync(next, token);
            snapshot = next;
        }
        finally { gate.Release(); }
    }

    internal async Task SettleGpuVoltageLockAsync(GpuOperation operation, Guid clientSessionId,
        ControlJournalSnapshot expected, Action verifyOriginal, CancellationToken token)
    {
        await gate.WaitAsync(token);
        try
        {
            var saved = await new ControlExecutionJournal(RootDirectory).ReadAsync(token);
            if (!JsonElement.DeepEquals(JsonSerializer.SerializeToElement(expected), JsonSerializer.SerializeToElement(saved)))
                throw new InvalidDataException("gpuVoltageLockJournalChanged");
            var receipt = saved.GpuVoltageLockSettlements.SingleOrDefault(item => item.OriginalOperation.OperationId == operation.OperationId);
            if (receipt is not null)
            {
                var completed = receipt.OriginalOperation.GpuVoltageLock!;
                if (completed.ClientSessionId != clientSessionId || completed.SessionId != operation.SessionId ||
                    completed.HardwareEpoch != operation.HardwareEpoch || completed.OwnerSid != operation.OwnerSid)
                    throw new InvalidDataException("gpuVoltageLockSettlementScopeInvalid");
                verifyOriginal();
                return;
            }
            var pending = CheckGpuAdmission(saved, operation);
            var recovery = pending.GpuVoltageLock ?? throw new InvalidDataException("gpuVoltageLockRecoveryMissing");
            if (clientSessionId == Guid.Empty || recovery.ClientSessionId != clientSessionId || recovery.SessionId != operation.SessionId ||
                !ValidGpuVoltageLock(recovery, pending) || saved.GpuVoltageLockSettlements.Length >= 128 ||
                pending.State.NativeModeApplyState == ApplyState.Unknown || pending.State.PendingStep is not null ||
                pending.State.Pages.Any(page => page.State is ApplyState.Unknown or ApplyState.Pending) ||
                pending.State.Fields.Any(pair => pair.Value.WriteState == ApplyState.Unknown))
                throw new InvalidDataException("gpuVoltageLockSettlementScopeInvalid");
            verifyOriginal();
            var unchanged = await new ControlExecutionJournal(RootDirectory).ReadAsync(token);
            if (!JsonElement.DeepEquals(JsonSerializer.SerializeToElement(saved), JsonSerializer.SerializeToElement(unchanged)))
                throw new InvalidDataException("gpuVoltageLockJournalChanged");
            if (saved.AppliedGpuVoltageLock?.GpuVoltageLock is { } applied &&
                (!SameVoltageLockOwner(applied, recovery) || !applied.Original.SequenceEqual(recovery.Original) ||
                !(applied.StepId == recovery.StepId && applied.Target.SequenceEqual(recovery.Target) ||
                  recovery.PreviousTarget is not null && applied.Target.SequenceEqual(recovery.PreviousTarget))))
                throw new InvalidDataException("gpuVoltageLockAppliedScopeInvalid");
            var next = Clone(saved with { Unresolved = saved.Unresolved.Where(item => item.OperationId != operation.OperationId).ToArray(),
                AppliedGpuVoltageLock = null,
                GpuVoltageLockSettlements = [.. saved.GpuVoltageLockSettlements, new(pending, DateTimeOffset.UtcNow)] });
            await WriteSnapshotAsync(next, token);
            snapshot = next;
        }
        finally { gate.Release(); }
    }

    internal async Task ArchiveCompletedGpuVoltageLockSettlementsAsync(ClientControlSessionSnapshot session,
        ControlJournalSnapshot expected, GpuVoltageLockSettlement[] archived, Action verifyArchive, CancellationToken token)
    {
        if (session.Phase != ClientControlSessionPhase.Completed) throw new InvalidDataException("gpuVoltageLockArchiveSessionIncomplete");
        await gate.WaitAsync(token);
        try
        {
            var capture = await new ClientControlSessionStore(RootDirectory).ReadAsync(token);
            var fresh = await new ControlExecutionJournal(RootDirectory).ReadAsync(token);
            if (capture?.Phase != ClientControlSessionPhase.Completed || !ClientControlSessionStore.SameCapture(session, capture) ||
                !JsonElement.DeepEquals(JsonSerializer.SerializeToElement(expected), JsonSerializer.SerializeToElement(fresh)) ||
                fresh.Unresolved.Length != 0 || fresh.AppliedGpuVoltageLock is not null || fresh.Current?.Fields.Count > 0 ||
                fresh.Current?.NativeModeOwnerClientSessionId is not null || fresh.Current?.WindowsScopeSessionId is not null)
                throw new InvalidDataException("gpuVoltageLockArchiveScopeChanged");
            bool Matches(GpuVoltageLockSettlement item) => item.OriginalOperation.GpuVoltageLock is { } value &&
                value.ClientSessionId == session.Handle.SessionId && value.SessionId == session.ServiceSessionId &&
                value.OwnerSid == session.OwnerSid && value.HardwareEpoch == session.Handle.HardwareEpoch && value.Identity == session.Identity;
            if (archived.Any(item => !Matches(item)) || !ValidVoltageLockSettlements(fresh with { GpuVoltageLockSettlements = archived }))
                throw new InvalidDataException("gpuVoltageLockArchiveScopeChanged");
            foreach (var receipt in fresh.GpuVoltageLockSettlements.Where(Matches))
                if (!archived.Any(item => JsonElement.DeepEquals(JsonSerializer.SerializeToElement(item), JsonSerializer.SerializeToElement(receipt))))
                    throw new InvalidDataException("gpuVoltageLockArchiveEvidenceMissing");
            verifyArchive();
            var unchanged = await new ControlExecutionJournal(RootDirectory).ReadAsync(token);
            capture = await new ClientControlSessionStore(RootDirectory).ReadAsync(token);
            if (capture?.Phase != ClientControlSessionPhase.Completed || !ClientControlSessionStore.SameCapture(session, capture) ||
                !JsonElement.DeepEquals(JsonSerializer.SerializeToElement(fresh), JsonSerializer.SerializeToElement(unchanged)))
                throw new InvalidDataException("gpuVoltageLockArchiveScopeChanged");
            var retained = fresh.GpuVoltageLockSettlements.Where(item => !Matches(item)).ToArray();
            if (retained.Length == fresh.GpuVoltageLockSettlements.Length) return;
            var next = Clone(fresh with { GpuVoltageLockSettlements = retained });
            await WriteSnapshotAsync(next, token);
            snapshot = next;
        }
        finally { gate.Release(); }
    }
}
