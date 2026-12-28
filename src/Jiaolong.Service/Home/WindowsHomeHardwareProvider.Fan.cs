using System.Diagnostics;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Errors;
using Jiaolong.Contracts.Models;
using Jiaolong.Hardware.Abstractions.Compatibility;
using Jiaolong.Hardware.Mechrevo.Wmi;

namespace Jiaolong.Service.Home;

public sealed partial class WindowsHomeHardwareProvider
{
    private BldingFanEcTransport? fanTransport;
    private Timer? fanTimer;
    private FanControlPlan? activeFanPlan;
    private bool strongCoolingActive;
    private bool fanTouched;
    private byte? fanPreviousStrongCooling;
    private FanEcControlState? fanLastEcState;
    private FanEcMappingState? fanLastEcMapping;
    private long fanApplyFirmwareWritesBefore;
    private long fanApplyEcWritesBefore;
    private bool fanApplyHadTransportBefore;
    private readonly AutomaticFanCeiling automaticFanCeiling = new();
    private readonly Func<Func<bool>, Func<bool>, Action<FanEcRecoveryCheckpoint>?, BldingFanEcTransport>? customFanTransportFactory;

    internal WindowsHomeHardwareProvider(ControlExecutionJournal journal,
        Func<Func<bool>, Func<bool>, Action<FanEcRecoveryCheckpoint>?, BldingFanEcTransport> fanTransportFactory,
        Func<bool>? thirdPartyFanWriterProbe = null) : this(controlJournal: journal)
    { customFanTransportFactory = fanTransportFactory; this.thirdPartyFanWriterProbe = thirdPartyFanWriterProbe; }

    private bool AllowWriteOnlyFanMapping() =>
        string.Equals(identity.BoardProduct, "MRID6-23", StringComparison.OrdinalIgnoreCase) &&
        string.Equals(identity.BiosVersion, "MRID6_23_P_V39", StringComparison.OrdinalIgnoreCase);

    private BldingFanEcTransport BuildFanTransport(Func<bool> accessAllowed, Func<bool> readAllowed,
        Action<FanEcRecoveryCheckpoint>? checkpointWriter) =>
        customFanTransportFactory is not null
            ? customFanTransportFactory(accessAllowed, readAllowed, checkpointWriter)
            : new(new PawnIoLpcEcPorts(accessAllowed), accessAllowed, readAllowed, checkpointWriter,
                allowWriteOnlyMapping: AllowWriteOnlyFanMapping());

    private BldingFanEcTransport CreateFanTransport()
    {
        var writer = controlJournal?.CreateFanEcCheckpointWriterAsync(identity, CancellationToken.None).GetAwaiter().GetResult();
        long work = Volatile.Read(ref backgroundWorkPaused);
        var lifecycle = Volatile.Read(ref powerLifecycle);
        long? version = lifecycle?.Version;
        bool Current() => !BackgroundWorkPaused && (writer is null ||
            Volatile.Read(ref backgroundWorkPaused) == work && ReferenceEquals(Volatile.Read(ref powerLifecycle), lifecycle) && lifecycle?.Version == version);
        return BuildFanTransport(Current, () => CpuHardwareReadAllowed, writer is null ? null : checkpoint =>
            {
                if (!Current()) throw new IOException("fanHardwareLifecycleChanged");
                writer(checkpoint);
                if (!Current()) throw new IOException("fanHardwareLifecycleChanged");
            });
    }

    private bool HasFanEcProtocol() =>
        string.Equals(identity.BoardProduct, "MRID6-23", StringComparison.OrdinalIgnoreCase) &&
        compatibilityDecision?.Capabilities.Items.Any(item => item.Key == "fanControl" && item.State == CapabilityState.Available) == true;

    private FanEcControlState? ReadFanEcControlLocked()
    {
        if (fanTransport is null) return fanLastEcState;
        try { return fanLastEcState = fanTransport.ReadControlState(); }
        catch (Exception error) { logger?.LogDebug(error, "Fan EC status read unavailable"); return null; }
    }

    private FanEcMappingState? ReadFanEcMappingLocked()
    {
        if (fanTransport is null) return fanLastEcMapping;
        try { return fanLastEcMapping = fanTransport.ReadMappingState(); }
        catch (Exception error) { logger?.LogDebug(error, "Fan EC mapping read unavailable"); return null; }
    }

    private BldingFanEcTransport RetainOrCreateFanTransport()
    {
        DiscardCompletedFanTransport();
        return fanTransport ?? CreateFanTransport();
    }

    private void DiscardCompletedFanTransport()
    {
        if (fanTransport?.LeaseCompleted != true) return;
        fanTransport.Dispose();
        fanTransport = null;
        fanLastEcMapping = null;
    }

    private CommandResult ExecuteFanLocked(HardwareCommand command, CancellationToken cancellationToken)
    {
        if (command is ReleaseFanControlCommand release)
        {
            var transport = fanTransport;
            long ecBefore = transport?.ValueWriteAttempts ?? 0, firmwareBefore = fanFirmwareWriteAttempts;
            bool Idle() => fanTransport is null && !fanTouched && activeFanPlan is null &&
                !strongCoolingActive && fanPreviousStrongCooling is null;
            bool idleBefore = Idle();
            try
            {
                if (release.Reason is ReleaseReason.SessionEnded or ReleaseReason.ServiceStopping or ReleaseReason.SystemSuspend)
                    FinishFanLocked();
                else ReleaseFanLocked();
                bool written = (transport?.ValueWriteAttempts ?? 0) != ecBefore || fanFirmwareWriteAttempts != firmwareBefore ||
                    fanTransport != transport && (fanTransport?.ValueWriteAttempts ?? 0) > 0;
                // A retained or completed lease still requires release evidence even if this call made no write.
                return FanSubmitted(command.OperationId) with
                { Mutation = written ? HardwareMutation.Changed : idleBefore && Idle() ? HardwareMutation.NoMutation : HardwareMutation.Unknown };
            }
            catch (Exception ex)
            {
                logger?.LogError(ex, "Fan EC release failed");
                return FanRecoveryRequired(command.OperationId);
            }
        }

        if (command is SetStrongCoolingCommand strong) return ExecuteStrongCoolingLocked(strong, cancellationToken);

        if (command is not SetFanControlCommand requested || !requested.RiskConfirmed ||
            CommandValidation.Validate(requested) is not null)
            return Rejected(command.OperationId, ErrorCode.ValidationFailed) with { Mutation = HardwareMutation.NoMutation };
        var plan = requested.Plan;

        if (!HasFanEcProtocol() || !PawnIoLpcEcPorts.HasTrustedDependency())
            return Rejected(command.OperationId, ErrorCode.CapabilityUnavailable) with { Mutation = HardwareMutation.NoMutation };

        if (ThirdPartyFanWriterRunning())
            return Rejected(command.OperationId, ErrorCode.ConflictDetected) with { Mutation = HardwareMutation.NoMutation };
        if (!strongCoolingActive && activeFanPlan is null && (fanTouched || fanPreviousStrongCooling is not null))
            return FanRecoveryRequired(command.OperationId);

        var telemetry = ReadTelemetryLocked(cancellationToken);
        if (!TryTargets(plan, telemetry, out var cpu, out var gpu))
            return Rejected(command.OperationId, ErrorCode.HardwareReadFailed) with { Mutation = HardwareMutation.NoMutation };
        if (telemetry.CpuTemperatureC >= 95 || telemetry.GpuTemperatureC >= 87 ||
            (telemetry.CpuTemperatureC >= 85 || telemetry.GpuTemperatureC >= 80) && (cpu < 50 || gpu < 50))
            return Rejected(command.OperationId, ErrorCode.ValidationFailed) with { Mutation = HardwareMutation.NoMutation };

        if (strongCoolingActive || activeFanPlan is not null && (activeFanPlan.Strategy == "Auto" || plan.Strategy == "Auto"))
        {
            try { ReleaseFanLocked(); }
            catch { return FanRecoveryRequired(command.OperationId); }
        }

        fanApplyFirmwareWritesBefore = fanPreviousStrongCooling is null ? fanFirmwareWriteAttempts : -1;
        fanApplyEcWritesBefore = fanTransport?.ValueWriteAttempts ?? 0;
        fanApplyHadTransportBefore = fanTransport is not null;
        try
        {
            PrepareFanStrongCoolingLocked(cancellationToken);
            fanTransport = RetainOrCreateFanTransport();
            fanTransport.Open();
            if (plan.Strategy == "Auto") ApplyAutomaticCeilingLocked(plan, telemetry, cpu, gpu);
            else fanTransport.SetTargets(cpu, gpu);
            fanTouched |= fanTransport.HasWritten;
            activeFanPlan = plan;
            strongCoolingActive = false;
            fanTimer ??= new Timer(_ => FanTick(), null, Timeout.Infinite, Timeout.Infinite);
            fanTimer.Change(1000, 1000);
            return FanSubmitted(command.OperationId);
        }
        catch (Exception ex)
        {
            return HandleFanApplyFailureLocked(command.OperationId, ex);
        }
    }

    private CommandResult HandleFanApplyFailureLocked(Guid operationId, Exception error)
    {
        logger?.LogError(error, "Fan EC apply failed");
        fanTouched |= fanTransport?.HasWritten == true;
        try
        {
            ReleaseFanLocked();
            if (fanTransport?.LeaseCompleted == true)
            {
                fanLastEcMapping = ReadFanEcMappingLocked();
                if (fanLastEcMapping?.Restored != true) throw new IOException("bldingFanMappingNotConfirmed");
                fanTransport.Dispose();
                fanTransport = null;
            }
        }
        catch (Exception releaseError)
        {
            logger?.LogError(releaseError, "Fan EC rollback failed");
            return FanRecoveryRequired(operationId);
        }
        var result = Rejected(operationId, ErrorCode.HardwareWriteFailed);
        if (error is IOException && error.Message == "bldingFanMappingNotConfirmed")
            result.Error!.Details["reason"] = "bldingFanMappingNotConfirmed";
        bool noHardwareWriteAttempted = !fanTouched && fanPreviousStrongCooling is null &&
            fanApplyFirmwareWritesBefore >= 0 && fanFirmwareWriteAttempts == fanApplyFirmwareWritesBefore &&
            (fanTransport is null && (!fanApplyHadTransportBefore || fanLastEcMapping is { Restored: true, TargetWritesStarted: false }) ||
             fanTransport is not null && fanTransport.ValueWriteAttempts == fanApplyEcWritesBefore && !fanTransport.HasWritten && !fanTransport.HasMappingLease);
        if (noHardwareWriteAttempted)
            result = result with { Mutation = HardwareMutation.NoMutation };
        return result;
    }

    public Task<bool> StopClientFanDynamicsAsync(CancellationToken token)
    {
        lock (gate)
        {
            token.ThrowIfCancellationRequested();
            ThrowIfDisposed();
            // Drain a running tick under the same lock, then prevent queued ticks from writing.
            if (activeFanPlan is not null || strongCoolingActive || fanTouched || fanPreviousStrongCooling is not null ||
                fanTransport?.HasUnsettledCheckpoint == true || fanTransport?.HasWritten == true)
                return Task.FromResult(false);
            fanTimer?.Change(Timeout.Infinite, Timeout.Infinite);
            automaticFanCeiling.Reset();
            InvalidateControlsReadCache();
            return Task.FromResult(true);
        }
    }

    private void FanTick()
    {
        if (BackgroundWorkPaused) return;
        if (!Monitor.TryEnter(gate)) return;
        try
        {
            if (disposed || BackgroundWorkPaused) return;
            if (strongCoolingActive)
            {
                if (fanTransport is null)
                {
                    // Native firmware boost owns its policy; no EC target refresh is required.
                    fanTimer?.Change(Timeout.Infinite, Timeout.Infinite);
                    return;
                }
                if (ThirdPartyFanWriterRunning())
                {
                    ReleaseFanLocked();
                    return;
                }
                fanTransport.SetTargets(StrongCoolingEcTarget, StrongCoolingEcTarget);
                fanTouched |= fanTransport.HasWritten;
                fanLastEcState = fanTransport.ReadControlState();
                InvalidateControlsReadCache();
                return;
            }
            if (activeFanPlan is null)
            {
                if (fanTouched || fanPreviousStrongCooling is not null) ReleaseFanLocked();
                return;
            }
            if (fanTransport is null) { ReleaseFanLocked(); return; }
            if (ThirdPartyFanWriterRunning())
            {
                ReleaseFanLocked();
                return;
            }
            var telemetry = ReadTelemetryLocked(CancellationToken.None);
            if (!TryTargets(activeFanPlan, telemetry, out var cpu, out var gpu) ||
                telemetry.CpuTemperatureC >= 95 || telemetry.GpuTemperatureC >= 87)
            {
                ReleaseFanLocked();
                return;
            }
            if (activeFanPlan.Strategy == "Auto") ApplyAutomaticCeilingLocked(activeFanPlan, telemetry, cpu, gpu);
            else fanTransport.SetTargets(cpu, gpu);
            fanTouched |= fanTransport.HasWritten;
            InvalidateControlsReadCache();
        }
        catch (Exception ex)
        {
            logger?.LogError(ex, "Fan EC update failed; releasing control");
            fanTouched |= fanTransport?.HasWritten == true;
            try { ReleaseFanLocked(); }
            catch (Exception releaseError) { logger?.LogError(releaseError, "Fan EC fallback failed"); }
        }
        finally { Monitor.Exit(gate); }
    }

    private void ApplyAutomaticCeilingLocked(FanControlPlan plan, HardwareSnapshot telemetry, byte cpu, byte gpu)
    {
        if (automaticFanCeiling.Update(plan.MaximumRpm!.Value, telemetry))
        {
            fanTransport!.SetTargets(cpu, gpu);
            fanTouched = true;
        }
        else if (fanTransport!.HasWritten)
        {
            fanTransport.Clear();
            fanLastEcState = fanTransport.ReadControlState();
            fanTouched = false;
        }
    }

    private void ReleaseFanLocked() => ReleaseFanCoreLocked(finalize: false);

    private void ReleaseFanCoreLocked(bool finalize, bool restoreStrongCooling = true)
    {
        if (BackgroundWorkPaused) throw new IOException("hardwareAccessPaused");
        InvalidateControlsReadCache();
        fanTouched |= fanTransport?.HasWritten == true;
        activeFanPlan = null;
        strongCoolingActive = false;
        automaticFanCeiling.Reset();
        fanTimer?.Change(Timeout.Infinite, Timeout.Infinite);
        bool ecReleased = false;
        try
        {
            if (fanTouched && fanTransport is null)
            {
                fanTransport = CreateFanTransport();
                fanTransport.Open();
            }
            if (fanTouched || fanTransport?.HasMappingLease == true)
            {
                if (finalize) fanTransport!.FinishLease();
                else fanTransport!.Clear();
                fanLastEcState = fanTransport.HasMappingLease && (finalize || fanTransport.LeaseCompleted)
                    ? null : fanTransport.ReadControlState();
            }
            fanTouched = false;
            ecReleased = true;
        }
        finally
        {
            try
            {
                if (!fanTouched && fanTransport?.HasMappingLease != true)
                {
                    fanTransport?.Dispose();
                    fanTransport = null;
                }
                // Restore the firmware flag only after releasing both EC targets.
                if (restoreStrongCooling && ecReleased && !fanTouched)
                {
                    RestoreStrongCoolingLocked();
                }
            }
            finally
            {
                InvalidateControlsReadCache();
                if (fanTouched || (restoreStrongCooling && fanPreviousStrongCooling is not null))
                {
                    fanTimer ??= new Timer(_ => FanTick(), null, Timeout.Infinite, Timeout.Infinite);
                    fanTimer.Change(1000, 1000);
                }
            }
        }
    }

    private void FinishFanLocked()
    {
        if (BackgroundWorkPaused) throw new IOException("hardwareAccessPaused");
        InvalidateControlsReadCache();
        if (fanTransport?.LeaseCompleted != true)
        {
            ReleaseFanCoreLocked(finalize: true);
        }
        else RestoreStrongCoolingLocked();
        fanLastEcMapping = ReadFanEcMappingLocked();
        // Unmapped target RAM is unavailable; only the independent mapping observation proves final restoration.
        if (fanTransport?.HasMappingLease == true)
        {
            if (fanLastEcMapping?.Restored != true) throw new IOException("bldingFanMappingNotConfirmed");
            fanLastEcState = null;
            // The completed lease's writer is bound to this capture, not the next session.
            // Preserve the fresh observation needed by the exit verifier before closing it.
            if (fanTransport.LeaseCompleted)
            {
                fanTransport.Dispose();
                fanTransport = null;
            }
        }
        InvalidateControlsReadCache();
    }

    private static bool HasSafeFanTelemetry(HardwareSnapshot telemetry)
    {
        var age = DateTimeOffset.UtcNow - telemetry.CapturedAtUtc;
        return telemetry.CpuTemperatureC is double cpu && double.IsFinite(cpu) && cpu is >= 0 and < 95 &&
            telemetry.GpuTemperatureC is double gpu && double.IsFinite(gpu) && gpu is >= 0 and < 87 &&
            age >= TimeSpan.FromSeconds(-1) && age <= TimeSpan.FromSeconds(3);
    }

    private static bool TryTargets(FanControlPlan plan, HardwareSnapshot telemetry, out byte cpu, out byte gpu)
    {
        cpu = gpu = 0;
        if (!HasSafeFanTelemetry(telemetry)) return false;
        double cpuTemperature = telemetry.CpuTemperatureC!.Value;
        double gpuTemperature = telemetry.GpuTemperatureC!.Value;

        if (plan.Strategy == "Auto")
        {
            if (plan.MaximumRpm is not (>= 1800 and <= 5800)) return false;
            if (telemetry.CpuFanRpm is not { } cpuRpm || telemetry.GpuFanRpm is not { } gpuRpm ||
                !double.IsFinite(cpuRpm) || !double.IsFinite(gpuRpm) || cpuRpm < 0 || gpuRpm < 0) return false;
            cpu = gpu = (byte)(plan.MaximumRpm.Value / 100);
            return true;
        }

        if (plan.Strategy == "Fixed")
        {
            cpu = gpu = (byte)Math.Clamp((plan.FixedRpm ?? 1800) / 100, 18, 58);
            return true;
        }
        if (plan.GpuPoints is null)
        {
            double sharedTemperature = Math.Max(cpuTemperature, gpuTemperature);
            cpu = gpu = ToEcTarget(Interpolate(plan.Points, sharedTemperature));
        }
        else
        {
            cpu = ToEcTarget(Interpolate(plan.Points, cpuTemperature));
            gpu = ToEcTarget(Interpolate(plan.GpuPoints, gpuTemperature));
        }
        if (plan.MaximumRpm is int maximum)
        {
            cpu = (byte)Math.Min(cpu, maximum / 100);
            gpu = (byte)Math.Min(gpu, maximum / 100);
        }
        return true;
    }

    private static byte ToEcTarget(double percent) =>
        (byte)Math.Clamp((int)Math.Round((1800 + Math.Clamp(percent, 0, 100) * 40) / 100), 18, 58);

    private static double Interpolate(FanPoint[] points, double temperature)
    {
        if (temperature <= points[0].TemperatureC) return points[0].Percent;
        for (int i = 1; i < points.Length; i++)
        {
            if (temperature > points[i].TemperatureC) continue;
            var left = points[i - 1];
            var right = points[i];
            return left.Percent + (right.Percent - left.Percent) *
                (temperature - left.TemperatureC) / (right.TemperatureC - left.TemperatureC);
        }
        return points[^1].Percent;
    }

    private readonly Func<bool>? thirdPartyFanWriterProbe;

    internal WindowsHomeHardwareProvider(Func<bool> thirdPartyFanWriterProbe) : this() =>
        this.thirdPartyFanWriterProbe = thirdPartyFanWriterProbe;

    private bool ThirdPartyFanWriterRunning()
    {
        if (thirdPartyFanWriterProbe is not null) return thirdPartyFanWriterProbe();
        try
        {
            foreach (string name in new[] { "第三方蛟龙游戏控制中心", "JiaoLongControl", "JiaoLongControl.Server" })
            {
                var processes = Process.GetProcessesByName(name);
                try { if (processes.Length > 0) return true; }
                finally { foreach (var process in processes) process.Dispose(); }
            }
            return false;
        }
        catch { return true; }
    }

    private CommandResult FanSubmitted(Guid operationId) => new(
        operationId, CommandState.Applied, null, RequiredUserAction.None, null, false);

    private static CommandResult FanRecoveryRequired(Guid operationId) => new(
        operationId, CommandState.RecoveryRequired, null, RequiredUserAction.None,
        ServiceError.Create(ErrorCode.RollbackFailed, operationId, false), false);
}
