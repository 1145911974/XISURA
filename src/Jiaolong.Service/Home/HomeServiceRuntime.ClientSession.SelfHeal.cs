using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Errors;
using Jiaolong.Contracts.Models;
using Jiaolong.Service.Ipc;
using Jiaolong.Service.Storage;

namespace Jiaolong.Service.Home;

public sealed partial class HomeServiceRuntime
{
    public Task<CommandResult> ResetClientSessionForSelfHealAsync(
        Guid operationId,
        ClientIdentity client,
        CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (!ClientIdentityVerifier.IsAuthorized(client) ||
            string.IsNullOrWhiteSpace(client.UserSid) ||
            client.ProcessId <= 0 ||
            client.ProcessCreationFileTimeUtc <= 0 ||
            client.ProcessCreationFileTimeUtc > DateTime.UtcNow.ToFileTimeUtc())
            return Task.FromResult(SessionRefused(operationId, ErrorCode.UnauthorizedClient));
        if (operationId == Guid.Empty)
            return Task.FromResult(SessionRefused(operationId, ErrorCode.ValidationFailed));

        return Execution.WithHardwareGateAsync(async () =>
        {
            // Refuse hijacking an active session owned by a DIFFERENT live client process in the SAME service epoch.
            ClientControlSessionSnapshot? prior = Volatile.Read(ref activeClientSession);
            if (prior is null && journal is not null)
            {
                try
                {
                    prior = await new ClientControlSessionStore(journal.RootDirectory).ReadAsync(token);
                }
                catch
                {
                    // Corrupt/unreadable session capture must never block self-heal.
                    prior = null;
                }
            }

            if (prior is { Phase: ClientControlSessionPhase.Active } &&
                prior.ServiceSessionId == SessionId &&
                (prior.ProcessId != client.ProcessId || prior.ProcessCreationFileTimeUtc != client.ProcessCreationFileTimeUtc) &&
                sessionProcessProbe.Observe(prior.ProcessId, prior.ProcessCreationFileTimeUtc) == ClientProcessState.Running)
            {
                return SessionRefused(operationId, ErrorCode.ConflictDetected);
            }

            // Stop orphaned software animation/fan loops without performing risky blind hardware writes.
            try { await provider.StopClientLightingDynamicsAsync(token); } catch { }
            try { await provider.StopClientFanDynamicsAsync(token); } catch { }

            if (provider is AdaptiveAutomationHardwareProvider adaptive)
            {
                try { await adaptive.ClearRetainedLegacyRecoveryAsync(token); } catch { }
            }

            string? archivePath = null;
            if (journal is not null)
            {
                archivePath = await journal.ArchiveAndResetForSelfHealAsync($"selfHeal:pid={client.ProcessId}", token);
            }
            else if (clientSessions is not null)
            {
                var fallbackStore = new AtomicJsonStore(MachinePaths.BaseDirectory, "client-control-session.json");
                try
                {
                    if (File.Exists(fallbackStore.FilePath)) File.Delete(fallbackStore.FilePath);
                }
                catch { }
            }

            ownedFields.Clear();
            lastSubmittedModeClientSessionId = null;
            lastSubmittedMode = null;
            fanOwner = null;
            fanOwnerClientSessionId = null;
            windowsScopeSessionId = null;
            turboBranches.Clear();
            recoveryAttachment = null;
            Volatile.Write(ref activeClientSession, null);
            Volatile.Write(ref controlExecutionState, null);
            Interlocked.Exchange(ref clientSessionClosing, 0);

            if (!IsSuspended && State.SupportState != DeviceSupportState.Ready)
            {
                try { await ReinitializeAsync(token); } catch { }
            }

            await WriteDiagnosticSafelyAsync(new Jiaolong.Diagnostics.DiagnosticEvent
            {
                TimestampUtc = DateTimeOffset.UtcNow,
                EventName = Jiaolong.Diagnostics.DiagnosticEventNames.ClientSessionSelfHealed,
                OperationId = operationId,
                CorrelationId = SessionId,
                ServiceVersion = typeof(HomeServiceRuntime).Assembly.GetName().Version?.ToString(),
                Fields = new Dictionary<string, string>
                {
                    ["clientPid"] = client.ProcessId.ToString(),
                    ["archived"] = archivePath is not null ? Path.GetFileName(archivePath) : "none"
                }
            }, token);

            return await CaptureClientSessionAsync(operationId, client, token);
        }, token);
    }
}
