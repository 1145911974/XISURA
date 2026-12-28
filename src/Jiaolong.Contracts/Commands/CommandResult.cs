using System.Text.Json.Serialization;
using Jiaolong.Contracts.Errors;
using Jiaolong.Contracts.Models;

namespace Jiaolong.Contracts.Commands;

[JsonConverter(typeof(LowerCamelEnumConverter<CommandState>))]
public enum CommandState
{
    Queued,
    Validating,
    Applying,
    Applied,
    Rejected,
    RolledBack,
    RecoveryRequired
}

public enum RequiredUserAction
{
    None,
    Restart
}

public enum HardwareMutation { Unknown, NoMutation, Changed }

public sealed record PerformanceModeEvidence(
    DateTimeOffset CapturedAtUtc, string Source, int ResponseOffset,
    string RawResponseHex, byte? RawValue, PerformanceMode? ParsedMode,
    PerformanceMode? RequestedMode, string VerificationLevel)
{
    public IReadOnlyDictionary<string, string> EffectiveState { get; init; } = new Dictionary<string, string>();
    public string? BeforeRawResponseHex { get; init; }
    public byte? BeforeRawValue { get; init; }
}

public sealed record CommandResult(
    Guid OperationId,
    CommandState State,
    HardwareSnapshot? VerifiedState,
    RequiredUserAction RequiredAction,
    ServiceError? Error,
    bool IsReplay)
{
    // Reserved for a profile whose effective-state semantics have independent evidence.
    public PerformanceMode? VerifiedPerformanceMode { get; init; }
    public PerformanceModeEvidence? ModeEvidence { get; init; }
    public HardwareMutation Mutation { get; init; } = HardwareMutation.Unknown;
    public ControlExecutionState? ExecutionState { get; init; }
    public long? CatalogRevision { get; init; }
    public ClientControlSessionHandle? ClientSession { get; init; }
    public ClientSessionRecoveryAttachment? RecoveryAttachment { get; init; }
    public string? SubmissionStatus { get; init; }
    public string? RestorationStatus { get; init; }
    public RestrictedOcExitPreview? RestrictedOcExitPreview { get; init; }
    public CpuOcAdoptionPreview? CpuOcAdoptionPreview { get; init; }
}

public static class CommandValidation
{
    public static ServiceError? Validate(HardwareCommand command) => command switch
    {
        ApplyTurboBranchCommand branch when !Enum.IsDefined(branch.Tier) => ServiceError.Create(ErrorCode.ValidationFailed, command.OperationId, false),
        ReleaseTurboBranchCommand release when release.BranchOperationId == Guid.Empty => ServiceError.Create(ErrorCode.ValidationFailed, command.OperationId, false),
        SetCpuTuningCommand cpu => ValidateCpu(cpu.Plan),
        SetCpuTuningBatchCommand batch => ValidateCpuBatch(batch),
        AuthorizeCpuPresetFollowCommand authorization => ValidateCpuPresetFollow(authorization),
        ConfirmRestrictedOcExitCommand confirmation => confirmation.ChallengeId != Guid.Empty && confirmation.RiskConfirmed
            ? null : ServiceError.Create(ErrorCode.ValidationFailed, confirmation.OperationId, false),
        InspectRestrictedOcExitCommand => null,
        InspectCpuOcOwnershipCommand => null,
        SetBootProcessorLimitCommand boot => boot.RiskConfirmed && boot.LogicalProcessors is null or (>= 1 and <= 64)
            ? null : ServiceError.Create(ErrorCode.ValidationFailed, boot.OperationId, false),
        AdoptCpuOcOwnershipCommand adoption => adoption.ChallengeId != Guid.Empty && adoption.RiskConfirmed
            ? null : ServiceError.Create(ErrorCode.ValidationFailed, adoption.OperationId, false),
        SubmitCpuSmuLimitCommand smu => smu.RiskConfirmed && MatchesPresetSubmission(smu.PresetSubmission, smu.Value, smu.Field switch
        {
            CpuSmuLimitField.StapmMilliwatts => CpuUnverifiedSubmissionField.SmuStapmMilliwatts,
            CpuSmuLimitField.FastPptMilliwatts => CpuUnverifiedSubmissionField.SmuFastPptMilliwatts,
            CpuSmuLimitField.SlowPptMilliwatts => CpuUnverifiedSubmissionField.SmuSlowPptMilliwatts,
            CpuSmuLimitField.VrmMilliamps => CpuUnverifiedSubmissionField.SmuVrmMilliamps,
            CpuSmuLimitField.RsmuTemperatureC => CpuUnverifiedSubmissionField.SmuRsmuTemperatureC,
            _ => null
        }) && (smu.Field is not (CpuSmuLimitField.OcEnabled or CpuSmuLimitField.OcClockMhz or CpuSmuLimitField.OcVoltageMillivolts or CpuSmuLimitField.OcClockOffsetMhz) || smu.PresetSubmission is null) && (smu.Field switch
        {
            CpuSmuLimitField.StapmMilliwatts or CpuSmuLimitField.FastPptMilliwatts or CpuSmuLimitField.SlowPptMilliwatts => smu.Value is >= 45_000 and <= 120_000,
            CpuSmuLimitField.VrmMilliamps => smu.Value is >= 1_000 and <= 200_000,
            CpuSmuLimitField.RsmuTemperatureC => smu.Value is >= 40 and <= 100,
            CpuSmuLimitField.OcEnabled => smu.Value is 0 or 1,
            CpuSmuLimitField.OcClockMhz => smu.Value is >= 1800 and <= 5100,
            CpuSmuLimitField.OcClockOffsetMhz => smu.Value is >= -500 and <= 1000,
            CpuSmuLimitField.OcVoltageMillivolts => smu.Value is >= 800 and <= 1200 && smu.Value % 25 == 0,
            _ => false
        }) ? null : ServiceError.Create(ErrorCode.ValidationFailed, smu.OperationId, false),
        SubmitCpuOemLimitCommand oem => oem.RiskConfirmed && Enum.IsDefined(oem.Field) &&
            MatchesPresetSubmission(oem.PresetSubmission, oem.Value, oem.Field switch
            {
                CpuOemLimitField.TemperatureLimitC => CpuUnverifiedSubmissionField.OemTemperatureLimitC,
                CpuOemLimitField.SplWatts => CpuUnverifiedSubmissionField.OemSplWatts,
                CpuOemLimitField.SpptWatts => CpuUnverifiedSubmissionField.OemSpptWatts,
                _ => null
            }) &&
            (oem.Field == CpuOemLimitField.TemperatureLimitC ? oem.Value is >= 40 and <= 100 : oem.Value is >= 45 and <= 75)
            ? null : ServiceError.Create(ErrorCode.ValidationFailed, oem.OperationId, false),
        SetGpuFrequencyLimitCommand gpu => ValidateGpu(gpu.Megahertz),
        SetGpuVoltageBoostCommand voltage => voltage.RiskConfirmed && voltage.ExpectedPercent <= 100 && voltage.Percent <= 100
            ? null : ServiceError.Create(ErrorCode.ValidationFailed, Guid.Empty, false),
        SetGpuVoltageLockCommand voltageLock => voltageLock.RiskConfirmed && voltageLock.Millivolts is >= 300 and <= 1300
            ? null : ServiceError.Create(ErrorCode.ValidationFailed, voltageLock.OperationId, false),
        SetGpuPowerLimitCommand or SetGpuPowerPolicyCommand => ServiceError.Create(ErrorCode.CapabilityUnavailable, Guid.Empty, false),
        SetGpuVfCurveCommand vf => vf.RiskConfirmed && vf.ExpectedOffsetsKhz is { Length: 127 } && vf.ExpectedOffsetsKhz[0] == 0 &&
            vf.OffsetsKhz is { Length: 127 } && vf.OffsetsKhz[0] == 0 && vf.OffsetsKhz.Skip(1).All(value => value is >= -200_000 and <= 200_000)
            ? null : ServiceError.Create(ErrorCode.ValidationFailed, Guid.Empty, false),
        SetGpuMemoryOffsetCommand memory => memory.RiskConfirmed && memory.OffsetKhz is >= -1_000_000 and <= 3_000_000 &&
            memory.OffsetKhz % 1000 == 0 && memory.ExpectedOffsetKhz is >= -1_000_000 and <= 3_000_000
            ? null : ServiceError.Create(ErrorCode.ValidationFailed, Guid.Empty, false),
        SetGpuCoreOffsetCommand core => core.RiskConfirmed && core.OffsetKhz is >= -1_000_000 and <= 1_000_000 &&
            core.OffsetKhz % 1000 == 0 && core.ExpectedOffsetKhz is >= -1_000_000 and <= 1_000_000 &&
            (core.ExpectedVfOffsetsKhz is null || core.ExpectedVfOffsetsKhz is { Length: 127 } && core.ExpectedVfOffsetsKhz[0] == 0)
            ? null : ServiceError.Create(ErrorCode.ValidationFailed, Guid.Empty, false),
        SetFanControlCommand fan => ValidateFan(fan.Plan),
        SetKeyboardLightingCommand lighting => lighting.Plan?.IsValid() == true
            ? null : ServiceError.Create(ErrorCode.ValidationFailed, Guid.Empty, false),
        _ => null
    };

    private static ServiceError? ValidateCpuPresetFollow(AuthorizeCpuPresetFollowCommand command)
    {
        if (command.ConfigurationRevision < 0 || !command.RiskConfirmed || command.Bindings is not { Length: > 0 and <= 24 } ||
            command.Bindings.Any(reference => reference is null || reference.Revision <= 0 ||
                !Enum.IsDefined(reference.Key.Mode) || reference.Key.Slot is < 1 or > 3 ||
                !(reference.Field switch
                {
                    CpuUnverifiedSubmissionField.OemTemperatureLimitC or CpuUnverifiedSubmissionField.SmuRsmuTemperatureC => reference.Value is >= 40 and <= 100,
                    CpuUnverifiedSubmissionField.OemSplWatts or CpuUnverifiedSubmissionField.OemSpptWatts => reference.Value is >= 45 and <= 75,
                    CpuUnverifiedSubmissionField.SmuStapmMilliwatts or CpuUnverifiedSubmissionField.SmuFastPptMilliwatts or CpuUnverifiedSubmissionField.SmuSlowPptMilliwatts => reference.Value is >= 45_000 and <= 120_000,
                    CpuUnverifiedSubmissionField.SmuVrmMilliamps => reference.Value is >= 1_000 and <= 200_000,
                    _ => false
                })) ||
            command.Bindings.Select(reference => (reference.Key, reference.Field)).Distinct().Count() != command.Bindings.Length)
            return ServiceError.Create(ErrorCode.ValidationFailed, command.OperationId, false);
        return null;
    }

    private static bool MatchesPresetSubmission(PresetSubmissionReference? reference, int value, CpuUnverifiedSubmissionField? field) =>
        reference is null || reference.Revision > 0 && Enum.IsDefined(reference.Key.Mode) &&
        reference.Key.Slot is >= 1 and <= 3 && field.HasValue && reference.Field == field.Value && reference.Value == value;

    private static ServiceError? ValidateCpuBatch(SetCpuTuningBatchCommand batch)
    {
        if (batch.NativeMode is not (null or PerformanceMode.Quiet or PerformanceMode.Balanced or PerformanceMode.Turbo) ||
            !batch.RiskConfirmed || batch.Plans is not { Length: > 0 and <= 20 } ||
            batch.Plans.Any(plan => plan is null || ValidateCpu(plan) is not null))
            return ServiceError.Create(ErrorCode.ValidationFailed, Guid.Empty, false);
        // These commands address the same physical limits on the supported Dragon Range layout.
        bool Conflicts(params IEnumerable<double?>[] aliases)
        {
            var populated = aliases.Select(values => values.Where(value => value.HasValue).ToArray()).Where(values => values.Length > 0).ToArray();
            return populated.Length > 1 && populated.SelectMany(values => values).Distinct().Take(2).Count() > 1;
        }
        if (batch.Plans.Any(plan => plan.BoostPolicy is not null) && batch.Plans.Any(plan => plan.BoostEnabled is not null) ||
            batch.Plans.Where(plan => plan.BoostPolicy is not null).Select(plan => plan.BoostPolicy).Distinct().Take(2).Count() > 1 ||
            Conflicts(batch.Plans.Select(plan => (double?)plan.SpptWatts), batch.Plans.Select(plan => plan.Advanced?.FastPptWatts), batch.Plans.Select(plan => plan.Advanced?.PptWatts)) ||
            Conflicts(batch.Plans.Select(plan => (double?)plan.TemperatureLimitC), batch.Plans.Select(plan => (double?)plan.Advanced?.Mp1TemperatureC), batch.Plans.Select(plan => (double?)plan.Advanced?.RsmuTemperatureC)) ||
            Conflicts(batch.Plans.Select(plan => (double?)plan.Advanced?.VrmCurrentMilliamps), batch.Plans.Select(plan => (double?)plan.Advanced?.TdcCurrentMilliamps)))
            return ServiceError.Create(ErrorCode.ValidationFailed, Guid.Empty, false);
        return null;
    }

    private static ServiceError? ValidateCpu(CpuTuningPlan plan)
    {
        if (plan.BoostPolicy is { IsValid: false } || plan.BoostPolicy is not null && plan.BoostEnabled is not null ||
            plan.TemperatureLimitC is < 40 or > 100 ||
            plan.SplWatts is < 1 or > 200 ||
            plan.SpptWatts is < 1 or > 250 ||
            plan.MaxFrequencyMhz is < 0 or > 6000 || plan.MaxFrequencyMhz is > 0 and < 500 ||
            plan.AcMaxFrequencyMhz is < 0 or > 6000 || plan.AcMaxFrequencyMhz is > 0 and < 500 ||
            plan.DcMaxFrequencyMhz is < 0 or > 6000 || plan.DcMaxFrequencyMhz is > 0 and < 500 ||
            plan.AcMinActiveCoresPercent is < 0 or > 100 ||
            plan.DcMinActiveCoresPercent is < 0 or > 100 ||
            plan.AcMinActiveCoresPercent.HasValue != plan.DcMinActiveCoresPercent.HasValue ||
            plan.EnabledCoreCount is < 1 or > 16 ||
            plan.NegativeCurveOptimizer is < -50 or > 0)
        {
            return ServiceError.Create(ErrorCode.ValidationFailed, Guid.Empty, false);
        }

        int curvePaths = (plan.NegativeCurveOptimizer.HasValue ? 1 : 0)
            + (plan.Advanced?.CurveOptimizerAll.HasValue == true ? 1 : 0)
            + (plan.Advanced?.PerCoreCurveOptimizer is { Count: > 0 } ? 1 : 0);
        if (curvePaths > 1 || (plan.Advanced is { } advanced && !ValidateAdvanced(advanced)))
            return ServiceError.Create(ErrorCode.ValidationFailed, Guid.Empty, false);

        return null;
    }

    private static bool ValidateAdvanced(AdvancedCpuTuningPlan plan) =>
        plan.OverclockEnabled is null && plan.OcClockMhz is null && plan.OcVoltageMillivolts is null && plan.PerCoreOcClockMhz is null &&
        plan.StapmWatts is not (< 1 or > 250) &&
        plan.FastPptWatts is not (< 1 or > 250) &&
        plan.SlowPptWatts is not (< 1 or > 250) &&
        plan.PptWatts is not (< 1 or > 250) &&
        plan.VrmCurrentMilliamps is not (< 1000 or > 200_000) &&
        plan.TdcCurrentMilliamps is not (< 1000 or > 200_000) &&
        plan.EdcCurrentMilliamps is not (< 1000 or > 200_000) &&
        plan.Mp1TemperatureC is not (< 40 or > 100) &&
        plan.RsmuTemperatureC is not (< 40 or > 100) &&
        plan.PboScalar is not (< 1 or > 10) &&
        plan.OcClockMhz is not (< 1800 or > 5100) &&
        plan.OcVoltageMillivolts is not (< 800 or > 1200) &&
        (plan.OcVoltageMillivolts is null || plan.OcVoltageMillivolts % 25 == 0) &&
        plan.CurveOptimizerAll is not (< -50 or > 0) &&
        (plan.PerCoreOcClockMhz is null || plan.PerCoreOcClockMhz.All(pair => pair.Key is >= 0 and < 8 && pair.Value is >= 1800 and <= 5100)) &&
        (plan.PerCoreCurveOptimizer is null || plan.PerCoreCurveOptimizer.All(pair => pair.Key is >= 0 and < 16 && pair.Value is >= -50 and <= 0));

    private static ServiceError? ValidateGpu(int? megahertz) =>
        megahertz is < 300 or > 5000
            ? ServiceError.Create(ErrorCode.ValidationFailed, Guid.Empty, false)
            : null;

    private static ServiceError? ValidateFan(FanControlPlan? plan)
    {
        if (plan is null || plan.Strategy is not ("Auto" or "Curve" or "Fixed") ||
            plan.FixedRpm is < 1800 or > 5800 ||
            plan.MaximumRpm is < 1800 or > 5800 ||
            (plan.Strategy == "Fixed" && plan.FixedRpm is null) ||
            (plan.Strategy == "Auto" && plan.MaximumRpm is null) ||
            !(plan.Strategy != "Curve" && plan.Points is { Length: 0 }) && !ValidPoints(plan.Points) ||
            (plan.GpuPoints is not null && !ValidPoints(plan.GpuPoints)))
            return ServiceError.Create(ErrorCode.ValidationFailed, Guid.Empty, false);
        return null;
    }

    private static bool ValidPoints(FanPoint[]? points) =>
        points is { Length: >= 2 and <= 71 } &&
        points.All(point => point is not null && point.Percent is >= 0 and <= 100 && point.TemperatureC is >= 30 and <= 100) &&
        points.Zip(points.Skip(1)).All(pair => pair.First.TemperatureC < pair.Second.TemperatureC);
}
