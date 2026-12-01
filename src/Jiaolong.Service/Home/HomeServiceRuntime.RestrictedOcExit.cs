using System.Text.Json;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Errors;

namespace Jiaolong.Service.Home;

public sealed partial class HomeServiceRuntime
{
    private sealed record RestrictedOcExitChallenge(Guid Id, ClientControlSessionSnapshot Session,
        bool KeepChanges, RestrictedOcExitFile[] Files, DateTimeOffset ExpiresAtUtc);
    private RestrictedOcExitChallenge? restrictedOcExitChallenge;

    private async Task<CommandResult> ExecuteRestrictedOcExitConfirmationAsync(ConfirmRestrictedOcExitCommand command, CancellationToken token)
    {
        var admission = Execution.CurrentAdmission;
        var session = Volatile.Read(ref activeClientSession);
        if (journal is null || admission is null || admission.Automatic || admission.ClientIdentity is null || session is null ||
            command.ClientSessionId != session.Handle.SessionId ||
            ValidateClientSessionCommand(command, admission.ClientIdentity, admission.Owner) is not null)
            return Rejected(command, ErrorCode.UnauthorizedClient);
        if (CommandValidation.Validate(command) is not null) return Rejected(command, ErrorCode.ValidationFailed);
        var challenge = TakeRestrictedOcExitChallenge(command.ChallengeId, session, command.KeepChanges);
        if (challenge is null) return Rejected(command, ErrorCode.CancelledBeforeApply);
        try
        {
            token.ThrowIfCancellationRequested();
            var files = await RestrictedOcExitEvidenceStore.ReadPreviewAsync(journal.RootDirectory, session, token);
            if (!challenge.Files.SequenceEqual(files)) return Rejected(command, ErrorCode.ConflictDetected);
            if (ValidateClientSessionCommand(command, admission.ClientIdentity, admission.Owner) is not null)
                return Rejected(command, ErrorCode.CancelledBeforeApply);
            await RestrictedOcExitEvidenceStore.RecordDecisionAsync(journal.RootDirectory, session, command.KeepChanges,
                challenge.Files, command.OperationId, command.ChallengeId, token);
            return new(command.OperationId, CommandState.Applied, null, RequiredUserAction.None, null, false)
            {
                Mutation = HardwareMutation.NoMutation,
                SubmissionStatus = "RestrictedExitDecisionRecorded", RestorationStatus = "Unavailable"
            };
        }
        catch (OperationCanceledException) { return Rejected(command, ErrorCode.CancelledBeforeApply); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or InvalidDataException or InvalidOperationException)
        { return Rejected(command, ErrorCode.ConflictDetected); }
    }

    // Confirmation must authenticate first and re-read these files before persisting its decision.
    private RestrictedOcExitChallenge? TakeRestrictedOcExitChallenge(Guid id, ClientControlSessionSnapshot session, bool keepChanges)
    {
        var current = restrictedOcExitChallenge;
        restrictedOcExitChallenge = null;
        return current is not null && current.Id == id && current.KeepChanges == keepChanges &&
            current.ExpiresAtUtc > DateTimeOffset.UtcNow && ClientControlSessionStore.SameCapture(current.Session, session) &&
            current.Session.Phase == session.Phase ? current : null;
    }

    // Intentionally not IsManaged: managed preparation persists an automation override.
    // The coordinator still holds its hardware gate for this read-only command.
    private async Task<CommandResult> ExecuteRestrictedOcExitPreviewAsync(InspectRestrictedOcExitCommand command, CancellationToken token)
    {
        var admission = Execution.CurrentAdmission;
        var session = Volatile.Read(ref activeClientSession);
        if (journal is null || admission is null || admission.Automatic || admission.ClientIdentity is null || session is null ||
            command.ClientSessionId != session.Handle.SessionId ||
            ValidateClientSessionCommand(command, admission.ClientIdentity, admission.Owner) is not null)
            return Rejected(command, ErrorCode.UnauthorizedClient);
        restrictedOcExitChallenge = null;
        try
        {
            var files = await RestrictedOcExitEvidenceStore.ReadPreviewAsync(journal.RootDirectory, session, token, allowNotRequired: true);
            token.ThrowIfCancellationRequested();
            if (ValidateClientSessionCommand(command, admission.ClientIdentity, admission.Owner) is not null)
                return Rejected(command, ErrorCode.CancelledBeforeApply);
            if (files.Length == 0)
                return new(command.OperationId, CommandState.Applied, null, RequiredUserAction.None, null, false)
                { Mutation = HardwareMutation.NoMutation, SubmissionStatus = "RestrictedExitNotRequired" };
            var challenge = new RestrictedOcExitChallenge(Guid.NewGuid(), session, command.KeepChanges, files,
                DateTimeOffset.UtcNow.AddMinutes(5));
            restrictedOcExitChallenge = challenge;
            return new(command.OperationId, CommandState.Applied, null, RequiredUserAction.None, null, false)
            {
                Mutation = HardwareMutation.NoMutation,
                RestrictedOcExitPreview = new(challenge.Id, challenge.KeepChanges, "Unknown",
                    files.Select(file => new RestrictedOcExitPreviewFile(file.Name, file.Length, file.Sha256)).ToArray())
            };
        }
        catch (OperationCanceledException) { return Rejected(command, ErrorCode.CancelledBeforeApply); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or InvalidDataException or InvalidOperationException)
        { return Rejected(command, ErrorCode.ConflictDetected); }
    }
}
