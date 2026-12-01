using System.Text.Json.Serialization;
using Jiaolong.Contracts.Models;
using Jiaolong.Service.Storage;

namespace Jiaolong.Service.Home;

public sealed record CpuFollowActivation(
    [property: JsonRequired] Guid ActivationId,
    [property: JsonRequired] Guid ServiceSessionId,
    [property: JsonRequired] Guid ClientSessionId,
    [property: JsonRequired] long HardwareEpoch,
    [property: JsonRequired] PresetKey AutomaticTargetKey,
    [property: JsonRequired] PresetKey? TargetPresetKey,
    [property: JsonRequired] long? TargetRevision,
    [property: JsonRequired] long ConfigurationRevision,
    [property: JsonRequired] long Sequence,
    [property: JsonRequired] Guid? PreviousActivationId,
    [property: JsonRequired] DateTimeOffset CreatedAtUtc);

public sealed record CpuFollowActivationSnapshot(
    [property: JsonRequired] int SchemaVersion,
    [property: JsonRequired] CpuFollowActivation Current,
    [property: JsonRequired] CpuFollowActivation[] History);

/// <summary>
/// Persists target identity only; an activation is neither hardware success nor write authorization.
/// One instance must own the file: independent instances/processes require external exclusion.
/// Scope changes fail closed; this store never transfers automatic write permission to a new session.
/// </summary>
public sealed class CpuFollowActivationStore
{
    public const string FileName = "cpu-follow-activation.json";
    private readonly AtomicJsonStore store;
    private readonly Guid serviceSessionId;
    private readonly SemaphoreSlim gate = new(1, 1);
    private bool observedExisting;

    public CpuFollowActivationStore(string root, Guid serviceSessionId)
    {
        if (serviceSessionId == Guid.Empty) throw new ArgumentException("Service session is required.", nameof(serviceSessionId));
        this.serviceSessionId = serviceSessionId;
        store = new AtomicJsonStore(root, FileName);
    }

    public async Task<CpuFollowActivation?> ReadCurrentAsync(Guid clientSessionId, long hardwareEpoch, CancellationToken token)
    {
        ValidateScope(clientSessionId, hardwareEpoch);
        await gate.WaitAsync(token);
        try
        {
            var saved = await ReadAsync(token);
            if (saved is null) return null;
            RequireScope(saved.Current, clientSessionId, hardwareEpoch);
            return saved.Current;
        }
        finally { gate.Release(); }
    }

    public async Task<CpuFollowActivation> GetOrCreateAsync(Guid clientSessionId, long hardwareEpoch,
        PresetKey automaticTargetKey, PresetKey? targetPresetKey, long? targetRevision, long configurationRevision, CancellationToken token)
    {
        ValidateScope(clientSessionId, hardwareEpoch);
        if (!ValidTarget(automaticTargetKey) || !ValidPage(targetPresetKey, targetRevision) || configurationRevision < 0)
            throw new ArgumentException("CPU follow target and revisions must be valid.");
        await gate.WaitAsync(token);
        try
        {
            var saved = await ReadAsync(token);
            if (saved is not null)
            {
                RequireScope(saved.Current, clientSessionId, hardwareEpoch);
                // Configuration changes do not re-arm the same target; retain its original capture.
                if (saved.Current.AutomaticTargetKey == automaticTargetKey && saved.Current.TargetPresetKey == targetPresetKey && saved.Current.TargetRevision == targetRevision)
                    return saved.Current;
            }

            var current = new CpuFollowActivation(Guid.NewGuid(), serviceSessionId, clientSessionId,
                hardwareEpoch, automaticTargetKey, targetPresetKey, targetRevision, configurationRevision,
                checked((saved?.Current.Sequence ?? 0) + 1), saved?.Current.ActivationId, DateTimeOffset.UtcNow);
            CpuFollowActivation[] history = saved is null ? [current] : [.. saved.History, current];
            await store.WriteAsync(new CpuFollowActivationSnapshot(1, current, history), token);
            observedExisting = true;
            return current;
        }
        finally { gate.Release(); }
    }

    private async Task<CpuFollowActivationSnapshot?> ReadAsync(CancellationToken token)
    {
        var exists = File.Exists(store.FilePath);
        var saved = await store.ReadAsync<CpuFollowActivationSnapshot>(token);
        if (saved is null)
        {
            if (exists || observedExisting) throw InvalidEvidence();
            return null;
        }
        observedExisting = true;
        if (saved is not { SchemaVersion: 1, Current: not null, History.Length: > 0 } ||
            saved.Current != saved.History[^1]) throw InvalidEvidence();

        var ids = new HashSet<Guid>();
        CpuFollowActivation? previous = null;
        foreach (var record in saved.History)
        {
            if (record is null || record.ActivationId == Guid.Empty || !ids.Add(record.ActivationId) ||
                record.ServiceSessionId == Guid.Empty || record.ClientSessionId == Guid.Empty || record.HardwareEpoch <= 0 ||
                !ValidTarget(record.AutomaticTargetKey) || !ValidPage(record.TargetPresetKey, record.TargetRevision) || record.ConfigurationRevision < 0 ||
                record.Sequence != (previous?.Sequence ?? 0) + 1 || record.PreviousActivationId != previous?.ActivationId ||
                record.CreatedAtUtc <= DateTimeOffset.UnixEpoch || record.CreatedAtUtc > DateTimeOffset.UtcNow ||
                previous is not null && (record.ServiceSessionId != previous.ServiceSessionId ||
                    record.ClientSessionId != previous.ClientSessionId || record.HardwareEpoch != previous.HardwareEpoch ||
                    record.AutomaticTargetKey == previous.AutomaticTargetKey && record.TargetPresetKey == previous.TargetPresetKey && record.TargetRevision == previous.TargetRevision))
                throw InvalidEvidence();
            previous = record;
        }
        return saved;
    }

    private void RequireScope(CpuFollowActivation record, Guid clientSessionId, long hardwareEpoch)
    {
        if (record.ServiceSessionId != serviceSessionId || record.ClientSessionId != clientSessionId || record.HardwareEpoch != hardwareEpoch)
            throw new InvalidDataException("CPU follow activation scope changed; prior evidence retained and automatic permission not inherited.");
    }

    private static void ValidateScope(Guid clientSessionId, long hardwareEpoch)
    {
        if (clientSessionId == Guid.Empty || hardwareEpoch <= 0) throw new ArgumentException("Client session and positive hardware epoch are required.");
    }

    private static bool ValidTarget(PresetKey target) => Enum.IsDefined(target.Mode) && target.Slot is >= 1 and <= 3;
    private static bool ValidPage(PresetKey? key, long? revision) => key is { } target
        ? ValidTarget(target) && revision is >= 0 : revision is null;
    private static InvalidDataException InvalidEvidence() => new("CPU follow activation evidence is missing or inconsistent; original retained.");
}
