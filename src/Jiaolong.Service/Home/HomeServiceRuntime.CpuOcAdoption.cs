using System.Text.Json;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Errors;

namespace Jiaolong.Service.Home;

public sealed partial class HomeServiceRuntime
{
    private sealed record OcAdoptionChallenge(Guid Id, ClientControlSessionSnapshot Session, CpuOcAdoptionSource Source, DateTimeOffset ExpiresAtUtc);
    private OcAdoptionChallenge? ocAdoptionChallenge;

    // The coordinator holds its hardware gate, serializing challenge consumption with OC submission and exit.
    private async Task<CommandResult> ExecuteCpuOcAdoptionAsync(HardwareCommand command, CancellationToken token)
    {
        var admission = Execution.CurrentAdmission;
        var session = Volatile.Read(ref activeClientSession);
        if (journal is null || admission is null || admission.Automatic || admission.ClientIdentity is null || session is null ||
            command.ClientSessionId != session.Handle.SessionId ||
            ValidateClientSessionCommand(command, admission.ClientIdentity, admission.Owner) is not null)
            return Rejected(command, ErrorCode.UnauthorizedClient);
        if (CommandValidation.Validate(command) is not null) return Rejected(command, ErrorCode.ValidationFailed);
        // An authenticated adoption attempt consumes its challenge even if later checks fail.
        var current = command is AdoptCpuOcOwnershipCommand ? ocAdoptionChallenge : null;
        if (command is AdoptCpuOcOwnershipCommand) ocAdoptionChallenge = null;
        try
        {
            if (!await CanSubmitOcAsync(session, token) || ValidateClientSessionCommand(command, admission.ClientIdentity, admission.Owner) is not null)
                return Rejected(command, ErrorCode.CommandInProgress);
            if (command is InspectCpuOcOwnershipCommand)
            {
                var source = await CpuOcOwnershipGuard.ReadAdoptionSourceAsync(journal.RootDirectory, session, token);
                if (ValidateClientSessionCommand(command, admission.ClientIdentity, admission.Owner) is not null)
                    return Rejected(command, ErrorCode.CancelledBeforeApply);
                var challenge = new OcAdoptionChallenge(Guid.NewGuid(), session, source, DateTimeOffset.UtcNow.AddMinutes(5));
                ocAdoptionChallenge = challenge;
                return new(command.OperationId, CommandState.Applied, null, RequiredUserAction.None, null, false)
                { Mutation = HardwareMutation.NoMutation, CpuOcAdoptionPreview = new(challenge.Id, source.Items) };
            }
            var adopt = (AdoptCpuOcOwnershipCommand)command;
            if (current is null || current.Id != adopt.ChallengeId || current.ExpiresAtUtc <= DateTimeOffset.UtcNow ||
                !ClientControlSessionStore.SameCapture(current.Session, session) || current.Session.Phase != session.Phase ||
                ValidateClientSessionCommand(command, admission.ClientIdentity, admission.Owner) is not null)
                return Rejected(command, ErrorCode.CancelledBeforeApply);
            await CpuOcOwnershipGuard.AdoptAsync(journal.RootDirectory, session, command.OperationId,
                current.Source.GlobalHash, current.Source.OwnerHash, current.Source.HistoryHash, adopt.RiskConfirmed, token);
            return new(command.OperationId, CommandState.Applied, null, RequiredUserAction.None, null, false)
            { Mutation = HardwareMutation.NoMutation, RestorationStatus = "CpuOcOwnershipAdoptedUnverified" };
        }
        catch (OperationCanceledException) { return Rejected(command, ErrorCode.CancelledBeforeApply); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or InvalidDataException or InvalidOperationException)
        { return Rejected(command, ErrorCode.ConflictDetected); }
    }
}
