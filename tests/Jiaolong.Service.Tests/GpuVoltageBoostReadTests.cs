using Jiaolong.Service.Home;

namespace Jiaolong.Service.Tests;

[TestClass]
public sealed class GpuVoltageBoostReadTests
{
    [TestMethod]
    public void Unsupported_voltage_boost_read_reports_failure_without_writing()
    {
        using var api = new NvapiVfInterop(_ => (_, _) => -104, () => [new IntPtr(1)]);
        Assert.ThrowsExactly<NvapiCallException>(() => api.ReadVoltageBoostPercent(new IntPtr(1)));
        Assert.IsFalse(api.WriteAttempted);
    }

    [TestMethod]
    public void Voltage_boost_reads_percent_without_write_access_and_rejects_invalid_driver_values()
    {
        foreach (uint percent in new uint[] { 0, 100, 101 })
        {
            using var api = new NvapiVfInterop(id => (gpu, bytes) =>
            {
                Assert.AreEqual(2649898145u, id);
                Assert.AreEqual(40, bytes.Length);
                Assert.AreEqual(40 | (1 << 16), BitConverter.ToInt32(bytes, 0));
                BitConverter.GetBytes(percent).CopyTo(bytes, 4);
                return 0;
            }, () => [new IntPtr(1)], hardwareAccessAllowed: () => false, hardwareReadAllowed: () => true);
            if (percent <= 100) Assert.AreEqual(percent, api.ReadVoltageBoostPercent(new IntPtr(1)));
            else Assert.ThrowsExactly<InvalidDataException>(() => api.ReadVoltageBoostPercent(new IntPtr(1)));
            Assert.IsFalse(api.WriteAttempted);
        }
    }
}
