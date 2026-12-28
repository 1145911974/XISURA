using System.Text.Json;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Errors;
using Jiaolong.Contracts.Models;
using Jiaolong.Hardware.Abstractions.Compatibility;
using Microsoft.Extensions.Logging;

namespace Jiaolong.Service.Home;

public sealed partial class WindowsHomeHardwareProvider
{
    private CapabilityDescriptor ReadGpuVoltageLockCapability(CancellationToken token)
    {
        CapabilityDescriptor Unavailable(string reason) => new("gpuVoltageLock", CapabilityState.Unavailable, reason);
        if (controlJournal is null || compatibilityDecision?.Mode != CompatibilityMode.Writable || !IsVerifiedGpuVfDevice())
            return Unavailable("gpuVoltageLockDeviceOrJournalUnavailable");
        if (BackgroundWorkPaused || gpuVfRecoveryRequired || gpuMemoryRecoveryRequired || gpuCoreRecoveryRequired || gpuVoltageBoostRecoveryRequired)
            return Unavailable("gpuVoltageLockRecoveryRequired");
        try
        {
            var saved = new ControlExecutionJournal(controlJournal.RootDirectory).ReadAsync(token).GetAwaiter().GetResult();
            if (saved.Unresolved.Length != 0 || saved.AppliedGpuVoltageBoost is not null)
                return Unavailable("gpuVoltageLockPriorOperationRequiresExit");
            using var api = CreateGpuVfInterop();
            var gpu = api.OpenSinglePhysicalGpu();
            var adapter = api.ReadAdapterIdentity(gpu);
            _ = api.ReadVoltageLockV1(gpu);
            if (!ControlExecutionJournal.ValidGpuAdapter(adapter) || api.ReadAdapterIdentity(gpu) != adapter)
                return Unavailable("gpuVoltageLockAdapterChanged");
            return new("gpuVoltageLock", CapabilityState.Available, "gpuVoltageLockUnverified");
        }
        catch (Exception error) when (error is not OperationCanceledException and not OutOfMemoryException)
        {
            logger?.LogDebug(error, "GPU voltage lock capability read unavailable");
            return Unavailable("gpuVoltageLockReadFailed");
        }
    }

    public Task<CommandResult> PromotePendingGpuVoltageLockAsync(Guid id, Guid clientSessionId, CancellationToken token)
    {
        lock (commandGate)
        lock (gate)
        {
            try
            {
                var operation = controlJournal?.CurrentGpuOperation ?? throw new IOException("gpuRecoveryAdmissionMissing");
                if (operation.OperationId != id) throw new InvalidDataException("gpuVoltageLockRecoveryAdmissionMismatch");
                var recovery = controlJournal!.ReadGpuVoltageLockAsync(operation, token).GetAwaiter().GetResult();
                var fresh = CaptureBoostLifecycle();
                using var api = CreateGpuVfInterop();
                var gpu = api.OpenSinglePhysicalGpu();
                void VerifyTarget()
                {
                    VerifyGpuVoltageLockScope(api, gpu, operation, recovery, token, fresh);
                    if (!api.ReadVoltageLockV1(gpu).Raw.SequenceEqual(recovery.Target))
                        throw new InvalidDataException("gpuVoltageLockTargetMismatch");
                    VerifyGpuVoltageLockScope(api, gpu, operation, recovery, token, fresh);
                }
                controlJournal.PromotePendingGpuVoltageLockAppliedAsync(operation, clientSessionId, VerifyTarget, token).GetAwaiter().GetResult();
                InvalidateControlsReadCache();
                return Task.FromResult(new CommandResult(id, CommandState.Applied, null, RequiredUserAction.None, null, false)
                    { Mutation = HardwareMutation.Changed, RestorationStatus = "GpuVoltageLockExitDecisionPending" });
            }
            catch (Exception error)
            {
                return Task.FromResult(new CommandResult(id, CommandState.RecoveryRequired, null, RequiredUserAction.None,
                    ServiceError.Create(ErrorCode.RollbackFailed, id, false) with
                    { Details = new() { ["reason"] = error.Message } }, false) { Mutation = HardwareMutation.Unknown });
            }
        }
    }

    public Task<bool> VerifyAppliedGpuVoltageLockTargetAsync(UnresolvedControlOperation expected, CancellationToken token)
    {
        lock (commandGate)
        lock (gate)
        {
            try
            {
                var operation = controlJournal?.CurrentGpuOperation ?? throw new IOException("gpuRecoveryAdmissionMissing");
                var recovery = expected.GpuVoltageLock ?? throw new InvalidDataException("gpuVoltageLockRecoveryMissing");
                if (operation.OperationId != expected.OperationId || operation.SessionId != recovery.SessionId ||
                    operation.HardwareEpoch != recovery.HardwareEpoch || operation.OwnerSid != recovery.OwnerSid || identity != recovery.Identity)
                    return Task.FromResult(false);
                var fresh = CaptureBoostRecoveryScope(token);
                var saved = new ControlExecutionJournal(controlJournal!.RootDirectory).ReadAsync(token).GetAwaiter().GetResult();
                if (saved.AppliedGpuVoltageLock is { } applied)
                {
                    if (!JsonElement.DeepEquals(JsonSerializer.SerializeToElement(applied), JsonSerializer.SerializeToElement(expected)))
                        return Task.FromResult(false);
                }
                else
                {
                    var path = Path.Combine(controlJournal.RootDirectory, "client-session-recovery.json");
                    using var plan = JsonDocument.Parse(File.ReadAllText(path));
                    var root = plan.RootElement;
                    if (!root.GetProperty("keepChanges").GetBoolean() || root.GetProperty("sessionId").GetGuid() != recovery.ClientSessionId ||
                        !JsonElement.DeepEquals(root.GetProperty("retainedJournal").GetProperty("appliedGpuVoltageLock"),
                            JsonSerializer.SerializeToElement(expected, new JsonSerializerOptions(JsonSerializerDefaults.Web)))) return Task.FromResult(false);
                }
                fresh();
                using var api = CreateGpuVfInterop();
                var gpu = api.OpenSinglePhysicalGpu();
                bool matches = api.ReadAdapterIdentity(gpu) == recovery.Adapter && api.ReadVoltageLockV1(gpu).Raw.SequenceEqual(recovery.Target) &&
                    api.ReadAdapterIdentity(gpu) == recovery.Adapter;
                fresh();
                return Task.FromResult(matches);
            }
            catch (Exception error) when (error is not OutOfMemoryException) { return Task.FromResult(false); }
        }
    }

    private CommandResult ExecuteGpuVoltageLockLocked(SetGpuVoltageLockCommand command, CancellationToken token)
    {
        if (controlJournal is null || command.ClientSessionId is not { } client || client == Guid.Empty)
            return GpuZeroWriteRejected(command, ErrorCode.CapabilityUnavailable, "gpuVoltageLockSessionRequired");
        if (ValidateGpuTuning(command, token) is { } rejected) return rejected;
        NvapiVfInterop? transport = null;
        bool recorded = false;
        try
        {
            var fresh = CaptureBoostLifecycle();
            var operation = controlJournal.CurrentGpuOperation ?? throw new IOException("gpuRecoveryAdmissionMissing");
            using var api = transport = CreateGpuVfInterop();
            var gpu = api.OpenSinglePhysicalGpu();
            var adapter = api.ReadAdapterIdentity(gpu);
            var original = api.ReadVoltageLockV1(gpu);
            var target = NvapiVfInterop.CreateVoltageLockV1Target(original, checked((uint)command.Millivolts * 1000));
            if (original.Raw.SequenceEqual(target.Raw))
                return new(command.OperationId, CommandState.Applied, null, RequiredUserAction.None, null, false)
                { Mutation = HardwareMutation.NoMutation };
            var recovery = new GpuVoltageLockRecovery(operation.SessionId, client, operation.HardwareEpoch,
                operation.OwnerSid, command.OperationId, identity, adapter, command.Millivolts, original.Raw, target.Raw);
            EnsureGpuTuningConditions(token);
            controlJournal.RecordGpuVoltageLockAsync(operation, recovery, token).GetAwaiter().GetResult();
            recorded = true;
            recovery = controlJournal.ReadGpuVoltageLockAsync(operation, token).GetAwaiter().GetResult();
            VerifyGpuVoltageLockScope(api, gpu, operation, recovery, token, fresh);
            api.WriteVoltageLockV1(gpu, original, target);
            VerifyGpuVoltageLockScope(api, gpu, operation, recovery, token, fresh);
            return new(command.OperationId, CommandState.Applied, null, RequiredUserAction.None, null, false)
            { Mutation = HardwareMutation.Changed, RestorationStatus = "GpuVoltageLockExitDecisionPending" };
        }
        catch (Exception error)
        {
            if (!recorded && transport?.WriteAttempted != true)
                return GpuZeroWriteRejected(command, ErrorCode.HardwareReadFailed, error.Message);
            var restored = recorded ? RollbackFailedGpuVoltageLockAsync(command.OperationId, CancellationToken.None).GetAwaiter().GetResult() : null;
            bool rollbackVerified = restored is { State: CommandState.Applied, Error: null };
            return new(command.OperationId, rollbackVerified ? CommandState.RolledBack : CommandState.RecoveryRequired, null, RequiredUserAction.None,
                ServiceError.Create(rollbackVerified ? ErrorCode.HardwareWriteFailed : ErrorCode.RollbackFailed, command.OperationId, false) with
                { Details = new() { ["reason"] = error.Message, ["restore"] = restored?.RestorationStatus ?? "Unverified" } }, false)
                { Mutation = rollbackVerified || transport?.WriteAttempted != true ? HardwareMutation.NoMutation : HardwareMutation.Unknown,
                    RestorationStatus = restored?.RestorationStatus };
        }
    }

    public Task<CommandResult> RollbackFailedGpuVoltageLockAsync(Guid operationId, CancellationToken token)
    {
        lock (commandGate)
        lock (gate)
        {
            try
            {
                ThrowIfDisposed();
                var operation = controlJournal?.CurrentGpuOperation ?? throw new IOException("gpuRecoveryAdmissionMissing");
                if (operation.OperationId != operationId) throw new InvalidDataException("gpuVoltageLockRecoveryAdmissionMismatch");
                var fresh = CaptureBoostRecoveryScope(token);
                var recovery = controlJournal!.ReadGpuVoltageLockAsync(operation, token).GetAwaiter().GetResult();
                var expected = new ControlExecutionJournal(controlJournal.RootDirectory).ReadAsync(token).GetAwaiter().GetResult();
                var previous = recovery.PreviousTarget ?? recovery.Original;
                using var api = CreateGpuVfInterop();
                var gpu = api.OpenSinglePhysicalGpu();
                void VerifyScope()
                {
                    fresh();
                    EnsurePendingGpuSafety(token);
                    if (controlJournal.CurrentGpuOperation != operation || identity != recovery.Identity ||
                        api.ReadAdapterIdentity(gpu) != recovery.Adapter ||
                        !JsonElement.DeepEquals(JsonSerializer.SerializeToElement(recovery), JsonSerializer.SerializeToElement(
                            controlJournal.ReadGpuVoltageLockAsync(operation, token).GetAwaiter().GetResult())))
                        throw new InvalidDataException("gpuVoltageLockRecoveryScopeChanged");
                    EnsureGpuWriteAccess(token);
                    fresh();
                }
                VerifyScope();
                var current = api.ReadVoltageLockV1(gpu);
                if (!current.Raw.SequenceEqual(previous))
                {
                    if (!current.Raw.SequenceEqual(recovery.Target)) throw new InvalidDataException("gpuVoltageLockExternalState");
                    VerifyScope();
                    api.WriteVoltageLockV1(gpu, current, new(previous));
                    InvalidateControlsReadCache();
                }
                void VerifyPrevious()
                {
                    VerifyScope();
                    if (!api.ReadVoltageLockV1(gpu).Raw.SequenceEqual(previous))
                        throw new InvalidDataException("gpuVoltageLockRestoreReadbackMismatch");
                    VerifyScope();
                }
                controlJournal.SettleFailedGpuVoltageLockAdjustmentAsync(operation, expected, VerifyPrevious, token).GetAwaiter().GetResult();
                InvalidateControlsReadCache();
                return Task.FromResult(new CommandResult(operationId, CommandState.Applied, null, RequiredUserAction.None, null, false)
                    { RestorationStatus = "GpuVoltageLockPreviousRestored", Mutation = HardwareMutation.NoMutation });
            }
            catch (Exception error)
            {
                return Task.FromResult(new CommandResult(operationId, CommandState.RecoveryRequired, null, RequiredUserAction.None,
                    ServiceError.Create(ErrorCode.RollbackFailed, operationId, false) with
                    { Details = new() { ["reason"] = error.Message } }, false) { Mutation = HardwareMutation.Unknown });
            }
        }
    }

    private void VerifyGpuVoltageLockScope(NvapiVfInterop api, IntPtr gpu, ControlExecutionJournal.GpuOperation operation,
        GpuVoltageLockRecovery recovery, CancellationToken token, Action fresh)
    {
        fresh();
        EnsurePendingGpuSafety(token);
        if (controlJournal?.CurrentGpuOperation != operation || identity != recovery.Identity ||
            api.ReadAdapterIdentity(gpu) != recovery.Adapter ||
            !JsonElement.DeepEquals(JsonSerializer.SerializeToElement(recovery), JsonSerializer.SerializeToElement(
                controlJournal.ReadGpuVoltageLockAsync(operation, token).GetAwaiter().GetResult())))
            throw new InvalidDataException("gpuVoltageLockRecoveryScopeChanged");
        EnsureGpuWriteAccess(token);
        fresh();
    }

    public Task<CommandResult> SettlePendingGpuVoltageLockAsync(Guid operationId, Guid clientSessionId, CancellationToken token)
    {
        lock (commandGate)
        lock (gate)
        {
            try
            {
                ThrowIfDisposed();
                var operation = controlJournal?.CurrentGpuOperation ?? throw new IOException("gpuRecoveryAdmissionMissing");
                if (operation.OperationId != operationId) throw new InvalidDataException("gpuVoltageLockRecoveryAdmissionMismatch");
                var fresh = CaptureBoostRecoveryScope(token);
                var recovery = controlJournal!.ReadGpuVoltageLockForSettlementAsync(operation, token).GetAwaiter().GetResult();
                var expected = new ControlExecutionJournal(controlJournal.RootDirectory).ReadAsync(token).GetAwaiter().GetResult();
                using var api = CreateGpuVfInterop();
                var gpu = api.OpenSinglePhysicalGpu();
                void VerifyOriginal()
                {
                    fresh();
                    EnsurePendingGpuSafety(token);
                    if (controlJournal.CurrentGpuOperation != operation || identity != recovery.Identity ||
                        api.ReadAdapterIdentity(gpu) != recovery.Adapter ||
                        !api.ReadVoltageLockV1(gpu).Raw.SequenceEqual(recovery.Original) ||
                        api.ReadAdapterIdentity(gpu) != recovery.Adapter)
                        throw new InvalidDataException("gpuVoltageLockRestoreReadbackMismatch");
                    fresh();
                }
                controlJournal.SettleGpuVoltageLockAsync(operation, clientSessionId, expected, VerifyOriginal, token).GetAwaiter().GetResult();
                InvalidateControlsReadCache();
                return Task.FromResult(new CommandResult(operationId, CommandState.Applied, null, RequiredUserAction.None, null, false)
                    { RestorationStatus = "GpuVoltageLockRestored", Mutation = HardwareMutation.NoMutation });
            }
            catch (Exception error)
            {
                return Task.FromResult(new CommandResult(operationId, CommandState.RecoveryRequired, null, RequiredUserAction.None,
                    ServiceError.Create(ErrorCode.RollbackFailed, operationId, false) with
                    { Details = new() { ["reason"] = error.Message } }, false) { Mutation = HardwareMutation.Unknown });
            }
        }
    }

    // This restores hardware only; the journal must remain until a separately verified settlement.
    public Task<CommandResult> RecoverPendingGpuVoltageLockAsync(Guid operationId, CancellationToken token)
    {
        lock (commandGate)
        lock (gate)
        {
            try
            {
                ThrowIfDisposed();
                var operation = controlJournal?.CurrentGpuOperation ?? throw new IOException("gpuRecoveryAdmissionMissing");
                if (operation.OperationId != operationId) throw new InvalidDataException("gpuVoltageLockRecoveryAdmissionMismatch");
                var fresh = CaptureBoostRecoveryScope(token);
                var recovery = controlJournal!.ReadGpuVoltageLockAsync(operation, token).GetAwaiter().GetResult();
                using var api = CreateGpuVfInterop();
                var gpu = api.OpenSinglePhysicalGpu();
                void VerifyScope()
                {
                    fresh();
                    EnsurePendingGpuSafety(token);
                    if (controlJournal.CurrentGpuOperation != operation || identity != recovery.Identity ||
                        api.ReadAdapterIdentity(gpu) != recovery.Adapter ||
                        !JsonElement.DeepEquals(JsonSerializer.SerializeToElement(recovery), JsonSerializer.SerializeToElement(
                            controlJournal.ReadGpuVoltageLockAsync(operation, token).GetAwaiter().GetResult())))
                        throw new InvalidDataException("gpuVoltageLockRecoveryScopeChanged");
                    EnsureGpuWriteAccess(token);
                    fresh();
                }
                VerifyScope();
                var current = api.ReadVoltageLockV1(gpu);
                if (!current.Raw.SequenceEqual(recovery.Original))
                {
                    if (!current.Raw.SequenceEqual(recovery.Target) &&
                        (recovery.PreviousTarget is null || !current.Raw.SequenceEqual(recovery.PreviousTarget)))
                        throw new InvalidDataException("gpuVoltageLockExternalState");
                    VerifyScope();
                    api.WriteVoltageLockV1(gpu, current, new(recovery.Original));
                    InvalidateControlsReadCache();
                }
                VerifyScope();
                if (!api.ReadVoltageLockV1(gpu).Raw.SequenceEqual(recovery.Original))
                    throw new InvalidDataException("gpuVoltageLockRestoreReadbackMismatch");
                VerifyScope();
                return Task.FromResult(new CommandResult(operationId, CommandState.Applied, null, RequiredUserAction.None, null, false)
                    { RestorationStatus = "GpuVoltageLockRestored", Mutation = HardwareMutation.Changed });
            }
            catch (Exception error)
            {
                return Task.FromResult(new CommandResult(operationId, CommandState.RecoveryRequired, null, RequiredUserAction.None,
                    ServiceError.Create(ErrorCode.RollbackFailed, operationId, false) with
                    { Details = new() { ["reason"] = error.Message } }, false) { Mutation = HardwareMutation.Unknown });
            }
        }
    }
}
