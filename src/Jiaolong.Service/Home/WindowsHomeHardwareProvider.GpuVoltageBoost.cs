using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Errors;
using System.Text.Json;

namespace Jiaolong.Service.Home;

public sealed partial class WindowsHomeHardwareProvider
{
    private bool gpuVoltageBoostRecoveryRequired;

    private CommandResult ExecuteGpuVoltageBoostLocked(SetGpuVoltageBoostCommand command, CancellationToken token)
    {
        if (gpuVoltageBoostRecoveryRequired || controlJournal is null)
            return GpuZeroWriteRejected(command, ErrorCode.CapabilityUnavailable, "gpuVoltageBoostRecoveryRequired");
        if (ValidateGpuTuning(command, token) is { } rejected) return rejected;
        NvapiVfInterop? transport = null;
        try
        {
            var fresh = CaptureBoostLifecycle();
            var operation = controlJournal.CurrentGpuOperation ?? throw new IOException("gpuRecoveryAdmissionMissing");
            using var api = transport = CreateGpuVfInterop();
            var gpu = api.OpenSinglePhysicalGpu();
            var adapter = api.ReadAdapterIdentity(gpu);
            var before = api.ReadVoltageBoostSnapshot(gpu);
            if (before.Percent != command.ExpectedPercent) return GpuZeroWriteRejected(command, ErrorCode.ReadBackMismatch);
            if (before.Percent == command.Percent)
                return new(command.OperationId, CommandState.Applied, null, RequiredUserAction.None, null, false)
                { Mutation = HardwareMutation.NoMutation };
            byte[] target = before.Raw.ToArray();
            BitConverter.GetBytes(command.Percent).CopyTo(target, 4);
            var recovery = new GpuVoltageBoostRecovery(operation.SessionId, operation.HardwareEpoch, operation.OwnerSid,
                command.OperationId, identity, adapter, before.Raw.ToArray(), target)
            { ClientSessionId = command.ClientSessionId };
            EnsureGpuTuningConditions(token);
            controlJournal.RecordGpuVoltageBoostAsync(operation, recovery, token).GetAwaiter().GetResult();
            recovery = controlJournal.ReadGpuVoltageBoostAsync(operation, token).GetAwaiter().GetResult();
            VerifyBoostScope(api, gpu, operation, recovery, token, fresh);
            try
            {
                api.SetVoltageBoostPercent(gpu, before, command.Percent);
                VerifyBoostScope(api, gpu, operation, recovery, token, fresh);
                gpuVfCacheAt = DateTimeOffset.MinValue;
        InvalidateControlsReadCache();
                return new(command.OperationId, CommandState.Applied, null, RequiredUserAction.None, null, false)
                { Mutation = HardwareMutation.Changed };
            }
            catch (Exception error)
            {
                if (!api.WriteAttempted) return GpuZeroWriteRejected(command, ErrorCode.HardwareReadFailed, error.Message);
                gpuVoltageBoostRecoveryRequired = true;
                try
                {
                    RestoreBoost(api, gpu, operation, recovery, CancellationToken.None, fresh);
                    gpuVoltageBoostRecoveryRequired = false;
                    return GpuRolledBack(command, error);
                }
                catch (Exception restoreError)
                {
                    return BoostRecoveryFailure(command, restoreError);
                }
            }
        }
        catch (Exception error)
        {
            if (transport?.WriteAttempted == true)
            {
                gpuVoltageBoostRecoveryRequired = true;
                return BoostRecoveryFailure(command, error);
            }
            return GpuZeroWriteRejected(command, ErrorCode.HardwareReadFailed, error.Message);
        }
    }

    internal Task<CommandResult> RecoverPendingGpuVoltageBoostAsync(Guid operationId, CancellationToken token)
    {
        lock (commandGate)
        lock (gate)
        {
            var command = new SetGpuVoltageBoostCommand(operationId, 0, 0, true);
            try
            {
                ThrowIfDisposed();
                var fresh = CaptureBoostRecoveryScope(token);
                var operation = controlJournal?.CurrentGpuOperation ?? throw new IOException("gpuRecoveryAdmissionMissing");
                if (operation.OperationId != operationId) throw new InvalidDataException("gpuRecoveryAdmissionMismatch");
                var recovery = controlJournal!.ReadGpuVoltageBoostAsync(operation, token).GetAwaiter().GetResult();
                using var api = CreateGpuVfInterop();
                var gpu = api.OpenSinglePhysicalGpu();
                RestoreBoost(api, gpu, operation, recovery, token, fresh);
                gpuVoltageBoostRecoveryRequired = false;
                InvalidateControlsReadCache();
                return Task.FromResult(new CommandResult(operationId, CommandState.Applied, null, RequiredUserAction.None, null, false));
            }
            catch (Exception error)
            {
                gpuVoltageBoostRecoveryRequired = true;
                return Task.FromResult(BoostRecoveryFailure(command, error));
            }
        }
    }

    public Task<bool> VerifyAppliedGpuVoltageBoostTargetAsync(GpuVoltageBoostRecovery expected, CancellationToken token)
    {
        lock (commandGate)
        lock (gate)
        {
            try
            {
                ThrowIfDisposed();
                var operation = controlJournal?.CurrentGpuOperation ?? throw new IOException("gpuRecoveryAdmissionMissing");
                var fresh = CaptureBoostRecoveryScope(token);
                void CheckScope()
                {
                    fresh(); EnsurePendingGpuSafety(token);
                    if (operation.OperationId != expected.StepId || operation.SessionId != expected.SessionId ||
                        operation.HardwareEpoch != expected.HardwareEpoch || operation.OwnerSid != expected.OwnerSid ||
                        controlJournal!.CurrentGpuOperation != operation || expected.ClientSessionId is null || expected.ClientSessionId == Guid.Empty ||
                        identity != expected.Identity) throw new InvalidDataException("gpuVoltageBoostRetentionScopeInvalid");
                    var saved = new ControlExecutionJournal(controlJournal.RootDirectory).ReadAsync(token).GetAwaiter().GetResult();
                    if (saved.Unresolved.Length != 0) throw new InvalidDataException("gpuVoltageBoostRetentionUnresolved");
                    if (saved.AppliedGpuVoltageBoost is { } applied)
                    {
                        if (!JsonElement.DeepEquals(JsonSerializer.SerializeToElement(applied), JsonSerializer.SerializeToElement(expected)))
                            throw new InvalidDataException("gpuVoltageBoostRetentionChanged");
                    }
                    else
                    {
                        var path = Path.Combine(controlJournal.RootDirectory, "client-session-recovery.json");
                        using var plan = JsonDocument.Parse(File.ReadAllText(path));
                        var root = plan.RootElement;
                        if (!root.GetProperty("keepChanges").GetBoolean() || root.GetProperty("sessionId").GetGuid() != expected.ClientSessionId ||
                            !JsonElement.DeepEquals(root.GetProperty("retainedJournal").GetProperty("appliedGpuVoltageBoost"),
                                JsonSerializer.SerializeToElement(expected, new JsonSerializerOptions(JsonSerializerDefaults.Web))))
                            throw new InvalidDataException("gpuVoltageBoostRetentionProofMissing");
                    }
                    var capture = new ClientControlSessionStore(controlJournal.RootDirectory).ReadAsync(token).GetAwaiter().GetResult();
                    if (capture is null || capture.Handle.SessionId != expected.ClientSessionId || capture.ServiceSessionId != expected.SessionId ||
                        capture.Handle.HardwareEpoch != expected.HardwareEpoch || capture.OwnerSid != expected.OwnerSid || capture.Identity != expected.Identity)
                        throw new InvalidDataException("gpuVoltageBoostRetentionCaptureChanged");
                }
                CheckScope();
                using var api = CreateGpuVfInterop(); var gpu = api.OpenSinglePhysicalGpu();
                if (api.ReadAdapterIdentity(gpu) != expected.Adapter || !api.ReadVoltageBoostSnapshot(gpu).Raw.SequenceEqual(expected.Target) ||
                    api.ReadAdapterIdentity(gpu) != expected.Adapter) return Task.FromResult(false);
                CheckScope();
                return Task.FromResult(true);
            }
            catch (Exception error) when (error is not OutOfMemoryException) { return Task.FromResult(false); }
        }
    }

    public Task<CommandResult> PromotePendingGpuVoltageBoostAsync(Guid id, Guid clientSessionId, CancellationToken token)
    {
        lock (commandGate)
        lock (gate)
        {
            var command = new SetGpuVoltageBoostCommand(id, 0, 0, true);
            try
            {
                ThrowIfDisposed();
                var operation = controlJournal?.CurrentGpuOperation ?? throw new IOException("gpuRecoveryAdmissionMissing");
                if (operation.OperationId != id) throw new InvalidDataException("gpuVoltageBoostAppliedScopeInvalid");
                var recovery = controlJournal!.ReadGpuVoltageBoostAsync(operation, token).GetAwaiter().GetResult();
                var fresh = CaptureBoostRecoveryScope(token);
                using var api = CreateGpuVfInterop(); var gpu = api.OpenSinglePhysicalGpu();
                void VerifyTarget()
                {
                    VerifyBoostScope(api, gpu, operation, recovery, token, fresh);
                    if (!api.ReadVoltageBoostSnapshot(gpu).Raw.SequenceEqual(recovery.Target))
                        throw new InvalidDataException("gpuVoltageBoostTargetReadbackMismatch");
                    VerifyBoostScope(api, gpu, operation, recovery, token, fresh);
                }
                VerifyTarget();
                controlJournal.PromoteGpuVoltageBoostAppliedAsync(operation, clientSessionId, VerifyTarget, token).GetAwaiter().GetResult();
                InvalidateControlsReadCache();
                return Task.FromResult(new CommandResult(id, CommandState.Applied, null, RequiredUserAction.None, null, false)
                    { Mutation = HardwareMutation.Changed });
            }
            catch (Exception error) { return Task.FromResult(BoostRecoveryFailure(command, error)); }
        }
    }

    Task<CommandResult> IHomeHardwareProvider.SettlePendingGpuVoltageBoostAsync(Guid id, Guid clientSessionId, CancellationToken token) =>
        SettlePendingGpuVoltageBoostAsync(id, clientSessionId, token);

    internal Task<CommandResult> SettlePendingGpuVoltageBoostAsync(Guid operationId, Guid clientSessionId, CancellationToken token)
    {
        lock (commandGate)
        lock (gate)
        {
            var command = new SetGpuVoltageBoostCommand(operationId, 0, 0, true);
            try
            {
                ThrowIfDisposed();
                var operation = controlJournal?.CurrentGpuOperation ?? throw new IOException("gpuRecoveryAdmissionMissing");
                var saved = new ControlExecutionJournal(controlJournal!.RootDirectory).ReadAsync(token).GetAwaiter().GetResult();
                var pending = saved.Unresolved.SingleOrDefault(item => item.OperationId == operationId);
                var receipt = saved.GpuVoltageBoostSettlements.SingleOrDefault(item => item.OriginalOperation.OperationId == operationId);
                var originalOperation = pending ?? receipt?.OriginalOperation ?? throw new InvalidDataException("gpuVoltageBoostSettlementMissing");
                var recovery = originalOperation.GpuVoltageBoost ?? throw new InvalidDataException("gpuVoltageBoostRecoveryMissing");
                if (operation.OperationId != operationId || recovery.SessionId != operation.SessionId ||
                    recovery.HardwareEpoch != operation.HardwareEpoch || recovery.OwnerSid != operation.OwnerSid ||
                    clientSessionId == Guid.Empty || recovery.ClientSessionId != clientSessionId ||
                    recovery.StepId != operationId || identity != recovery.Identity || saved.Identity != recovery.Identity ||
                    saved.CurrentOwnerSid != operation.OwnerSid || saved.Current is null ||
                    !JsonElement.DeepEquals(JsonSerializer.SerializeToElement(saved.Current), JsonSerializer.SerializeToElement(originalOperation.State)) ||
                    saved.Unresolved.Length != (pending is null ? 0 : 1))
                    throw new InvalidDataException("gpuVoltageBoostSettlementScopeInvalid");
                var lifecycle = CaptureBoostLifecycle();
                var fresh = CaptureBoostRecoveryScope(token);
                using var api = CreateGpuVfInterop();
                var gpu = api.OpenSinglePhysicalGpu();
                void VerifyOriginal()
                {
                    fresh();
                    EnsurePendingGpuSafety(token);
                    if (lightingDetachPublishing || controlJournal.CurrentGpuOperation != operation || identity != recovery.Identity ||
                        api.ReadAdapterIdentity(gpu) != recovery.Adapter)
                        throw new InvalidDataException("gpuVoltageBoostSettlementScopeInvalid");
                    if (!api.ReadVoltageBoostSnapshot(gpu).Raw.SequenceEqual(recovery.Original))
                        throw new InvalidDataException("gpuVoltageBoostRestoreReadbackMismatch");
                    if (api.ReadAdapterIdentity(gpu) != recovery.Adapter || controlJournal.CurrentGpuOperation != operation || identity != recovery.Identity)
                        throw new InvalidDataException("gpuVoltageBoostSettlementScopeInvalid");
                    EnsurePendingGpuSafety(token);
                    fresh();
                }
                VerifyOriginal();
                if (pending is not null)
                    controlJournal.SettleGpuVoltageBoostAsync(operation, clientSessionId, saved, VerifyOriginal, token).GetAwaiter().GetResult();
                lifecycle();
                fresh = CaptureBoostRecoveryScope(token);
                VerifyOriginal();
                lifecycle();
                gpuVoltageBoostRecoveryRequired = false;
                InvalidateControlsReadCache();
                return Task.FromResult(new CommandResult(operationId, CommandState.Applied, null, RequiredUserAction.None, null, false)
                { Mutation = HardwareMutation.NoMutation, RestorationStatus = "GpuVoltageBoostRestored" });
            }
            catch (Exception error)
            {
                gpuVoltageBoostRecoveryRequired = true;
                return Task.FromResult(BoostRecoveryFailure(command, error));
            }
        }
    }

    private void VerifyBoostScope(NvapiVfInterop api, IntPtr gpu, ControlExecutionJournal.GpuOperation operation,
        GpuVoltageBoostRecovery recovery, CancellationToken token, Action fresh)
    {
        fresh();
        EnsurePendingGpuSafety(token);
        if (lightingDetachPublishing || controlJournal?.CurrentGpuOperation != operation || identity != recovery.Identity ||
            api.ReadAdapterIdentity(gpu) != recovery.Adapter ||
            !JsonElement.DeepEquals(JsonSerializer.SerializeToElement(recovery),
                JsonSerializer.SerializeToElement(controlJournal.ReadGpuVoltageBoostAsync(operation, token).GetAwaiter().GetResult())))
            throw new InvalidDataException("gpuVoltageBoostRecoveryScopeChanged");
        EnsureGpuWriteAccess(token);
        fresh();
    }

    private bool ReconcileGpuVoltageBoostLocked(CancellationToken token)
    {
        var operation = controlJournal?.CurrentGpuOperation;
        if (operation is null || gpuVfRecoveryRequired || gpuMemoryRecoveryRequired || gpuCoreRecoveryRequired) return false;
        var fresh = CaptureBoostRecoveryScope(token);
        var recovery = controlJournal!.ReadGpuVoltageBoostAsync(operation, token).GetAwaiter().GetResult();
        using var api = CreateGpuVfInterop();
        var gpu = api.OpenSinglePhysicalGpu();
        VerifyBoostScope(api, gpu, operation, recovery, token, fresh);
        if (!api.ReadVoltageBoostSnapshot(gpu).Raw.SequenceEqual(recovery.Original)) return false;
        VerifyBoostScope(api, gpu, operation, recovery, token, fresh);
        // Physical restoration only: this does not resolve or delete the durable WAL.
        gpuVoltageBoostRecoveryRequired = false;
        return true;
    }

    private void RestoreBoost(NvapiVfInterop api, IntPtr gpu, ControlExecutionJournal.GpuOperation operation,
        GpuVoltageBoostRecovery recovery, CancellationToken token, Action fresh)
    {
        VerifyBoostScope(api, gpu, operation, recovery, token, fresh);
        var current = api.ReadVoltageBoostSnapshot(gpu);
        if (!current.Raw.SequenceEqual(recovery.Original))
        {
            if (!current.Raw.SequenceEqual(recovery.Target) &&
                (recovery.PreviousTarget is null || !current.Raw.SequenceEqual(recovery.PreviousTarget)))
                throw new InvalidDataException("gpuVoltageBoostExternalState");
            VerifyBoostScope(api, gpu, operation, recovery, token, fresh);
            api.RestoreVoltageBoostSnapshot(gpu, new(BitConverter.ToUInt32(recovery.Original, 4), recovery.Original), current);
            InvalidateControlsReadCache();
        }
        VerifyBoostScope(api, gpu, operation, recovery, token, fresh);
        if (!api.ReadVoltageBoostSnapshot(gpu).Raw.SequenceEqual(recovery.Original))
            throw new InvalidDataException("gpuVoltageBoostRestoreReadbackMismatch");
        VerifyBoostScope(api, gpu, operation, recovery, token, fresh);
        gpuVfCacheAt = DateTimeOffset.MinValue;
        InvalidateControlsReadCache();
    }

    private Action CaptureBoostRecoveryScope(CancellationToken token)
    {
        var lifecycle = CaptureBoostLifecycle();
        var expected = JsonSerializer.SerializeToElement(new ControlExecutionJournal(controlJournal!.RootDirectory)
            .ReadAsync(token).GetAwaiter().GetResult());
        return () =>
        {
            lifecycle();
            var current = new ControlExecutionJournal(controlJournal.RootDirectory).ReadAsync(token).GetAwaiter().GetResult();
            if (!JsonElement.DeepEquals(expected, JsonSerializer.SerializeToElement(current)))
                throw new InvalidDataException("gpuVoltageBoostRecoveryJournalChanged");
            lifecycle();
        };
    }

    private Action CaptureBoostLifecycle()
    {
        long work = Volatile.Read(ref backgroundWorkPaused);
        var lifecycle = Volatile.Read(ref powerLifecycle);
        long? version = lifecycle?.Version;
        return () =>
        {
            if (BackgroundWorkPaused || Volatile.Read(ref backgroundWorkPaused) != work ||
                !ReferenceEquals(lifecycle, Volatile.Read(ref powerLifecycle)) || lifecycle?.Version != version)
                throw new IOException("gpuVoltageBoostLifecycleChanged");
        };
    }

    private static CommandResult BoostRecoveryFailure(HardwareCommand command, Exception error) => new(
        command.OperationId, CommandState.RecoveryRequired, null, RequiredUserAction.None,
        ServiceError.Create(ErrorCode.RollbackFailed, command.OperationId, false) with
        { Details = new() { ["reason"] = error.Message } }, false) { Mutation = HardwareMutation.Unknown };
}
