using System.Text.Json;
using System.Text.Json.Serialization;
using System.Security.Cryptography;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Errors;
using Jiaolong.Contracts.Models;
using Jiaolong.Service.Storage;

namespace Jiaolong.Service.Home;

// Durable evidence only. This guard is not connected to a production OC command.
internal enum CpuOcSubmissionKind { Enabled, ClockMhz, VoltageMillivolts, ClockOffsetMhz }
internal enum CpuOcAdmission { Clear, SameOwnerSubmitted, Blocked }

internal sealed record CpuOcSubmissionEvidence(
    [property: JsonRequired] Guid OperationId,
    [property: JsonRequired] Guid ServiceSessionId,
    [property: JsonRequired] Guid ClientSessionId,
    [property: JsonRequired] long HardwareEpoch,
    [property: JsonRequired] CpuOcSubmissionKind Kind,
    [property: JsonRequired] int Value,
    [property: JsonRequired] string Status)
{
    [JsonRequired] public string OwnerSid { get; init; } = "";
    [JsonRequired] public HardwareIdentity? Identity { get; init; }
}

internal sealed record CpuOcAdoption(
    [property: JsonRequired] Guid AdoptionId,
    [property: JsonRequired] Guid? PreviousAdoptionId,
    [property: JsonRequired] Guid ServiceSessionId,
    [property: JsonRequired] Guid ClientSessionId,
    [property: JsonRequired] long HardwareEpoch,
    [property: JsonRequired] string OwnerSid,
    [property: JsonRequired] HardwareIdentity Identity,
    [property: JsonRequired] string CoveredEvidenceHash,
    [property: JsonRequired] Guid[] CoveredOperationIds);

internal sealed record CpuOcAdoptionHistory([property: JsonRequired] int SchemaVersion,
    [property: JsonRequired] CpuOcAdoption[] Entries);
internal sealed record CpuOcAdoptionSource(string GlobalHash, string OwnerHash, string? HistoryHash, CpuOcAdoptionItem[] Items);
internal sealed record CpuOcEvidenceProof(Guid OperationId, string Sha256);

internal static class CpuOcOwnershipGuard
{
    internal const string DirectoryName = "cpu-oc-submissions";
    internal const string IndexName = "cpu-oc-submission-index.json";
    internal const string AdoptionName = "cpu-oc-adoptions.json";

    // A stable digest binds exit decisions to exact submitted/uncertain records for this capture.
    // A valid complete empty set returns null; malformed/missing evidence throws and must block recovery.
    internal static Task<string?> ReadSessionOcEvidenceAsync(string root, ClientControlSessionSnapshot session, CancellationToken token) =>
        ReadOcEvidenceAsync(root, session, null, token);

    // Exit and restart recovery must also protect OC evidence owned by any earlier session.
    internal static Task<string?> ReadBlockingOcEvidenceAsync(string root, CancellationToken token) =>
        ReadOcEvidenceAsync(root, null, null, token);

    // Caller authenticates ownerSid; only that owner's records contribute to the digest.
    // All records and the global index are still validated before any digest is returned.
    internal static Task<string?> ReadOwnerOcEvidenceAsync(string root, string ownerSid, CancellationToken token)
    {
        if (string.IsNullOrWhiteSpace(ownerSid)) throw new ArgumentException("Owner SID is required.", nameof(ownerSid));
        return ReadOcEvidenceAsync(root, null, ownerSid, token);
    }

    private static async Task<string?> ReadOcEvidenceAsync(string root, ClientControlSessionSnapshot? session, string? ownerSid, CancellationToken token)
    {
        var records = await ReadAllOcEvidenceAsync(root, token);
        return EvidenceHash(records.Where(record => record.Status != "NoMutation" &&
            (ownerSid is null || record.OwnerSid == ownerSid) && (session is null || record.ServiceSessionId == session.ServiceSessionId &&
             record.ClientSessionId == session.Handle.SessionId && record.HardwareEpoch == session.Handle.HardwareEpoch &&
             record.OwnerSid == session.OwnerSid && record.Identity == session.Identity)));
    }

    private static string? EvidenceHash(IEnumerable<CpuOcSubmissionEvidence> records)
    {
        var values = records.OrderBy(item => item.OperationId).ToArray();
        return values.Length == 0 ? null : Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(values)));
    }

    private static string RecordHash(CpuOcSubmissionEvidence record) =>
        Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(record)));

    internal static async Task<CpuOcEvidenceProof[]> CaptureBlockingProofAsync(string root, CancellationToken token)
    {
        var records = await ReadAllOcEvidenceAsync(root, token);
        await ReadAdoptionHistoryAsync(root, records, token);
        return records.Where(record => record.Status != "NoMutation").OrderBy(record => record.OperationId)
            .Select(record => new CpuOcEvidenceProof(record.OperationId, RecordHash(record))).ToArray();
    }

    internal static async Task VerifyArchivedProofAsync(string root, CpuOcEvidenceProof[] proof, string? expectedGlobalHash,
        ClientControlSessionSnapshot oldSession, ClientControlSessionSnapshot currentSession, CancellationToken token)
    {
        if (proof is null || proof.Any(item => item is null || item.OperationId == Guid.Empty || item.Sha256 is not { Length: 64 } ||
                !item.Sha256.All(char.IsAsciiHexDigit)) || proof.Select(item => item.OperationId).Distinct().Count() != proof.Length ||
            oldSession is null || currentSession is null || oldSession.OwnerSid != currentSession.OwnerSid || oldSession.Identity != currentSession.Identity)
            throw new InvalidDataException("ocArchivedProofInvalid");
        var records = await ReadAllOcEvidenceAsync(root, token);
        var history = await ReadAdoptionHistoryAsync(root, records, token);
        var blocking = records.Where(record => record.Status != "NoMutation").ToArray();
        var archived = blocking.Where(record => proof.Any(item => item.OperationId == record.OperationId)).ToArray();
        if (archived.Length != proof.Length || archived.Any(record =>
                !string.Equals(proof.Single(item => item.OperationId == record.OperationId).Sha256, RecordHash(record), StringComparison.Ordinal)) ||
            !string.Equals(EvidenceHash(archived), expectedGlobalHash, StringComparison.Ordinal))
            throw new InvalidDataException("ocArchivedEvidenceChanged");
        var added = blocking.Where(record => !proof.Any(item => item.OperationId == record.OperationId)).ToArray();
        if (added.Length == 0) return;
        if (added.Any(record => record.Status != "SubmittedUnverified" || record.OwnerSid != currentSession.OwnerSid ||
                record.Identity != currentSession.Identity || record.ServiceSessionId != currentSession.ServiceSessionId ||
                record.ClientSessionId != currentSession.Handle.SessionId || record.HardwareEpoch != currentSession.Handle.HardwareEpoch))
            throw new InvalidDataException("ocArchivedEvidenceUnexpectedAppend");
        var adoption = history?.Entries[^1];
        if (adoption is null || adoption.OwnerSid != currentSession.OwnerSid || adoption.Identity != currentSession.Identity ||
            adoption.ServiceSessionId != currentSession.ServiceSessionId || adoption.ClientSessionId != currentSession.Handle.SessionId ||
            adoption.HardwareEpoch != currentSession.Handle.HardwareEpoch || archived.Any(item => !adoption.CoveredOperationIds.Contains(item.OperationId)))
            throw new InvalidDataException("ocArchivedAdoptionMissing");
    }

    private static async Task<CpuOcSubmissionEvidence[]> ReadAllOcEvidenceAsync(string root, CancellationToken token)
    {
        string directory = Path.Combine(root, DirectoryName), indexPath = Path.Combine(root, IndexName);
        var indexStore = new AtomicJsonStore(root, IndexName);
        if (!Directory.Exists(directory) && !File.Exists(directory) && !File.Exists(indexPath) && !Directory.Exists(indexPath))
        {
            if (await indexStore.ReadAsync<CpuOcSubmissionEvidence>(token) is null) return [];
            throw new InvalidDataException("ocEvidenceDirectoryMissing");
        }
        if (!Directory.Exists(directory) || !File.Exists(indexPath)) throw new InvalidDataException("ocEvidenceMissing");
        var index = await indexStore.ReadAsync<CpuOcSubmissionEvidence>(token);
        if (!Valid(index)) throw new InvalidDataException("ocEvidenceIndexInvalid");
        bool found = false, mismatch = false;
        var ids = new HashSet<Guid>();
        var matching = new List<CpuOcSubmissionEvidence>();
        foreach (string path in Directory.EnumerateFiles(directory, "*.json"))
        {
            token.ThrowIfCancellationRequested();
            var record = await new AtomicJsonStore(directory, Path.GetFileName(path)).ReadAsync<CpuOcSubmissionEvidence>(token);
            if (!Valid(record) || !ids.Add(record!.OperationId) ||
                !string.Equals(Path.GetFileNameWithoutExtension(path), record.OperationId.ToString("N"), StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("ocEvidenceRecordInvalid");
            if (record.OperationId == index!.OperationId)
            {
                mismatch = record != index;
                found = true;
            }
            matching.Add(record);
        }
        if (!found) throw new InvalidDataException("ocEvidenceIndexUnmatched");
        if (mismatch) throw new InvalidDataException("ocEvidenceIndexMismatch");
        return matching.ToArray();
    }

    private static async Task<CpuOcAdoptionHistory?> ReadAdoptionHistoryAsync(string root, CpuOcSubmissionEvidence[] records, CancellationToken token)
    {
        var saved = await new AtomicJsonStore(root, AdoptionName).ReadAsync<CpuOcAdoptionHistory>(token);
        if (saved is null) return null;
        if (saved.SchemaVersion != 1 || saved.Entries is not { Length: > 0 }) throw new InvalidDataException("ocAdoptionInvalid");
        var ids = new HashSet<Guid>();
        CpuOcAdoption? previous = null;
        foreach (var entry in saved.Entries)
        {
            if (entry is null || entry.AdoptionId == Guid.Empty || !ids.Add(entry.AdoptionId) || entry.PreviousAdoptionId != previous?.AdoptionId ||
                entry.ServiceSessionId == Guid.Empty || entry.ClientSessionId == Guid.Empty || entry.HardwareEpoch <= 0 ||
                string.IsNullOrWhiteSpace(entry.OwnerSid) || entry.Identity is null || entry.CoveredOperationIds is not { Length: > 0 } ||
                entry.CoveredOperationIds.Any(id => id == Guid.Empty) || entry.CoveredOperationIds.Distinct().Count() != entry.CoveredOperationIds.Length)
                throw new InvalidDataException("ocAdoptionInvalid");
            var covered = records.Where(record => entry.CoveredOperationIds.Contains(record.OperationId)).ToArray();
            if (covered.Length != entry.CoveredOperationIds.Length || covered.Any(record => record.Status != "SubmittedUnverified" ||
                record.OwnerSid != entry.OwnerSid || record.Identity != entry.Identity) || EvidenceHash(covered) != entry.CoveredEvidenceHash)
                throw new InvalidDataException("ocAdoptionEvidenceChanged");
            previous = entry;
        }
        return saved;
    }

    internal static async Task<string?> ReadAdoptionHistoryHashAsync(string root, CancellationToken token)
    {
        var records = await ReadAllOcEvidenceAsync(root, token);
        var history = await ReadAdoptionHistoryAsync(root, records, token);
        return history is null ? null : Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(history)));
    }

    internal static async Task<CpuOcAdoptionSource> ReadAdoptionSourceAsync(string root, ClientControlSessionSnapshot session, CancellationToken token)
    {
        var records = await ReadAllOcEvidenceAsync(root, token);
        var attempted = records.Where(record => record.Status != "NoMutation").ToArray();
        if (attempted.Length is 0 or > 256 || attempted.Any(record => record.Status != "SubmittedUnverified" ||
            record.OwnerSid != session.OwnerSid || record.Identity != session.Identity))
            throw new InvalidDataException("ocAdoptionEvidenceUnavailable");
        var history = await ReadAdoptionHistoryAsync(root, records, token);
        string globalHash = EvidenceHash(attempted)!;
        string ownerHash = EvidenceHash(attempted.Where(record => record.OwnerSid == session.OwnerSid))!;
        string? historyHash = history is null ? null : Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(history)));
        return new(globalHash, ownerHash, historyHash, attempted.OrderBy(record => record.OperationId)
            .Select(record => new CpuOcAdoptionItem(record.Kind.ToString(), record.Value, record.Status)).ToArray());
    }

    // Caller must authenticate the session and hold the hardware gate through all reads and the atomic write.
    // This changes only future submission ownership; it does not write hardware or assert restoration.
    internal static async Task<CpuOcAdoption> AdoptAsync(string root, ClientControlSessionSnapshot session,
        Guid adoptionId, string expectedGlobalHash, string expectedOwnerHash, string? expectedHistoryHash,
        bool riskConfirmed, CancellationToken token)
    {
        if (!riskConfirmed || adoptionId == Guid.Empty || session is null || session.Phase != ClientControlSessionPhase.Active ||
            session.ServiceSessionId == Guid.Empty || session.Handle.SessionId == Guid.Empty || session.Handle.HardwareEpoch <= 0 ||
            string.IsNullOrWhiteSpace(session.OwnerSid) || session.Identity is null)
            throw new InvalidDataException("ocAdoptionUnauthorized");
        var records = await ReadAllOcEvidenceAsync(root, token);
        var blocking = records.Where(record => record.Status != "NoMutation").ToArray();
        if (blocking.Length == 0 || blocking.Any(record => record.Status != "SubmittedUnverified" ||
            record.OwnerSid != session.OwnerSid || record.Identity != session.Identity) ||
            EvidenceHash(blocking) != expectedGlobalHash || EvidenceHash(blocking.Where(record => record.OwnerSid == session.OwnerSid)) != expectedOwnerHash)
            throw new InvalidDataException("ocAdoptionEvidenceChanged");
        var history = await ReadAdoptionHistoryAsync(root, records, token);
        string? actualHistoryHash = history is null ? null : Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(history)));
        if (!string.Equals(actualHistoryHash, expectedHistoryHash, StringComparison.Ordinal) ||
            history?.Entries.Any(entry => entry.AdoptionId == adoptionId) == true)
            throw new InvalidDataException("ocAdoptionHistoryChanged");
        var adoption = new CpuOcAdoption(adoptionId, history?.Entries[^1].AdoptionId, session.ServiceSessionId,
            session.Handle.SessionId, session.Handle.HardwareEpoch, session.OwnerSid, session.Identity,
            expectedGlobalHash, blocking.Select(item => item.OperationId).Order().ToArray());
        var updated = new CpuOcAdoptionHistory(1, [.. (history?.Entries ?? []), adoption]);
        await new AtomicJsonStore(root, AdoptionName).WriteAsync(updated, token);
        return adoption;
    }

    // Caller must compute these flags from authoritative journal and recovery plans under the hardware gate.
    internal static bool MaySubmit(bool priorModeOrCpuRecovery, bool unresolvedJournal, bool ocEvidenceBlocks) =>
        !priorModeOrCpuRecovery && !unresolvedJournal && !ocEvidenceBlocks;

    // Caller must hold the hardware gate across admission, journal checks, this method and dispatch.
    // Production dispatch is intentionally not connected until exit/recovery ownership is integrated.
    internal static async Task<CommandResult> SubmitAsync(string root, CpuOcSubmissionEvidence pending,
        Func<Task<CommandResult>> dispatch, CancellationToken token)
    {
        if (!Valid(pending) || pending.Status != "Pending") throw new ArgumentException("Invalid OC submission evidence.");
        token.ThrowIfCancellationRequested();
        var admission = await AssessForNewSubmissionAsync(root, pending.ServiceSessionId, pending.ClientSessionId, pending.HardwareEpoch, pending.OwnerSid, pending.Identity!, token);
        if (admission == CpuOcAdmission.Blocked)
            return Refused(pending.OperationId, HardwareMutation.NoMutation, "ocOwnershipUnresolved");
        string directory = Path.Combine(root, DirectoryName);
        var record = new AtomicJsonStore(directory, pending.OperationId.ToString("N") + ".json");
        if (File.Exists(record.FilePath)) return Refused(pending.OperationId, HardwareMutation.NoMutation, "ocOperationAlreadyRecorded");
        var index = new AtomicJsonStore(root, IndexName);
        await record.WriteAsync(pending, token);
        await index.WriteAsync(pending, token);
        CommandResult result;
        bool entered = false;
        try
        {
            token.ThrowIfCancellationRequested();
            entered = true;
            result = await dispatch();
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        { result = Refused(pending.OperationId, entered ? HardwareMutation.Unknown : HardwareMutation.NoMutation, error.GetType().Name); }
        string status = result.Mutation == HardwareMutation.NoMutation ? "NoMutation" :
            result is { State: CommandState.Applied, Error: null } ? "SubmittedUnverified" : "Unknown";
        try
        {
            var completed = pending with { Status = status };
            await record.WriteAsync(completed, CancellationToken.None);
            await index.WriteAsync(completed, CancellationToken.None);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
        { return Refused(pending.OperationId, HardwareMutation.Unknown, "ocAuditIncomplete"); }
        return result with { SubmissionStatus = status, RestorationStatus = "Unavailable" };
    }

    private static CommandResult Refused(Guid operationId, HardwareMutation mutation, string reason) =>
        new(operationId, mutation == HardwareMutation.NoMutation ? CommandState.Rejected : CommandState.RecoveryRequired,
            null, RequiredUserAction.None, ServiceError.Create(ErrorCode.HardwareWriteFailed, operationId, false) with
            { Details = new() { ["reason"] = reason } }, false)
        { Mutation = mutation, SubmissionStatus = mutation == HardwareMutation.NoMutation ? "NoMutation" : "Unknown", RestorationStatus = "Unavailable" };

    // Only the same service/client/epoch may continue an already submitted OC sequence.
    // This admission check is not an authorization and must be followed by a durable Pending write
    // while the caller holds the same exclusive hardware and journal gate through dispatch.
    internal static async Task<CpuOcAdmission> AssessForNewSubmissionAsync(string root, Guid service, Guid client,
        long epoch, string owner, HardwareIdentity identity, CancellationToken token)
    {
        if (service == Guid.Empty || client == Guid.Empty || epoch <= 0 || string.IsNullOrWhiteSpace(owner) || identity is null) return CpuOcAdmission.Blocked;
        try
        {
            var records = await ReadAllOcEvidenceAsync(root, token);
            var history = await ReadAdoptionHistoryAsync(root, records, token);
            var attempted = records.Where(record => record.Status != "NoMutation").ToArray();
            if (attempted.Any(record => record.Status != "SubmittedUnverified" || record.OwnerSid != owner || record.Identity != identity))
                return CpuOcAdmission.Blocked;
            if (attempted.Length == 0) return CpuOcAdmission.Clear;
            var foreign = attempted.Where(record => record.ServiceSessionId != service || record.ClientSessionId != client || record.HardwareEpoch != epoch).ToArray();
            if (foreign.Length == 0) return CpuOcAdmission.SameOwnerSubmitted;
            var latest = history?.Entries[^1];
            return latest is not null && latest.ServiceSessionId == service && latest.ClientSessionId == client && latest.HardwareEpoch == epoch &&
                latest.OwnerSid == owner && latest.Identity == identity && foreign.All(record => latest.CoveredOperationIds.Contains(record.OperationId))
                ? CpuOcAdmission.SameOwnerSubmitted : CpuOcAdmission.Blocked;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
        { return CpuOcAdmission.Blocked; }
    }

    // NoMutation proves no OC dispatch; every attempted or ambiguous record remains blocking across sessions.
    // No automatic expiry, reset, default value, or journal replacement is implied.
    internal static async Task<bool> HasBlockingEvidenceAsync(string root, CancellationToken token)
    {
        string directory = Path.Combine(root, DirectoryName);
        string indexPath = Path.Combine(root, IndexName);
        if (!Directory.Exists(directory) && !File.Exists(directory) && !File.Exists(indexPath) && !Directory.Exists(indexPath))
        {
            // Preserve AtomicJsonStore's missing-current/backup detection.
            try { return await new AtomicJsonStore(root, IndexName).ReadAsync<CpuOcSubmissionEvidence>(token) is not null; }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or InvalidDataException) { return true; }
        }
        try
        {
            if (!Directory.Exists(directory) || !File.Exists(indexPath)) return true;
            var index = await new AtomicJsonStore(root, IndexName).ReadAsync<CpuOcSubmissionEvidence>(token);
            if (!Valid(index)) return true;
            bool found = false;
            var ids = new HashSet<Guid>();
            foreach (string path in Directory.EnumerateFiles(directory, "*.json"))
            {
                token.ThrowIfCancellationRequested();
                var record = await new AtomicJsonStore(directory, Path.GetFileName(path)).ReadAsync<CpuOcSubmissionEvidence>(token);
                if (!Valid(record) || !ids.Add(record!.OperationId) ||
                    !string.Equals(Path.GetFileNameWithoutExtension(path), record.OperationId.ToString("N"), StringComparison.OrdinalIgnoreCase) ||
                    record.Status != "NoMutation") return true;
                if (record.OperationId == index!.OperationId)
                {
                    if (record != index) return true;
                    found = true;
                }
            }
            return !found || index!.Status != "NoMutation";
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
        { return true; }
    }

    internal static bool Valid(CpuOcSubmissionEvidence? record) => record is not null &&
        record.OperationId != Guid.Empty && record.ServiceSessionId != Guid.Empty && record.ClientSessionId != Guid.Empty &&
        record.HardwareEpoch > 0 && !string.IsNullOrWhiteSpace(record.OwnerSid) && record.Identity is not null && Enum.IsDefined(record.Kind) &&
        (record.Kind switch
        {
            CpuOcSubmissionKind.Enabled => record.Value is 0 or 1,
            CpuOcSubmissionKind.ClockMhz => record.Value is >= 1800 and <= 5100,
            CpuOcSubmissionKind.ClockOffsetMhz => record.Value is >= -500 and <= 1000,
            CpuOcSubmissionKind.VoltageMillivolts => record.Value is >= 800 and <= 1200 && record.Value % 25 == 0,
            _ => false
        }) && record.Status is "Pending" or "Unknown" or "SubmittedUnverified" or "NoMutation";
}
