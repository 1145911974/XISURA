using System.Text.Json;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Errors;

namespace Jiaolong.Service.Home;

public sealed partial class HomeServiceRuntime
{
    private async Task<CommandResult?> CheckPersistedAdmissionAsync(HardwareCommand command, CancellationToken token,
        bool blockAnyPending)
    {
        if (ControlExecutionCoordinator.IsManaged(command) && provider is AdaptiveAutomationHardwareProvider adaptive &&
            await adaptive.HasRetainedLegacyRecoveryAsync(token))
            return RecoveryRefusal(command, "adaptivePersistedRecoveryRequired");
        if ((!ControlExecutionCoordinator.IsManaged(command) && command is not SetMuxModeCommand) || journal is null) return null;
        try
        {
            var saved = await journal.ReadAsync(token);
            if (saved.Unresolved.Any(item => item.OperationId == command.OperationId))
                return Rejected(command, ErrorCode.IdempotencyConflict) with
                    { State = CommandState.RecoveryRequired, Mutation = HardwareMutation.NoMutation };
            if (ControlExecutionJournal.RequiresGpuRecoveryCheck(command) &&
                saved.Unresolved.Any(ControlExecutionJournal.HasPendingGpuRecovery))
                return RecoveryRefusal(command, "gpuPersistedRecoveryRequired");
            return blockAnyPending && saved.Unresolved.Length > 0 && !AllowsIndependentLighting(command, saved)
                ? RecoveryRefusal(command, "persistedRecoveryRequired") : null;
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            return Rejected(command, ErrorCode.CancelledBeforeApply) with { Mutation = HardwareMutation.NoMutation };
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
        {
            return Rejected(command, ErrorCode.InternalFailure) with
            {
                Mutation = HardwareMutation.NoMutation,
                Error = ServiceError.Create(ErrorCode.InternalFailure, command.OperationId, false) with
                    { Details = new() { ["reason"] = "controlJournalUnreadable", ["errorType"] = error.GetType().Name,
                        ["writeAttempted"] = bool.FalseString } }
            };
        }
    }

    private bool AllowsIndependentLighting(HardwareCommand command, ControlJournalSnapshot saved)
    {
        var session = Volatile.Read(ref activeClientSession);
        if (command is not (SetKeyboardLightingCommand or SetLidLogoCommand) ||
            session is not { Phase: ClientControlSessionPhase.Active } || saved.Unresolved is not [var pending] ||
            pending.CommandKind is not (nameof(SetCpuTuningCommand) or nameof(SetCpuTuningBatchCommand)) ||
            pending.OwnerSid != session.OwnerSid || pending.Identity != session.Identity ||
            pending.NativeModeAttempt is not null || pending.GpuRecovery is not null || pending.GpuAttempt is not null ||
            pending.GpuVoltageBoost is not null || pending.GpuVoltageLock is not null ||
            saved.Current is not { NativeModeApplyState: Jiaolong.Contracts.Models.ApplyState.Confirmed,
                PendingStep: null, CpuWriteBatch: { } batch } current || batch.OperationId != pending.OperationId ||
            current.NativeModeOwnerClientSessionId is not null || current.Fields.Count == 0 ||
            !MatchesPendingCpuState(session, current, pending.State) ||
            PriorPendingCpuFields(session, saved).Length == 0 ||
            pending.State.Fields.Any(pair => !pair.Key.StartsWith("performance.", StringComparison.OrdinalIgnoreCase) ||
                pair.Value.ClientSessionId != session.Handle.SessionId || pair.Value.OwnerOperationId != pending.OperationId) ||
            saved.RecoveryScope?.ServiceSessionId != session.ServiceSessionId || saved.RecoveryScope.FanOwnerClientSessionId is not null ||
            saved.FanEcRecovery is not null || saved.FanFirmwareRecovery is not null ||
            saved.AppliedGpuVoltageBoost is not null || saved.AppliedGpuVoltageLock is not null) return false;
        return true;
    }


    private static CommandResult RecoveryRefusal(HardwareCommand command, string reason) =>
        Rejected(command, ErrorCode.RollbackFailed) with
        {
            State = CommandState.RecoveryRequired,
            Mutation = HardwareMutation.NoMutation,
            Error = ServiceError.Create(ErrorCode.RollbackFailed, command.OperationId, false) with
                { Details = new() { ["reason"] = reason, ["writeAttempted"] = bool.FalseString } }
        };
}
