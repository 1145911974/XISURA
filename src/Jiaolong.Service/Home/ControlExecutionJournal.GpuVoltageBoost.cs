using System.Text.Json;
using Jiaolong.Contracts.Models;

namespace Jiaolong.Service.Home;

public sealed record GpuVoltageBoostRecovery(Guid SessionId, long HardwareEpoch, string OwnerSid,
    Guid StepId, HardwareIdentity Identity, GpuAdapterIdentity Adapter, byte[] Original, byte[] Target)
{
    // Absent on legacy WAL: never infer a client capture from the service session.
    public Guid? ClientSessionId { get; init; }
    public byte[]? PreviousTarget { get; init; }
}

public sealed record GpuVoltageBoostSettlement(UnresolvedControlOperation OriginalOperation, DateTimeOffset SettledAtUtc);

public sealed partial class ControlExecutionJournal
{
    internal async Task RecordGpuVoltageBoostAsync(GpuOperation operation, GpuVoltageBoostRecovery recovery, CancellationToken token)
    {
        await gate.WaitAsync(token);
        try
        {
            var saved = await LoadAsync(token);
            var pending = CheckGpuAdmission(saved, operation);
            if (saved.AppliedGpuVoltageLock is not null || !ValidGpuVoltageBoost(recovery, pending) || recovery.SessionId != operation.SessionId ||
                pending.GpuRecovery is not null || pending.GpuAttempt is not null || pending.GpuVoltageBoost is not null || pending.GpuVoltageLock is not null)
                throw new InvalidDataException("gpuVoltageBoostRecoveryConflict");
            if (saved.AppliedGpuVoltageBoost is { } applied)
            {
                if (!SameBoostOwner(applied, recovery) || !applied.Target.SequenceEqual(recovery.Original))
                    throw new InvalidDataException("gpuVoltageBoostAppliedStateChanged");
                recovery = recovery with { Original = applied.Original.ToArray(), PreviousTarget = applied.Target.ToArray() };
            }
            var next = Clone(saved with { Unresolved = saved.Unresolved.Select(item => item.OperationId == operation.OperationId
                ? item with { GpuVoltageBoost = recovery } : item).ToArray() });
            await WriteSnapshotAsync(next, token);
            snapshot = next;
        }
        finally { gate.Release(); }
    }

    internal async Task<GpuVoltageBoostRecovery> ReadGpuVoltageBoostAsync(GpuOperation operation, CancellationToken token)
        => await ReadGpuVoltageBoostIfPresentAsync(operation, token) ?? throw new InvalidDataException("gpuVoltageBoostRecoveryMissing");

    internal async Task<GpuVoltageBoostRecovery?> ReadGpuVoltageBoostIfPresentAsync(GpuOperation operation, CancellationToken token)
    {
        var saved = await new ControlExecutionJournal(RootDirectory).ReadAsync(token);
        var recovery = CheckGpuAdmission(saved, operation).GpuVoltageBoost;
        if (recovery is null) return null;
        if (recovery.SessionId != operation.SessionId || recovery.HardwareEpoch != operation.HardwareEpoch || recovery.OwnerSid != operation.OwnerSid)
            throw new InvalidDataException("gpuVoltageBoostRecoveryScopeChanged");
        return recovery;
    }

    private static bool ValidBoostSettlements(ControlJournalSnapshot saved) =>
        saved.GpuVoltageBoostSettlements is { Length: <= 128 } receipts &&
        receipts.All(item => item is not null && item.SettledAtUtc != default && item.OriginalOperation is { } original &&
            original.OperationId != Guid.Empty && original.GpuVoltageBoost is { ClientSessionId: { } client } boost &&
            client != Guid.Empty && ValidGpuVoltageBoost(boost, original) &&
            !saved.Unresolved.Any(pending => pending.OperationId == original.OperationId)) &&
        receipts.Select(item => item.OriginalOperation.OperationId).Distinct().Count() == receipts.Length;

    internal async Task SettleGpuVoltageBoostAsync(GpuOperation operation, Guid clientSessionId,
        ControlJournalSnapshot expected, Action verifyPhysicalOriginal, CancellationToken token)
    {
        await gate.WaitAsync(token);
        try
        {
            var fresh = await new ControlExecutionJournal(RootDirectory).ReadAsync(token);
            if (!JsonElement.DeepEquals(JsonSerializer.SerializeToElement(expected), JsonSerializer.SerializeToElement(fresh)))
                throw new InvalidDataException("gpuVoltageBoostRecoveryJournalChanged");
            var pending = CheckGpuAdmission(fresh, operation);
            var boost = pending.GpuVoltageBoost ?? throw new InvalidDataException("gpuVoltageBoostRecoveryMissing");
            if (pending.GpuVoltageLock is not null || clientSessionId == Guid.Empty || boost.ClientSessionId != clientSessionId || boost.SessionId != operation.SessionId ||
                boost.StepId != operation.OperationId || !ValidGpuVoltageBoost(boost, pending) ||
                pending.State.NativeModeApplyState == ApplyState.Unknown || pending.NativeModeAttempt is not null ||
                pending.State.PendingStep is not null || pending.State.Pages.Any(page => page.State is ApplyState.Unknown or ApplyState.Pending) ||
                pending.State.Fields.Any(pair => pair.Value.WriteState == ApplyState.Unknown) ||
                fresh.GpuVoltageBoostSettlements.Length >= 128)
                throw new InvalidDataException("gpuVoltageBoostSettlementScopeInvalid");
            verifyPhysicalOriginal();
            var unchanged = await new ControlExecutionJournal(RootDirectory).ReadAsync(token);
            if (!JsonElement.DeepEquals(JsonSerializer.SerializeToElement(fresh), JsonSerializer.SerializeToElement(unchanged)))
                throw new InvalidDataException("gpuVoltageBoostRecoveryJournalChanged");
            var next = Clone(fresh with
            {
                Unresolved = fresh.Unresolved.Where(item => item.OperationId != operation.OperationId).ToArray(),
                AppliedGpuVoltageBoost = fresh.AppliedGpuVoltageBoost is { } applied && SameBoostOwner(applied, boost) ? null : fresh.AppliedGpuVoltageBoost,
                GpuVoltageBoostSettlements = [.. fresh.GpuVoltageBoostSettlements, new(pending, DateTimeOffset.UtcNow)]
            });
            // Receipt and removal share one atomic journal replacement; ambiguous replies retry the receipt.
            await WriteSnapshotAsync(next, token);
            snapshot = next;
        }
        finally { gate.Release(); }
    }

    internal async Task ArchiveCompletedGpuBoostSettlementsAsync(ClientControlSessionSnapshot session,
        ControlJournalSnapshot expected, GpuVoltageBoostSettlement[] archived, Action verifyArchive, CancellationToken token)
    {
        if (session.Phase != ClientControlSessionPhase.Completed)
            throw new InvalidDataException("gpuVoltageBoostArchiveSessionIncomplete");
        await gate.WaitAsync(token);
        try
        {
            var capture = await new ClientControlSessionStore(RootDirectory).ReadAsync(token);
            var fresh = await new ControlExecutionJournal(RootDirectory).ReadAsync(token);
            if (capture?.Phase != ClientControlSessionPhase.Completed || !ClientControlSessionStore.SameCapture(session, capture) ||
                !JsonElement.DeepEquals(JsonSerializer.SerializeToElement(expected), JsonSerializer.SerializeToElement(fresh)) ||
                fresh.Unresolved.Length != 0 || fresh.Current?.Fields.Count > 0 || fresh.Current?.NativeModeOwnerClientSessionId is not null ||
                fresh.Current?.WindowsScopeSessionId is not null)
                throw new InvalidDataException("gpuVoltageBoostArchiveScopeChanged");
            bool Matches(GpuVoltageBoostSettlement receipt) => receipt.OriginalOperation.GpuVoltageBoost is { } boost &&
                boost.ClientSessionId == session.Handle.SessionId && boost.SessionId == session.ServiceSessionId &&
                boost.OwnerSid == session.OwnerSid && boost.HardwareEpoch == session.Handle.HardwareEpoch && boost.Identity == session.Identity;
            if (archived.Any(item => !Matches(item)) ||
                !ValidBoostSettlements(fresh with { Unresolved = [], GpuVoltageBoostSettlements = archived }))
                throw new InvalidDataException("gpuVoltageBoostArchiveScopeChanged");
            var retained = fresh.GpuVoltageBoostSettlements.Where(item => !Matches(item)).ToArray();
            foreach (var receipt in fresh.GpuVoltageBoostSettlements.Where(Matches))
                if (!archived.Any(item => JsonElement.DeepEquals(JsonSerializer.SerializeToElement(item), JsonSerializer.SerializeToElement(receipt))))
                    throw new InvalidDataException("gpuVoltageBoostArchiveEvidenceMissing");
            verifyArchive();
            capture = await new ClientControlSessionStore(RootDirectory).ReadAsync(token);
            var unchanged = await new ControlExecutionJournal(RootDirectory).ReadAsync(token);
            if (capture?.Phase != ClientControlSessionPhase.Completed || !ClientControlSessionStore.SameCapture(session, capture) ||
                !JsonElement.DeepEquals(JsonSerializer.SerializeToElement(fresh), JsonSerializer.SerializeToElement(unchanged)))
                throw new InvalidDataException("gpuVoltageBoostArchiveScopeChanged");
            if (retained.Length == fresh.GpuVoltageBoostSettlements.Length) return;
            var next = Clone(fresh with { GpuVoltageBoostSettlements = retained });
            await WriteSnapshotAsync(next, token);
            snapshot = next;
        }
        finally { gate.Release(); }
    }

    internal async Task ArchiveHistoricalGpuBoostSettlementsAsync(ClientControlSessionSnapshot current,
        ClientControlSessionSnapshot completed, ControlJournalSnapshot expected, GpuVoltageBoostSettlement[] archived,
        Action verifyArchive, CancellationToken token)
    {
        await gate.WaitAsync(token);
        try
        {
            var capture = await new ClientControlSessionStore(RootDirectory).ReadAsync(token);
            var fresh = await new ControlExecutionJournal(RootDirectory).ReadAsync(token);
            if (current.Phase != ClientControlSessionPhase.Completed || completed.Phase != ClientControlSessionPhase.Completed ||
                current.Handle.SessionId == completed.Handle.SessionId || capture?.Phase != ClientControlSessionPhase.Completed ||
                !ClientControlSessionStore.SameCapture(current, capture) || fresh.Unresolved.Length != 0 ||
                !JsonElement.DeepEquals(JsonSerializer.SerializeToElement(expected), JsonSerializer.SerializeToElement(fresh)) ||
                !ValidBoostSettlements(fresh with { GpuVoltageBoostSettlements = archived }))
                throw new InvalidDataException("gpuVoltageBoostArchiveScopeChanged");
            foreach (var receipt in archived)
            {
                var original = receipt.OriginalOperation;
                var boost = original.GpuVoltageBoost!;
                if (boost.ClientSessionId != completed.Handle.SessionId || boost.SessionId != completed.ServiceSessionId ||
                    boost.OwnerSid != completed.OwnerSid || boost.HardwareEpoch != completed.Handle.HardwareEpoch ||
                    boost.Identity != completed.Identity || original.Identity != completed.Identity || original.OwnerSid != completed.OwnerSid ||
                    !fresh.GpuVoltageBoostSettlements.Any(item => JsonElement.DeepEquals(JsonSerializer.SerializeToElement(item), JsonSerializer.SerializeToElement(receipt))))
                    throw new InvalidDataException("gpuVoltageBoostArchiveScopeChanged");
            }
            verifyArchive();
            capture = await new ClientControlSessionStore(RootDirectory).ReadAsync(token);
            var unchanged = await new ControlExecutionJournal(RootDirectory).ReadAsync(token);
            if (capture?.Phase != ClientControlSessionPhase.Completed || !ClientControlSessionStore.SameCapture(current, capture) ||
                !JsonElement.DeepEquals(JsonSerializer.SerializeToElement(fresh), JsonSerializer.SerializeToElement(unchanged)))
                throw new InvalidDataException("gpuVoltageBoostArchiveScopeChanged");
            var ids = archived.Select(item => item.OriginalOperation.OperationId).ToHashSet();
            var next = Clone(fresh with { GpuVoltageBoostSettlements = fresh.GpuVoltageBoostSettlements
                .Where(item => !ids.Contains(item.OriginalOperation.OperationId)).ToArray() });
            await WriteSnapshotAsync(next, token);
            snapshot = next;
        }
        finally { gate.Release(); }
    }

    private static bool SameBoostOwner(GpuVoltageBoostRecovery left, GpuVoltageBoostRecovery right) =>
        left.ClientSessionId == right.ClientSessionId && left.SessionId == right.SessionId && left.HardwareEpoch == right.HardwareEpoch &&
        left.OwnerSid == right.OwnerSid && left.Identity == right.Identity && left.Adapter == right.Adapter;

    internal static bool ValidAppliedBoost(GpuVoltageBoostRecovery value) => value.ClientSessionId is { } client && client != Guid.Empty &&
        ValidGpuVoltageBoost(value, new(value.StepId, DateTimeOffset.UtcNow, value.Identity,
            new(1, value.HardwareEpoch, 1, ControlModeId.Office, PerformanceMode.Quiet, [], [])) { OwnerSid = value.OwnerSid });

    internal async Task PromoteGpuVoltageBoostAppliedAsync(GpuOperation operation, Guid client, Action verifyTarget, CancellationToken token)
    {
        await gate.WaitAsync(token);
        try
        {
            var saved = await new ControlExecutionJournal(RootDirectory).ReadAsync(token);
            var pending = CheckGpuAdmission(saved, operation);
            var boost = pending.GpuVoltageBoost ?? throw new InvalidDataException("gpuVoltageBoostRecoveryMissing");
            if (pending.GpuVoltageLock is not null || boost.ClientSessionId != client || client == Guid.Empty || boost.SessionId != operation.SessionId || !ValidAppliedBoost(boost) ||
                saved.Unresolved.Length != 1) throw new InvalidDataException("gpuVoltageBoostAppliedScopeInvalid");
            verifyTarget();
            if (!JsonElement.DeepEquals(JsonSerializer.SerializeToElement(saved),
                JsonSerializer.SerializeToElement(await new ControlExecutionJournal(RootDirectory).ReadAsync(token))))
                throw new InvalidDataException("gpuVoltageBoostRecoveryJournalChanged");
            var next = Clone(saved with { Unresolved = [], AppliedGpuVoltageBoost = boost });
            await WriteSnapshotAsync(next, token); snapshot = next;
        }
        finally { gate.Release(); }
    }

    internal async Task PrepareAppliedGpuBoostRestoreAsync(ClientControlSessionSnapshot session, CancellationToken token)
    {
        await gate.WaitAsync(token);
        try
        {
            var saved = await new ControlExecutionJournal(RootDirectory).ReadAsync(token);
            if (saved.AppliedGpuVoltageBoost is not { } boost) return;
            if (saved.Unresolved.Length != 0 || saved.Current is null || boost.ClientSessionId != session.Handle.SessionId ||
                boost.SessionId != session.ServiceSessionId || boost.OwnerSid != session.OwnerSid || boost.Identity != session.Identity ||
                boost.HardwareEpoch != session.Handle.HardwareEpoch || saved.Current.Fields.Any(pair => pair.Value.WriteState == ApplyState.Unknown))
                throw new InvalidDataException("gpuVoltageBoostAppliedScopeInvalid");
            var state = saved.Current;
            var pending = new UnresolvedControlOperation(boost.StepId, DateTimeOffset.UtcNow, boost.Identity, state)
            { OwnerSid = boost.OwnerSid, CommandKind = nameof(Jiaolong.Contracts.Commands.SetGpuVoltageBoostCommand), GpuVoltageBoost = boost };
            var next = Clone(saved with { Current = state, Unresolved = [pending] });
            await WriteSnapshotAsync(next, token); snapshot = next;
        }
        finally { gate.Release(); }
    }

    private static bool ValidGpuVoltageBoost(GpuVoltageBoostRecovery value, UnresolvedControlOperation operation) =>
        operation.GpuRecovery is null && operation.GpuAttempt is null &&
        value.SessionId != Guid.Empty && value.HardwareEpoch > 0 && value.HardwareEpoch == operation.State.HardwareEpoch &&
        value.OwnerSid == operation.OwnerSid && !string.IsNullOrWhiteSpace(value.OwnerSid) && value.OwnerSid.Length <= 256 &&
        value.StepId != Guid.Empty && value.Identity is not null && value.Identity == operation.Identity && ValidGpuAdapter(value.Adapter) &&
        new[] { value.Identity.BoardProduct, value.Identity.BiosVersion, value.Identity.CpuModel, value.Identity.GpuName }
            .All(text => !string.IsNullOrWhiteSpace(text) && text.Length <= 256 && text != "未知") &&
        ValidBoostRaw(value.Original) && ValidBoostRaw(value.Target) &&
        (value.PreviousTarget is null || ValidBoostRaw(value.PreviousTarget) &&
            value.PreviousTarget.Where((_, i) => i < 4 || i >= 8).SequenceEqual(value.Original.Where((_, i) => i < 4 || i >= 8))) &&
        value.Original.Where((_, i) => i < 4 || i >= 8).SequenceEqual(value.Target.Where((_, i) => i < 4 || i >= 8));

    private static bool ValidBoostRaw(byte[]? raw) => raw is { Length: 40 } &&
        BitConverter.ToUInt32(raw, 0) == (40u | 1u << 16) && BitConverter.ToUInt32(raw, 4) <= 100;
}
