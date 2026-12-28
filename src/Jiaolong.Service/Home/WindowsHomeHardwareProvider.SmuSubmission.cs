using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Errors;
using Jiaolong.Contracts.Models;
using Jiaolong.Hardware.Abstractions.Compatibility;
using Jiaolong.Hardware.Mechrevo.Controls;

namespace Jiaolong.Service.Home;

public sealed partial class WindowsHomeHardwareProvider
{
    private readonly Func<bool?>? smuSubmissionAcPower;
    private readonly Func<HardwareSnapshot>? smuSubmissionTelemetry;
    internal static bool SupportsSmuSubmission(HardwareIdentity device) =>
        string.Equals(device.BoardProduct, "MRID6-23", StringComparison.OrdinalIgnoreCase) &&
        (string.Equals(device.BiosVersion, "MRID6_23_P_V35", StringComparison.OrdinalIgnoreCase) ||
         string.Equals(device.BiosVersion, "MRID6_23_P_V39", StringComparison.OrdinalIgnoreCase)) &&
        string.Equals(device.CpuModel, "AMD Ryzen 7 7745HX with Radeon Graphics", StringComparison.OrdinalIgnoreCase);

    internal static CapabilityDescriptor OcSubmissionCapability(CompatibilityDecision? decision, HardwareIdentity device, bool hasTransport, bool manualUnverifiedCandidateEnabled = false)
    {
        // This is manual submission authority, never a claim of physical readback or reliable OC restoration.
        bool available = manualUnverifiedCandidateEnabled && decision?.Mode == CompatibilityMode.Writable && hasTransport && SupportsSmuSubmission(device) &&
            decision.Capabilities.Items.Any(item => item.Key == "cpuTuning:smu" && item.State == CapabilityState.Available);
        return new("cpuTuning:oc", available ? CapabilityState.Available : CapabilityState.Unavailable,
            available ? "ocSubmissionUnverified" : "ocSubmissionUnavailable");
    }

    internal static bool IsSafeOcTelemetry(HardwareSnapshot telemetry, DateTimeOffset now) =>
        telemetry.CpuTemperatureC is double value && double.IsFinite(value) && value is >= 0 and < 80 &&
        telemetry.CpuTemperatureObservedAtUtc is { } observed && now - observed >= TimeSpan.FromSeconds(-1) &&
        now - observed <= TimeSpan.FromSeconds(3);

    private CommandResult ExecuteCpuSmuSubmissionLocked(SubmitCpuSmuLimitCommand command, CancellationToken token)
    {
        CommandResult Failure(bool attempted, ErrorCode code, string reason) =>
            new(command.OperationId, attempted ? CommandState.RecoveryRequired : CommandState.Rejected, null, RequiredUserAction.None,
                ServiceError.Create(code, command.OperationId, false) with { Details = new() { ["reason"] = reason } }, false)
            { Mutation = attempted ? HardwareMutation.Unknown : HardwareMutation.NoMutation,
                SubmissionStatus = attempted ? "Unknown" : "NoMutation", RestorationStatus = "Unavailable" };

        if (command.Field is CpuSmuLimitField.OcClockMhz or CpuSmuLimitField.OcClockOffsetMhz)
            return Failure(false, ErrorCode.CapabilityUnavailable, "ocClockFieldSemanticsUncertain");
        if (command.Field == CpuSmuLimitField.OcVoltageMillivolts)
            return Failure(false, ErrorCode.CapabilityUnavailable, "ocVoltageFieldSemanticsUncertain");

        bool oc = command.Field is CpuSmuLimitField.OcEnabled or CpuSmuLimitField.OcClockMhz or CpuSmuLimitField.OcVoltageMillivolts or CpuSmuLimitField.OcClockOffsetMhz;
        bool capabilityAvailable = oc
            ? OcSubmissionCapability(compatibilityDecision, identity, cpuTuningTransport?.HasSmuLimitTransport == true,
                manualUnverifiedCandidateEnabled: true).State == CapabilityState.Available
            : compatibilityDecision?.Capabilities.Items.Any(item => item.Key == "cpuTuning:smu" && item.State == CapabilityState.Available) == true;
        if (CommandValidation.Validate(command) is not null || compatibilityDecision?.Mode != CompatibilityMode.Writable ||
            !capabilityAvailable ||
            !SupportsSmuSubmission(identity) ||
            cpuTuningTransport?.HasSmuLimitTransport != true || BackgroundWorkPaused || !CpuHardwareReadAllowed)
            return Failure(false, ErrorCode.CapabilityUnavailable, "smuSubmissionUnavailable");
        if ((smuSubmissionAcPower is null ? SystemPowerStatusReader.Read().AcPowerConnected : smuSubmissionAcPower()) is not true)
            return Failure(false, ErrorCode.ValidationFailed, "acPowerRequired");
        var telemetry = smuSubmissionTelemetry is null ? ReadTelemetryLocked(token) : smuSubmissionTelemetry();
        if (oc ? !IsSafeOcTelemetry(telemetry, DateTimeOffset.UtcNow) :
            telemetry.CpuTemperatureC is not double current || !double.IsFinite(current) || current >= 80)
            return Failure(false, ErrorCode.ValidationFailed, "cpuThermalHeadroomRequired");
        var (field, value) = command.Field switch
        {
            CpuSmuLimitField.StapmMilliwatts => (CpuTuningField.StapmWatts, (object)(command.Value / 1000d)),
            CpuSmuLimitField.FastPptMilliwatts => (CpuTuningField.FastPptWatts, (object)(command.Value / 1000d)),
            CpuSmuLimitField.SlowPptMilliwatts => (CpuTuningField.SlowPptWatts, (object)(command.Value / 1000d)),
            CpuSmuLimitField.VrmMilliamps => (CpuTuningField.VrmCurrentMilliamps, (object)command.Value),
            CpuSmuLimitField.RsmuTemperatureC => (CpuTuningField.RsmuTemperatureC, (object)command.Value),
            CpuSmuLimitField.OcEnabled => (CpuTuningField.OverclockEnabled, (object)(command.Value == 1)),
            CpuSmuLimitField.OcClockMhz => (CpuTuningField.OcClockMhz, (object)command.Value),
            CpuSmuLimitField.OcClockOffsetMhz => (CpuTuningField.OcClockOffsetMhz, (object)command.Value),
            CpuSmuLimitField.OcVoltageMillivolts => (CpuTuningField.OcVoltageMillivolts, (object)command.Value),
            _ => throw new ArgumentOutOfRangeException(nameof(command))
        };
        return SubmitCpuSmuCore(command, () => cpuTuningTransport.SubmitSmuLimitUnverifiedAsync(field, value, token), token);
    }

    internal static CommandResult SubmitCpuSmuCore(SubmitCpuSmuLimitCommand command, Func<Task> dispatch, CancellationToken token)
    {
        bool started = false;
        try
        {
            token.ThrowIfCancellationRequested();
            started = true;
            dispatch().GetAwaiter().GetResult();
            return new(command.OperationId, CommandState.Applied, null, RequiredUserAction.None, null, false)
            { Mutation = HardwareMutation.Changed, SubmissionStatus = "SubmittedUnverified", RestorationStatus = "Unavailable" };
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            var code = started ? ErrorCode.HardwareWriteFailed : ErrorCode.CancelledBeforeApply;
            return new(command.OperationId, started ? CommandState.RecoveryRequired : CommandState.Rejected, null, RequiredUserAction.None,
                ServiceError.Create(code, command.OperationId, false) with { Details = new() { ["reason"] = error.Message } }, false)
            { Mutation = started ? HardwareMutation.Unknown : HardwareMutation.NoMutation,
                SubmissionStatus = started ? "Unknown" : "NoMutation", RestorationStatus = "Unavailable" };
        }
    }
}
