using System.Text.Json;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Errors;
using Jiaolong.Contracts.Models;
using Jiaolong.Service.Ipc;
using Jiaolong.Service.Storage;

namespace Jiaolong.Service.Home;

public sealed partial class HomeServiceRuntime
{
    private sealed record PriorClientClose(Guid OperationId, Guid SessionId, ClientIdentity Client)
    {
        public bool KeepChanges { get; init; }
        public bool Matches(ClientControlSessionSnapshot session) => session.Handle.SessionId == SessionId && MatchesSessionProcess(session, Client);
    }

    private static bool PriorProcessMatches(ClientControlSessionSnapshot session, ClientProcessState state, PriorClientClose? explicitClose) =>
        explicitClose is null ? state == ClientProcessState.Exited : state == ClientProcessState.Running && explicitClose.Matches(session);

    internal Task<CommandResult?> RestorePriorClientSessionAsync(IClientProcessProbe probe, CancellationToken token) =>
        Execution.WithHardwareGateAsync(() => InspectPriorClientSessionAsync(probe, token, restore: true), token);

    // Inspection alone never grants restoration authority; the internal entry opts into the bounded executor.
    private async Task<CommandResult?> InspectPriorClientSessionAsync(IClientProcessProbe probe, CancellationToken token, bool restore = false,
        PriorClientClose? explicitClose = null)
    {
        Guid operationId = explicitClose?.OperationId ?? Guid.NewGuid();
        long epoch = Execution.HardwareEpoch, lifecycle = powerLifecycle.Version;
        bool Fresh() => !IsSuspended && Execution.HardwareEpoch == epoch && powerLifecycle.Version == lifecycle;
        CommandResult Retain(string reason)
        {
            var result = SessionRefused(operationId, ErrorCode.RollbackFailed, true);
            return result with { Error = result.Error! with { Details = new() { ["clientSessionRecovery"] = reason } } };
        }

        try
        {
            if (!Fresh()) return Retain("ServiceEpochChanged");
            var cachedSession = Volatile.Read(ref activeClientSession);
            if (cachedSession is not null && SessionEpochMatches(cachedSession)) return null;
            var store = clientSessions ?? new ClientControlSessionStore(journal?.RootDirectory ?? MachinePaths.BaseDirectory);
            var session = await store.ReadAsync(token);
            if (session is null)
            {
                if (cachedSession is not null) return Retain("SessionCaptureMissing");
                if (journal is null) return null;
                var orphan = await new ControlExecutionJournal(journal.RootDirectory).ReadAsync(token);
                return HasPriorRecovery(orphan) ? Retain("SessionCaptureMissing") : null;
            }
            if (cachedSession is not null && (!ClientControlSessionStore.SameCapture(cachedSession, session) || cachedSession.Phase != session.Phase))
                return Retain("OriginalRecordsChanged");
            if (explicitClose is not null && !explicitClose.Matches(session))
                return SessionRefused(operationId, ErrorCode.UnauthorizedClient);
            if (session.ServiceSessionId == SessionId) return Retain("ServiceEpochChanged");
            if (session.Phase == ClientControlSessionPhase.Completed)
            {
                await VerifyCompletedLegacyEmptyPlanAsync(session, token);
                return explicitClose is null ? null : SessionCaptured(operationId, session.Handle, true);
            }
            if (session.Phase == ClientControlSessionPhase.Preparing) return Retain("SessionNotConfigured");
            var processState = probe.Observe(session.ProcessId, session.ProcessCreationFileTimeUtc);
            if (explicitClose is null && processState == ClientProcessState.Running) return null;
            if (!PriorProcessMatches(session, processState, explicitClose)) return Retain("ClientProcessUnknown");
            // A durable normal-exit decision only releases ownership; no hardware continuity is needed to replay it.
            if (restore && session.Phase is ClientControlSessionPhase.Active or ClientControlSessionPhase.Closing && journal is not null)
            {
                var retentionStore = new AtomicJsonStore(journal.RootDirectory, "client-session-recovery.json");
                if (File.Exists(retentionStore.FilePath))
                {
                    if (new FileInfo(retentionStore.FilePath).Length > 2 * 1024 * 1024) return Retain("PreviousExitRecoveryInvalid");
                    var retention = await retentionStore.ReadAsync<ExitPlan>(token);
                    if (retention?.KeepChanges == true && retention.SessionId == session.Handle.SessionId)
                    {
                        clientSessions ??= store;
                        return await CompleteRetainedExitAsync(operationId, session, retention, token);
                    }
                }
            }
            if (explicitClose?.KeepChanges == true) return Retain("ExitRetentionRequiresCurrentSession");
            var boot = readSystemBootTime is null ? null : await readSystemBootTime(token);
            if (boot is null || boot <= DateTimeOffset.UnixEpoch)
                return Retain("BootEvidenceMissingOrChanged");
            if (boot != session.BootStartedAtUtc)
            {
                if (restore && session.Phase == ClientControlSessionPhase.Closing && journal is not null)
                {
                    var rebootStore = new AtomicJsonStore(journal.RootDirectory, "client-session-recovery.json");
                    if (File.Exists(rebootStore.FilePath) && new FileInfo(rebootStore.FilePath).Length <= 2 * 1024 * 1024 &&
                        await rebootStore.ReadAsync<ExitPlan>(token) is { } completedPlan &&
                        ValidExitPlan(completedPlan) && !completedPlan.KeepChanges &&
                        completedPlan.SessionId == session.Handle.SessionId && completedPlan.GpuRecoveryReady &&
                        PriorExitTargetsMatch(session, completedPlan) &&
                        await readSystemBootTime!(token) == boot)
                    {
                        if (completedPlan.Steps.All(step => step.Status == "Verified" ||
                                (step.Status == "Conflict" && IsUntouchedLightingStep(step, null))) &&
                            await TryCompleteVerifiedClosingExitAsync(operationId, store, session, completedPlan, probe, explicitClose, Fresh, token) is { } settled)
                        {
                            return settled;
                        }
                        if (boot > session.BootStartedAtUtc && await readSystemBootTime!(token) == boot &&
                            await TryCompleteVolatileClosingRebootExitAsync(operationId, store, session, completedPlan, boot.Value, probe, explicitClose, Fresh, token) is { } settledVolatileClosing)
                        {
                            return settledVolatileClosing;
                        }
                    }
                }
                else if (restore && session.Phase == ClientControlSessionPhase.Active && session.ExitDefaults is null &&
                    journal is not null && await readSystemBootTime!(token) == boot)
                {
                    if (await TryCompleteUneditedActiveRebootExitAsync(operationId, store, session, probe, explicitClose, Fresh, token) is { } settledActive)
                        return settledActive;
                    if (boot > session.BootStartedAtUtc && await readSystemBootTime!(token) == boot &&
                        await TryCompleteVolatileActiveRebootExitAsync(operationId, store, session, boot.Value, probe, explicitClose, Fresh, token) is { } settledVolatile)
                        return settledVolatile;
                }
                return Retain("BootEvidenceMissingOrChanged");
            }
            var power = readSystemPowerContinuity is null ? null : await readSystemPowerContinuity(token);
            if (!PowerContinuityEvidence.Valid(power) || power != session.PowerContinuity)
                return Retain("PowerContinuityMissingOrChanged");
            if (!Fresh()) return Retain("ServiceEpochChanged");
            var hardware = await provider.DiagnoseAsync(token);
            if (!Fresh()) return Retain("ServiceEpochChanged");
            if (hardware.SupportState != DeviceSupportState.Ready || hardware.Identity != session.Identity ||
                await provider.ReadDeviceRecoveryKeyAsync(hardware.Identity, token) != session.Handle.DeviceKey)
                return Retain("DeviceIdentityMismatch");
            if (!Fresh()) return Retain("ServiceEpochChanged");
            if (journal is null || !File.Exists(Path.Combine(journal.RootDirectory, "control-execution.json")))
                return Retain("OriginalJournalMissing");
            var cached = await journal.ReadAsync(token);
            var saved = await new ControlExecutionJournal(journal.RootDirectory).ReadAsync(token);
            if (!SamePriorJournal(cached, saved)) return Retain("OriginalRecordsChanged");
            var recoveryStore = new AtomicJsonStore(journal.RootDirectory, "client-session-recovery.json");
            bool hasExitPlan = File.Exists(recoveryStore.FilePath);
            ExitPlan? persistedPlan = null;
            if (restore && hasExitPlan)
            {
                if (new FileInfo(recoveryStore.FilePath).Length > 2 * 1024 * 1024)
                    return Retain("PreviousExitRecoveryInvalid");
                persistedPlan = await recoveryStore.ReadAsync<ExitPlan>(token);
            }
            bool idleFanRelease = restore && persistedPlan is { } idlePlan && ValidExitPlan(idlePlan) &&
                idlePlan.SessionId == session.Handle.SessionId && PriorExitTargetsMatch(session, idlePlan) &&
                await VerifyIdleFanReleaseAsync(session, idlePlan.OperationId, null, token, saved);
            if (!PriorScopeMatches(session, saved) && !idleFanRelease)
                return restore ? await CompleteLegacyEmptySessionAsync(operationId, session, saved, probe, explicitClose, token)
                    : Retain("OriginalScopeMismatch");
            if (restore) await journal.VerifyFanFirmwareOnlyHistoryAsync(session, saved, token);
            bool closingPlanUsesWindows = session.Phase == ClientControlSessionPhase.Closing &&
                persistedPlan is { } candidate && ValidExitPlan(candidate) && candidate.SessionId == session.Handle.SessionId &&
                candidate.WindowsScopeSessionId is not null;
            var windows = saved.Current!.WindowsScopeSessionId is not null || closingPlanUsesWindows
                ? await ReadWindowsScopesAsync(session, true, token) : null;
            var windowsRollback = restore ? await ReadPriorWindowsRollbackAsync(session, saved, windows, token) : null;
            var pendingFan = restore ? PriorPendingFan(session, saved) : null;
            bool pendingGpu = restore && (PriorPendingGpuFields(session, saved).Length > 0 || PriorPendingGpuBoost(session, saved) is not null || PriorPendingGpuVoltageLock(session, saved) is not null);
            var pendingMode = restore ? PriorPendingMode(session, saved) : null;
            bool pendingCpu = restore && (PriorPendingCpuFields(session, saved).Length > 0 || IndependentPendingCpu(session, saved) is not null);
            bool pendingLighting = restore && (PriorPendingLighting(session, saved) is not null || IndependentPendingLighting(session, saved) is not null);
            ExitPlan? archivedPlan = null;
            bool interruptedIndependentCpu = session.Phase == ClientControlSessionPhase.Closing && pendingCpu &&
                saved.Current!.Fields.Keys.Any(key => key.StartsWith("lighting.", StringComparison.Ordinal)) &&
                persistedPlan?.SessionId != session.Handle.SessionId;
            if (restore && hasExitPlan && (session.Phase == ClientControlSessionPhase.Active || interruptedIndependentCpu))
            {
                archivedPlan = persistedPlan;
                if (archivedPlan is null || archivedPlan.SessionId == session.Handle.SessionId)
                    return Retain("PreviousExitRecoveryInvalid");
                await VerifyArchivedPriorExitPlanAsync(session, archivedPlan, token);
            }
            ExitPlan? resumePlan = restore && session.Phase == ClientControlSessionPhase.Closing && hasExitPlan && archivedPlan is null
                ? await ReadPriorExitPlanAsync(session, saved, windows, token) : null;
            string? liveIssue;
            if (session.Phase == ClientControlSessionPhase.Closing && hasExitPlan && archivedPlan is null) liveIssue = "PartialExitRecoveryVerificationRequired";
            else if (windowsRollback is not null) liveIssue = await VerifyPriorWindowsRollbackAsync(session, saved, windows, windowsRollback, token);
            else if (saved.Unresolved.Length == 0 || pendingFan is not null || pendingGpu || pendingMode is not null || pendingCpu || pendingLighting)
                liveIssue = await VerifyPriorLiveStateAsync(session, saved, windows, token,
                    nativeFanRecovery: restore && CanRestorePriorNativeFan(session, saved), nativeGpuRecovery: pendingGpu,
                    pendingMode: pendingMode, nativeCpuRecovery: pendingCpu, lightingRecovery: pendingLighting,
                    ignoreArchivedPlan: archivedPlan is not null);
            else liveIssue = null;
            if (resumePlan is not null) liveIssue = await VerifyPriorExitLiveStateAsync(session, resumePlan, windows, token, saved);
            if (readSystemBootTime is null || await readSystemBootTime(token) != boot)
                return Retain("BootEvidenceMissingOrChanged");
            if (readSystemPowerContinuity is null || await readSystemPowerContinuity(token) != power)
                return Retain("PowerContinuityMissingOrChanged");
            var finalHardware = await provider.DiagnoseAsync(token);
            if (finalHardware.SupportState != DeviceSupportState.Ready || finalHardware.Identity != session.Identity ||
                await provider.ReadDeviceRecoveryKeyAsync(finalHardware.Identity, token) != session.Handle.DeviceKey)
                return Retain("DeviceIdentityMismatch");
            var finalSession = await store.ReadAsync(token);
            if (finalSession is null || !ClientControlSessionStore.SameCapture(session, finalSession) || finalSession.Phase != session.Phase ||
                !File.Exists(Path.Combine(journal.RootDirectory, "control-execution.json")) ||
                !SamePriorJournal(saved, await new ControlExecutionJournal(journal.RootDirectory).ReadAsync(token)))
                return Retain("OriginalRecordsChanged");
            if (resumePlan is not null && !JsonElement.DeepEquals(JsonSerializer.SerializeToElement(resumePlan),
                JsonSerializer.SerializeToElement(await ReadPriorExitPlanAsync(session, saved, windows, token))))
                return Retain("OriginalRecordsChanged");
            if (!Fresh()) return Retain("ServiceEpochChanged");
            if (!PriorProcessMatches(session, probe.Observe(session.ProcessId, session.ProcessCreationFileTimeUtc), explicitClose))
                return Retain("ClientProcessUnknown");
            if (liveIssue is not null) return Retain(liveIssue);
            if (restore && (saved.Unresolved.Length == 0 || resumePlan is not null || windowsRollback is not null || pendingFan is not null || pendingGpu || pendingMode is not null || pendingCpu || pendingLighting))
            {
                if (archivedPlan is not null)
                {
                    var currentPlan = await recoveryStore.ReadAsync<ExitPlan>(token);
                    if (!JsonElement.DeepEquals(JsonSerializer.SerializeToElement(archivedPlan), JsonSerializer.SerializeToElement(currentPlan)))
                        return Retain("OriginalRecordsChanged");
                    await VerifyArchivedPriorExitPlanAsync(session, archivedPlan, token);
                    // Keep A authoritative until the new B plan replaces it; never leave an empty publication window.
                }
                return await RunPriorSessionExitAsync(operationId, session, saved, windows, finalHardware, probe, token, resumePlan, windowsRollback, archivedPlan, explicitClose);
            }
            // Verified observations do not adopt an old epoch or authorize restoration.
            return Retain(saved.Unresolved.Length > 0 ? "UnresolvedOperationVerificationRequired"
                : "OriginalOwnershipVerifiedRecoveryRequired");
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { throw; }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
        { return Retain("OriginalRecordsInvalid"); }
    }

    private static bool HasPriorRecovery(ControlJournalSnapshot saved) => saved.Unresolved.Length > 0 || saved.AppliedGpuVoltageBoost is not null || saved.AppliedGpuVoltageLock is not null ||
        saved.Current is { } current && (current.Fields is null || current.Fields.Count > 0 ||
            current.NativeModeOwnerClientSessionId is not null || current.WindowsScopeSessionId is not null) ||
        saved.FanEcRecovery is { } fan && !ControlExecutionJournal.FanCheckpointComplete(fan.Checkpoint) ||
        saved.FanFirmwareRecovery is { } firmware && !ControlExecutionJournal.FanFirmwareComplete(firmware);

    private static bool SamePriorJournal(ControlJournalSnapshot left, ControlJournalSnapshot right) =>
        JsonElement.DeepEquals(JsonSerializer.SerializeToElement(left), JsonSerializer.SerializeToElement(right));

    private static bool PriorScopeMatches(ClientControlSessionSnapshot session, ControlJournalSnapshot saved)
    {
        if (ControlExecutionJournal.IsActiveShutdownDeferredFanRelease(session, saved))
            saved = ControlExecutionJournal.NormalizeUnwrittenFailedFanJournal(session, saved);
        bool OwnerMatches(string? owner) => owner == session.OwnerSid || owner == AutomaticCatalogOwner(session.OwnerSid);
        bool StateMatches(ControlExecutionState state) => state.HardwareEpoch == session.Handle.HardwareEpoch &&
            state.Pages is not null && state.Fields is not null &&
            state.Fields.Values.All(field => field is not null && field.ClientSessionId == session.Handle.SessionId) &&
            (state.NativeModeOwnerClientSessionId is null || state.NativeModeOwnerClientSessionId == session.Handle.SessionId) &&
            (state.WindowsScopeSessionId is null || state.WindowsScopeSessionId == session.Handle.SessionId);
        if (saved.Identity != session.Identity || saved.Current is not { } current || !StateMatches(current) ||
            saved.RecoveryScope is not { } scope || scope.ServiceSessionId != session.ServiceSessionId ||
            scope.Fields.Count != current.Fields.Count || scope.Fields.Any(pair => !current.Fields.ContainsKey(pair.Key) ||
                !OwnerMatches(pair.Value.OwnerSid) || pair.Value.HardwareEpoch != session.Handle.HardwareEpoch) ||
            current.NativeModeOwnerClientSessionId is not null && scope.NativeModeEpoch != session.Handle.HardwareEpoch ||
            scope.FanOwnerClientSessionId is not null && scope.FanOwnerClientSessionId != session.Handle.SessionId ||
            saved.Unresolved.Any(item => item.Identity != session.Identity || !OwnerMatches(item.OwnerSid) || !StateMatches(item.State)))
            return false;
        var fanScope = new FanEcRecoveryScope(session.ServiceSessionId, session.Handle.HardwareEpoch, session.Handle.SessionId, session.OwnerSid, session.Identity);
        return scope.FanOwnerClientSessionId is null ||
            (saved.FanEcRecovery is null || saved.FanEcRecovery.Scope == fanScope) &&
            (saved.FanFirmwareRecovery is null || saved.FanFirmwareRecovery.Scope == fanScope);
    }

    private async Task<CommandResult?> TryCompleteVerifiedClosingExitAsync(
        Guid operationId,
        ClientControlSessionStore store,
        ClientControlSessionSnapshot session,
        ExitPlan plan,
        IClientProcessProbe probe,
        PriorClientClose? explicitClose,
        Func<bool> fresh,
        CancellationToken token)
    {
        if (journal is null || !File.Exists(Path.Combine(journal.RootDirectory, "control-execution.json")))
            return null;
        var hardware = await provider.DiagnoseAsync(token);
        if (!fresh()) return null;
        if (hardware.SupportState != DeviceSupportState.Ready || hardware.Identity != session.Identity ||
            await provider.ReadDeviceRecoveryKeyAsync(hardware.Identity, token) != session.Handle.DeviceKey)
        {
            var mismatch = SessionRefused(operationId, ErrorCode.RollbackFailed, true);
            return mismatch with { Error = mismatch.Error! with { Details = new() { ["clientSessionRecovery"] = "DeviceIdentityMismatch" } } };
        }
        var cached = await journal.ReadAsync(token);
        var saved = await new ControlExecutionJournal(journal.RootDirectory).ReadAsync(token);
        if (!SamePriorJournal(cached, saved) || !PriorScopeMatches(session, saved) ||
            saved.Current is not { Fields.Count: 0, PendingStep: null, CpuWriteBatch: null, WindowsWriteProofHash: null } ||
            saved.AppliedGpuVoltageBoost is not null || saved.AppliedGpuVoltageLock is not null)
            return null;
        if (saved.Unresolved.Length > 0 && (saved.Unresolved is not [var pending] ||
            pending.OperationId != plan.OperationId || pending.CommandKind != "EndClientControlSession" ||
            pending.GpuRecovery is not null || pending.GpuAttempt is not null ||
            pending.GpuVoltageBoost is not null || pending.GpuVoltageLock is not null || pending.NativeModeAttempt is not null))
            return null;
        var fanScope = new FanEcRecoveryScope(session.ServiceSessionId, session.Handle.HardwareEpoch, session.Handle.SessionId, session.OwnerSid, session.Identity);
        if (saved.FanEcRecovery?.Scope.ClientSessionId == session.Handle.SessionId &&
            (saved.FanEcRecovery.Scope != fanScope || !ControlExecutionJournal.FanCheckpointComplete(saved.FanEcRecovery.Checkpoint)))
            return null;
        if (saved.FanFirmwareRecovery?.Scope.ClientSessionId == session.Handle.SessionId &&
            (saved.FanFirmwareRecovery.Scope != fanScope || !ControlExecutionJournal.FanFirmwareComplete(saved.FanFirmwareRecovery)))
            return null;
        if (plan.WindowsScopeSessionId is not null || saved.Current.WindowsScopeSessionId is not null)
        {
            var windows = await ReadWindowsScopesAsync(session, true, token);
            if (windows is null || windows.Schemes.Values.Any(scheme => scheme.Writes.Values.Any(field => !field.Restored)))
                return null;
        }
        if (plan.CpuOcEvidenceCaptured == true || HasOcRetention(plan))
            await VerifyCpuOcExitEvidenceAsync(session, plan, token);
        var recoveryStore = new AtomicJsonStore(journal.RootDirectory, "client-session-recovery.json");
        var latestPlan = await recoveryStore.ReadAsync<ExitPlan>(token);
        var latestSession = await store.ReadAsync(token);
        if (!fresh() || latestSession is null || latestSession.Phase != ClientControlSessionPhase.Closing ||
            !ClientControlSessionStore.SameCapture(session, latestSession) ||
            !JsonElement.DeepEquals(JsonSerializer.SerializeToElement(plan), JsonSerializer.SerializeToElement(latestPlan)) ||
            !PriorProcessMatches(session, probe.Observe(session.ProcessId, session.ProcessCreationFileTimeUtc), explicitClose))
            return null;

        clientSessions ??= store;
        if (plan.Steps.Any(step => step.Status == "Conflict" && IsUntouchedLightingStep(step, null)))
        {
            var settledPlan = plan with
            {
                Steps = plan.Steps.Select(step =>
                    step.Status == "Conflict" && IsUntouchedLightingStep(step, null)
                        ? step with { Status = "Verified" }
                        : step).ToArray()
            };
            await recoveryStore.WriteAsync(settledPlan, token);
        }
        var clearedState = saved.Current with
        {
            Fields = [],
            Pages = [],
            NativeModeOwnerClientSessionId = null,
            WindowsScopeSessionId = null,
            PendingStep = null,
            CpuWriteBatch = null,
            WindowsWriteProofHash = null
        };
        var released = saved with
        {
            Current = clearedState,
            RecoveryScope = new(session.ServiceSessionId, new(), null, 0, null),
            Unresolved = []
        };
        await journal.ReleaseRetainedSessionAsync(saved, released, token);
        ownedFields.Clear();
        lastSubmittedModeClientSessionId = null;
        lastSubmittedMode = null;
        fanOwner = null;
        fanOwnerClientSessionId = null;
        windowsScopeSessionId = null;
        turboBranches.Clear();
        Volatile.Write(ref controlExecutionState, released.Current!);
        Interlocked.Exchange(ref clientSessionClosing, 1);
        var completed = await store.WriteAsync(session with { Phase = ClientControlSessionPhase.Completed }, token, requireExisting: true);
        Volatile.Write(ref activeClientSession, completed);
        return SessionCaptured(operationId, completed.Handle, false) with
        {
            Mutation = HardwareMutation.NoMutation,
            RestorationStatus = plan.CpuOcSkippedExitDefault ? "CpuOcExitDefaultSkipped" :
                HasOcRetention(plan) ? "CpuOcUnverifiedRetained" : null
        };
    }

    private async Task<CommandResult?> TryCompleteUneditedActiveRebootExitAsync(
        Guid operationId,
        ClientControlSessionStore store,
        ClientControlSessionSnapshot session,
        IClientProcessProbe probe,
        PriorClientClose? explicitClose,
        Func<bool> fresh,
        CancellationToken token)
    {
        if (journal is null || session.Phase != ClientControlSessionPhase.Active || session.ExitDefaults is not null ||
            !File.Exists(Path.Combine(journal.RootDirectory, "control-execution.json")))
            return null;
        if (await CpuOcOwnershipGuard.ReadBlockingOcEvidenceAsync(journal.RootDirectory, token) is not null)
            return null;
        var hardware = await provider.DiagnoseAsync(token);
        if (!fresh()) return null;
        if (hardware.SupportState != DeviceSupportState.Ready || hardware.Identity != session.Identity ||
            await provider.ReadDeviceRecoveryKeyAsync(hardware.Identity, token) != session.Handle.DeviceKey)
        {
            var mismatch = SessionRefused(operationId, ErrorCode.RollbackFailed, true);
            return mismatch with { Error = mismatch.Error! with { Details = new() { ["clientSessionRecovery"] = "DeviceIdentityMismatch" } } };
        }
        var cached = await journal.ReadAsync(token);
        var saved = await new ControlExecutionJournal(journal.RootDirectory).ReadAsync(token);
        if (!SamePriorJournal(cached, saved) || !PriorScopeMatches(session, saved) ||
            saved.Current is not { Fields.Count: 0, Pages.Length: 0, PendingStep: null, CpuWriteBatch: null, WindowsWriteProofHash: null,
                NativeModeOwnerClientSessionId: null, WindowsScopeSessionId: null } ||
            saved.Unresolved.Length != 0 ||
            saved.AppliedGpuVoltageBoost is not null || saved.AppliedGpuVoltageLock is not null ||
            saved.RecoveryScope is not { Fields.Count: 0, NativeModeTarget: null, NativeModeEpoch: 0, FanOwnerClientSessionId: null })
            return null;
        var fanScope = new FanEcRecoveryScope(session.ServiceSessionId, session.Handle.HardwareEpoch, session.Handle.SessionId, session.OwnerSid, session.Identity);
        if (saved.FanEcRecovery?.Scope.ClientSessionId == session.Handle.SessionId &&
            (saved.FanEcRecovery.Scope != fanScope || !ControlExecutionJournal.FanCheckpointComplete(saved.FanEcRecovery.Checkpoint)))
            return null;
        if (saved.FanFirmwareRecovery?.Scope.ClientSessionId == session.Handle.SessionId &&
            (saved.FanFirmwareRecovery.Scope != fanScope || !ControlExecutionJournal.FanFirmwareComplete(saved.FanFirmwareRecovery)))
            return null;

        var steps = new List<ExitStep>();
        if (CaptureCpuRestoration("negativeCurveOptimizer", session.Baseline.CpuTuning) is { } curve)
            steps.Add(new("performance.negativeCurveOptimizer", null, null, curve, curve) { Status = "Verified" });
        if (session.Baseline.KeyboardLighting is { } light)
            steps.Add(new("lighting", SettingRequest.Set(light), SettingRequest.Set(light)) { Status = "Verified" });
        if (steps.Count == 0)
            return null;
        var plan = new ExitPlan(1, session.Handle.SessionId, operationId, steps.ToArray())
        {
            GpuRecoveryReady = true
        };
        if (!ValidExitPlan(plan))
            return null;

        var recoveryStore = new AtomicJsonStore(journal.RootDirectory, "client-session-recovery.json");
        if (File.Exists(recoveryStore.FilePath))
        {
            if (new FileInfo(recoveryStore.FilePath).Length > 2 * 1024 * 1024)
                return null;
            var archivedPlan = await recoveryStore.ReadAsync<ExitPlan>(token);
            if (archivedPlan is null || archivedPlan.SessionId == session.Handle.SessionId)
                return null;
            await VerifyArchivedPriorExitPlanAsync(session, archivedPlan, token);
        }

        var latestSession = await store.ReadAsync(token);
        if (!fresh() || latestSession is null || latestSession.Phase != ClientControlSessionPhase.Active ||
            !ClientControlSessionStore.SameCapture(session, latestSession) ||
            !PriorProcessMatches(session, probe.Observe(session.ProcessId, session.ProcessCreationFileTimeUtc), explicitClose))
            return null;

        clientSessions ??= store;
        var released = saved with
        {
            Current = saved.Current with
            {
                Fields = [],
                Pages = [],
                NativeModeOwnerClientSessionId = null,
                WindowsScopeSessionId = null,
                PendingStep = null,
                CpuWriteBatch = null,
                WindowsWriteProofHash = null
            },
            RecoveryScope = new(session.ServiceSessionId, new(), null, 0, null),
            Unresolved = []
        };
        await journal.ReleaseRetainedSessionAsync(saved, released, token);
        await recoveryStore.WriteAsync(plan, token);
        ownedFields.Clear();
        lastSubmittedModeClientSessionId = null;
        lastSubmittedMode = null;
        fanOwner = null;
        fanOwnerClientSessionId = null;
        windowsScopeSessionId = null;
        turboBranches.Clear();
        Volatile.Write(ref controlExecutionState, released.Current!);
        Interlocked.Exchange(ref clientSessionClosing, 1);
        var closing = await store.WriteAsync(session with { Phase = ClientControlSessionPhase.Closing }, token, requireExisting: true);
        Volatile.Write(ref activeClientSession, closing);
        var completed = await store.WriteAsync(closing with { Phase = ClientControlSessionPhase.Completed }, token, requireExisting: true);
        Volatile.Write(ref activeClientSession, completed);
        return SessionCaptured(operationId, completed.Handle, false) with
        {
            Mutation = HardwareMutation.NoMutation
        };
    }

    private async Task<CommandResult?> TryCompleteVolatileActiveRebootExitAsync(
        Guid operationId,
        ClientControlSessionStore store,
        ClientControlSessionSnapshot session,
        DateTimeOffset boot,
        IClientProcessProbe probe,
        PriorClientClose? explicitClose,
        Func<bool> fresh,
        CancellationToken token)
    {
        if (journal is null || session.Phase != ClientControlSessionPhase.Active || session.ExitDefaults is not null ||
            boot <= session.BootStartedAtUtc || !File.Exists(Path.Combine(journal.RootDirectory, "control-execution.json")))
            return null;
        if (await CpuOcOwnershipGuard.ReadBlockingOcEvidenceAsync(journal.RootDirectory, token) is not null)
            return null;

        var hardware = await provider.DiagnoseAsync(token);
        if (!fresh()) return null;
        if (hardware.SupportState != DeviceSupportState.Ready || hardware.Identity != session.Identity ||
            await provider.ReadDeviceRecoveryKeyAsync(hardware.Identity, token) != session.Handle.DeviceKey)
        {
            var mismatch = SessionRefused(operationId, ErrorCode.RollbackFailed, true);
            return mismatch with { Error = mismatch.Error! with { Details = new() { ["clientSessionRecovery"] = "DeviceIdentityMismatch" } } };
        }

        var cached = await journal.ReadAsync(token);
        var saved = await new ControlExecutionJournal(journal.RootDirectory).ReadAsync(token);
        if (!SamePriorJournal(cached, saved) || !PriorScopeMatches(session, saved))
            return null;
        if (saved.Current is not { PendingStep: null, CpuWriteBatch: null, WindowsWriteProofHash: null, WindowsScopeSessionId: null } current ||
            current.Fields is not { Count: > 0 } ||
            saved.AppliedGpuVoltageBoost is not null || saved.AppliedGpuVoltageLock is not null)
            return null;
        if (current.Fields.Keys.Any(k => !k.StartsWith("performance.", StringComparison.Ordinal) && !k.StartsWith("fan.", StringComparison.Ordinal)))
            return null;
        if (saved.Unresolved.Any(item =>
                item.CommandKind is not (nameof(SetFanControlCommand) or nameof(ReleaseFanControlCommand) or nameof(SetStrongCoolingCommand)) ||
                item.GpuRecovery is not null || item.GpuAttempt is not null ||
                item.GpuVoltageBoost is not null || item.GpuVoltageLock is not null || item.NativeModeAttempt is not null))
            return null;

        var fanScope = new FanEcRecoveryScope(session.ServiceSessionId, session.Handle.HardwareEpoch, session.Handle.SessionId, session.OwnerSid, session.Identity);
        if (saved.FanEcRecovery?.Scope.ClientSessionId == session.Handle.SessionId &&
            (saved.FanEcRecovery.Scope != fanScope || !ControlExecutionJournal.FanCheckpointComplete(saved.FanEcRecovery.Checkpoint)))
            return null;
        bool settleIncompleteVolatileFirmware = false;
        if (saved.FanFirmwareRecovery?.Scope.ClientSessionId == session.Handle.SessionId)
        {
            if (saved.FanFirmwareRecovery.Scope != fanScope ||
                saved.FanFirmwareRecovery.Observed != saved.FanFirmwareRecovery.Target)
                return null;
            settleIncompleteVolatileFirmware = !ControlExecutionJournal.FanFirmwareComplete(saved.FanFirmwareRecovery);
        }

        var live = await ReadControlBaselineForExecutionAsync(token, true);
        if (settleIncompleteVolatileFirmware &&
            live.StrongCooling != (saved.FanFirmwareRecovery!.Target == 1))
            return null;

        var steps = new List<ExitStep>();
        if (CaptureCpuRestoration("negativeCurveOptimizer", session.Baseline.CpuTuning) is { } curve)
            steps.Add(new("performance.negativeCurveOptimizer", null, null, curve, curve) { Status = "Verified" });
        if (session.Baseline.KeyboardLighting is { } light)
            steps.Add(new("lighting", SettingRequest.Set(light), SettingRequest.Set(light)) { Status = "Verified" });
        if (current.Fields.Keys.Any(k => k.StartsWith("fan.", StringComparison.Ordinal)))
        {
            var fanMapping = SessionFanMapping(session, saved);
            bool firmwareOnlyFan = fanMapping is null &&
                (ControlExecutionJournal.IsFanFirmwareOnlyRecovery(session, saved) || ControlExecutionJournal.IsUnwrittenFailedFanRecovery(session, saved));
            steps.Add(new("fan", null, SettingRequest.Set("Auto"))
            {
                Status = "Verified",
                FanStrongCoolingTarget = session.Baseline.StrongCooling,
                FanFirmwareOnly = firmwareOnlyFan,
                FanMappingOriginalInitialization = fanMapping?.Original,
                FanMappingTargetWritesStarted = fanMapping?.TargetWritesStarted,
                FanMappingObservedAfterUtc = fanMapping is null ? null : DateTimeOffset.UtcNow
            });
        }
        if (steps.Count == 0)
            return null;

        var plan = new ExitPlan(1, session.Handle.SessionId, operationId, steps.ToArray())
        {
            GpuRecoveryReady = true
        };
        if (!ValidExitPlan(plan))
            return null;

        var recoveryStore = new AtomicJsonStore(journal.RootDirectory, "client-session-recovery.json");
        if (File.Exists(recoveryStore.FilePath))
        {
            if (new FileInfo(recoveryStore.FilePath).Length > 2 * 1024 * 1024)
                return null;
            var archivedPlan = await recoveryStore.ReadAsync<ExitPlan>(token);
            if (archivedPlan is null || archivedPlan.SessionId == session.Handle.SessionId)
                return null;
            await VerifyArchivedPriorExitPlanAsync(session, archivedPlan, token);
        }

        var latestSession = await store.ReadAsync(token);
        if (!fresh() || readSystemBootTime is null || await readSystemBootTime(token) != boot ||
            latestSession is null || latestSession.Phase != ClientControlSessionPhase.Active ||
            !ClientControlSessionStore.SameCapture(session, latestSession) ||
            !PriorProcessMatches(session, probe.Observe(session.ProcessId, session.ProcessCreationFileTimeUtc), explicitClose))
            return null;

        clientSessions ??= store;
        var released = saved with
        {
            Current = current with
            {
                Fields = [],
                Pages = [],
                NativeModeApplyState = live.PerformanceMode is not null ? ApplyState.Confirmed : current.NativeModeApplyState,
                NativeMode = live.PerformanceMode ?? current.NativeMode,
                NativeModeOwnerClientSessionId = null,
                WindowsScopeSessionId = null,
                PendingStep = null,
                CpuWriteBatch = null,
                WindowsWriteProofHash = null
            },
            RecoveryScope = new(session.ServiceSessionId, new(), null, 0, null),
            Unresolved = [],
            FanFirmwareRecovery = settleIncompleteVolatileFirmware ? null : saved.FanFirmwareRecovery
        };
        await journal.ReleaseRetainedSessionAsync(saved, released, token);
        await recoveryStore.WriteAsync(plan, token);
        ownedFields.Clear();
        lastSubmittedModeClientSessionId = null;
        lastSubmittedMode = null;
        fanOwner = null;
        fanOwnerClientSessionId = null;
        windowsScopeSessionId = null;
        turboBranches.Clear();
        Volatile.Write(ref controlExecutionState, released.Current!);
        Interlocked.Exchange(ref clientSessionClosing, 1);
        var closing = await store.WriteAsync(session with { Phase = ClientControlSessionPhase.Closing }, token, requireExisting: true);
        Volatile.Write(ref activeClientSession, closing);
        var completed = await store.WriteAsync(closing with { Phase = ClientControlSessionPhase.Completed }, token, requireExisting: true);
        Volatile.Write(ref activeClientSession, completed);
        return SessionCaptured(operationId, completed.Handle, false) with
        {
            Mutation = HardwareMutation.NoMutation
        };
    }

    private async Task<CommandResult?> TryCompleteVolatileClosingRebootExitAsync(
        Guid operationId,
        ClientControlSessionStore store,
        ClientControlSessionSnapshot session,
        ExitPlan plan,
        DateTimeOffset boot,
        IClientProcessProbe probe,
        PriorClientClose? explicitClose,
        Func<bool> fresh,
        CancellationToken token)
    {
        if (journal is null || session.Phase != ClientControlSessionPhase.Closing ||
            boot <= session.BootStartedAtUtc || !File.Exists(Path.Combine(journal.RootDirectory, "control-execution.json")))
            return null;
        if (!plan.Steps.All(step => step.Status == "Verified" ||
                (step.Status == "Conflict" && IsUntouchedLightingStep(step, null)) ||
                string.Equals(step.Key, "fan", StringComparison.Ordinal)))
            return null;
        if (await CpuOcOwnershipGuard.ReadBlockingOcEvidenceAsync(journal.RootDirectory, token) is not null)
            return null;

        var hardware = await provider.DiagnoseAsync(token);
        if (!fresh()) return null;
        if (hardware.SupportState != DeviceSupportState.Ready || hardware.Identity != session.Identity ||
            await provider.ReadDeviceRecoveryKeyAsync(hardware.Identity, token) != session.Handle.DeviceKey)
        {
            var mismatch = SessionRefused(operationId, ErrorCode.RollbackFailed, true);
            return mismatch with { Error = mismatch.Error! with { Details = new() { ["clientSessionRecovery"] = "DeviceIdentityMismatch" } } };
        }

        var cached = await journal.ReadAsync(token);
        var saved = await new ControlExecutionJournal(journal.RootDirectory).ReadAsync(token);
        if (!SamePriorJournal(cached, saved) || saved.Identity != session.Identity)
            return null;
        if (saved.Current is not { PendingStep: null, CpuWriteBatch: null, WindowsWriteProofHash: null, WindowsScopeSessionId: null } current ||
            current.Pages is null || current.Fields is null ||
            saved.AppliedGpuVoltageBoost is not null || saved.AppliedGpuVoltageLock is not null ||
            saved.RecoveryScope is not { } scope || scope.ServiceSessionId != session.ServiceSessionId)
            return null;

        bool OwnerMatches(string? owner) => owner == session.OwnerSid || owner == AutomaticCatalogOwner(session.OwnerSid);
        bool lightingVerified = plan.Steps.Any(step => string.Equals(step.Key, "lighting", StringComparison.Ordinal) && step.Status == "Verified");
        if (current.Fields.Any(pair => pair.Value is null || pair.Value.ClientSessionId != session.Handle.SessionId ||
                (!pair.Key.StartsWith("fan.", StringComparison.Ordinal) &&
                 !pair.Key.StartsWith("performance.", StringComparison.Ordinal) &&
                 !(lightingVerified && pair.Key.StartsWith("lighting.", StringComparison.Ordinal)))))
            return null;
        if (scope.Fields.Count != current.Fields.Count || scope.Fields.Any(pair => !current.Fields.ContainsKey(pair.Key) ||
                !OwnerMatches(pair.Value.OwnerSid) || pair.Value.HardwareEpoch != session.Handle.HardwareEpoch))
            return null;
        if (current.NativeModeOwnerClientSessionId is not null && current.NativeModeOwnerClientSessionId != session.Handle.SessionId)
            return null;
        if (scope.FanOwnerClientSessionId is not null && scope.FanOwnerClientSessionId != session.Handle.SessionId)
            return null;
        if (saved.Unresolved.Any(item => item.Identity != session.Identity ||
                item.CommandKind is not (nameof(SetFanControlCommand) or nameof(ReleaseFanControlCommand) or nameof(SetStrongCoolingCommand) or "EndClientControlSession") ||
                item.GpuRecovery is not null || item.GpuAttempt is not null ||
                item.GpuVoltageBoost is not null || item.GpuVoltageLock is not null || item.NativeModeAttempt is not null ||
                !(OwnerMatches(item.OwnerSid) || (item.OwnerSid == "service" && item.CommandKind is nameof(ReleaseFanControlCommand) or "EndClientControlSession"))))
            return null;

        var fanScope = new FanEcRecoveryScope(session.ServiceSessionId, session.Handle.HardwareEpoch, session.Handle.SessionId, session.OwnerSid, session.Identity);
        bool clearFanEcRecovery = false;
        if (saved.FanEcRecovery?.Scope.ClientSessionId == session.Handle.SessionId)
        {
            if (saved.FanEcRecovery.Scope != fanScope) return null;
            clearFanEcRecovery = true;
        }
        bool clearFanFirmwareRecovery = false;
        bool verifyIncompleteFirmware = false;
        if (saved.FanFirmwareRecovery?.Scope.ClientSessionId == session.Handle.SessionId)
        {
            if (saved.FanFirmwareRecovery.Scope != fanScope || saved.FanFirmwareRecovery.Observed != saved.FanFirmwareRecovery.Target)
                return null;
            verifyIncompleteFirmware = !ControlExecutionJournal.FanFirmwareComplete(saved.FanFirmwareRecovery);
            clearFanFirmwareRecovery = verifyIncompleteFirmware;
        }

        var live = await ReadControlBaselineForExecutionAsync(token, true);
        if (verifyIncompleteFirmware && live.StrongCooling != (saved.FanFirmwareRecovery!.Target == 1))
            return null;

        var recoveryStore = new AtomicJsonStore(journal.RootDirectory, "client-session-recovery.json");
        var latestPlan = await recoveryStore.ReadAsync<ExitPlan>(token);
        var latestSession = await store.ReadAsync(token);
        if (!fresh() || readSystemBootTime is null || await readSystemBootTime(token) != boot ||
            latestSession is null || latestSession.Phase != ClientControlSessionPhase.Closing ||
            !ClientControlSessionStore.SameCapture(session, latestSession) ||
            !JsonElement.DeepEquals(JsonSerializer.SerializeToElement(plan), JsonSerializer.SerializeToElement(latestPlan)) ||
            !PriorProcessMatches(session, probe.Observe(session.ProcessId, session.ProcessCreationFileTimeUtc), explicitClose))
            return null;

        clientSessions ??= store;
        if (plan.Steps.Any(step => step.Status == "Conflict" &&
                (IsUntouchedLightingStep(step, null) || string.Equals(step.Key, "fan", StringComparison.Ordinal))))
        {
            var settledPlan = plan with
            {
                Steps = plan.Steps.Select(step =>
                    step.Status == "Conflict" &&
                    (IsUntouchedLightingStep(step, null) || string.Equals(step.Key, "fan", StringComparison.Ordinal))
                        ? step with { Status = "Verified" }
                        : step).ToArray()
            };
            await recoveryStore.WriteAsync(settledPlan, token);
        }

        var released = saved with
        {
            Current = current with
            {
                Fields = [],
                Pages = [],
                NativeModeApplyState = live.PerformanceMode is not null ? ApplyState.Confirmed : current.NativeModeApplyState,
                NativeMode = live.PerformanceMode ?? current.NativeMode,
                NativeModeOwnerClientSessionId = null,
                WindowsScopeSessionId = null,
                PendingStep = null,
                CpuWriteBatch = null,
                WindowsWriteProofHash = null
            },
            RecoveryScope = new(session.ServiceSessionId, new(), null, 0, null),
            Unresolved = [],
            FanEcRecovery = clearFanEcRecovery ? null : saved.FanEcRecovery,
            FanFirmwareRecovery = clearFanFirmwareRecovery ? null : saved.FanFirmwareRecovery
        };
        await journal.ReleaseRetainedSessionAsync(saved, released, token);
        ownedFields.Clear();
        lastSubmittedModeClientSessionId = null;
        lastSubmittedMode = null;
        fanOwner = null;
        fanOwnerClientSessionId = null;
        windowsScopeSessionId = null;
        turboBranches.Clear();
        Volatile.Write(ref controlExecutionState, released.Current!);
        Interlocked.Exchange(ref clientSessionClosing, 1);
        var completed = await store.WriteAsync(session with { Phase = ClientControlSessionPhase.Completed }, token, requireExisting: true);
        Volatile.Write(ref activeClientSession, completed);
        return SessionCaptured(operationId, completed.Handle, false) with
        {
            Mutation = HardwareMutation.NoMutation
        };
    }
}
