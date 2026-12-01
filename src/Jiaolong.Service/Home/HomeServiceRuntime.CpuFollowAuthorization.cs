using System.Text.Json;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Errors;
using Jiaolong.Contracts.Models;

namespace Jiaolong.Service.Home;

internal sealed record CpuFollowAuthorization(string OwnerSid, Guid ServiceSessionId, Guid ClientSessionId,
    long HardwareEpoch, long ConfigurationRevision, PresetSubmissionReference[] Bindings);

public sealed partial class HomeServiceRuntime
{
    private CpuFollowAuthorization? cpuFollowAuthorization;
    private readonly Dictionary<(Guid ClientSessionId, long HardwareEpoch), (CpuFollowActivationStore Activations, CpuFollowFieldAttemptStore Attempts)> cpuFollowStores = [];

    private (CpuFollowActivationStore Activations, CpuFollowFieldAttemptStore Attempts) CpuFollowStores(ClientControlSessionSnapshot session)
    {
        if (journal is null) throw new InvalidOperationException("CPU follow requires a durable journal.");
        var scope = (session.Handle.SessionId, Execution.HardwareEpoch);
        if (cpuFollowStores.TryGetValue(scope, out var stores)) return stores;
        // Each session and hardware epoch owns its evidence; later scopes retain prior Pending records.
        string root = Path.Combine(journal.RootDirectory, "cpu-follow", SessionId.ToString("N"), session.Handle.SessionId.ToString("N"),
            scope.HardwareEpoch.ToString(System.Globalization.CultureInfo.InvariantCulture));
        stores = (new(root, SessionId), new(root, SessionId));
        cpuFollowStores.Add(scope, stores);
        return stores;
    }

    internal Task<(CpuFollowTargetIntent Intent, CpuFollowActivation Activation)?> PrepareCpuFollowTargetAsync(
        string owner, long revision, PresetKey target, CancellationToken token) =>
        Execution.WithHardwareGateAsync<(CpuFollowTargetIntent Intent, CpuFollowActivation Activation)?>(async () =>
    {
        if (provider is not AdaptiveAutomationHardwareProvider adaptive || journal is null || !CanRunClientAutomation(owner)) return null;
        var session = Volatile.Read(ref activeClientSession);
        if (session is null) return null;
        var intent = await adaptive.SelectCpuFollowTargetAsync(owner, revision, target, token);
        if (intent is null) return null;
        var stores = CpuFollowStores(session);
        var activation = await adaptive.WithCpuFollowSelectionAsync(intent, async () =>
        {
            if (!CanRunClientAutomation(owner) || !ReferenceEquals(session, Volatile.Read(ref activeClientSession))) return null;
            var previous = await stores.Activations.ReadCurrentAsync(session.Handle.SessionId, Execution.HardwareEpoch, token);
            // Bootstrap only before any activation exists. Missing attempts after activation are not recoverable evidence.
            if (previous is null) await stores.Attempts.InitializeAsync(session.Handle.SessionId, Execution.HardwareEpoch, token);
            var selection = intent.PerformanceSelection;
            return await stores.Activations.GetOrCreateAsync(session.Handle.SessionId, Execution.HardwareEpoch, target,
                selection is { Follow: true } ? selection.Key : null, selection is { Follow: true } ? selection.Revision : null, revision, token);
        }, token);
        return activation is null ? null : ((CpuFollowTargetIntent Intent, CpuFollowActivation Activation)?)(intent, activation);
    }, token);

    internal Task<CpuFollowFieldAttempt?> ReadCpuFollowAttemptAsync(CpuFollowActivation activation,
        PresetSubmissionReference reference, CancellationToken token) => Execution.WithHardwareGateAsync(async () =>
    {
        var session = Volatile.Read(ref activeClientSession);
        if (session is null || !CanRunClientAutomation(session.OwnerSid) || activation.ServiceSessionId != SessionId ||
            activation.ClientSessionId != session.Handle.SessionId || activation.HardwareEpoch != Execution.HardwareEpoch)
            throw new InvalidDataException("cpuFollowAttemptScopeChanged");
        var stores = CpuFollowStores(session);
        if (await stores.Activations.ReadCurrentAsync(session.Handle.SessionId, Execution.HardwareEpoch, token) != activation)
            throw new InvalidDataException("cpuFollowAttemptActivationChanged");
        return await stores.Attempts.ReadAttemptAsync(activation, reference, token);
    }, token);

    // Hardware and configuration gates are held. This callback never re-enters the coordinator or configuration store.
    private async Task<CommandResult> DispatchCpuFollowAttemptAsync(HardwareCommand command, CpuFollowActivation activation,
        PresetSubmissionReference reference, Func<Task<CommandResult>> dispatch, CancellationToken token)
    {
        var admission = Execution.CurrentAdmission;
        var session = Volatile.Read(ref activeClientSession);
        if (admission is not { Automatic: true } || session is null ||
            !IsCpuFollowScopeCurrent(admission.Owner, reference, cpuFollowAuthorization?.ConfigurationRevision ?? -1) ||
            activation.ServiceSessionId != SessionId || activation.ClientSessionId != session.Handle.SessionId ||
            activation.HardwareEpoch != Execution.HardwareEpoch || activation.TargetPresetKey != reference.Key || activation.TargetRevision != reference.Revision)
            return Rejected(command, ErrorCode.CancelledBeforeApply) with { Mutation = HardwareMutation.NoMutation };
        var stores = CpuFollowStores(session);
        if (await stores.Activations.ReadCurrentAsync(session.Handle.SessionId, Execution.HardwareEpoch, token) != activation)
            return Rejected(command, ErrorCode.CancelledBeforeApply) with { Mutation = HardwareMutation.NoMutation };
        var reservation = await stores.Attempts.ReserveAsync(activation, reference, command.OperationId, token);
        if (!reservation.Created)
            return Rejected(command, ErrorCode.CommandInProgress) with { Mutation = HardwareMutation.NoMutation };
        CommandResult result;
        try
        {
            token.ThrowIfCancellationRequested();
            result = IsCpuFollowScopeCurrent(admission.Owner, reference, cpuFollowAuthorization?.ConfigurationRevision ?? -1)
                ? await dispatch() : Rejected(command, ErrorCode.CancelledBeforeApply) with { Mutation = HardwareMutation.NoMutation };
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            result = Rejected(command, ErrorCode.HardwareWriteFailed) with { Mutation = HardwareMutation.Unknown };
        }
        var state = result.Mutation == HardwareMutation.NoMutation ? CpuFollowFieldAttemptState.NoMutation :
            result is { State: CommandState.Applied, Error: null }
                ? CpuFollowFieldAttemptState.SubmittedUnverified : CpuFollowFieldAttemptState.Unknown;
        try { await stores.Attempts.RecordOutcomeAsync(activation, reference, command.OperationId, state, CancellationToken.None); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException or JsonException)
        { return Rejected(command, ErrorCode.HardwareWriteFailed) with { Mutation = HardwareMutation.Unknown }; }
        return result;
    }

    private bool IsCpuFollowScopeCurrent(string owner, PresetSubmissionReference? binding, long revision)
    {
        var authorization = Volatile.Read(ref cpuFollowAuthorization);
        var session = Volatile.Read(ref activeClientSession);
        return binding is not null && authorization is not null && session is not null &&
            Volatile.Read(ref clientSessionClosing) == 0 && session.Phase == ClientControlSessionPhase.Active &&
            SessionEpochMatches(session) && authorization.OwnerSid == owner && session.OwnerSid == owner &&
            authorization.ServiceSessionId == SessionId && authorization.ClientSessionId == session.Handle.SessionId &&
            authorization.HardwareEpoch == Execution.HardwareEpoch && authorization.ConfigurationRevision == revision &&
            authorization.Bindings.Contains(binding);
    }

    private async Task<(bool Authorized, long? ConfigurationRevision)> AuthorizeCpuSubmissionAsync(HardwareCommand command, PresetSubmissionReference? reference,
        bool riskConfirmed, CancellationToken token)
    {
        var admission = Execution.CurrentAdmission;
        var session = Volatile.Read(ref activeClientSession);
        if (admission is null || session is null || !riskConfirmed ||
            ValidateClientSessionCommand(command, admission.ClientIdentity, admission.Owner) is not null) return (false, null);
        if (!admission.Automatic)
            return (admission.ClientIdentity is not null && command.ClientSessionId == session.Handle.SessionId &&
                MatchesPublishedCpuPreset(reference, admission.Owner), null);
        if (reference is null || provider is not AdaptiveAutomationHardwareProvider adaptive) return (false, null);
        var revision = await adaptive.ReadAutomaticConfigurationRevisionAsync(command.OperationId, token);
        bool authorized = revision is long current && await HasCpuFollowAuthorizationAsync(admission.Owner, current, reference, token) &&
            MatchesPublishedCpuPreset(reference, AutomaticCatalogOwner(admission.Owner));
        return (authorized, authorized ? revision : null);
    }

    internal async Task<bool> HasCpuFollowAuthorizationAsync(string owner, long configurationRevision,
        PresetSubmissionReference binding, CancellationToken token)
    {
        var authorization = Volatile.Read(ref cpuFollowAuthorization);
        var session = Volatile.Read(ref activeClientSession);
        if (authorization is null || session is null || Volatile.Read(ref clientSessionClosing) != 0 ||
            session.Phase != ClientControlSessionPhase.Active || !SessionEpochMatches(session) ||
            authorization.OwnerSid != owner || session.OwnerSid != owner || authorization.ServiceSessionId != SessionId ||
            authorization.ClientSessionId != session.Handle.SessionId || authorization.HardwareEpoch != Execution.HardwareEpoch ||
            authorization.ConfigurationRevision != configurationRevision || !authorization.Bindings.Contains(binding)) return false;
        return provider is AdaptiveAutomationHardwareProvider adaptive &&
            await adaptive.MatchesCpuFollowAuthorizationAsync(owner, configurationRevision, [binding], token) &&
            ReferenceEquals(authorization, Volatile.Read(ref cpuFollowAuthorization)) &&
            ReferenceEquals(session, Volatile.Read(ref activeClientSession)) && Volatile.Read(ref clientSessionClosing) == 0 &&
            SessionEpochMatches(session);
    }

    private async Task<CommandResult> AuthorizeCpuPresetFollowAsync(AuthorizeCpuPresetFollowCommand command, CancellationToken token)
    {
        var admission = Execution.CurrentAdmission;
        var session = Volatile.Read(ref activeClientSession);
        if (admission is null || admission.Automatic || admission.ClientIdentity is null || session is null ||
            command.ClientSessionId != session.Handle.SessionId ||
            ValidateClientSessionCommand(command, admission.ClientIdentity, admission.Owner) is not null)
            return Rejected(command, ErrorCode.UnauthorizedClient);
        if (CommandValidation.Validate(command) is not null) return Rejected(command, ErrorCode.ValidationFailed);
        if (provider is not AdaptiveAutomationHardwareProvider adaptive ||
            !await adaptive.MatchesCpuFollowAuthorizationAsync(admission.Owner, command.ConfigurationRevision, command.Bindings, token) ||
            ValidateClientSessionCommand(command, admission.ClientIdentity, admission.Owner) is not null)
            return Rejected(command, ErrorCode.CancelledBeforeApply);
        token.ThrowIfCancellationRequested();
        Volatile.Write(ref cpuFollowAuthorization, new(admission.Owner, SessionId, session.Handle.SessionId,
            Execution.HardwareEpoch, command.ConfigurationRevision, command.Bindings.ToArray()));
        return new(command.OperationId, CommandState.Applied, null, RequiredUserAction.None, null, false)
            { Mutation = HardwareMutation.NoMutation };
    }
}
