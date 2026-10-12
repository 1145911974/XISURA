using Jiaolong.Contracts.Models;

namespace Jiaolong.Service.Home;

public sealed partial class WindowsHomeHardwareProvider
{
    private FieldCapability[] CreateFieldCapabilities(CapabilityDescriptor[] items, CpuTuningState? cpu)
    {
        bool Available(string key) => items.Any(item => item.Key == key && item.State == CapabilityState.Available);
        bool GpuOffsetReadable(bool memory)
        {
            var state = gpuVfCache;
            if (state is null || state.Error is not null || state.Nodes.Length != 127) return false;
            int? offset = memory ? state.MemoryOffsetKhz : state.CoreOffsetKhz;
            int? minimum = memory ? state.MemoryMinimumOffsetKhz : state.CoreMinimumOffsetKhz;
            int? maximum = memory ? state.MemoryMaximumOffsetKhz : state.CoreMaximumOffsetKhz;
            return offset.HasValue && minimum.HasValue && maximum.HasValue &&
                Math.Max(-200_000, minimum.Value) <= Math.Min(200_000, maximum.Value) &&
                offset.Value >= minimum.Value && offset.Value <= maximum.Value;
        }
        bool vfReadable = gpuVfCache is { Error: null, Nodes.Length: 127 };
        bool coreReadable = GpuOffsetReadable(memory: false);
        bool memoryReadable = GpuOffsetReadable(memory: true);
        var result = new List<FieldCapability>();
        void Add(string field, string capability, bool readable, double? minimum, double? maximum, string unit, string source, bool writable = true,
            string modeSideEffect = "PreservesSelectedMode")
        {
            bool available = Available(capability) && writable;
            result.Add(new(field, available ? CapabilityState.Available : readable ? CapabilityState.ReadOnly : CapabilityState.Unavailable,
                readable, available, minimum, maximum, minimum.HasValue ? 1 : null, unit, source,
                modeSideEffect, available ? DateTimeOffset.UtcNow : null, 0));
        }
        Add("acMaxFrequencyMhz", "cpuTuning", cpu?.AcFrequency() is not null, 0, 6000, "MHz", "windowsPowerApi", cpu is not null);
        Add("dcMaxFrequencyMhz", "cpuTuning", cpu?.DcFrequency() is not null, 0, 6000, "MHz", "windowsPowerApi", cpu is not null);
        Add("isBoostEnabled", "cpuTuning", cpu?.BoostEnabled is not null, null, null, "", "windowsPowerApi", cpu?.BoostEnabled is not null);
        Add("windowsPowerSchemeId", "cpuTuning", cpu?.WindowsPowerSchemeId is not null, null, null, "", "windowsPowerApi", cpu is not null);
        Add("acMinActiveCoresPercent", "cpuTuning", cpu?.AcMinActiveCoresPercent is not null, 0, 100, "%", "windowsPowerApi", cpu?.AcMinActiveCoresPercent is not null);
        Add("dcMinActiveCoresPercent", "cpuTuning", cpu?.DcMinActiveCoresPercent is not null, 0, 100, "%", "windowsPowerApi", cpu?.DcMinActiveCoresPercent is not null);
        // OEM setters can select custom/Turbo internally; no verified preserve-mode mapping exists yet.
        Add("temperatureLimitC", "cpuTuning", cpu?.TemperatureLimitC is not null, null, null, "°C", "oemModeSideEffectUnknown", false, "Unknown");
        Add("splWatts", "cpuTuning", cpu?.SplWatts is not null, null, null, "W", "oemModeSideEffectUnknown", false, "Unknown");
        Add("spptWatts", "cpuTuning", cpu?.SpptWatts is not null, null, null, "W", "oemModeSideEffectUnknown", false, "Unknown");
        Add("negativeCurveOptimizer", "cpuTuning:curveOptimizer", cpu?.HasCompleteCurveValues() == true, -30, 0, "", "hardwareReadback", cpu?.HasCompleteCurveValues() == true);
        Add("pboScalar", "cpuTuning:pbo", cpu?.PboScalar is >= 1 and <= 10, 1, 10, "", "hardwareReadback", cpu?.PboScalar is >= 1 and <= 10);
        Add("advancedCpuTuning", "cpuTuning:smu", cpu?.AdvancedLimits is not null, null, null, "", "advancedProtocolUnsupported", false);
        Add("coreFrequencyLimitMhz", "gpuFrequencyLimit", false, gpuClockState?.MinimumMhz, gpuClockState?.MaximumMhz, "MHz", "nvidiaSmiRangeOnly", false);
        Add("coreOffsetKhz", "gpuCoreOffset", coreReadable, -200000, 200000, "kHz",
            coreReadable ? "nvapiReadback" : gpuVfCache?.Error ?? "gpuCoreOffsetReadFailed", coreReadable);
        Add("memoryOffsetKhz", "gpuMemoryOffset", memoryReadable, -200000, 200000, "kHz",
            memoryReadable ? "nvapiReadback" : gpuVfCache?.Error ?? "gpuMemoryOffsetReadFailed", memoryReadable);
        Add("vfOffsetsKhz", "gpuVfCurve", vfReadable, null, null, "kHz",
            vfReadable ? "nvapiReadback" : gpuVfCache?.Error ?? "gpuVfReadFailed", vfReadable);
        foreach (string field in new[] { "strategy", "maximumRpm", "fixedRpm", "cpu", "gpu", "shared", "isShared" })
            Add(field, "fanControl", false, field is "maximumRpm" or "fixedRpm" ? 1500 : null,
                field is "maximumRpm" or "fixedRpm" ? 6000 : null, "", "ecSubmission");
        Add("strongCooling", "strongCooling", false, null, null, "", "ecSubmission");
        foreach (string field in new[] { "effect", "brightness", "hex", "speed", "logo" })
            Add(field, "keyboardLighting", false, field == "brightness" ? 0 : null, field == "brightness" ? 3 : null, "", "oemLightingSubmission");
        return result.ToArray();
    }
}
