using System.Text.Json;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Errors;
using Jiaolong.Contracts.Models;
using Jiaolong.Service.Storage;

namespace Jiaolong.Service.Home;

internal sealed record CpuOemSubmission(Guid OperationId, HardwareIdentity Identity, string OwnerSid,
    Guid ServiceSessionId, Guid ClientSessionId, long HardwareEpoch, CpuOemLimitField Field, int Value,
    DateTimeOffset StartedAtUtc, string Status = "Pending", DateTimeOffset? CompletedAtUtc = null, string? Error = null)
{
    public PresetSubmissionReference? PresetSubmission { get; init; }
    public long? AutomaticConfigurationRevision { get; init; }
}

public sealed partial class HomeServiceRuntime
{
    private async Task<CommandResult> ExecuteOemSubmissionAsync(SubmitCpuOemLimitCommand command,
        CancellationToken token, Guid connectionId)
    {
        var admission = Execution.CurrentAdmission;
        var session = Volatile.Read(ref activeClientSession);
        if (CommandValidation.Validate(command) is not null)
            return Rejected(command, ErrorCode.ValidationFailed);
        if (journal is null || admission is null || session is null)
            return Rejected(command, ErrorCode.UnauthorizedClient);
        var authorization = await AuthorizeCpuSubmissionAsync(command, command.PresetSubmission, command.RiskConfirmed, token);
        if (!authorization.Authorized)
            return Rejected(command, ErrorCode.UnauthorizedClient);
        var submission = new CpuOemSubmission(command.OperationId, State.Identity, admission.Owner,
            SessionId, session.Handle.SessionId, Execution.HardwareEpoch, command.Field, command.Value, DateTimeOffset.UtcNow)
        { PresetSubmission = command.PresetSubmission, AutomaticConfigurationRevision = authorization.ConfigurationRevision };
        // Setter-only requests never acquire fabricated baseline/session restoration authority.
        return await SubmitOemWithAuditAsync(journal.RootDirectory, submission,
            () => ExecuteHardwareDirectAsync(command, token, connectionId), token);
    }

    internal static async Task<CommandResult> SubmitOemWithAuditAsync(string root, CpuOemSubmission submission,
        Func<Task<CommandResult>> dispatch, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        string directory = Path.Combine(root, "cpu-oem-submissions");
        if (await HasUnresolvedOemSubmissionAsync(root, token))
            return OemSubmissionUnknown(submission.OperationId, "oemSubmissionOutcomeUnresolved");
        var store = new AtomicJsonStore(directory, submission.OperationId.ToString("N") + ".json");
        if (File.Exists(store.FilePath)) return OemSubmissionUnknown(submission.OperationId, "oemSubmissionAlreadyRecorded");
        await store.WriteAsync(submission, token);
        var index = new AtomicJsonStore(root, "cpu-oem-submission-index.json");
        await index.WriteAsync(submission, token);
        CommandResult result;
        try { token.ThrowIfCancellationRequested(); result = await dispatch(); }
        catch (Exception error) when (error is not OutOfMemoryException)
        { result = OemSubmissionUnknown(submission.OperationId, error.GetType().Name); }
        string status = result.Mutation == HardwareMutation.NoMutation ? "NoMutation" :
            result is { State: CommandState.Applied, Error: null } ? "SubmittedUnverified" : "Unknown";
        try
        {
            var completed = submission with { Status = status, CompletedAtUtc = DateTimeOffset.UtcNow,
                Error = result.Error?.Code.ToString() };
            await store.WriteAsync(completed, CancellationToken.None);
            await index.WriteAsync(completed, CancellationToken.None);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        { return OemSubmissionUnknown(submission.OperationId, "oemSubmissionAuditIncomplete"); }
        return status == "Unknown" ? OemSubmissionUnknown(submission.OperationId, "oemSubmissionOutcomeUnknown") :
            result with { SubmissionStatus = status, RestorationStatus = "Unavailable" };
    }

    private async Task<CommandResult?> GuardUnresolvedOemSubmissionAsync(HardwareCommand command, CancellationToken token)
    {
        if (command is not (SubmitCpuOemLimitCommand or SubmitCpuSmuLimitCommand or SetCpuTuningCommand or SetCpuTuningBatchCommand or
            SetPerformanceModeCommand or ApplyControlRequestCommand or ApplyTurboBranchCommand or ReleaseTurboBranchCommand)) return null;
        if (journal is null) return null;
        if (!IsOcSubmission(command) && MayAffectOc(command) && await CpuOcOwnershipGuard.HasBlockingEvidenceAsync(journal.RootDirectory, token))
            return SmuAliasConflict(command);
        if (await ConflictsWithSubmittedSmuAliasAsync(command, token))
            return SmuAliasConflict(command);
        if (!(await HasUnresolvedOemSubmissionAsync(journal.RootDirectory, token) ||
            await HasUnresolvedSmuSubmissionAsync(journal.RootDirectory, token))) return null;
        // Exit recovery has its own durable scopes and does not enter this new-intent gate.
        return OemSubmissionUnknown(command.OperationId, "oemSubmissionOutcomeUnresolved") with { Mutation = HardwareMutation.NoMutation };
    }

    internal static async Task<bool> HasUnresolvedOemSubmissionAsync(string root, CancellationToken token)
    {
        string directory = Path.Combine(root, "cpu-oem-submissions");
        string indexPath = Path.Combine(root, "cpu-oem-submission-index.json");
        if (!Directory.Exists(directory) && !File.Exists(directory) && !File.Exists(indexPath) && !Directory.Exists(indexPath)) return false;
        try
        {
            if (!Directory.Exists(directory) || !File.Exists(indexPath)) return true;
            var index = await new AtomicJsonStore(root, Path.GetFileName(indexPath)).ReadAsync<CpuOemSubmission>(token);
            if (index is null || index.OperationId == Guid.Empty || index.Status is not ("NoMutation" or "SubmittedUnverified")) return true;
            bool found = false;
            foreach (string path in Directory.EnumerateFiles(directory, "*.json"))
            {
                var record = await new AtomicJsonStore(directory, Path.GetFileName(path)).ReadAsync<CpuOemSubmission>(token);
                if (record is null || record.Status is not ("NoMutation" or "SubmittedUnverified")) return true;
                if (record.OperationId == index.OperationId) { if (record != index) return true; found = true; }
            }
            return !found;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
        { return true; }
    }

    private static CommandResult OemSubmissionUnknown(Guid operationId, string reason) =>
        new(operationId, CommandState.RecoveryRequired, null, RequiredUserAction.None,
            ServiceError.Create(ErrorCode.HardwareWriteFailed, operationId, false) with
            { Details = new() { ["reason"] = reason } }, false)
        { Mutation = HardwareMutation.Unknown, SubmissionStatus = "Unknown", RestorationStatus = "Unavailable" };
}
