using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Errors;
using Jiaolong.Contracts.Models;
using Jiaolong.Service.Ipc;
using Jiaolong.Service.Storage;
using System.Text.Json;

namespace Jiaolong.Service.Home;

public sealed partial class HomeServiceRuntime
{
    private sealed record RecoveryAttachment(Guid Id, ClientIdentity Client, ClientControlSessionSnapshot Original,
        long CurrentEpoch, long Lifecycle);
    private RecoveryAttachment? recoveryAttachment;

    public Task<CommandResult> GetClientSessionRecoveryOfferAsync(Guid operationId, ClientIdentity client, CancellationToken token) =>
        Execution.WithHardwareGateAsync(async () =>
        {
            if (operationId == Guid.Empty) return SessionRefused(operationId, ErrorCode.ValidationFailed);
            if (!ValidRecoveryClient(client)) return SessionRefused(operationId, ErrorCode.UnauthorizedClient);
            try
            {
                if (journal is null || IsSuspended) return SessionRefused(operationId, ErrorCode.ConflictDetected);
                long epoch = Execution.HardwareEpoch, lifecycle = powerLifecycle.Version;
                var disk = await new ClientControlSessionStore(journal.RootDirectory).ReadAsync(token);
                if (disk is not { Phase: ClientControlSessionPhase.Closing } || disk.OwnerSid != client.UserSid)
                    return SessionRefused(operationId, ErrorCode.ConflictDetected);
                var original = await ReadAttachableSessionAsync(client, disk.Handle.SessionId, token);
                if (original is null || !ClientControlSessionStore.SameCapture(disk, original) ||
                    IsSuspended || epoch != Execution.HardwareEpoch || lifecycle != powerLifecycle.Version)
                    return SessionRefused(operationId, ErrorCode.ConflictDetected);
                return SessionCaptured(operationId, original.Handle, false) with { SubmissionStatus = "RecoveryAvailable" };
            }
            catch (OperationCanceledException) { return SessionRefused(operationId, ErrorCode.CancelledBeforeApply); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
            { return SessionRefused(operationId, ErrorCode.ConflictDetected); }
        }, token);

    private sealed class AttachedProcessProbe(ClientControlSessionSnapshot original, IClientProcessProbe inner, Func<bool> valid) : IClientProcessProbe
    {
        public ClientProcessState Observe(int processId, long creationFileTimeUtc) =>
            valid() && processId == original.ProcessId && creationFileTimeUtc == original.ProcessCreationFileTimeUtc
                ? inner.Observe(processId, creationFileTimeUtc) : ClientProcessState.Unknown;
    }

    public Task<CommandResult> AttachClientSessionRecoveryAsync(Guid operationId, Guid sessionId,
        ClientIdentity client, CancellationToken token) => Execution.WithHardwareGateAsync(async () =>
    {
        if (operationId == Guid.Empty || sessionId == Guid.Empty) return SessionRefused(operationId, ErrorCode.ValidationFailed);
        if (!ValidRecoveryClient(client)) return SessionRefused(operationId, ErrorCode.UnauthorizedClient);
        try
        {
            long epoch = Execution.HardwareEpoch, lifecycle = powerLifecycle.Version;
            var original = await ReadAttachableSessionAsync(client, sessionId, token);
            if (original is null || IsSuspended || epoch != Execution.HardwareEpoch || lifecycle != powerLifecycle.Version)
                return SessionRefused(operationId, ErrorCode.ConflictDetected);
            var attachment = new RecoveryAttachment(Guid.NewGuid(), client, original, epoch, lifecycle);
            recoveryAttachment = attachment;
            return SessionCaptured(operationId, original.Handle, false) with
            {
                SubmissionStatus = "RecoveryAttachmentReadOnly",
                RecoveryAttachment = new(attachment.Id, original.Handle)
            };
        }
        catch (OperationCanceledException) { return SessionRefused(operationId, ErrorCode.CancelledBeforeApply); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
        { return SessionRefused(operationId, ErrorCode.ConflictDetected); }
    }, token);

    // Explicit recovery only. No attachment is ever accepted by ordinary command/session authentication.
    public async Task<CommandResult> ContinueAttachedClientSessionRecoveryAsync(Guid operationId, Guid attachmentId,
        ClientIdentity client, CancellationToken token)
    {
        RecoveryAttachment? selected = null;
        var validated = await Execution.WithHardwareGateAsync(async () =>
        {
            var attachment = recoveryAttachment;
            if (operationId == Guid.Empty || attachmentId == Guid.Empty || !ValidRecoveryClient(client) || attachment is null ||
                attachment.Id != attachmentId || attachment.Client.ConnectionId != client.ConnectionId ||
                attachment.Client.UserSid != client.UserSid || attachment.Client.SessionId != client.SessionId ||
                attachment.Client.ProcessId != client.ProcessId || attachment.Client.ProcessCreationFileTimeUtc != client.ProcessCreationFileTimeUtc ||
                attachment.CurrentEpoch != Execution.HardwareEpoch || attachment.Lifecycle != powerLifecycle.Version || IsSuspended)
                return false;
            try
            {
                var original = await ReadAttachableSessionAsync(client, attachment.Original.Handle.SessionId, token);
                if (original is null || original.Phase != attachment.Original.Phase ||
                    !ClientControlSessionStore.SameCapture(original, attachment.Original)) return false;
                selected = attachment;
                return true;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
            { return false; }
        }, token);
        if (!validated) return SessionRefused(operationId, ErrorCode.UnauthorizedClient);
        // Existing recovery rechecks process, original capture, boot, power continuity and ownership before each write.
        var bound = selected!;
        return await RecoverExitedClientSessionAsync(new AttachedProcessProbe(bound.Original, sessionProcessProbe,
            () => ReferenceEquals(recoveryAttachment, bound) && !IsSuspended &&
                bound.CurrentEpoch == Execution.HardwareEpoch && bound.Lifecycle == powerLifecycle.Version), token)
            ?? SessionRefused(operationId, ErrorCode.ConflictDetected);
    }

    private static bool ValidRecoveryClient(ClientIdentity client) => ClientIdentityVerifier.IsAuthorized(client) &&
        !string.IsNullOrWhiteSpace(client.UserSid) && client.ConnectionId != Guid.Empty && client.ProcessId > 0 &&
        client.ProcessCreationFileTimeUtc > 0 && client.ProcessCreationFileTimeUtc <= DateTime.UtcNow.ToFileTimeUtc();

    private async Task<ClientControlSessionSnapshot?> ReadAttachableSessionAsync(ClientIdentity client, Guid sessionId, CancellationToken token)
    {
        if (journal is null || IsSuspended) return null;
        var original = await new ClientControlSessionStore(journal.RootDirectory).ReadAsync(token);
        if (original is not { Phase: ClientControlSessionPhase.Closing } || original.Handle.SessionId != sessionId ||
            original.OwnerSid != client.UserSid || sessionProcessProbe.Observe(original.ProcessId, original.ProcessCreationFileTimeUtc) != ClientProcessState.Exited)
            return null;
        var cached = Volatile.Read(ref activeClientSession);
        if (cached is not null && (!ClientControlSessionStore.SameCapture(cached, original) || cached.Phase != original.Phase)) return null;
        var current = await GetStateAsync(token);
        if (original.Identity != current.Identity || await provider.ReadDeviceRecoveryKeyAsync(original.Identity, token) != original.Handle.DeviceKey)
            return null;
        var saved = await journal.ReadAsync(token);
        if (!PriorScopeMatches(original, saved) || !SamePriorJournal(saved, await new ControlExecutionJournal(journal.RootDirectory).ReadAsync(token)))
            return null;
        var final = await new ClientControlSessionStore(journal.RootDirectory).ReadAsync(token);
        return final is not null && final.Phase == original.Phase && ClientControlSessionStore.SameCapture(final, original) &&
            sessionProcessProbe.Observe(original.ProcessId, original.ProcessCreationFileTimeUtc) == ClientProcessState.Exited ? original : null;
    }
}
