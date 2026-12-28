using System.Text.Json;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Errors;
using Jiaolong.Service.Ipc;
using Jiaolong.Service.Storage;

namespace Jiaolong.Service.Home;

public sealed partial class HomeServiceRuntime
{
    private sealed record ExplicitRetentionEvidence(int SchemaVersion, string Decision, Guid SessionId,
        string OwnerSid, DateTimeOffset DecidedAtUtc, Dictionary<string, byte[]> Files);

    // Offline maintenance only: the caller must authenticate the owner and exclude other GUI/service processes.
    internal Task<CommandResult> RetainExitedSessionAsync(Guid sessionId, string ownerSid, CancellationToken token, Action? verifyOffline = null) =>
        Execution.WithHardwareGateAsync(async () =>
        {
            var operation = Guid.NewGuid();
            CommandResult Refuse(string reason) => SessionRefused(operation, ErrorCode.RollbackFailed, true) with
            { Mutation = HardwareMutation.NoMutation, Error = ServiceError.Create(ErrorCode.RollbackFailed, operation, true) with
                { Details = new() { ["clientSessionRecovery"] = reason } } };
            try
            {
                if (journal is null || sessionId == Guid.Empty || string.IsNullOrWhiteSpace(ownerSid) || !LegacyRuntimeEmpty() || IsSuspended)
                    return Refuse("ExplicitRetentionRuntimeNotEmpty");
                clientSessions ??= new(journal.RootDirectory);
                var session = await clientSessions.ReadAsync(token);
                if (session is null || session.Handle.SessionId != sessionId || session.OwnerSid != ownerSid ||
                    session.ServiceSessionId == SessionId || session.Phase is not (ClientControlSessionPhase.Active or ClientControlSessionPhase.Closing or ClientControlSessionPhase.Completed))
                    return Refuse("ExplicitRetentionCaptureMismatch");
                void VerifyProcess()
                {
                    verifyOffline?.Invoke();
                    if (sessionProcessProbe.Observe(session.ProcessId, session.ProcessCreationFileTimeUtc) != ClientProcessState.Exited)
                        throw new InvalidDataException("ExplicitRetentionProcessNotExited");
                }
                VerifyProcess();
                var json = new JsonSerializerOptions(JsonSerializerDefaults.Web);
                var currentJournal = await new ControlExecutionJournal(journal.RootDirectory).ReadAsync(token);
                bool closingUnwrittenFan = session.Phase == ClientControlSessionPhase.Closing &&
                    ControlExecutionJournal.IsUnwrittenFailedFanRecovery(session, currentJournal);
                string archiveDir = Path.Combine(journal.RootDirectory, "explicit-retention-evidence");
                MachinePaths.EnsureSafeDirectory(archiveDir);
                string path = Path.Combine(archiveDir, sessionId.ToString("N") + ".json");
                MachinePaths.EnsureSafeFile(path);
                if (!File.Exists(path))
                {
                    if (session.Phase != ClientControlSessionPhase.Active && !closingUnwrittenFan) return Refuse("ExplicitRetentionEvidenceMissing");
                    var files = new Dictionary<string, byte[]>(StringComparer.Ordinal);
                    foreach (var file in Directory.EnumerateFiles(journal.RootDirectory, "*.json*", SearchOption.TopDirectoryOnly))
                    {
                        MachinePaths.EnsureSafeFile(file);
                        var info = new FileInfo(file);
                        if (info.Length > 2 * 1024 * 1024 || files.Count >= 256) return Refuse("ExplicitRetentionEvidenceTooLarge");
                        files.Add(info.Name, await File.ReadAllBytesAsync(file, token));
                    }
                    if (!files.ContainsKey("client-control-session.json") || !files.ContainsKey("control-execution.json"))
                        return Refuse("ExplicitRetentionEvidenceMissing");
                    var captured = JsonSerializer.Deserialize<ClientControlSessionSnapshot>(files["client-control-session.json"], json);
                    var saved = JsonSerializer.Deserialize<ControlJournalSnapshot>(files["control-execution.json"], json);
                    if (captured is null || captured.Phase != session.Phase || !ClientControlSessionStore.SameCapture(captured, session) ||
                        saved is null || !SamePriorJournal(saved, await new ControlExecutionJournal(journal.RootDirectory).ReadAsync(token)))
                        return Refuse("ExplicitRetentionEvidenceChanged");
                    foreach (var (name, bytes) in files)
                        if (!(await File.ReadAllBytesAsync(Path.Combine(journal.RootDirectory, name), token)).AsSpan().SequenceEqual(bytes))
                            return Refuse("ExplicitRetentionEvidenceChanged");
                    VerifyProcess();
                    var evidence = new ExplicitRetentionEvidence(1, "KeepCurrentWithoutHardwareWrites", sessionId, ownerSid, DateTimeOffset.UtcNow, files);
                    string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
                    try
                    {
                        await using (var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                        {
                            await JsonSerializer.SerializeAsync(output, evidence, json, token);
                            await output.FlushAsync(token);
                            output.Flush(flushToDisk: true);
                        }
                        File.Move(temporary, path, overwrite: false);
                    }
                    finally { if (File.Exists(temporary)) File.Delete(temporary); }
                }
                var proof = JsonSerializer.Deserialize<ExplicitRetentionEvidence>(await File.ReadAllBytesAsync(path, token), json);
                if (proof is not { SchemaVersion: 1, Decision: "KeepCurrentWithoutHardwareWrites" } || proof.SessionId != sessionId || proof.OwnerSid != ownerSid ||
                    !proof.Files.TryGetValue("client-control-session.json", out var originalBytes) ||
                    !proof.Files.TryGetValue("control-execution.json", out var originalJournalBytes) ||
                    JsonSerializer.Deserialize<ClientControlSessionSnapshot>(originalBytes, json) is not { } original ||
                    JsonSerializer.Deserialize<ControlJournalSnapshot>(originalJournalBytes, json) is not { } originalJournalForProof ||
                    !(original.Phase == ClientControlSessionPhase.Active ||
                      original.Phase == ClientControlSessionPhase.Closing && ControlExecutionJournal.IsUnwrittenFailedFanRecovery(original, originalJournalForProof)) ||
                    !ClientControlSessionStore.SameCapture(original, session))
                    return Refuse("ExplicitRetentionEvidenceInvalid");
                VerifyProcess();
                if (session.Phase == ClientControlSessionPhase.Active || closingUnwrittenFan)
                {
                    var currentPlanStore = new AtomicJsonStore(journal.RootDirectory, "client-session-recovery.json");
                    var currentPlan = File.Exists(currentPlanStore.FilePath) ? await currentPlanStore.ReadAsync<ExitPlan>(token) : null;
                    bool alreadyPrepared = currentPlan is { KeepChanges: true } && currentPlan.SessionId == sessionId;
                    foreach (var (name, bytes) in proof.Files)
                    {
                        if (alreadyPrepared && (name == "client-session-recovery.json" || name.StartsWith("client-session-recovery.json.", StringComparison.Ordinal))) continue;
                        var currentFile = Path.Combine(journal.RootDirectory, name);
                        if (!File.Exists(currentFile) || !(await File.ReadAllBytesAsync(currentFile, token)).AsSpan().SequenceEqual(bytes))
                            return Refuse("ExplicitRetentionEvidenceChanged");
                    }
                    VerifyProcess();
                    await PrepareRetainedExitAsync(operation, session, token);
                }
                var planStore = new AtomicJsonStore(journal.RootDirectory, "client-session-recovery.json");
                var plan = await planStore.ReadAsync<ExitPlan>(token);
                var originalJournal = JsonSerializer.Deserialize<ControlJournalSnapshot>(proof.Files["control-execution.json"], json);
                if (plan is null || !plan.KeepChanges || plan.SessionId != sessionId || originalJournal is null ||
                    plan.RetainedJournal is null || !SamePriorJournal(plan.RetainedJournal, originalJournal))
                    return Refuse("ExplicitRetentionDecisionMissing");
                if (session.Phase != ClientControlSessionPhase.Completed)
                {
                    VerifyProcess();
                    var result = await CompleteRetainedExitAsync(operation, session, plan, token);
                    if (result.State != CommandState.Applied) return result;
                    session = (await clientSessions.ReadAsync(token))!;
                }
                VerifyProcess();
                await VerifyRetainedExitEvidenceAsync(session, plan, token);
                VerifyProcess();
                await ArchiveCompletedClientSessionAsync(session, token);
                return SessionCaptured(operation, session.Handle, false) with { Mutation = HardwareMutation.NoMutation };
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested) { return Refuse("ExplicitRetentionCancelled"); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
            { return Refuse(error is InvalidDataException ? error.Message : "ExplicitRetentionRecordsInvalid"); }
        }, token);
}
