using System.Security.Cryptography;
using System.Text.Json;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Errors;
using Jiaolong.Contracts.Models;
using Jiaolong.Service.Storage;

namespace Jiaolong.Service.Home;

public sealed partial class HomeServiceRuntime
{
    private static bool ValidClosingFanRestartPlan(ExitPlan plan)
    {
        try
        {
            if (plan is not { SchemaVersion: 1, KeepChanges: true, IdleFanRestart: null, WindowsScopeSessionId: null,
                GpuRecoveryReady: true, RetainedWindows: null, RetainedSession: { Phase: ClientControlSessionPhase.Closing } session,
                RetainedJournal: { } saved, ClosingFanRestart: { } decision } || plan.SessionId != session.Handle.SessionId ||
                plan.OperationId == Guid.Empty || plan.Steps is not [{ Key: "retainedChanges", Status: "Verified", Expected: null, Target: null }] ||
                decision.PreviousPlanBytes is not { Length: > 0 and <= 2097152 } || decision.Release(saved) is not { } released ||
                !SamePriorJournal(released, ReleasedRetainedJournal(plan))) return false;
            var captured = JsonSerializer.Deserialize<ClientControlSessionSnapshot>(decision.Evidence.CaptureBytes, new JsonSerializerOptions(JsonSerializerDefaults.Web));
            using var archive = JsonDocument.Parse(decision.ArchiveBytes);
            using var originalPlan = JsonDocument.Parse(decision.PreviousPlanBytes);
            return captured is not null && ClientControlSessionStore.SameCapture(session, captured) &&
                archive.RootElement.TryGetProperty("recovery", out var recovery) && JsonElement.DeepEquals(recovery, originalPlan.RootElement);
        }
        catch (Exception error) when (error is JsonException or InvalidOperationException or ArgumentException)
        { return false; }
    }

    internal Task<CommandResult> AcknowledgeClosingFanRestartAsync(Guid sessionId, CancellationToken token,
        string? expectedOwnerSid = null, Action? verifyOffline = null) =>
        Execution.WithHardwareGateAsync(async () =>
        {
            Guid operation = Guid.NewGuid();
            CommandResult Refuse(string reason) => SessionRefused(operation, ErrorCode.RollbackFailed, true) with
            { Mutation = HardwareMutation.NoMutation, Error = ServiceError.Create(ErrorCode.RollbackFailed, operation, true) with
                { Details = new() { ["clientSessionRecovery"] = reason } } };
            try
            {
                if (journal is null || sessionId == Guid.Empty || !LegacyRuntimeEmpty() || IsSuspended)
                    return Refuse("ClosingRestartRuntimeNotEmpty");
                clientSessions ??= new(journal.RootDirectory);
                var session = await clientSessions.ReadAsync(token);
                if (session is null || session.Handle.SessionId != sessionId || session.ServiceSessionId == SessionId ||
                    expectedOwnerSid is not null && session.OwnerSid != expectedOwnerSid ||
                    session.Phase is not (ClientControlSessionPhase.Closing or ClientControlSessionPhase.Completed))
                    return Refuse("ClosingRestartCaptureMismatch");
                void VerifyProcess()
                {
                    verifyOffline?.Invoke();
                    if (IsSuspended || sessionProcessProbe.Observe(session.ProcessId, session.ProcessCreationFileTimeUtc) != ClientProcessState.Exited)
                        throw new InvalidDataException("ClosingRestartProcessNotExited");
                }
                VerifyProcess();
                var planStore = new AtomicJsonStore(journal.RootDirectory, "client-session-recovery.json");
                var captureStore = new AtomicJsonStore(journal.RootDirectory, "client-control-session.json");
                var journalStore = new AtomicJsonStore(journal.RootDirectory, "control-execution.json");
                var planBytes = await ReadCompletedArchiveAsync(planStore, token);
                var json = new JsonSerializerOptions(JsonSerializerDefaults.Web);
                var prior = JsonSerializer.Deserialize<ExitPlan>(planBytes, json);
                var saved = await journal.ReadAsync(token);
                ExitPlan plan;
                if (prior?.ClosingFanRestart is not null)
                {
                    if (!ValidClosingFanRestartPlan(prior) || !ClientControlSessionStore.SameCapture(session, prior.RetainedSession!) ||
                        prior.ClosingFanRestart.Release(saved) is null) return Refuse("ClosingRestartDecisionInvalid");
                    plan = prior;
                }
                else
                {
                    if (session.Phase != ClientControlSessionPhase.Closing || prior is null || saved.Unresolved.Length != 1 ||
                        saved.FanEcRecovery is not { } ec || prior.SessionId != ec.Scope.ClientSessionId)
                        return Refuse("ClosingRestartOriginalEvidenceInvalid");
                    var boot = readSystemBootTime is null ? null : await readSystemBootTime(token);
                    if (boot is null) return Refuse("ClosingRestartBootMissing");
                    var captureBytes = await ReadCompletedArchiveAsync(captureStore, token);
                    var journalBytes = await ReadCompletedArchiveAsync(journalStore, token);
                    var archiveStore = new AtomicJsonStore(Path.Combine(journal.RootDirectory, "completed-client-sessions"), ec.Scope.ClientSessionId.ToString("N") + ".json");
                    var archiveBytes = await ReadCompletedArchiveAsync(archiveStore, token);
                    string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));
                    var binding = new ClosingFanRestartBinding(session.Handle, session.ServiceSessionId, session.OwnerSid,
                        session.Handle.DeviceKey, session.Identity, saved.Unresolved[0].OperationId, ec.Scope,
                        boot.Value, DateTimeOffset.UtcNow, Hash(captureBytes), Hash(journalBytes));
                    var evidence = new ClosingFanRestartEvidence(1, "KeepCurrentWithoutHardwareWritesAfterRestart", captureBytes, journalBytes, boot.Value);
                    var decision = ClosingFanRestartDecision.Prepare(evidence, binding, archiveBytes, Hash(archiveBytes));
                    if (decision is null) return Refuse("ClosingRestartOriginalEvidenceInvalid");
                    decision = decision with { PreviousPlanBytes = planBytes.ToArray() };
                    plan = new(1, sessionId, operation, [new("retainedChanges", null, null) { Status = "Verified" }])
                    { KeepChanges = true, RetainedSession = session, RetainedJournal = saved, ClosingFanRestart = decision };
                    if (!ValidClosingFanRestartPlan(plan)) return Refuse("ClosingRestartOriginalPlanMismatch");
                    await VerifyArchivedPriorExitPlanAsync(session, prior, token);
                    await journal.VerifyIdleFanReleaseHistoryAsync(session, saved, token);
                    var hardware = await provider.DiagnoseAsync(token);
                    if (hardware.SupportState != DeviceSupportState.Ready || hardware.Identity != session.Identity ||
                        await provider.ReadDeviceRecoveryKeyAsync(hardware.Identity, token) != session.Handle.DeviceKey)
                        return Refuse("ClosingRestartDeviceChanged");
                    VerifyProcess();
                    if (readSystemBootTime is null || await readSystemBootTime(token) != boot ||
                        !(await ReadCompletedArchiveAsync(captureStore, token)).AsSpan().SequenceEqual(captureBytes) ||
                        !(await ReadCompletedArchiveAsync(journalStore, token)).AsSpan().SequenceEqual(journalBytes) ||
                        !(await ReadCompletedArchiveAsync(planStore, token)).AsSpan().SequenceEqual(planBytes) ||
                        !(await ReadCompletedArchiveAsync(archiveStore, token)).AsSpan().SequenceEqual(archiveBytes))
                        return Refuse("ClosingRestartOriginalRecordsChanged");
                    if (JsonSerializer.SerializeToUtf8Bytes(plan, json).Length > 2 * 1024 * 1024)
                        return Refuse("ClosingRestartDecisionTooLarge");
                    VerifyProcess();
                    await planStore.WriteAsync(plan, token);
                }
                if (session.Phase != ClientControlSessionPhase.Completed)
                {
                    VerifyProcess();
                    var result = await CompleteRetainedExitAsync(operation, session, plan, token, VerifyProcess);
                    if (result.State != CommandState.Applied) return result;
                    session = (await clientSessions.ReadAsync(token))!;
                }
                VerifyProcess();
                await VerifyRetainedExitEvidenceAsync(session, plan, token);
                await ArchiveCompletedClientSessionAsync(session, token);
                return SessionCaptured(operation, session.Handle, false) with { Mutation = HardwareMutation.NoMutation };
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested) { return Refuse("ClosingRestartCancelled"); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
            { return Refuse(error is InvalidDataException ? error.Message : "ClosingRestartRecordsInvalid"); }
        }, token);
}
