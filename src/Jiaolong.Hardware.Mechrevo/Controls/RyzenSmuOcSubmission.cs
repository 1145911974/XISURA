namespace Jiaolong.Hardware.Mechrevo.Controls;

// AM5_V1 / Dragon Range RSMU commands from GaoXanSheng/JiaolongControl,
// RyzenSmuController.cs at 0e5504769aa3f57fb6c5642802db40938b7b0125 (MIT).
// Encoding only: not a write authorization, a readback, or a recovery plan.
internal static class RyzenSmuOcSubmission
{
    internal static RyzenSmuLimitWrite Build(CpuTuningField field, object? value) => (field, value) switch
    {
        (CpuTuningField.OverclockEnabled, bool enabled) => new(false, enabled ? 0x5Du : 0x5Eu, 0),
        // Bounds match the existing command contract, not a verified device safety rating.
        // Upstream CLI calls 0x5F an offset; absolute MHz semantics remain unresolved.
        (CpuTuningField.OcClockMhz, _) => throw new ArgumentException("ocClockFieldSemanticsUncertain"),
        (CpuTuningField.OcClockOffsetMhz, int offset) when offset is >= -500 and <= 1000 => new(false, 0x5F, unchecked((uint)offset)),
        (CpuTuningField.OcVoltageMillivolts, int mv) when mv is >= 800 and <= 1200 && mv % 25 == 0 => new(false, 0x61, (uint)mv),
        _ => throw new ArgumentException("Unsupported CPU OC field or value.")
    };
}
