using System.Security.Cryptography;
using System.Text.Json;
using Jiaolong.Contracts.Models;
using Jiaolong.Service.Storage;

namespace Jiaolong.Service.Home;

// Persistence only: this does not authorize exit or release ownership. Callers must hold
// the service hardware gate while capturing, rechecking and recording the evidence.
internal sealed record RestrictedOcExitFile(string Name, long Length, string Sha256);
internal sealed record RestrictedOcExitBinding(Guid ServiceSessionId, ClientControlSessionHandle Handle,
    HardwareIdentity Identity, string OwnerSid, Guid ConfirmationOperationId, Guid ChallengeId, string CaptureSha256)
{
    public ClientControlSessionPhase? ConfirmationPhase { get; init; }
}
internal sealed record RestrictedOcExitEvidence(int SchemaVersion, Guid SessionId, string OwnerSid,
    bool KeepChanges, string Status, RestrictedOcExitFile[] Files)
{
    public RestrictedOcExitBinding? Binding { get; init; }
}

internal static class RestrictedOcExitEvidenceStore
{
    private const int MaximumFiles = 1024;
    private const long MaximumFileBytes = 1024 * 1024;
    private const long MaximumPreviewBytes = 8 * 1024 * 1024;

    // Archive validation only: caller first proves Completed capture/archive provenance.
    // Never use this entry point to authorize recovery writes.
    internal static async Task VerifyArchivedDecisionAsync(string root, ClientControlSessionSnapshot completed,
        RestrictedOcExitEvidence expected, CancellationToken token)
    {
        if (completed.Phase != ClientControlSessionPhase.Completed || expected.SchemaVersion != 2 || !ValidBinding(expected))
            throw new InvalidDataException("restrictedExitArchiveInvalid");
        var binding = expected.Binding!;
        if (binding.ServiceSessionId != completed.ServiceSessionId || binding.Handle != completed.Handle ||
            binding.OwnerSid != completed.OwnerSid || binding.Identity != completed.Identity ||
            binding.CaptureSha256 != CaptureHash(completed with { Phase = binding.ConfirmationPhase!.Value }))
            throw new InvalidDataException("restrictedExitDecisionCaptureMismatch");
        string path = Path.Combine(root, "restricted-oc-exits", completed.Handle.SessionId.ToString("N") + ".json");
        byte[] before = await ReadExistingBytesAsync(path, MaximumFileBytes, token);
        var saved = JsonSerializer.Deserialize<RestrictedOcExitEvidence>(before, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        if (saved is null || !SameEvidence(saved, expected)) throw new InvalidDataException("restrictedExitDecisionChanged");
        var first = await ReadPreviewSnapshotAsync(root, token);
        RequirePreviewIndexMismatch(first);
        var second = await ReadPreviewSnapshotAsync(root, token);
        RequirePreviewIndexMismatch(second);
        if (!first.Select(file => file.File).SequenceEqual(expected.Files) ||
            !second.Select(file => file.File).SequenceEqual(expected.Files) ||
            !before.AsEnumerable().SequenceEqual(await ReadExistingBytesAsync(path, MaximumFileBytes, token)))
            throw new InvalidDataException("restrictedExitEvidenceChanged");
        token.ThrowIfCancellationRequested();
    }

    internal static bool SameDecision(RestrictedOcExitEvidence left, RestrictedOcExitEvidence right) => SameEvidence(left, right);

    // Caller authenticates the session and holds the hardware gate. Verification cannot authorize hardware by itself.
    internal static async Task<RestrictedOcExitEvidence> VerifyDecisionAsync(string root, ClientControlSessionSnapshot session,
        CancellationToken token)
    {
        if (session.Phase is not (ClientControlSessionPhase.Active or ClientControlSessionPhase.Closing))
            throw new InvalidDataException("restrictedExitSessionInvalid");
        string sessionPath = Path.Combine(root, "client-control-session.json");
        byte[] sessionBytes = await ReadExistingBytesAsync(sessionPath, 2 * 1024 * 1024, token);
        var json = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        var saved = JsonSerializer.Deserialize<ClientControlSessionSnapshot>(sessionBytes, json);
        if (saved is null || !ClientControlSessionStore.SameCapture(saved, session) || saved.Phase != session.Phase)
            throw new InvalidDataException("restrictedExitSessionInvalid");
        string decisionPath = Path.Combine(root, "restricted-oc-exits", session.Handle.SessionId.ToString("N") + ".json");
        byte[] decisionBytes = await ReadExistingBytesAsync(decisionPath, MaximumFileBytes, token);
        var evidence = JsonSerializer.Deserialize<RestrictedOcExitEvidence>(decisionBytes, json);
        if (evidence is null || evidence.SchemaVersion != 2 || !ValidBinding(evidence) || evidence.Status != "Unknown")
            throw new InvalidDataException("restrictedExitDecisionBindingRequired");
        var binding = evidence.Binding!;
        if (binding.ServiceSessionId != session.ServiceSessionId || binding.Handle != session.Handle ||
            binding.Identity != session.Identity || binding.OwnerSid != session.OwnerSid ||
            evidence.SessionId != session.Handle.SessionId || evidence.OwnerSid != session.OwnerSid ||
            !(binding.ConfirmationPhase == session.Phase || binding.ConfirmationPhase == ClientControlSessionPhase.Active &&
                session.Phase == ClientControlSessionPhase.Closing) ||
            binding.CaptureSha256 != CaptureHash(session with { Phase = binding.ConfirmationPhase!.Value }))
            throw new InvalidDataException("restrictedExitDecisionCaptureMismatch");
        var files = await ReadPreviewAsync(root, session, token);
        if (evidence.Files is null || !evidence.Files.SequenceEqual(files))
            throw new InvalidDataException("restrictedExitEvidenceChanged");
        var decisionAfter = await ReadExistingBytesAsync(decisionPath, MaximumFileBytes, token);
        var sessionAfter = await ReadExistingBytesAsync(sessionPath, 2 * 1024 * 1024, token);
        if (!decisionBytes.SequenceEqual(decisionAfter) || !sessionBytes.SequenceEqual(sessionAfter))
            throw new InvalidDataException("restrictedExitDecisionChanged");
        token.ThrowIfCancellationRequested();
        return evidence;
    }

    private static async Task<byte[]> ReadExistingBytesAsync(string path, long maximumBytes, CancellationToken token)
    {
        string? directory = Path.GetDirectoryName(path);
        if (directory is null || !Directory.Exists(directory) || !File.Exists(path))
            throw new InvalidDataException("restrictedExitEvidenceMissing");
        for (DirectoryInfo? current = new DirectoryInfo(directory); current is not null; current = current.Parent)
            if ((current.Attributes & FileAttributes.ReparsePoint) != 0) throw new IOException("restrictedExitEvidenceUnsafe");
        MachinePaths.EnsureSafeFile(path);
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
        long length = stream.Length;
        if (length > maximumBytes) throw new InvalidDataException("restrictedExitEvidenceTooLarge");
        byte[] bytes = new byte[(int)length];
        await stream.ReadExactlyAsync(bytes, token);
        if (stream.ReadByte() != -1) throw new InvalidDataException("restrictedExitEvidenceTooLarge");
        return bytes;
    }

    // Records consent only; this never freezes a session, writes hardware, or releases ownership.
    internal static async Task<RestrictedOcExitEvidence> RecordDecisionAsync(string root, ClientControlSessionSnapshot session,
        bool keepChanges, RestrictedOcExitFile[] expectedFiles, Guid confirmationOperationId, Guid challengeId, CancellationToken token)
    {
        if (confirmationOperationId == Guid.Empty || challengeId == Guid.Empty)
            throw new InvalidDataException("restrictedExitConfirmationInvalid");
        var current = await ReadPreviewAsync(root, session, token);
        if (!expectedFiles.SequenceEqual(current)) throw new InvalidDataException("restrictedExitEvidenceChanged");
        token.ThrowIfCancellationRequested();
        var binding = new RestrictedOcExitBinding(session.ServiceSessionId, session.Handle, session.Identity, session.OwnerSid,
            confirmationOperationId, challengeId, CaptureHash(session)) { ConfirmationPhase = session.Phase };
        var evidence = new RestrictedOcExitEvidence(2, session.Handle.SessionId, session.OwnerSid, keepChanges, "Unknown", current)
            { Binding = binding };
        var store = new AtomicJsonStore(Path.Combine(root, "restricted-oc-exits"), session.Handle.SessionId.ToString("N") + ".json");
        var existing = await store.ReadAsync<RestrictedOcExitEvidence>(token);
        if (existing is not null)
        {
            if (existing.SchemaVersion != 2 || !ValidBinding(existing))
                throw new InvalidDataException("restrictedExitDecisionBindingRequired");
            // A lost ACK may require fresh consent. Verify the original capture and evidence,
            // then retain its operation/challenge instead of replacing the durable binding.
            var verified = await VerifyDecisionAsync(root, session, token);
            if (!SameEvidence(existing, verified) || existing.KeepChanges != keepChanges ||
                !existing.Files.SequenceEqual(expectedFiles))
                throw new InvalidDataException("restrictedExitDecisionChanged");
            evidence = existing;
        }
        else
        {
            if (File.Exists(store.FilePath)) throw new InvalidDataException("restrictedExitEvidenceInvalid");
            await store.WriteAsync(evidence, token);
        }
        var persisted = await store.ReadAsync<RestrictedOcExitEvidence>(token);
        if (persisted is null || !SameEvidence(persisted, evidence)) throw new InvalidDataException("restrictedExitDecisionChanged");
        var afterWrite = await ReadPreviewAsync(root, session, token);
        if (!expectedFiles.SequenceEqual(afterWrite)) throw new InvalidDataException("restrictedExitEvidenceChanged");
        return evidence;
    }

    internal static async Task<RestrictedOcExitEvidence> CaptureAsync(string root, ClientControlSessionSnapshot session,
        bool keepChanges, CancellationToken token)
    {
        if (session.Phase is not (ClientControlSessionPhase.Active or ClientControlSessionPhase.Closing))
            throw new InvalidDataException("restrictedExitSessionInvalid");
        var savedSession = await new ClientControlSessionStore(root).ReadAsync(token);
        if (savedSession is null || savedSession.ServiceSessionId != session.ServiceSessionId ||
            savedSession.Handle != session.Handle || savedSession.OwnerSid != session.OwnerSid ||
            savedSession.Identity != session.Identity || savedSession.Phase != session.Phase)
            throw new InvalidDataException("restrictedExitSessionInvalid");
        await RequireIndexMismatchAsync(root, token);
        var first = await ReadFilesAsync(root, token);
        await RequireIndexMismatchAsync(root, token);
        var second = await ReadFilesAsync(root, token);
        if (!first.SequenceEqual(second)) throw new InvalidDataException("restrictedExitEvidenceChanged");
        var evidence = new RestrictedOcExitEvidence(1, session.Handle.SessionId, session.OwnerSid,
            keepChanges, "Unknown", first);
        var store = new AtomicJsonStore(Path.Combine(root, "restricted-oc-exits"), session.Handle.SessionId.ToString("N") + ".json");
        var existing = await store.ReadAsync<RestrictedOcExitEvidence>(token);
        if (existing is not null)
        {
            if (!SameEvidence(existing, evidence)) throw new InvalidDataException("restrictedExitDecisionChanged");
            return existing;
        }
        if (File.Exists(store.FilePath)) throw new InvalidDataException("restrictedExitEvidenceInvalid");
        await store.WriteAsync(evidence, token);
        var afterWrite = await ReadFilesAsync(root, token);
        if (!first.SequenceEqual(afterWrite))
            throw new InvalidDataException("restrictedExitEvidenceChanged");
        return evidence;
    }

    internal static async Task VerifyAsync(string root, RestrictedOcExitEvidence evidence, CancellationToken token)
    {
        if (evidence.SchemaVersion is not (1 or 2) || evidence.SchemaVersion == 2 && !ValidBinding(evidence) ||
            evidence.SessionId == Guid.Empty || string.IsNullOrWhiteSpace(evidence.OwnerSid) ||
            evidence.Status != "Unknown" || evidence.Files is not { Length: > 0 and <= MaximumFiles })
            throw new InvalidDataException("restrictedExitEvidenceChanged");
        var store = new AtomicJsonStore(Path.Combine(root, "restricted-oc-exits"), evidence.SessionId.ToString("N") + ".json");
        var persisted = await store.ReadAsync<RestrictedOcExitEvidence>(token);
        if (persisted is null || !SameEvidence(persisted, evidence))
            throw new InvalidDataException("restrictedExitEvidenceChanged");
        var current = await ReadFilesAsync(root, token);
        if (!evidence.Files.SequenceEqual(current))
            throw new InvalidDataException("restrictedExitEvidenceChanged");
    }

    // Read-only preview: no decision file is created and no ownership is released.
    internal static async Task<RestrictedOcExitFile[]> ReadPreviewAsync(string root, ClientControlSessionSnapshot session, CancellationToken token,
        bool allowNotRequired = false)
    {
        var sessionBytes = await ReadExistingBytesAsync(Path.Combine(root, "client-control-session.json"), 2 * 1024 * 1024, token);
        var saved = JsonSerializer.Deserialize<ClientControlSessionSnapshot>(sessionBytes, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        if (saved is null || !ClientControlSessionStore.SameCapture(saved, session) || saved.Phase != session.Phase)
            throw new InvalidDataException("restrictedExitSessionInvalid");
        if (allowNotRequired && HasNoOcEvidence(root))
        {
            token.ThrowIfCancellationRequested();
            if (!HasNoOcEvidence(root)) throw new InvalidDataException("restrictedExitEvidenceChanged");
            return [];
        }
        var first = await ReadPreviewSnapshotAsync(root, token);
        bool firstMismatch = PreviewIndexMismatch(first);
        var second = await ReadPreviewSnapshotAsync(root, token);
        token.ThrowIfCancellationRequested();
        bool secondMismatch = PreviewIndexMismatch(second);
        if (firstMismatch != secondMismatch || !first.Select(item => item.File).SequenceEqual(second.Select(item => item.File)))
            throw new InvalidDataException("restrictedExitEvidenceChanged");
        if (!firstMismatch)
        {
            if (allowNotRequired) return [];
            throw new InvalidDataException("restrictedExitEvidenceConsistent");
        }
        return first.Select(item => item.File).ToArray();
    }

    private static bool HasNoOcEvidence(string root) =>
        !Path.Exists(Path.Combine(root, CpuOcOwnershipGuard.DirectoryName)) &&
        !Directory.EnumerateFileSystemEntries(root, CpuOcOwnershipGuard.IndexName + "*").Any() &&
        !Directory.EnumerateFileSystemEntries(root, CpuOcOwnershipGuard.AdoptionName + "*").Any();

    private sealed record PreviewFile(RestrictedOcExitFile File, byte[] Bytes);

    private static async Task<PreviewFile[]> ReadPreviewSnapshotAsync(string root, CancellationToken token)
    {
        string directory = Path.Combine(root, CpuOcOwnershipGuard.DirectoryName);
        if (!Directory.Exists(root) || !Directory.Exists(directory))
            throw new InvalidDataException("restrictedExitEvidenceMissing");
        if ((File.GetAttributes(root) & FileAttributes.ReparsePoint) != 0 ||
            (File.GetAttributes(directory) & FileAttributes.ReparsePoint) != 0)
            throw new IOException("restrictedExitEvidenceUnsafe");
        string index = Path.Combine(root, CpuOcOwnershipGuard.IndexName);
        if (!File.Exists(index)) throw new InvalidDataException("restrictedExitEvidenceMissing");
        var paths = Directory.EnumerateFiles(directory).Concat(Directory.EnumerateFiles(root,
            CpuOcOwnershipGuard.IndexName + "*")).Take(MaximumFiles + 1).ToArray();
        if (paths.Length is 0 or > MaximumFiles) throw new InvalidDataException("restrictedExitEvidenceTooLarge");
        long totalBytes = 0;
        foreach (string path in paths)
        {
            MachinePaths.EnsureSafeFile(path);
            long length = new FileInfo(path).Length;
            totalBytes += length;
            if (length > MaximumFileBytes || totalBytes > MaximumPreviewBytes)
                throw new InvalidDataException("restrictedExitEvidenceTooLarge");
        }
        var result = new List<PreviewFile>(paths.Length);
        totalBytes = 0;
        foreach (string path in paths.OrderBy(path => path, StringComparer.Ordinal))
        {
            token.ThrowIfCancellationRequested();
            MachinePaths.EnsureSafeFile(path);
            await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
            long length = stream.Length;
            totalBytes += length;
            if (length > MaximumFileBytes || totalBytes > MaximumPreviewBytes)
                throw new InvalidDataException("restrictedExitEvidenceTooLarge");
            byte[] bytes = new byte[(int)length];
            await stream.ReadExactlyAsync(bytes, token);
            if (stream.ReadByte() != -1) throw new InvalidDataException("restrictedExitEvidenceTooLarge");
            result.Add(new(new(Path.GetRelativePath(root, path), bytes.Length,
                Convert.ToHexString(SHA256.HashData(bytes))), bytes));
        }
        return result.ToArray();
    }

    private static void RequirePreviewIndexMismatch(PreviewFile[] files)
    {
        if (!PreviewIndexMismatch(files)) throw new InvalidDataException("restrictedExitEvidenceConsistent");
    }

    private static bool PreviewIndexMismatch(PreviewFile[] files)
    {
        var json = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        var indexFile = files.Single(file => file.File.Name == CpuOcOwnershipGuard.IndexName);
        var index = JsonSerializer.Deserialize<CpuOcSubmissionEvidence>(indexFile.Bytes, json);
        if (!CpuOcOwnershipGuard.Valid(index)) throw new InvalidDataException("ocEvidenceIndexInvalid");
        bool found = false, mismatch = false;
        var ids = new HashSet<Guid>();
        foreach (var file in files.Where(file => Path.GetDirectoryName(file.File.Name) == CpuOcOwnershipGuard.DirectoryName &&
            string.Equals(Path.GetExtension(file.File.Name), ".json", StringComparison.OrdinalIgnoreCase)))
        {
            var record = JsonSerializer.Deserialize<CpuOcSubmissionEvidence>(file.Bytes, json);
            if (!CpuOcOwnershipGuard.Valid(record) || !ids.Add(record!.OperationId) ||
                !string.Equals(Path.GetFileNameWithoutExtension(file.File.Name), record.OperationId.ToString("N"), StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("ocEvidenceRecordInvalid");
            if (record.OperationId == index!.OperationId) { found = true; mismatch = record != index; }
        }
        if (!found) throw new InvalidDataException("ocEvidenceIndexUnmatched");
        return mismatch;
    }

    // V1 remains inspectable evidence, never a V2 confirmation authorization.
    private static bool ValidBinding(RestrictedOcExitEvidence evidence) => evidence.Binding is { } binding &&
        binding.ServiceSessionId != Guid.Empty && binding.Handle is not null && binding.Identity is not null &&
        binding.Handle.SessionId == evidence.SessionId && binding.Handle.HardwareEpoch > 0 &&
        binding.OwnerSid == evidence.OwnerSid && !string.IsNullOrWhiteSpace(binding.OwnerSid) &&
        binding.ConfirmationOperationId != Guid.Empty && binding.ChallengeId != Guid.Empty &&
        binding.ConfirmationPhase is ClientControlSessionPhase.Active or ClientControlSessionPhase.Closing &&
        binding.CaptureSha256 is { Length: 64 } hash && hash.All(Uri.IsHexDigit);

    private static string CaptureHash(ClientControlSessionSnapshot session) =>
        Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(session,
            new JsonSerializerOptions(JsonSerializerDefaults.Web))));

    private static bool SameEvidence(RestrictedOcExitEvidence left, RestrictedOcExitEvidence right) =>
        left.SchemaVersion == right.SchemaVersion && left.SessionId == right.SessionId && left.OwnerSid == right.OwnerSid &&
        left.KeepChanges == right.KeepChanges && left.Status == right.Status && left.Binding == right.Binding &&
        left.Files is not null && left.Files.SequenceEqual(right.Files);

    private static async Task RequireIndexMismatchAsync(string root, CancellationToken token)
    {
        try { await CpuOcOwnershipGuard.ReadBlockingOcEvidenceAsync(root, token); }
        catch (InvalidDataException error) when (error.Message == "ocEvidenceIndexMismatch") { return; }
        throw new InvalidDataException("restrictedExitEvidenceConsistent");
    }

    private static async Task<RestrictedOcExitFile[]> ReadFilesAsync(string root, CancellationToken token)
    {
        string directory = Path.Combine(root, CpuOcOwnershipGuard.DirectoryName);
        MachinePaths.EnsureSafeDirectory(root);
        if (!Directory.Exists(directory)) throw new InvalidDataException("restrictedExitEvidenceMissing");
        MachinePaths.EnsureSafeDirectory(directory);
        string index = Path.Combine(root, CpuOcOwnershipGuard.IndexName);
        if (!File.Exists(index)) throw new InvalidDataException("restrictedExitEvidenceMissing");
        var paths = Directory.EnumerateFiles(directory).Concat(Directory.EnumerateFiles(root,
            CpuOcOwnershipGuard.IndexName + "*")).OrderBy(path => path, StringComparer.Ordinal).ToArray();
        if (paths.Length is 0 or > MaximumFiles) throw new InvalidDataException("restrictedExitEvidenceTooLarge");
        var result = new List<RestrictedOcExitFile>(paths.Length);
        foreach (string path in paths)
        {
            token.ThrowIfCancellationRequested();
            MachinePaths.EnsureSafeFile(path);
            if (new FileInfo(path).Length > MaximumFileBytes) throw new InvalidDataException("restrictedExitEvidenceTooLarge");
            byte[] bytes = await File.ReadAllBytesAsync(path, token);
            if (bytes.LongLength > MaximumFileBytes) throw new InvalidDataException("restrictedExitEvidenceTooLarge");
            result.Add(new(Path.GetRelativePath(root, path), bytes.LongLength, Convert.ToHexString(SHA256.HashData(bytes))));
        }
        return result.ToArray();
    }
}
