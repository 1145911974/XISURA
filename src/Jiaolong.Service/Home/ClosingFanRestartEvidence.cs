using Jiaolong.Contracts.Models;
using Jiaolong.Contracts.Commands;
using System.Security.Cryptography;
using System.Text.Json;

namespace Jiaolong.Service.Home;

internal sealed record ClosingFanRestartBinding(ClientControlSessionHandle Handle, Guid ServiceSessionId,
    string OwnerSid, string DeviceKey, HardwareIdentity Identity, Guid OperationId, FanEcRecoveryScope PreviousScope,
    DateTimeOffset RestartBootUtc, DateTimeOffset VerifiedAtUtc, string CaptureSha256, string JournalSha256);

internal sealed record ClosingFanRestartEvidence(int SchemaVersion, string Decision, byte[] CaptureBytes,
    byte[] JournalBytes, DateTimeOffset RestartBootUtc)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { AllowDuplicateProperties = false };
    private static readonly string[] FanFields = ["fan.cpu", "fan.gpu", "fan.fixedRpm", "fan.maximumRpm", "fan.strategy"];

    // This verifies evidence against independently trusted bindings, never hardware state or permission to write.
    internal static bool IsValid(ClosingFanRestartEvidence? evidence, ClosingFanRestartBinding? expected)
    {
        try
        {
            if (evidence is not { SchemaVersion: 1, Decision: "KeepCurrentWithoutHardwareWritesAfterRestart" } ||
                expected is null || expected.Handle is null || expected.Identity is null || expected.PreviousScope is null ||
                expected.OperationId == Guid.Empty || expected.ServiceSessionId == Guid.Empty ||
                expected.Handle.SessionId == Guid.Empty || expected.Handle.HardwareEpoch <= 0 ||
                string.IsNullOrWhiteSpace(expected.OwnerSid) || string.IsNullOrWhiteSpace(expected.DeviceKey) ||
                expected.Handle.DeviceKey != expected.DeviceKey ||
                new[] { expected.Identity.BoardProduct, expected.Identity.BiosVersion, expected.Identity.CpuModel, expected.Identity.GpuName }
                    .Any(string.IsNullOrWhiteSpace) ||
                !Matches(evidence.CaptureBytes, expected.CaptureSha256) || !Matches(evidence.JournalBytes, expected.JournalSha256) ||
                evidence.RestartBootUtc != expected.RestartBootUtc || expected.VerifiedAtUtc < expected.RestartBootUtc ||
                expected.VerifiedAtUtc > DateTimeOffset.UtcNow.AddSeconds(1))
                return false;

            var capture = JsonSerializer.Deserialize<ClientControlSessionSnapshot>(evidence.CaptureBytes, Json);
            var saved = JsonSerializer.Deserialize<ControlJournalSnapshot>(evidence.JournalBytes, Json);
            if (capture is not { SchemaVersion: 1, Phase: ClientControlSessionPhase.Closing, Baseline: { StrongCooling: false, ActiveFanControlPlan: null } } ||
                capture.Handle != expected.Handle || capture.ServiceSessionId != expected.ServiceSessionId ||
                capture.OwnerSid != expected.OwnerSid || capture.Identity != expected.Identity ||
                capture.ProcessId <= 0 || capture.ProcessCreationFileTimeUtc <= 0 ||
                capture.BootStartedAtUtc is not { } oldBoot || oldBoot <= DateTimeOffset.UnixEpoch ||
                oldBoot > capture.Handle.CapturedAtUtc || expected.RestartBootUtc <= capture.Handle.CapturedAtUtc ||
                expected.RestartBootUtc <= oldBoot ||
                saved is not { SchemaVersion: 1, Current: { } state, Unresolved: [var pending], FanEcRecovery: { } ec } ||
                saved.Identity != expected.Identity || saved.CurrentOwnerSid != expected.OwnerSid ||
                state.HardwareEpoch != expected.Handle.HardwareEpoch ||
                state.NativeModeApplyState != ApplyState.Confirmed || state.NativeModeOwnerClientSessionId is not null ||
                state.WindowsScopeSessionId is not null || state.PendingStep is not null || state.CpuWriteBatch is not null || state.WindowsWriteProofHash is not null ||
                state.Pages is not [{ Page: ControlPageId.Fan, State: ApplyState.Unknown }] ||
                state.Fields.Count != FanFields.Length || FanFields.Any(key => !state.Fields.ContainsKey(key)) ||
                state.Fields.Values.Any(field => field is null || field.WriteState != ApplyState.Unknown ||
                    field.OwnerOperationId != expected.OperationId || field.ClientSessionId != expected.Handle.SessionId) ||
                pending.OperationId != expected.OperationId || pending.CommandKind != nameof(ReleaseFanControlCommand) ||
                pending.OwnerSid != expected.OwnerSid || pending.Identity != expected.Identity ||
                pending.RecordedAtUtc < capture.Handle.CapturedAtUtc || pending.RecordedAtUtc >= expected.RestartBootUtc ||
                !JsonElement.DeepEquals(JsonSerializer.SerializeToElement(pending.State), JsonSerializer.SerializeToElement(state)) ||
                pending.GpuRecovery is not null || pending.GpuAttempt is not null || pending.GpuVoltageBoost is not null ||
                pending.GpuVoltageLock is not null || pending.NativeModeAttempt is not null ||
                saved.AppliedGpuVoltageBoost is not null || saved.AppliedGpuVoltageLock is not null ||
                saved.GpuVoltageBoostSettlements.Length != 0 || saved.GpuVoltageLockSettlements.Length != 0 || saved.FanFirmwareRecovery is not null)
                return false;

            var prior = expected.PreviousScope;
            var scope = saved.RecoveryScope;
            return scope is not null && scope.ServiceSessionId == expected.ServiceSessionId &&
                scope.FanOwnerClientSessionId == expected.Handle.SessionId && scope.NativeModeTarget is null && scope.NativeModeEpoch == 0 &&
                scope.Fields.Count == FanFields.Length && FanFields.All(key => scope.Fields.TryGetValue(key, out var owner) &&
                    owner is not null && owner.OwnerSid == expected.OwnerSid && owner.HardwareEpoch == expected.Handle.HardwareEpoch) &&
                prior.ClientSessionId != Guid.Empty && prior.ClientSessionId != expected.Handle.SessionId &&
                prior.ServiceSessionId == expected.ServiceSessionId && prior.HardwareEpoch == expected.Handle.HardwareEpoch &&
                prior.OwnerSid == expected.OwnerSid && prior.Identity == expected.Identity && ec.Scope == prior &&
                ec.Checkpoint is { Released: false, Unchanged: true, MappingLease: { Original: 0, Expected: 0,
                    Pending.Length: 0, TargetsCaptured: false, Restored: true, TargetWritesStarted: false } } checkpoint &&
                checkpoint.Baseline.Count == 0 && checkpoint.Expected.Count == 0 && checkpoint.Pending.Count == 0;
        }
        catch (Exception error) when (error is JsonException or ArgumentException or InvalidOperationException or NullReferenceException or NotSupportedException)
        { return false; }
    }

    private static bool Matches(byte[]? bytes, string? hash) => bytes is { Length: > 0 and <= 2 * 1024 * 1024 } &&
        hash is { Length: 64 } && string.Equals(Convert.ToHexString(SHA256.HashData(bytes)), hash, StringComparison.Ordinal);

    private sealed record PriorArchive(ClientControlSessionSnapshot Session, JsonElement Recovery, FanEcRecoverySnapshot? FanEcRecovery);

    // Hash and scope must be obtained independently by the caller before authorizing any state transition.
    internal static bool IsPriorArchiveValid(ClosingFanRestartEvidence? evidence, ClosingFanRestartBinding? binding,
        byte[]? archiveBytes, string? archiveSha256)
    {
        if (!IsValid(evidence, binding) || !Matches(archiveBytes, archiveSha256)) return false;
        try
        {
            var archive = JsonSerializer.Deserialize<PriorArchive>(archiveBytes!, Json);
            var saved = JsonSerializer.Deserialize<ControlJournalSnapshot>(evidence!.JournalBytes, Json)!;
            var capture = JsonSerializer.Deserialize<ClientControlSessionSnapshot>(evidence.CaptureBytes, Json)!;
            var scope = binding!.PreviousScope;
            if (!string.Equals(capture.PreviousCompletedArchiveSha256, archiveSha256, StringComparison.OrdinalIgnoreCase) ||
                archive?.Session is not { SchemaVersion: 1, Phase: ClientControlSessionPhase.Completed, Handle: not null } session ||
                session.Handle.SessionId != scope.ClientSessionId || session.Handle.HardwareEpoch != scope.HardwareEpoch ||
                session.Handle.DeviceKey != binding.DeviceKey || session.ServiceSessionId != scope.ServiceSessionId ||
                session.OwnerSid != scope.OwnerSid || session.Identity != scope.Identity ||
                !JsonElement.DeepEquals(JsonSerializer.SerializeToElement(archive.FanEcRecovery), JsonSerializer.SerializeToElement(saved.FanEcRecovery)))
                return false;
            var recovery = archive.Recovery;
            return recovery.ValueKind == JsonValueKind.Object && recovery.TryGetProperty("sessionId", out var id) &&
                id.ValueKind == JsonValueKind.String && id.TryGetGuid(out var parsed) && parsed == scope.ClientSessionId &&
                recovery.TryGetProperty("gpuRecoveryReady", out var gpu) && gpu.ValueKind == JsonValueKind.True &&
                recovery.TryGetProperty("steps", out var steps) && steps.ValueKind == JsonValueKind.Array &&
                steps.GetArrayLength() is > 0 and <= 64 && steps.EnumerateArray().All(step =>
                    step.ValueKind == JsonValueKind.Object && step.TryGetProperty("status", out var status) &&
                    status.ValueKind == JsonValueKind.String && status.GetString() == "Verified");
        }
        catch (Exception error) when (error is JsonException or InvalidOperationException or ArgumentException or NotSupportedException)
        { return false; }
    }
}

// Pure transition: persist the decision before applying its released journal on disk.
internal sealed record ClosingFanRestartDecision(ClosingFanRestartEvidence Evidence, ClosingFanRestartBinding Binding,
    byte[] ArchiveBytes, string ArchiveSha256)
{
    public byte[]? PreviousPlanBytes { get; init; }
    internal static ClosingFanRestartDecision? Prepare(ClosingFanRestartEvidence evidence, ClosingFanRestartBinding binding,
        byte[] archive, string archiveSha256) =>
        ClosingFanRestartEvidence.IsPriorArchiveValid(evidence, binding, archive, archiveSha256)
            ? new(evidence with { CaptureBytes = evidence.CaptureBytes.ToArray(), JournalBytes = evidence.JournalBytes.ToArray() },
                binding, archive.ToArray(), archiveSha256) : null;

    internal ControlJournalSnapshot? Release(ControlJournalSnapshot current)
    {
        if (!ClosingFanRestartEvidence.IsPriorArchiveValid(Evidence, Binding, ArchiveBytes, ArchiveSha256)) return null;
        var original = JsonSerializer.Deserialize<ControlJournalSnapshot>(Evidence.JournalBytes, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
        var state = original.Current! with { Fields = [], Pages = [], NativeModeOwnerClientSessionId = null,
            WindowsScopeSessionId = null, PendingStep = null, CpuWriteBatch = null, WindowsWriteProofHash = null };
        var released = original with { Current = state, RecoveryScope = new(original.RecoveryScope!.ServiceSessionId, new(), null, 0, null),
            Unresolved = [], FanEcRecovery = null, FanFirmwareRecovery = null, AppliedGpuVoltageBoost = null, AppliedGpuVoltageLock = null };
        bool Same(ControlJournalSnapshot a, ControlJournalSnapshot b) => JsonElement.DeepEquals(
            JsonSerializer.SerializeToElement(a), JsonSerializer.SerializeToElement(b));
        return Same(current, original) || Same(current, released) ? released : null;
    }
}
