using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Errors;
using Jiaolong.Contracts.Models;
using Jiaolong.Hardware.Abstractions.Compatibility;
using Jiaolong.Hardware.Mechrevo.Controls;
using Jiaolong.Hardware.Mechrevo.Wmi;

namespace Jiaolong.Service.Home;

public sealed partial class WindowsHomeHardwareProvider
{
    private CommandResult ExecuteCpuOemSubmissionLocked(SubmitCpuOemLimitCommand command, CancellationToken token)
    {
        if (CommandValidation.Validate(command) is not null || compatibilityDecision?.Mode != CompatibilityMode.Writable ||
            compatibilityDecision.Capabilities.Items.All(item => item.Key != "cpuTuning" || item.State != CapabilityState.Available) ||
            cpuTuningTransport is null || BackgroundWorkPaused || !CpuHardwareReadAllowed)
            return OemSubmissionFailure(command, false, ErrorCode.CapabilityUnavailable, "oemSubmissionUnavailable");
        if (SystemPowerStatusReader.Read().AcPowerConnected is not true)
            return OemSubmissionFailure(command, false, ErrorCode.ValidationFailed, "acPowerRequired");
        var temperature = ReadTelemetryLocked(token).CpuTemperatureC;
        if (temperature is not double current || !double.IsFinite(current) || current >= 80)
            return OemSubmissionFailure(command, false, ErrorCode.ValidationFailed, "cpuThermalHeadroomRequired");
        var field = command.Field switch
        {
            CpuOemLimitField.TemperatureLimitC => CpuTuningField.TemperatureLimitC,
            CpuOemLimitField.SplWatts => CpuTuningField.SplWatts,
            CpuOemLimitField.SpptWatts => CpuTuningField.SpptWatts,
            _ => throw new ArgumentOutOfRangeException(nameof(command))
        };
        return SubmitCpuOemCore(command, () => cpuTuningTransport.SubmitOemLimitUnverifiedAsync(field, command.Value, token), token);
    }

    private static CommandResult SubmitCpuOemCore(SubmitCpuOemLimitCommand command, Func<Task<MiReadResult>> dispatch, CancellationToken token)
    {
        bool dispatchStarted = false;
        try
        {
            token.ThrowIfCancellationRequested();
            dispatchStarted = true;
            var response = dispatch().GetAwaiter().GetResult();
            if (response.Quality != DataQuality.Good)
                return OemSubmissionFailure(command, response.Reason != "writeTransportUnavailable", ErrorCode.HardwareWriteFailed, response.Reason ?? "oemResponseUnknown");
            return new(command.OperationId, CommandState.Applied, null, RequiredUserAction.None, null, false)
            { Mutation = HardwareMutation.Changed, SubmissionStatus = "SubmittedUnverified", RestorationStatus = "Unavailable" };
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            bool attempted = error.Data["miWriteAttempted"] is bool known ? known : dispatchStarted;
            return OemSubmissionFailure(command, attempted,
                attempted ? ErrorCode.HardwareWriteFailed : ErrorCode.CancelledBeforeApply, error.Message);
        }
    }

    private static CommandResult OemSubmissionFailure(SubmitCpuOemLimitCommand command, bool attempted, ErrorCode code, string reason) =>
        new(command.OperationId, attempted ? CommandState.RecoveryRequired : CommandState.Rejected, null, RequiredUserAction.None,
            ServiceError.Create(code, command.OperationId, false) with { Details = new() { ["reason"] = reason } }, false)
        { Mutation = attempted ? HardwareMutation.Unknown : HardwareMutation.NoMutation,
            SubmissionStatus = attempted ? "Unknown" : "NoMutation", RestorationStatus = "Unavailable" };
}
