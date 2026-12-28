using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Errors;
using Jiaolong.Contracts.Models;
using Jiaolong.Hardware.Mechrevo.Wmi;

namespace Jiaolong.Service.Home;

public sealed partial class WindowsHomeHardwareProvider
{
    private const byte StrongCoolingEcTarget = 68;
    private long fanFirmwareWriteAttempts;
    private byte? fanExpectedStrongCooling;
    private byte? fanPendingStrongCoolingBefore;

    private bool ShouldUseEcStrongCoolingLocked() =>
        AllowWriteOnlyFanMapping() &&
        HasFanEcProtocol() &&
        (customFanTransportFactory is not null || PawnIoLpcEcPorts.HasTrustedDependency());
    public Task RetainClientNativeCoolingAsync(CancellationToken token)
    {
        lock (commandGate) lock (gate)
        {
            token.ThrowIfCancellationRequested();
            ThrowIfDisposed();
            if (fanTransport is not null || activeFanPlan is not null || fanTouched)
                throw new InvalidDataException("fanDynamicsActiveDuringRetainedExit");
            fanTimer?.Change(Timeout.Infinite, Timeout.Infinite);
            if (fanPreviousStrongCooling is null)
                return Task.CompletedTask;
            if (!TryReadControlByte(StrongCoolingBinding(), out var current, token) || current != fanExpectedStrongCooling)
                throw new IOException("strongCoolingRetainedOwnershipChanged");
            strongCoolingActive = false;
            fanPreviousStrongCooling = fanExpectedStrongCooling = fanPendingStrongCoolingBefore = null;
            InvalidateControlsReadCache();
            return Task.CompletedTask;
        }
    }
    private bool? ReadStrongCoolingStateLocked(bool? firmwareEnabled)
    {
        if (ShouldUseEcStrongCoolingLocked())
        {
            if (!strongCoolingActive || fanTransport is null) return false;
            var ec = ReadFanEcControlLocked();
            return ec is null ? null : IsStrongCoolingEcConfirmed(ec);
        }
        if (!strongCoolingActive || fanTransport is null) return firmwareEnabled;
        var ecState = ReadFanEcControlLocked();
        return ecState is null ? null : IsStrongCoolingEcConfirmed(ecState);
    }

    private static bool IsStrongCoolingEcConfirmed(FanEcControlState ec) =>
        ec.CpuTarget == StrongCoolingEcTarget && ec.GpuTarget == StrongCoolingEcTarget &&
        DateTimeOffset.UtcNow - ec.CapturedAtUtc is var age &&
        age >= TimeSpan.FromSeconds(-1) && age <= TimeSpan.FromSeconds(3);

    private VerifiedWmiBinding StrongCoolingBinding()
    {
        if (compatibilityDecision is null || !MiHomeControlBindingFactory.TryCreate(compatibilityDecision, MiHomeControlKind.StrongCooling, out var binding))
            throw new IOException("strongCoolingBindingUnavailable");
        return binding!;
    }

    private void WriteStrongCoolingLocked(byte value, CancellationToken token, byte before, bool restoring)
    {
        var scope = FanFirmwareScopeLocked(token);
        if (scope is not null) controlJournal!.RecordFanFirmwareAsync(scope, before, value, null, restoring, token).GetAwaiter().GetResult();
        fanExpectedStrongCooling = value;
        fanPendingStrongCoolingBefore = before;
        var binding = StrongCoolingBinding();
        EnsureFanRecoveryAccess();
        InvalidateControlsReadCache();
        MiReadResult write;
        try { write = miInterface.WriteOnceAsync(binding, new byte[] { value }, token).GetAwaiter().GetResult(); }
        catch (Exception error) { if (error.Data["miWriteAttempted"] is true) fanFirmwareWriteAttempts++; InvalidateControlsReadCache(); throw; }
        InvalidateControlsReadCache();
        if (write.Reason != "writeTransportUnavailable") fanFirmwareWriteAttempts++;
        EnsureFanRecoveryAccess();
        if (write.Quality != DataQuality.Good || !TryReadControlByte(binding, out var after, token) || after != value)
            throw new IOException("strongCoolingWriteNotConfirmed");
        if (scope is not null) controlJournal!.RecordFanFirmwareAsync(scope, before, value, value, restoring, token).GetAwaiter().GetResult();
        fanPendingStrongCoolingBefore = null;
    }

    private FanEcRecoveryScope? FanFirmwareScopeLocked(CancellationToken token)
    {
        if (controlJournal is null) return null;
        var capture = controlJournal.ValidateFanCaptureAsync(identity, token).GetAwaiter().GetResult();
        return new(capture.ServiceSessionId, capture.Handle.HardwareEpoch, capture.Handle.SessionId, capture.OwnerSid, identity);
    }

    private void PrepareFanStrongCoolingLocked(CancellationToken token, bool captureUnchanged = true)
    {
        if (!TryReadControlByte(StrongCoolingBinding(), out var before, token) || before > 1)
            throw new IOException("strongCoolingReadFailed");
        if (before != 0 || captureUnchanged) fanPreviousStrongCooling ??= before;
        if (before != 0) WriteStrongCoolingLocked(0, token, before, restoring: false);
    }

    private void RestoreStrongCoolingLocked()
    {
        EnsureFanRecoveryAccess();
        if (fanPreviousStrongCooling is not byte previous) return;
        if (!TryReadControlByte(StrongCoolingBinding(), out var current, CancellationToken.None) || current > 1)
            throw new IOException("strongCoolingRestoreReadFailed");
        if (current != previous)
        {
            var record = controlJournal?.ReadAsync(CancellationToken.None).GetAwaiter().GetResult().FanFirmwareRecovery;
            byte? expected = record is not null && record.Scope == FanFirmwareScopeLocked(CancellationToken.None) ? record.Target : fanExpectedStrongCooling;
            bool pendingBefore = record is { Observed: null } ? current == record.Before :
                record is null && current == fanPendingStrongCoolingBefore;
            if (current != expected && !pendingBefore) throw new IOException("strongCoolingOwnershipChanged");
            WriteStrongCoolingLocked(previous, CancellationToken.None, current, restoring: true);
        }
        else if (controlJournal is not null)
        {
            var prior = controlJournal.ReadAsync(CancellationToken.None).GetAwaiter().GetResult().FanFirmwareRecovery;
            if (prior is not null && !ControlExecutionJournal.FanFirmwareComplete(prior))
            {
                var scope = FanFirmwareScopeLocked(CancellationToken.None)!;
                if (prior.Scope != scope || previous != prior.OriginalBefore) throw new IOException("strongCoolingRecoveryScopeChanged");
                controlJournal.RecordFanFirmwareAsync(scope, current, previous, null, true, CancellationToken.None).GetAwaiter().GetResult();
                controlJournal.RecordFanFirmwareAsync(scope, current, previous, previous, true, CancellationToken.None).GetAwaiter().GetResult();
            }
        }
        fanPreviousStrongCooling = null;
        fanExpectedStrongCooling = null;
        fanPendingStrongCoolingBefore = null;
        InvalidateControlsReadCache();
    }

    private CommandResult ExecuteStrongCoolingLocked(SetStrongCoolingCommand command, CancellationToken token)
    {
        if (BackgroundWorkPaused) return Rejected(command.OperationId, ErrorCode.CancelledBeforeApply) with { Mutation = HardwareMutation.NoMutation };
        if (!string.Equals(identity.BoardProduct, "MRID6-23", StringComparison.OrdinalIgnoreCase) ||
            compatibilityDecision?.Mode != Jiaolong.Hardware.Abstractions.Compatibility.CompatibilityMode.Writable ||
            !MiHomeControlBindingFactory.TryCreate(compatibilityDecision, MiHomeControlKind.StrongCooling, out _))
            return Rejected(command.OperationId, ErrorCode.CapabilityUnavailable) with { Mutation = HardwareMutation.NoMutation };
        if (ThirdPartyFanWriterRunning()) return Rejected(command.OperationId, ErrorCode.ConflictDetected) with { Mutation = HardwareMutation.NoMutation };
        try
        {
            if (!TryReadControlByte(StrongCoolingBinding(), out var before, token) || before > 1)
                return Rejected(command.OperationId, ErrorCode.HardwareReadFailed) with { Mutation = HardwareMutation.NoMutation };
        }
        catch (Exception error)
        {
            var code = error is OperationCanceledException || error.Message == "hardwareAccessPaused" ? ErrorCode.CancelledBeforeApply : ErrorCode.HardwareReadFailed;
            return Rejected(command.OperationId, code) with
            {
                Mutation = HardwareMutation.NoMutation,
                Error = ServiceError.Create(code, command.OperationId, false) with
                { Details = new() { ["reason"] = error.Message, ["writeAttempted"] = bool.FalseString } }
            };
        }
        try
        {
            bool ecStrongCooling = command.Enabled && ShouldUseEcStrongCoolingLocked();
            DiscardCompletedFanTransport();
            if (command.Enabled && strongCoolingActive && activeFanPlan is null)
            {
                if (!TryReadControlByte(StrongCoolingBinding(), out byte activeCurrent, token) || activeCurrent > 1)
                    throw new IOException("strongCoolingReadFailed");
                if (fanExpectedStrongCooling is byte activeExpected && activeCurrent != activeExpected)
                    throw new IOException("strongCoolingOwnershipChanged");
                if (ecStrongCooling
                    ? fanTransport is not null && activeCurrent == 0 &&
                      ReadFanEcControlLocked() is { } activeEc && IsStrongCoolingEcConfirmed(activeEc)
                    : activeCurrent == 1)
                    return FanSubmitted(command.OperationId) with { Mutation = HardwareMutation.NoMutation };
            }
            // Release any prior curve/fixed/EC boost lease before changing strong cooling state.
            bool hadActiveFanControl = activeFanPlan is not null || fanTouched || strongCoolingActive;
            if (hadActiveFanControl) ReleaseFanCoreLocked(finalize: false, restoreStrongCooling: command.Enabled);
            if (ecStrongCooling)
            {
                // V39 firmware flag 20 clamps/overrides EC targets; keep WMI 20 at 0 and drive both EC targets to max speed.
                PrepareFanStrongCoolingLocked(token, captureUnchanged: false);
                fanTransport = RetainOrCreateFanTransport();
                fanTransport.Open();
                fanTransport.SetTargets(StrongCoolingEcTarget, StrongCoolingEcTarget);
                fanTouched |= fanTransport.HasWritten;
                strongCoolingActive = true;
                fanLastEcState = fanTransport.ReadControlState();
                fanTimer ??= new Timer(_ => FanTick(), null, Timeout.Infinite, Timeout.Infinite);
                fanTimer.Change(1000, 1000);
                return FanSubmitted(command.OperationId);
            }
            if (!TryReadControlByte(StrongCoolingBinding(), out byte current, token) || current > 1)
                throw new IOException("strongCoolingReadFailed");
            if (fanExpectedStrongCooling is byte expected && current != expected)
                throw new IOException("strongCoolingOwnershipChanged");
            byte target = command.Enabled ? (byte)1 : (byte)0;
            if (current == target)
            {
                strongCoolingActive = command.Enabled;
                fanTimer?.Change(Timeout.Infinite, Timeout.Infinite);
                return hadActiveFanControl
                    ? FanSubmitted(command.OperationId)
                    : FanSubmitted(command.OperationId) with { Mutation = HardwareMutation.NoMutation };
            }
            fanPreviousStrongCooling ??= current;
            bool restoringToBaseline = fanPreviousStrongCooling == target;
            WriteStrongCoolingLocked(target, token, current, restoring: restoringToBaseline);
            if (restoringToBaseline)
            {
                fanPreviousStrongCooling = null;
                fanExpectedStrongCooling = null;
            }
            strongCoolingActive = command.Enabled;
            fanTimer?.Change(Timeout.Infinite, Timeout.Infinite);
            return FanSubmitted(command.OperationId);
        }
        catch (Exception ex)
        {
            logger?.LogError(ex, "Strong cooling failed; restoring prior state");
            fanTouched |= fanTransport?.HasWritten == true;
            try
            {
                ReleaseFanLocked();
            }
            catch { return FanRecoveryRequired(command.OperationId); }
            return Rejected(command.OperationId, ErrorCode.HardwareWriteFailed);
        }
    }
}
