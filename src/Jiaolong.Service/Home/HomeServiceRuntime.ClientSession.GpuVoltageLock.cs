using System.Text.Json;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;
using Jiaolong.Contracts.Errors;

namespace Jiaolong.Service.Home;

public sealed partial class HomeServiceRuntime
{
    private async Task<CommandResult> ExecuteManualGpuVoltageLockAsync(SetGpuVoltageLockCommand command, CancellationToken token,
        Func<Task<bool>>? publishedPresetCurrent = null)
    {
        var session = Volatile.Read(ref activeClientSession);
        var admission = Execution.CurrentAdmission;
        CommandResult Refuse(string reason) => Rejected(command, ErrorCode.CapabilityUnavailable) with
        { Mutation = HardwareMutation.NoMutation, Error = ServiceError.Create(ErrorCode.CapabilityUnavailable, command.OperationId, false) with
            { Details = new() { ["reason"] = reason } } };
        if (journal is null || session is not { Phase: ClientControlSessionPhase.Active } || admission is null ||
            admission.Automatic && publishedPresetCurrent is null ||
            admission.Owner != session.OwnerSid || command.ClientSessionId != session.Handle.SessionId ||
            command.OperationId != admission.OperationId || !SessionEpochMatches(session) || CommandValidation.Validate(command) is not null)
            return Refuse("gpuVoltageLockSessionUnavailable");
        var saved = await new ControlExecutionJournal(journal.RootDirectory).ReadAsync(token);
        if (saved.Unresolved.Length != 0 || saved.AppliedGpuVoltageBoost is not null) return Refuse("gpuVoltageLockPriorRecoveryRequired");
        if (saved.AppliedGpuVoltageLock?.GpuVoltageLock is { } applied &&
            (applied.ClientSessionId != session.Handle.SessionId || applied.SessionId != session.ServiceSessionId ||
             applied.OwnerSid != session.OwnerSid || applied.HardwareEpoch != session.Handle.HardwareEpoch || applied.Identity != session.Identity))
            return Refuse("gpuVoltageLockAppliedScopeInvalid");
        if (publishedPresetCurrent is not null && !await publishedPresetCurrent()) return Refuse("gpuVoltageLockPresetChanged");
        if (!CanExecute(command, await GetStateAsync(token))) return Refuse("gpuVoltageLockUnavailable");
        if (publishedPresetCurrent is not null && saved.AppliedGpuVoltageLock is { GpuVoltageLock: { } current } record &&
            current.Millivolts == command.Millivolts)
        {
            using var scope = journal.BindGpuOperation(new(current.StepId, current.SessionId, current.HardwareEpoch, session.OwnerSid));
            if (!await provider.VerifyAppliedGpuVoltageLockTargetAsync(record, token) || !await publishedPresetCurrent())
                return Refuse("gpuVoltageLockTargetChanged");
            return new(command.OperationId, CommandState.Applied, null, RequiredUserAction.None, null, false)
                { Mutation = HardwareMutation.NoMutation };
        }
        var controls = await ReadControlBaselineForExecutionAsync(token, false);
        if (controls.PerformanceMode is not { } mode || ownedFields.Values.Any(item => item.State == ApplyState.Unknown) ||
            controlExecutionState?.PendingStep is not null || controlExecutionState?.NativeModeApplyState == ApplyState.Unknown)
            return Refuse("gpuVoltageLockRecoveryBaselineUnavailable");
        SetPendingLegacy(command, mode);
        await PersistExecutionAsync(command.OperationId, true, token, commandKind: nameof(SetGpuVoltageLockCommand));
        if (publishedPresetCurrent is not null && !await publishedPresetCurrent())
        {
            await PersistExecutionAsync(command.OperationId, false, token, noMutation: true);
            return Refuse("gpuVoltageLockPresetChanged");
        }
        var result = await ExecuteProviderAsync(command, token);
        if (result is { State: CommandState.Applied, Error: null, Mutation: not HardwareMutation.NoMutation })
        {
            using var scope = journal.BindGpuOperation(new(command.OperationId, JournalServiceSessionId, JournalHardwareEpoch, session.OwnerSid));
            bool presetCurrent;
            try { presetCurrent = !token.IsCancellationRequested && (publishedPresetCurrent is null || await publishedPresetCurrent()); }
            catch (OperationCanceledException) { presetCurrent = false; }
            if (presetCurrent)
                result = await provider.PromotePendingGpuVoltageLockAsync(command.OperationId, session.Handle.SessionId, token);
            if (!presetCurrent || result is not { State: CommandState.Applied, Error: null })
            {
                var rollback = await provider.RollbackFailedGpuVoltageLockAsync(command.OperationId, CancellationToken.None);
                result = Rejected(command, ErrorCode.CancelledBeforeApply) with
                {
                    State = rollback is { State: CommandState.Applied, Error: null } ? CommandState.Rejected : CommandState.RecoveryRequired,
                    Mutation = rollback is { State: CommandState.Applied, Error: null } ? HardwareMutation.NoMutation : HardwareMutation.Unknown,
                    RestorationStatus = rollback.RestorationStatus
                };
            }
        }
        var persisted = await new ControlExecutionJournal(journal.RootDirectory).ReadAsync(CancellationToken.None);
        if (!persisted.Unresolved.Any(item => item.OperationId == command.OperationId && item.GpuVoltageLock is not null))
            await PersistExecutionAsync(command.OperationId, false, CancellationToken.None, noMutation: true);
        return result;
    }

    private static GpuVoltageLockRecovery? PriorPendingGpuVoltageLock(ClientControlSessionSnapshot session, ControlJournalSnapshot saved)
    {
        if (saved.Unresolved is not [var pending] || pending.GpuVoltageLock is not { } recovery ||
            pending.CommandKind != nameof(SetGpuVoltageLockCommand) || pending.GpuAttempt is not null ||
            pending.GpuRecovery is not null || pending.GpuVoltageBoost is not null || pending.NativeModeAttempt is not null ||
            recovery.ClientSessionId != session.Handle.SessionId || recovery.SessionId != session.ServiceSessionId ||
            recovery.StepId != pending.OperationId || recovery.OwnerSid != session.OwnerSid ||
            recovery.HardwareEpoch != session.Handle.HardwareEpoch || recovery.Identity != session.Identity ||
            pending.OwnerSid != session.OwnerSid || pending.Identity != session.Identity || saved.Identity != session.Identity ||
            pending.State.HardwareEpoch != session.Handle.HardwareEpoch || saved.CurrentOwnerSid != session.OwnerSid ||
            saved.Current is null || !JsonElement.DeepEquals(JsonSerializer.SerializeToElement(saved.Current), JsonSerializer.SerializeToElement(pending.State)) ||
            pending.State.NativeModeApplyState == ApplyState.Unknown || pending.State.PendingStep is not null ||
            pending.State.Pages.Any(page => page.State is ApplyState.Unknown or ApplyState.Pending) ||
            pending.State.Fields.Any(pair => pair.Value.WriteState == ApplyState.Unknown)) return null;
        return recovery;
    }

    private async Task<bool> RecoverPriorGpuVoltageLockAsync(ClientControlSessionSnapshot session, ControlJournalSnapshot saved, CancellationToken token)
    {
        if (journal is null || PriorPendingGpuVoltageLock(session, saved) is null ||
            !(CheckedPriorRestore() is { } prior ? ClientControlSessionStore.SameCapture(session, prior.Session) : SessionEpochMatches(session)) ||
            !JsonElement.DeepEquals(JsonSerializer.SerializeToElement(saved),
                JsonSerializer.SerializeToElement(await new ControlExecutionJournal(journal.RootDirectory).ReadAsync(token)))) return false;
        var pending = saved.Unresolved.Single();
        return await Execution.WithRecoveryAdmissionAsync(pending.OperationId, session.OwnerSid, async () =>
        {
            using var scope = journal.BindGpuOperation(new(pending.OperationId, JournalServiceSessionId, JournalHardwareEpoch, session.OwnerSid));
            var recovered = await TrackHardwareDispatchAsync(() => provider.RecoverPendingGpuVoltageLockAsync(pending.OperationId, token));
            if (recovered is not { State: CommandState.Applied, Error: null } ||
                !JsonElement.DeepEquals(JsonSerializer.SerializeToElement(saved),
                    JsonSerializer.SerializeToElement(await new ControlExecutionJournal(journal.RootDirectory).ReadAsync(token)))) return false;
            var settled = await provider.SettlePendingGpuVoltageLockAsync(pending.OperationId, session.Handle.SessionId, token);
            if (settled is not { State: CommandState.Applied, Error: null } ||
                !(CheckedPriorRestore() is { } current ? ClientControlSessionStore.SameCapture(session, current.Session) : SessionEpochMatches(session))) return false;
            var completed = await new ControlExecutionJournal(journal.RootDirectory).ReadAsync(token);
            var receipt = completed.GpuVoltageLockSettlements.SingleOrDefault(item => item.OriginalOperation.OperationId == pending.OperationId);
            if (receipt is null || !JsonElement.DeepEquals(JsonSerializer.SerializeToElement(pending), JsonSerializer.SerializeToElement(receipt.OriginalOperation))) return false;
            return JsonElement.DeepEquals(JsonSerializer.SerializeToElement(saved with { Unresolved = [], AppliedGpuVoltageLock = null,
                GpuVoltageLockSettlements = [.. saved.GpuVoltageLockSettlements, receipt] }), JsonSerializer.SerializeToElement(completed));
        });
    }

    private async Task RetryCapturedGpuVoltageLockSettlementAsync(ClientControlSessionSnapshot session, ControlJournalSnapshot saved, CancellationToken token)
    {
        if (journal is null || saved.Unresolved.Length != 0) return;
        var candidates = saved.GpuVoltageLockSettlements.Where(item =>
            item.OriginalOperation.GpuVoltageLock?.ClientSessionId == session.Handle.SessionId &&
            item.OriginalOperation.GpuVoltageLock.SessionId == session.ServiceSessionId &&
            JsonElement.DeepEquals(JsonSerializer.SerializeToElement(item.OriginalOperation.State), JsonSerializer.SerializeToElement(saved.Current))).ToArray();
        if (candidates.Length == 0) return;
        if (candidates.Length != 1) throw new InvalidDataException("gpuVoltageLockSettlementAmbiguous");
        var original = candidates[0].OriginalOperation;
        if (PriorPendingGpuVoltageLock(session, saved with { Unresolved = [original] }) is null ||
            !(CheckedPriorRestore() is { } prior ? ClientControlSessionStore.SameCapture(session, prior.Session) : SessionEpochMatches(session)))
            throw new InvalidDataException("gpuVoltageLockSettlementScopeInvalid");
        await Execution.WithRecoveryAdmissionAsync(original.OperationId, session.OwnerSid, async () =>
        {
            using var scope = journal.BindGpuOperation(new(original.OperationId, JournalServiceSessionId, JournalHardwareEpoch, session.OwnerSid));
            var result = await provider.SettlePendingGpuVoltageLockAsync(original.OperationId, session.Handle.SessionId, token);
            if (result is not { State: CommandState.Applied, Error: null } ||
                !(CheckedPriorRestore() is { } current ? ClientControlSessionStore.SameCapture(session, current.Session) : SessionEpochMatches(session)) ||
                !JsonElement.DeepEquals(JsonSerializer.SerializeToElement(saved),
                    JsonSerializer.SerializeToElement(await new ControlExecutionJournal(journal.RootDirectory).ReadAsync(token))))
                throw new InvalidDataException("gpuVoltageLockSettlementRetryFailed");
            return true;
        });
    }
}
