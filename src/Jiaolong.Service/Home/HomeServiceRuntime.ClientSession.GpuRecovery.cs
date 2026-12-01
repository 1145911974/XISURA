using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;
using System.Text.Json;

namespace Jiaolong.Service.Home;

public sealed partial class HomeServiceRuntime
{
    private async Task<CommandResult> ExecuteManualGpuBoostCandidateAsync(SetGpuVoltageBoostCommand command, CancellationToken token,
        Func<Task<bool>>? publishedPresetCurrent = null)
    {
        var session = Volatile.Read(ref activeClientSession);
        var admission = Execution.CurrentAdmission;
        CommandResult Refuse(string reason) => Rejected(command, Jiaolong.Contracts.Errors.ErrorCode.CapabilityUnavailable) with
        { Mutation = HardwareMutation.NoMutation, Error = Jiaolong.Contracts.Errors.ServiceError.Create(
            Jiaolong.Contracts.Errors.ErrorCode.CapabilityUnavailable, command.OperationId, false) with { Details = new() { ["reason"] = reason } } };
        if (journal is null || session is not { Phase: ClientControlSessionPhase.Active } || admission is null ||
            admission.Automatic && publishedPresetCurrent is null ||
            admission.Owner != session.OwnerSid || command.ClientSessionId != session.Handle.SessionId ||
            command.OperationId != admission.OperationId || !SessionEpochMatches(session) || CommandValidation.Validate(command) is not null)
            return Refuse("gpuVoltageBoostManualCandidateUnavailable");
        var saved = await new ControlExecutionJournal(journal.RootDirectory).ReadAsync(token);
        if (saved.Unresolved.Length != 0)
            return Refuse("gpuVoltageBoostSingleAdjustmentUntilExit");
        if (publishedPresetCurrent is not null && !await publishedPresetCurrent()) return Refuse("gpuVoltageBoostPresetChanged");
        var current = await GetStateAsync(token);
        if (!CanExecute(command, current)) return Refuse("gpuVoltageBoostUnavailable");
        if (saved.AppliedGpuVoltageBoost is { } applied && (applied.ClientSessionId != session.Handle.SessionId ||
            applied.SessionId != session.ServiceSessionId || applied.OwnerSid != session.OwnerSid || applied.HardwareEpoch != session.Handle.HardwareEpoch ||
            applied.Identity != session.Identity)) return Refuse("gpuVoltageBoostAppliedScopeInvalid");
        var controls = await ReadControlBaselineForExecutionAsync(token, false);
        if (publishedPresetCurrent is not null && controls.GpuVf is { Error: null or "gpuVfReadFailed", VoltageBoostError: null, VoltageBoostPercent: <= 100 } observed &&
            observed.VoltageBoostPercent == command.Percent && observed.Source?.StartsWith("suspended", StringComparison.Ordinal) != true)
        {
            if (saved.AppliedGpuVoltageBoost is { } owned)
                await VerifyRetainedBoostTargetAsync(session, owned, token);
            return new(command.OperationId, CommandState.Applied, null, RequiredUserAction.None, null, false)
                { Mutation = HardwareMutation.NoMutation };
        }
        if (controls.PerformanceMode is not { } mode || ownedFields.Values.Any(item => item.State == ApplyState.Unknown) ||
            controlExecutionState?.PendingStep is not null || controlExecutionState?.NativeModeApplyState == ApplyState.Unknown)
            return Refuse("gpuVoltageBoostRecoveryBaselineUnavailable");
        SetPendingLegacy(command, mode);
        await PersistExecutionAsync(command.OperationId, true, token, commandKind: nameof(SetGpuVoltageBoostCommand));
        if (publishedPresetCurrent is not null && !await publishedPresetCurrent())
        {
            await PersistExecutionAsync(command.OperationId, false, token, noMutation: true);
            return Refuse("gpuVoltageBoostPresetChanged");
        }
        var result = await ExecuteProviderAsync(command, token);
        if (result is { State: CommandState.Applied, Error: null, Mutation: not HardwareMutation.NoMutation })
        {
            using var scope = journal.BindGpuOperation(new(command.OperationId, JournalServiceSessionId, JournalHardwareEpoch, session.OwnerSid));
            result = await provider.PromotePendingGpuVoltageBoostAsync(command.OperationId, session.Handle.SessionId, token);
        }
        var persisted = await new ControlExecutionJournal(journal.RootDirectory).ReadAsync(CancellationToken.None);
        if (!persisted.Unresolved.Any(item => item.OperationId == command.OperationId && item.GpuVoltageBoost is not null))
            await PersistExecutionAsync(command.OperationId, false, CancellationToken.None, noMutation: true);
        return result with { RestorationStatus = "GpuVoltageBoostExitDecisionPending" };
    }

    private static GpuVoltageBoostRecovery? PriorPendingGpuBoost(ClientControlSessionSnapshot session, ControlJournalSnapshot saved)
    {
        if (saved.Unresolved is not [var pending] || pending.GpuVoltageBoost is not { } boost ||
            pending.CommandKind != nameof(SetGpuVoltageBoostCommand) || pending.GpuAttempt is not null || pending.GpuRecovery is not null ||
            boost.ClientSessionId is null || boost.ClientSessionId == Guid.Empty || boost.ClientSessionId != session.Handle.SessionId ||
            boost.StepId != pending.OperationId || boost.SessionId != session.ServiceSessionId ||
            boost.OwnerSid != session.OwnerSid || boost.HardwareEpoch != session.Handle.HardwareEpoch || boost.Identity != session.Identity ||
            pending.OwnerSid != session.OwnerSid || pending.Identity != session.Identity || saved.Identity != session.Identity ||
            pending.State.HardwareEpoch != session.Handle.HardwareEpoch || saved.CurrentOwnerSid != session.OwnerSid ||
            saved.Current is null || !JsonElement.DeepEquals(JsonSerializer.SerializeToElement(saved.Current), JsonSerializer.SerializeToElement(pending.State)) ||
            pending.State.Pages.Any(page => page.State is ApplyState.Unknown or ApplyState.Pending) || pending.State.PendingStep is not null ||
            pending.State.Fields.Any(pair => pair.Value.WriteState == ApplyState.Unknown && pair.Value.OwnerOperationId != pending.OperationId) ||
            boost.Original is not { Length: 40 } || boost.Target is not { Length: 40 } ||
            BitConverter.ToUInt32(boost.Original, 0) != (40u | 1u << 16) || BitConverter.ToUInt32(boost.Target, 0) != (40u | 1u << 16) ||
            BitConverter.ToUInt32(boost.Original, 4) > 100 || BitConverter.ToUInt32(boost.Target, 4) > 100 ||
            !boost.Original.Where((_, index) => index < 4 || index >= 8).SequenceEqual(boost.Target.Where((_, index) => index < 4 || index >= 8)))
            return null;
        return boost;
    }

    private async Task<bool> RecoverPriorGpuBoostAsync(ClientControlSessionSnapshot session, ControlJournalSnapshot saved, CancellationToken token)
    {
        if (journal is null || PriorPendingGpuBoost(session, saved) is null ||
            !(CheckedPriorRestore() is { } prior ? ClientControlSessionStore.SameCapture(session, prior.Session) : SessionEpochMatches(session)) ||
            !JsonElement.DeepEquals(JsonSerializer.SerializeToElement(saved),
                JsonSerializer.SerializeToElement(await new ControlExecutionJournal(journal.RootDirectory).ReadAsync(token))))
            return false;
        var pending = saved.Unresolved.Single();
        return await Execution.WithRecoveryAdmissionAsync(pending.OperationId, session.OwnerSid, async () =>
        {
            using var scope = journal.BindGpuOperation(new(pending.OperationId, JournalServiceSessionId, JournalHardwareEpoch, session.OwnerSid));
            var recovered = await TrackHardwareDispatchAsync(() => provider.RecoverPendingGpuAsync(pending.OperationId, token));
            if (!JsonElement.DeepEquals(JsonSerializer.SerializeToElement(saved),
                JsonSerializer.SerializeToElement(await new ControlExecutionJournal(journal.RootDirectory).ReadAsync(token))))
                throw new InvalidDataException("gpuVoltageBoostRecoveryJournalChanged");
            if (recovered is not { State: CommandState.Applied, Error: null } || !await provider.ReconcileGpuRecoveryAsync(token))
                return false;
            if (!JsonElement.DeepEquals(JsonSerializer.SerializeToElement(saved),
                JsonSerializer.SerializeToElement(await new ControlExecutionJournal(journal.RootDirectory).ReadAsync(token))))
                throw new InvalidDataException("gpuVoltageBoostRecoveryJournalChanged");
            var settled = await provider.SettlePendingGpuVoltageBoostAsync(pending.OperationId, session.Handle.SessionId, token);
            if (settled is not { State: CommandState.Applied, Error: null } ||
                !(CheckedPriorRestore() is { } currentPrior ? ClientControlSessionStore.SameCapture(session, currentPrior.Session) : SessionEpochMatches(session)))
                return false;
            var completed = await new ControlExecutionJournal(journal.RootDirectory).ReadAsync(token);
            var receipt = completed.GpuVoltageBoostSettlements.SingleOrDefault(item => item.OriginalOperation.OperationId == pending.OperationId);
            if (receipt is null || !JsonElement.DeepEquals(JsonSerializer.SerializeToElement(pending), JsonSerializer.SerializeToElement(receipt.OriginalOperation)))
                return false;
            var expected = saved with { Unresolved = [], AppliedGpuVoltageBoost = saved.AppliedGpuVoltageBoost is { } applied &&
                applied.ClientSessionId == session.Handle.SessionId ? null : saved.AppliedGpuVoltageBoost,
                GpuVoltageBoostSettlements = [.. saved.GpuVoltageBoostSettlements, receipt] };
            return JsonElement.DeepEquals(JsonSerializer.SerializeToElement(expected), JsonSerializer.SerializeToElement(completed));
        });
    }

    private async Task RetryCapturedGpuBoostSettlementAsync(ClientControlSessionSnapshot session, ControlJournalSnapshot saved, CancellationToken token)
    {
        if (journal is null || saved.Unresolved.Length != 0) return;
        var candidates = saved.GpuVoltageBoostSettlements.Where(item =>
            item.OriginalOperation.GpuVoltageBoost?.ClientSessionId == session.Handle.SessionId &&
            item.OriginalOperation.GpuVoltageBoost.SessionId == session.ServiceSessionId &&
            JsonElement.DeepEquals(JsonSerializer.SerializeToElement(item.OriginalOperation.State), JsonSerializer.SerializeToElement(saved.Current))).ToArray();
        if (candidates.Length == 0) return;
        if (candidates.Length != 1) throw new InvalidDataException("gpuVoltageBoostSettlementAmbiguous");
        var receipt = candidates[0];
        var original = receipt.OriginalOperation;
        // Reuse the WAL admission rules; the receipt is evidence to reverify, never physical proof.
        if (PriorPendingGpuBoost(session, saved with { Unresolved = [original] }) is null ||
            !(CheckedPriorRestore() is { } prior ? ClientControlSessionStore.SameCapture(session, prior.Session) : SessionEpochMatches(session)))
            throw new InvalidDataException("gpuVoltageBoostSettlementScopeInvalid");
        await Execution.WithRecoveryAdmissionAsync(original.OperationId, session.OwnerSid, async () =>
        {
            using var scope = journal.BindGpuOperation(new(original.OperationId, JournalServiceSessionId, JournalHardwareEpoch, session.OwnerSid));
            var result = await provider.SettlePendingGpuVoltageBoostAsync(original.OperationId, session.Handle.SessionId, token);
            if (result is not { State: CommandState.Applied, Error: null } ||
                !(CheckedPriorRestore() is { } current ? ClientControlSessionStore.SameCapture(session, current.Session) : SessionEpochMatches(session)) ||
                !JsonElement.DeepEquals(JsonSerializer.SerializeToElement(saved),
                    JsonSerializer.SerializeToElement(await new ControlExecutionJournal(journal.RootDirectory).ReadAsync(token))))
                throw new InvalidDataException("gpuVoltageBoostSettlementRetryFailed");
            return true;
        });
    }

    private static string[] PriorPendingGpuFields(ClientControlSessionSnapshot session, ControlJournalSnapshot saved)
    {
        var step = CompoundPageStep(saved, ControlPageId.Gpu);
        if (saved.Unresolved is not [var pending] || pending.GpuAttempt is not { } attempt || pending.GpuRecovery is not { } first ||
            attempt.StepId != (step?.Command.OperationId ?? pending.OperationId) || first.SessionId != session.ServiceSessionId || attempt.Before.SessionId != session.ServiceSessionId ||
            first.HardwareEpoch != session.Handle.HardwareEpoch || attempt.Before.HardwareEpoch != session.Handle.HardwareEpoch ||
            first.OwnerSid != session.OwnerSid || attempt.Before.OwnerSid != session.OwnerSid ||
            first.Identity != session.Identity || attempt.Before.Identity != session.Identity || first.Adapter != attempt.Before.Adapter ||
            pending.OwnerSid != session.OwnerSid || pending.Identity != session.Identity || pending.State.HardwareEpoch != session.Handle.HardwareEpoch ||
            saved.Current is null || !JsonElement.DeepEquals(JsonSerializer.SerializeToElement(saved.Current), JsonSerializer.SerializeToElement(pending.State)) ||
            pending.State.NativeModeApplyState == ApplyState.Unknown || !CompletedCompoundMode(session, saved) ||
            step is null && pending.State.Pages.Any(page => page.Page != ControlPageId.Gpu || page.Key is not null || page.Revision != 0) ||
            pending.State.Fields.Any(pair => pair.Value.WriteState == ApplyState.Unknown && pair.Value.OwnerOperationId != pending.OperationId))
            return [];
        string[] fields = (step?.Command.GetType().Name ?? pending.CommandKind) switch
        {
            nameof(SetGpuCoreOffsetCommand) when attempt.Kind == "core" => ["coreOffsetKhz", "vfOffsetsKhz"],
            nameof(SetGpuMemoryOffsetCommand) when attempt.Kind == "memory" => ["memoryOffsetKhz"],
            nameof(SetGpuVfCurveCommand) when attempt.Kind == "vf" => ["vfOffsetsKhz"],
            _ => []
        };
        if (fields.Length == 0 || (step?.Fields.Length ?? pending.State.Fields.Count(pair => pair.Value.OwnerOperationId == pending.OperationId)) != fields.Length)
            return [];
        SettingRequest Target(string field) => field switch
        {
            "coreOffsetKhz" => SettingRequest.Set(attempt.Pstate.CoreOffsetKhz),
            "memoryOffsetKhz" => SettingRequest.Set(attempt.Pstate.MemoryOffsetKhz),
            _ => SettingRequest.Set(attempt.VfOffsetsKhz)
        };
        foreach (string field in fields)
        {
            string key = "gpu." + field;
            if (!pending.State.Fields.TryGetValue(key, out var persisted) || persisted.ClientSessionId != session.Handle.SessionId ||
                persisted.OwnerOperationId != pending.OperationId || !ExitSame(persisted.LastWritten, Target(field)))
                return [];
        }
        return fields;
    }

    private async Task<bool> RecoverPriorManualGpuAsync(ClientControlSessionSnapshot session, ControlJournalSnapshot saved, CancellationToken token)
    {
        if (saved.Unresolved.Any(item => item.GpuVoltageLock is not null))
            return await RecoverPriorGpuVoltageLockAsync(session, saved, token);
        if (saved.Unresolved.Any(item => item.GpuVoltageBoost is not null))
            return await RecoverPriorGpuBoostAsync(session, saved, token);
        string[] fields = PriorPendingGpuFields(session, saved);
        if (fields.Length == 0) return false;
        var pending = saved.Unresolved.Single();
        var attempt = pending.GpuAttempt!;
        foreach (string field in fields)
        {
            string key = "gpu." + field;
            var persisted = pending.State.Fields[key];
            if (
                !ownedFields.TryGetValue(key, out var owner) || owner.OperationId != pending.OperationId ||
                owner.ClientSessionId != session.Handle.SessionId || owner.OwnerSid != session.OwnerSid || owner.Epoch != session.Handle.HardwareEpoch ||
                !ExitSame(owner.LastWritten, persisted.LastWritten))
                return false;
        }
        return await Execution.WithRecoveryAdmissionAsync(pending.OperationId, session.OwnerSid, async () =>
        {
            using var scope = journal!.BindGpuOperation(new(pending.OperationId, JournalServiceSessionId, JournalHardwareEpoch, session.OwnerSid));
            bool previouslyDispatched = hardwareDispatched.Value?.Started == true;
            var recovered = await TrackHardwareDispatchAsync(() => provider.RecoverPendingGpuAsync(pending.OperationId, token));
            if (!previouslyDispatched && recovered.Mutation == HardwareMutation.NoMutation && hardwareDispatched.Value is { } dispatch)
                dispatch.Started = false;
            if (recovered is not { State: CommandState.Applied, Error: null } || !await provider.ReconcileGpuRecoveryAsync(token)) return false;
            var controls = await ReadControlBaselineForExecutionAsync(token, true);
            var before = attempt.Before;
            if (controls.GpuVf is not { Error: null, Nodes.Length: 127 } gpu || gpu.CoreOffsetKhz != before.Pstate.CoreOffsetKhz ||
                gpu.MemoryOffsetKhz != before.Pstate.MemoryOffsetKhz || !gpu.Nodes.Select(node => node.OffsetKhz).SequenceEqual(before.VfOffsetsKhz))
                return false;
            bool admitted = CheckedPriorRestore() is { } prior ? ClientControlSessionStore.SameCapture(session, prior.Session) : SessionEpochMatches(session);
            if (!admitted || !JsonElement.DeepEquals(JsonSerializer.SerializeToElement(saved),
                JsonSerializer.SerializeToElement(await new ControlExecutionJournal(journal.RootDirectory).ReadAsync(token))))
                return false;
            var priorState = controlExecutionState;
            var priorOwners = fields.ToDictionary(field => "gpu." + field, field => ownedFields["gpu." + field]);
            try
            {
                var observed = ControlPlanCompiler.Read(ControlPageId.Gpu, controls);
                foreach (string field in fields)
                {
                    string key = "gpu." + field;
                    ownedFields[key] = ownedFields[key] with { LastWritten = observed[field], State = ApplyState.Confirmed };
                }
                Volatile.Write(ref controlExecutionState, pending.State with { Fields = SnapshotFields(), Pages = [], PendingStep = null });
                await PersistExecutionAsync(pending.OperationId, false, token, commandKind: pending.CommandKind);
                Volatile.Write(ref state, State with { Controls = controls });
                return true;
            }
            catch
            {
                foreach (var pair in priorOwners) ownedFields[pair.Key] = pair.Value;
                Volatile.Write(ref controlExecutionState, priorState);
                throw;
            }
        });
    }
}
