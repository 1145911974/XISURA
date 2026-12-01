using System.Text.Json;
using System.Text.Json.Serialization;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;
using Jiaolong.Service.Storage;

namespace Jiaolong.Service.Home;

public enum CpuFollowFieldAttemptState { Pending, SubmittedUnverified, Unknown, NoMutation }

public sealed record CpuFollowFieldAttempt(
    [property: JsonRequired] CpuFollowActivation Activation,
    [property: JsonRequired] PresetSubmissionReference Reference,
    [property: JsonRequired] Guid OperationId,
    [property: JsonRequired] CpuFollowFieldAttemptState State);

public sealed record CpuFollowFieldAttemptReservation(CpuFollowFieldAttempt Attempt, bool Created);

public sealed record CpuFollowFieldAttemptSnapshot(
    [property: JsonRequired] int SchemaVersion,
    [property: JsonRequired] Guid ServiceSessionId,
    [property: JsonRequired] Guid ClientSessionId,
    [property: JsonRequired] long HardwareEpoch,
    [property: JsonRequired] CpuFollowFieldAttempt[] Attempts);

/// <summary>
/// Evidence only; not wired to dispatch and grants no hardware permission. Reserve inside the actual
/// authorization gate; only Created=true permits that caller to dispatch, after Pending is durable.
/// A crash, cancellation, or any existing record suppresses retry, including NoMutation.
/// The instance lock does not exclude other instances/processes; the service must own the file exclusively.
/// </summary>
public sealed class CpuFollowFieldAttemptStore
{
    public const string FileName = "cpu-follow-field-attempts.json";
    private readonly AtomicJsonStore store;
    private readonly Guid serviceSessionId;
    private readonly SemaphoreSlim gate = new(1, 1);
    private bool observedExisting;

    public CpuFollowFieldAttemptStore(string root, Guid serviceSessionId)
    {
        if (serviceSessionId == Guid.Empty) throw new ArgumentException("Service session is required.", nameof(serviceSessionId));
        this.serviceSessionId = serviceSessionId;
        store = new AtomicJsonStore(root, FileName);
    }

    /// <summary>
    /// Explicit first-install bootstrap only. Never call to recover missing evidence: total deletion of
    /// the index and backups cannot be distinguished from first install without an external durable anchor.
    /// </summary>
    public async Task InitializeAsync(Guid clientSessionId, long hardwareEpoch, CancellationToken token)
    {
        ValidateScope(clientSessionId, hardwareEpoch);
        await gate.WaitAsync(token);
        try
        {
            if (File.Exists(store.FilePath) || observedExisting)
            {
                RequireScope(await ReadAsync(token), clientSessionId, hardwareEpoch);
                return;
            }
            await store.WriteAsync(new CpuFollowFieldAttemptSnapshot(1, serviceSessionId, clientSessionId, hardwareEpoch, []), token);
            observedExisting = true;
        }
        finally { gate.Release(); }
    }

    public async Task<CpuFollowFieldAttempt?> ReadAttemptAsync(CpuFollowActivation activation,
        PresetSubmissionReference reference, CancellationToken token)
    {
        ValidateBinding(activation, reference);
        await gate.WaitAsync(token);
        try
        {
            var saved = await ReadAsync(token);
            RequireScope(saved, activation.ClientSessionId, activation.HardwareEpoch);
            RequireActivationConsistency(saved, activation);
            return Find(saved, activation, reference);
        }
        finally { gate.Release(); }
    }

    public async Task<CpuFollowFieldAttemptReservation> ReserveAsync(CpuFollowActivation activation,
        PresetSubmissionReference reference, Guid operationId, CancellationToken token)
    {
        ValidateBinding(activation, reference);
        if (operationId == Guid.Empty) throw new ArgumentException("Operation ID is required.", nameof(operationId));
        await gate.WaitAsync(token);
        try
        {
            var saved = await ReadAsync(token);
            RequireScope(saved, activation.ClientSessionId, activation.HardwareEpoch);
            RequireActivationConsistency(saved, activation);
            var existing = Find(saved, activation, reference);
            if (existing is not null) return new(existing, false);
            if (saved.Attempts.Any(item => item.OperationId == operationId)) throw InvalidEvidence();
            var attempt = new CpuFollowFieldAttempt(activation, reference, operationId, CpuFollowFieldAttemptState.Pending);
            await store.WriteAsync(saved with { Attempts = [.. saved.Attempts, attempt] }, token);
            return new(attempt, true);
        }
        finally { gate.Release(); }
    }

    public async Task<CpuFollowFieldAttempt> RecordOutcomeAsync(CpuFollowActivation activation,
        PresetSubmissionReference reference, Guid operationId, CpuFollowFieldAttemptState state, CancellationToken token)
    {
        ValidateBinding(activation, reference);
        if (operationId == Guid.Empty || !Enum.IsDefined(state) || state == CpuFollowFieldAttemptState.Pending)
            throw new ArgumentException("A nonempty operation and terminal outcome are required.");
        await gate.WaitAsync(token);
        try
        {
            var saved = await ReadAsync(token);
            RequireScope(saved, activation.ClientSessionId, activation.HardwareEpoch);
            RequireActivationConsistency(saved, activation);
            var existing = Find(saved, activation, reference);
            if (existing is null || existing.OperationId != operationId) throw InvalidEvidence();
            if (existing.State == state) return existing;
            if (existing.State != CpuFollowFieldAttemptState.Pending) throw InvalidEvidence();
            var updated = existing with { State = state };
            await store.WriteAsync(saved with { Attempts = saved.Attempts.Select(x => x == existing ? updated : x).ToArray() }, token);
            return updated;
        }
        finally { gate.Release(); }
    }

    private async Task<CpuFollowFieldAttemptSnapshot> ReadAsync(CancellationToken token)
    {
        var document = await store.ReadAsync<JsonElement>(token);
        if (document.ValueKind != JsonValueKind.Object || !document.TryGetProperty("attempts", out var attempts) || attempts.ValueKind != JsonValueKind.Array)
            throw InvalidEvidence();
        foreach (var item in attempts.EnumerateArray())
        {
            // The shared reference contract has no JsonRequired attributes; defaults are not evidence.
            if (item.ValueKind != JsonValueKind.Object || !item.TryGetProperty("reference", out var reference) ||
                reference.ValueKind != JsonValueKind.Object || !reference.TryGetProperty("key", out var key) ||
                key.ValueKind != JsonValueKind.Object || !key.TryGetProperty("mode", out _) || !key.TryGetProperty("slot", out _) ||
                !reference.TryGetProperty("revision", out _) || !reference.TryGetProperty("field", out _) || !reference.TryGetProperty("value", out _))
                throw InvalidEvidence();
        }
        var saved = document.Deserialize<CpuFollowFieldAttemptSnapshot>(new JsonSerializerOptions(JsonSerializerDefaults.Web));
        if (saved is null || saved.SchemaVersion != 1 || saved.Attempts is null ||
            saved.ServiceSessionId == Guid.Empty || saved.ClientSessionId == Guid.Empty || saved.HardwareEpoch <= 0)
            throw InvalidEvidence();
        observedExisting = true;
        var ids = new HashSet<Guid>();
        var fields = new HashSet<(Guid, CpuUnverifiedSubmissionField)>();
        foreach (var attempt in saved.Attempts)
        {
            if (attempt is null || attempt.Activation is null || attempt.Reference is null ||
                attempt.OperationId == Guid.Empty || !ids.Add(attempt.OperationId) || !Enum.IsDefined(attempt.State))
                throw InvalidEvidence();
            ValidateBinding(attempt.Activation, attempt.Reference);
            if (attempt.Activation.ServiceSessionId != saved.ServiceSessionId || attempt.Activation.ClientSessionId != saved.ClientSessionId ||
                attempt.Activation.HardwareEpoch != saved.HardwareEpoch || !fields.Add((attempt.Activation.ActivationId, attempt.Reference.Field)))
                throw InvalidEvidence();
            RequireActivationConsistency(saved, attempt.Activation);
        }
        return saved;
    }

    private static CpuFollowFieldAttempt? Find(CpuFollowFieldAttemptSnapshot saved, CpuFollowActivation activation, PresetSubmissionReference reference)
    {
        var found = saved.Attempts.SingleOrDefault(x => x.Activation.ActivationId == activation.ActivationId && x.Reference.Field == reference.Field);
        if (found is not null && found.Reference != reference) throw InvalidEvidence();
        return found;
    }

    private static void RequireActivationConsistency(CpuFollowFieldAttemptSnapshot saved, CpuFollowActivation activation)
    {
        if (saved.Attempts.Any(x => x is null || x.Activation is null || x.Activation.ActivationId == activation.ActivationId && x.Activation != activation))
            throw InvalidEvidence();
    }

    private void RequireScope(CpuFollowFieldAttemptSnapshot saved, Guid clientSessionId, long hardwareEpoch)
    {
        if (saved.ServiceSessionId != serviceSessionId || saved.ClientSessionId != clientSessionId || saved.HardwareEpoch != hardwareEpoch)
            throw InvalidEvidence();
    }

    private void ValidateBinding(CpuFollowActivation activation, PresetSubmissionReference reference)
    {
        if (activation is null || reference is null || activation.ActivationId == Guid.Empty || activation.ServiceSessionId != serviceSessionId ||
            activation.ClientSessionId == Guid.Empty || activation.HardwareEpoch <= 0 || activation.Sequence <= 0 ||
            activation.ConfigurationRevision < 0 || activation.TargetRevision is not >= 0 || activation.CreatedAtUtc <= DateTimeOffset.UnixEpoch ||
            !Enum.IsDefined(activation.AutomaticTargetKey.Mode) || activation.AutomaticTargetKey.Slot is < 1 or > 3 ||
            activation.TargetPresetKey is not { } page || !Enum.IsDefined(page.Mode) || page.Slot is < 1 or > 3 ||
            reference.Key != activation.TargetPresetKey || reference.Revision != activation.TargetRevision || !Enum.IsDefined(reference.Field))
            throw InvalidEvidence();
    }

    private static void ValidateScope(Guid clientSessionId, long hardwareEpoch)
    {
        if (clientSessionId == Guid.Empty || hardwareEpoch <= 0) throw new ArgumentException("Client session and positive hardware epoch are required.");
    }

    private static InvalidDataException InvalidEvidence() => new("CPU follow field attempt evidence is missing, inconsistent, or outside the bound scope; automatic retry denied.");
}
