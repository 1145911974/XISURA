using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;

namespace Jiaolong.Service.Home;

public static class HomeCapabilityCatalog
{
    internal static string PresetFieldCapability(string field) => field switch
    {
        "voltageBoostPercentSetting" => "voltageBoost",
        "voltageLockMillivoltsSetting" => "voltageLock",
        _ => field
    };

    public static IReadOnlyList<string> ControlKeys { get; } =
    [
        "performanceMode",
        "cpuTuning",
        "cpuTuning:curveOptimizer",
        "cpuTuning:smu",
        "cpuTuning:oc",
        "cpuTuning:pbo",
        "strongCooling",
        "fanControl",
        "keyboardLighting",
        "gpuVfCurve",
        "gpuMemoryOffset",
        "gpuCoreOffset",
        "gpuFrequencyLimit",
        "gpuPowerLimit",
        "quickSetting:wifi",
        "quickSetting:bluetooth",
        "quickSetting:touchpad",
        "quickSetting:fnLock",
        "quickSetting:lidLogo",
        "quickSetting:osd"
    ];

    public static string RequiredCapability(HardwareCommand command) => command switch
    {
        SetPerformanceModeCommand => "performanceMode",
        SetMuxModeCommand => "muxMode",
        SetCpuTuningCommand or SetCpuTuningBatchCommand or SubmitCpuOemLimitCommand or SubmitCpuSmuLimitCommand or SetBootProcessorLimitCommand => "cpuTuning",
        SetGpuVfCurveCommand => "gpuVfCurve",
        SetGpuMemoryOffsetCommand => "gpuMemoryOffset",
        SetGpuCoreOffsetCommand => "gpuCoreOffset",
        SetGpuFrequencyLimitCommand => "gpuFrequencyLimit",
        SetGpuVoltageBoostCommand => "gpuVoltageBoost",
        SetGpuVoltageLockCommand => "gpuVoltageLock",
        SetGpuPowerLimitCommand => "gpuPowerLimit",
        SetGpuPowerPolicyCommand => "gpuPowerLimit",
        SetLidLogoCommand => "quickSetting:lidLogo",
        SetStrongCoolingCommand => "strongCooling",
        SetFanControlCommand or ReleaseFanControlCommand => "fanControl",
        SetKeyboardLightingCommand or RestoreKeyboardLightingPreviewCommand => "keyboardLighting",
        SetQuickSettingCommand quick => QuickSettingKey(quick.Setting),
        _ => command.GetType().Name
    };

    public static string QuickSettingKey(QuickSettingKind setting) =>
        setting == QuickSettingKind.StrongCooling
            ? "strongCooling"
            : $"quickSetting:{ToLowerCamel(setting.ToString())}";

    public static CapabilityDescriptor[] ReadOnlyControls(string reason) =>
        ControlKeys.Select(key => new CapabilityDescriptor(key, CapabilityState.ReadOnly, reason)).ToArray();

    internal static CapabilityDescriptor[] WithFieldAvailability(CapabilityDescriptor[] items, FieldCapability[] fields) =>
        items.Select(item =>
        {
            string? fieldKey = item.Key switch
            {
                "cpuTuning:smu" => "advancedCpuTuning",
                "gpuFrequencyLimit" => "coreFrequencyLimitMhz",
                "gpuCoreOffset" => "coreOffsetKhz",
                "gpuMemoryOffset" => "memoryOffsetKhz",
                "gpuVfCurve" => "vfOffsetsKhz",
                _ => null
            };
            if (fieldKey is null || item.State != CapabilityState.Available) return item;
            // Independently verified scalars do not require the aggregate protocol.
            if (item.Key == "cpuTuning:smu" && fields.Any(field => field.Key is "pptWatts" or "mp1TemperatureC" or "tdcCurrentMilliamps" or "edcCurrentMilliamps" &&
                field is { Availability: CapabilityState.Available, Readable: true, Writable: true, VerifiedAtUtc: not null }))
                return item;
            var field = fields.FirstOrDefault(value => value.Key == fieldKey);
            if (field is { Availability: CapabilityState.Available, Writable: true }) return item;
            return item with
            {
                State = field?.Readable == true ? CapabilityState.ReadOnly : CapabilityState.Unavailable,
                Reason = fieldKey == "coreFrequencyLimitMhz" ? "gpuClockLimitReadbackUnavailable"
                    : field?.Source ?? "fieldCapabilityUnavailable"
            };
        }).ToArray();

    private static string ToLowerCamel(string value) =>
        value.Length == 0 ? value : char.ToLowerInvariant(value[0]) + value[1..];
}
