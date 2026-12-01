using System.Text.Json;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Errors;
using Jiaolong.Contracts.Models;
using Jiaolong.Service.Storage;

namespace Jiaolong.Service.Home;

internal sealed record CpuSmuSubmission(Guid OperationId, HardwareIdentity Identity, string OwnerSid,
    Guid ServiceSessionId, Guid ClientSessionId, long HardwareEpoch, CpuSmuLimitField Field, int Value,
    DateTimeOffset StartedAtUtc, string Status = "Pending", DateTimeOffset? CompletedAtUtc = null, string? Error = null)
{
    public PresetSubmissionReference? PresetSubmission { get; init; }
    public long? AutomaticConfigurationRevision { get; init; }
}

public sealed partial class HomeServiceRuntime
{
    private bool MatchesPublishedCpuPreset(PresetSubmissionReference? reference, string owner)
    {
        if (reference is null) return true;
        try
        {
            var selection = new PageSelection(ControlPageId.Performance, true, reference.Key, reference.Revision);
            var preset = Execution.Catalog.Resolve(owner, [selection]).Single();
            return preset.CpuUnverifiedSubmissions?.Any(item => item.Field == reference.Field && item.Value == reference.Value) == true;
        }
        catch (Exception error) when (error is InvalidDataException or InvalidOperationException or ArgumentException)
        { return false; }
    }

    private static CommandResult SmuAliasConflict(HardwareCommand command) =>
        new(command.OperationId, CommandState.Rejected, null, RequiredUserAction.None,
            ServiceError.Create(ErrorCode.CommandInProgress, command.OperationId, false) with
            { Details = new() { ["reason"] = "smuSubmissionRecoveryOwnershipConflict" } }, false)
        { Mutation = HardwareMutation.NoMutation, SubmissionStatus = "NoMutation", RestorationStatus = "Unavailable" };

    private async Task<CommandResult> ExecuteSmuSubmissionAsync(SubmitCpuSmuLimitCommand command,
        CancellationToken token, Guid connectionId)
    {
        var admission = Execution.CurrentAdmission;
        var session = Volatile.Read(ref activeClientSession);
        if (CommandValidation.Validate(command) is not null) return Rejected(command, ErrorCode.ValidationFailed);
        if (journal is null || admission is null || session is null)
            return Rejected(command, ErrorCode.UnauthorizedClient);
        var authorization = await AuthorizeCpuSubmissionAsync(command, command.PresetSubmission, command.RiskConfirmed, token);
        if (!authorization.Authorized)
            return Rejected(command, ErrorCode.UnauthorizedClient);
        if (command.Field is CpuSmuLimitField.OcClockMhz or CpuSmuLimitField.OcClockOffsetMhz or CpuSmuLimitField.OcVoltageMillivolts)
            return new(command.OperationId, CommandState.Rejected, null, RequiredUserAction.None,
                ServiceError.Create(ErrorCode.CapabilityUnavailable, command.OperationId, false) with
                { Details = new() { ["reason"] = command.Field == CpuSmuLimitField.OcVoltageMillivolts
                    ? "ocVoltageFieldSemanticsUncertain" : "ocClockFieldSemanticsUncertain" } }, false)
            { Mutation = HardwareMutation.NoMutation, SubmissionStatus = "NoMutation", RestorationStatus = "Unavailable" };
        if (IsOcSubmission(command))
        {
            if (!await CanExitManualOcCandidateAsync(session, token))
                return new(command.OperationId, CommandState.Rejected, null, RequiredUserAction.None,
                    ServiceError.Create(ErrorCode.CapabilityUnavailable, command.OperationId, false) with
                    { Details = new() { ["reason"] = "ocCandidateRequiresStaticIdleBaseline" } }, false)
                { Mutation = HardwareMutation.NoMutation, SubmissionStatus = "NoMutation", RestorationStatus = "Unavailable" };
            if (admission.Automatic || command.PresetSubmission is not null ||
                !await CanSubmitOcAsync(session, token))
                return SmuAliasConflict(command);
            var evidence = new CpuOcSubmissionEvidence(command.OperationId, SessionId, session.Handle.SessionId,
                Execution.HardwareEpoch, command.Field switch
                {
                    CpuSmuLimitField.OcEnabled => CpuOcSubmissionKind.Enabled,
                    CpuSmuLimitField.OcClockMhz => CpuOcSubmissionKind.ClockMhz,
                    CpuSmuLimitField.OcClockOffsetMhz => CpuOcSubmissionKind.ClockOffsetMhz,
                    CpuSmuLimitField.OcVoltageMillivolts => CpuOcSubmissionKind.VoltageMillivolts,
                    _ => throw new InvalidOperationException()
                }, command.Value, "Pending") { OwnerSid = admission.Owner, Identity = State.Identity };
            return await CpuOcOwnershipGuard.SubmitAsync(journal.RootDirectory, evidence,
                () => ExecuteHardwareDirectAsync(command, token, connectionId), token);
        }
        string? alias = command.Field switch
        {
            CpuSmuLimitField.FastPptMilliwatts => "performance.pptWatts",
            CpuSmuLimitField.VrmMilliamps => "performance.tdcCurrentMilliamps",
            _ => null
        };
        if (alias is not null && (ownedFields.ContainsKey(alias) || lastSubmittedModeClientSessionId is not null))
            return SmuAliasConflict(command);
        var submission = new CpuSmuSubmission(command.OperationId, State.Identity, admission.Owner,
            SessionId, session.Handle.SessionId, Execution.HardwareEpoch, command.Field, command.Value, DateTimeOffset.UtcNow)
        { PresetSubmission = command.PresetSubmission, AutomaticConfigurationRevision = authorization.ConfigurationRevision };
        return await SubmitSmuWithAuditAsync(journal.RootDirectory, submission,
            () => ExecuteHardwareDirectAsync(command, token, connectionId), token);
    }

    private static bool IsOcSubmission(HardwareCommand command) => command is SubmitCpuSmuLimitCommand
        { Field: CpuSmuLimitField.OcEnabled or CpuSmuLimitField.OcClockMhz or CpuSmuLimitField.OcVoltageMillivolts or CpuSmuLimitField.OcClockOffsetMhz };

    private bool MayAffectOc(HardwareCommand command)
    {
        static bool Cpu(CpuTuningPlan plan) => plan.TemperatureLimitC is not null || plan.SplWatts is not null ||
            plan.SpptWatts is not null || plan.EnabledCoreCount is not null || plan.NegativeCurveOptimizer is not null || plan.Advanced is not null;
        if (command is SetCpuTuningCommand cpu) return Cpu(cpu.Plan);
        if (command is SetCpuTuningBatchCommand batch) return batch.NativeMode is not null || batch.Plans.Any(Cpu);
        if (command is ApplyControlRequestCommand request &&
            (request.Request is { Origin: ControlOrigin.ModeFollow, Pages: [{ Follow: true, Page: ControlPageId.Gpu or ControlPageId.Fan }] } ||
             provider is AdaptiveAutomationHardwareProvider lighting && lighting.IsModeLightingFollowOperation(request.OperationId) && lighting.MatchesModeLightingFollowRequest(request)))
            return false;
        return true;
    }

    // This executes under the existing hardware gate; never infer original OC values from live telemetry.
    private async Task<bool> CanSubmitOcAsync(ClientControlSessionSnapshot session, CancellationToken token)
    {
        if (journal is null || session.Phase != ClientControlSessionPhase.Active || session.Identity != State.Identity ||
            session.ExitDefaults?.CurveOptimizerAll is not null ||
            lastSubmittedModeClientSessionId is not null || ownedFields.Keys.Any(key => key.StartsWith("performance.", StringComparison.OrdinalIgnoreCase))) return false;
        try
        {
            var diskSession = await new ClientControlSessionStore(journal.RootDirectory).ReadAsync(token);
            if (diskSession is null || !ClientControlSessionStore.SameCapture(session, diskSession) || diskSession.Phase != session.Phase)
                return false;
            var journalCurrent = await journal.ReadAsync(token);
            var journalDisk = await new ControlExecutionJournal(journal.RootDirectory).ReadAsync(token);
            if (!SamePriorJournal(journalCurrent, journalDisk) || journalCurrent.Unresolved.Length != 0 ||
                journalCurrent.Current is { } current && (current.Fields is null ||
                    current.NativeModeOwnerClientSessionId is not null || current.PendingStep is not null ||
                    current.Fields.Keys.Any(key => key.StartsWith("performance.", StringComparison.OrdinalIgnoreCase)))) return false;
            var exitStore = new AtomicJsonStore(journal.RootDirectory, "client-session-recovery.json");
            var old = await exitStore.ReadAsync<ExitPlan>(token);
            if (old is not null)
            {
                if (old.SessionId == session.Handle.SessionId || !ValidExitPlan(old, allowLegacyEmpty: true) ||
                    old.Steps.Any(step => step.Status != "Verified")) return false;
                await VerifyArchivedPriorExitPlanAsync(session, old, token);
            }
            else if (File.Exists(exitStore.FilePath)) return false;
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or InvalidDataException or InvalidOperationException)
        { return false; }
    }

    private async Task<bool> CanExitManualOcCandidateAsync(ClientControlSessionSnapshot session, CancellationToken token)
    {
        // Temporary candidate condition, not a restriction on ordinary fan/lighting features.
        if (session.Baseline.KeyboardLighting is not { Effect: "Fixed" } baselineLight || !baselineLight.IsValid() ||
            session.Baseline.StrongCooling != false || session.Baseline.ActiveFanControlPlan is not null) return false;
        try
        {
            var controls = await provider.ReadControlBaselineAsync(token, includeCpuAdvanced: true);
            return controls.KeyboardLighting is { Effect: "Fixed" } currentLight && currentLight.IsValid() &&
                !controls.KeyboardLightingPreviewActive && controls.ActiveFanControlPlan is null &&
                !controls.FanAutomaticCeilingActive && controls.StrongCooling == false;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException)
        { return false; }
    }

    internal static async Task<CommandResult> SubmitSmuWithAuditAsync(string root, CpuSmuSubmission submission,
        Func<Task<CommandResult>> dispatch, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        string directory = Path.Combine(root, "cpu-smu-submissions");
        if (await HasUnresolvedSmuSubmissionAsync(root, token))
            return OemSubmissionUnknown(submission.OperationId, "smuSubmissionOutcomeUnresolved");
        var store = new AtomicJsonStore(directory, submission.OperationId.ToString("N") + ".json");
        if (File.Exists(store.FilePath)) return OemSubmissionUnknown(submission.OperationId, "smuSubmissionAlreadyRecorded");
        await store.WriteAsync(submission, token);
        var index = new AtomicJsonStore(root, "cpu-smu-submission-index.json");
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
        { return OemSubmissionUnknown(submission.OperationId, "smuSubmissionAuditIncomplete"); }
        return status == "Unknown" ? OemSubmissionUnknown(submission.OperationId, "smuSubmissionOutcomeUnknown") :
            result with { SubmissionStatus = status, RestorationStatus = "Unavailable" };
    }

    internal static async Task<bool> HasUnresolvedSmuSubmissionAsync(string root, CancellationToken token)
    {
        string directory = Path.Combine(root, "cpu-smu-submissions");
        string indexPath = Path.Combine(root, "cpu-smu-submission-index.json");
        if (!Directory.Exists(directory) && !File.Exists(directory) && !File.Exists(indexPath) && !Directory.Exists(indexPath)) return false;
        try
        {
            if (!Directory.Exists(directory) || !File.Exists(indexPath)) return true;
            var index = await new AtomicJsonStore(root, Path.GetFileName(indexPath)).ReadAsync<CpuSmuSubmission>(token);
            if (index is null || index.OperationId == Guid.Empty || index.Status is not ("NoMutation" or "SubmittedUnverified")) return true;
            bool found = false;
            foreach (string path in Directory.EnumerateFiles(directory, "*.json"))
            {
                var record = await new AtomicJsonStore(directory, Path.GetFileName(path)).ReadAsync<CpuSmuSubmission>(token);
                if (record is null || record.Status is not ("NoMutation" or "SubmittedUnverified")) return true;
                if (record.OperationId == index.OperationId) { if (record != index) return true; found = true; }
            }
            return !found;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
        { return true; }
    }

    private async Task<bool> ConflictsWithSubmittedSmuAliasAsync(HardwareCommand command, CancellationToken token)
    {
        var session = Volatile.Read(ref activeClientSession);
        if (journal is null || session is null) return false;
        bool independentPage = command is ApplyControlRequestCommand request &&
            (request.Request is { Origin: ControlOrigin.ModeFollow, Pages:
                [{ Follow: true, Page: ControlPageId.Gpu or ControlPageId.Fan }] } ||
             provider is AdaptiveAutomationHardwareProvider lighting && lighting.IsModeLightingFollowOperation(request.OperationId) &&
                lighting.MatchesModeLightingFollowRequest(request));
        bool mayAffectPpt = !independentPage && command is (SetPerformanceModeCommand or ApplyControlRequestCommand or ApplyTurboBranchCommand or ReleaseTurboBranchCommand);
        bool mayAffectTdc = mayAffectPpt;
        foreach (var plan in command switch
        {
            SetCpuTuningCommand cpu => new[] { cpu.Plan },
            SetCpuTuningBatchCommand batch => batch.Plans,
            _ => Array.Empty<CpuTuningPlan>()
        })
        {
            mayAffectPpt |= plan.Advanced?.PptWatts is not null;
            mayAffectTdc |= plan.Advanced?.TdcCurrentMilliamps is not null;
        }
        if (!mayAffectPpt && !mayAffectTdc) return false;
        string directory = Path.Combine(journal.RootDirectory, "cpu-smu-submissions");
        if (!Directory.Exists(directory)) return false;
        try
        {
            foreach (string path in Directory.EnumerateFiles(directory, "*.json"))
            {
                var record = await new AtomicJsonStore(directory, Path.GetFileName(path)).ReadAsync<CpuSmuSubmission>(token);
                if (record is null) return true;
                if (record.ClientSessionId == session.Handle.SessionId && record.Status == "SubmittedUnverified" &&
                    (mayAffectPpt && record.Field == CpuSmuLimitField.FastPptMilliwatts ||
                     mayAffectTdc && record.Field == CpuSmuLimitField.VrmMilliamps)) return true;
            }
            return false;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
        { return true; }
    }
}
