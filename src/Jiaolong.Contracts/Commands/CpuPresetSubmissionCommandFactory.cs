using Jiaolong.Contracts.Models;

namespace Jiaolong.Contracts.Commands;

public static class CpuPresetSubmissionCommandFactory
{
    public static HardwareCommand? Create(PresetSubmissionReference reference, Guid operationId, bool riskConfirmed)
    {
        HardwareCommand? command = reference.Field switch
        {
            CpuUnverifiedSubmissionField.OemTemperatureLimitC => new SubmitCpuOemLimitCommand(operationId, CpuOemLimitField.TemperatureLimitC, reference.Value, riskConfirmed),
            CpuUnverifiedSubmissionField.OemSplWatts => new SubmitCpuOemLimitCommand(operationId, CpuOemLimitField.SplWatts, reference.Value, riskConfirmed),
            CpuUnverifiedSubmissionField.OemSpptWatts => new SubmitCpuOemLimitCommand(operationId, CpuOemLimitField.SpptWatts, reference.Value, riskConfirmed),
            CpuUnverifiedSubmissionField.SmuStapmMilliwatts => new SubmitCpuSmuLimitCommand(operationId, CpuSmuLimitField.StapmMilliwatts, reference.Value, riskConfirmed),
            CpuUnverifiedSubmissionField.SmuFastPptMilliwatts => new SubmitCpuSmuLimitCommand(operationId, CpuSmuLimitField.FastPptMilliwatts, reference.Value, riskConfirmed),
            CpuUnverifiedSubmissionField.SmuSlowPptMilliwatts => new SubmitCpuSmuLimitCommand(operationId, CpuSmuLimitField.SlowPptMilliwatts, reference.Value, riskConfirmed),
            CpuUnverifiedSubmissionField.SmuVrmMilliamps => new SubmitCpuSmuLimitCommand(operationId, CpuSmuLimitField.VrmMilliamps, reference.Value, riskConfirmed),
            CpuUnverifiedSubmissionField.SmuRsmuTemperatureC => new SubmitCpuSmuLimitCommand(operationId, CpuSmuLimitField.RsmuTemperatureC, reference.Value, riskConfirmed),
            _ => null
        };
        return command switch
        {
            SubmitCpuOemLimitCommand oem => oem with { PresetSubmission = reference },
            SubmitCpuSmuLimitCommand smu => smu with { PresetSubmission = reference },
            _ => null
        };
    }
}
