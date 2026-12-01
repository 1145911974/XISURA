using Jiaolong.Hardware.Mechrevo.Controls;

namespace Jiaolong.Hardware.Tests;

[TestClass]
public sealed class RyzenSmuOcSubmissionTests
{
    [TestMethod]
    public void Dragon_range_oc_uses_one_rsmu_command_with_the_user_value()
    {
        var transport = new FakeTransport();
        (CpuTuningField Field, object Value, uint Command, uint Argument)[] cases =
        [
            (CpuTuningField.OverclockEnabled, true, 0x5D, 0),
            (CpuTuningField.OverclockEnabled, false, 0x5E, 0),
            (CpuTuningField.OcClockOffsetMhz, -500, 0x5F, unchecked((uint)-500)),
            (CpuTuningField.OcClockOffsetMhz, 0, 0x5F, 0),
            (CpuTuningField.OcClockOffsetMhz, 1000, 0x5F, 1000),
            (CpuTuningField.OcVoltageMillivolts, 1000, 0x61, 1000)
        ];
        foreach (var item in cases)
        {
            var write = RyzenSmuOcSubmission.Build(item.Field, item.Value);
            transport.WriteAdvancedLimit(write, CancellationToken.None);
            Assert.AreEqual(new RyzenSmuLimitWrite(false, item.Command, item.Argument), transport.Writes[^1]);
            Assert.IsNull(transport.Writes[^1].FallbackRsmu);
        }
        Assert.AreEqual(cases.Length, transport.Writes.Count);
    }

    [TestMethod]
    public void Rejects_unmapped_per_core_and_invalid_types_or_values()
    {
        (CpuTuningField Field, object? Value)[] cases =
        [
            (CpuTuningField.OverclockEnabled, 1),
            (CpuTuningField.OcClockMhz, 3800),
            (CpuTuningField.OcClockMhz, 1799),
            (CpuTuningField.OcClockMhz, 5101),
            (CpuTuningField.OcClockMhz, 3800d),
            (CpuTuningField.OcClockOffsetMhz, -501),
            (CpuTuningField.OcClockOffsetMhz, 1001),
            (CpuTuningField.OcClockOffsetMhz, 100d),
            (CpuTuningField.OcVoltageMillivolts, 799),
            (CpuTuningField.OcVoltageMillivolts, 1201),
            (CpuTuningField.OcVoltageMillivolts, 1001),
            (CpuTuningField.PerCoreOcClockMhz, new Dictionary<int, int> { [0] = 3800 }),
            (CpuTuningField.OcVoltageMillivolts, null)
        ];
        foreach (var item in cases)
            Assert.ThrowsExactly<ArgumentException>(() => RyzenSmuOcSubmission.Build(item.Field, item.Value));
    }

    private sealed class FakeTransport : ISmuCpuLimitTransport
    {
        public List<RyzenSmuLimitWrite> Writes { get; } = [];
        public CpuSmuLimitSnapshot ReadLimitSnapshot(CancellationToken cancellationToken) => throw new NotSupportedException();
        public void WriteAdvancedLimit(RyzenSmuLimitWrite write, CancellationToken cancellationToken) => Writes.Add(write);
    }
}
