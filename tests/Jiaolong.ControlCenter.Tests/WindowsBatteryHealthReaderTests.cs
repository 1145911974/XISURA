using Jiaolong_ControlCenter.Services;

namespace Jiaolong.ControlCenter.Tests;

[TestClass]
public sealed class WindowsBatteryHealthReaderTests
{
    [TestMethod]
    public void Absent_battery_formats_ac_only_summary()
    {
        Assert.IsNull(BatteryHealthSnapshot.Absent.HealthPercent);
        Assert.AreEqual("交流直供 / 未检测到电池", BatteryHealthSnapshot.Absent.FormatHealthSummary());
        Assert.AreEqual("—", BatteryHealthSnapshot.Absent.FormatCycleSummary());
    }

    [TestMethod]
    public void Health_percent_and_summaries_format_when_design_and_full_present()
    {
        var snap = new BatteryHealthSnapshot(true, 62000, 55800, 50000, 77, 15400, true, false);
        Assert.AreEqual(90, snap.HealthPercent);
        Assert.AreEqual("90%（55.8 / 62.0 Wh）", snap.FormatHealthSummary());
        Assert.AreEqual("77 次循环 · 已接通电源", snap.FormatCycleSummary());
    }

    [TestMethod]
    public void Health_percent_clamps_and_handles_missing_design_capacity()
    {
        var over = new BatteryHealthSnapshot(true, 50000, 52000, 52000, 2, 15800, true, true);
        Assert.AreEqual(100, over.HealthPercent);
        Assert.AreEqual("2 次循环 · 充电中", over.FormatCycleSummary());

        var noDesign = new BatteryHealthSnapshot(true, null, 31970, 31120, 77, 15400, false, false);
        Assert.IsNull(noDesign.HealthPercent);
        Assert.AreEqual("满充 32.0 Wh · 15.40 V", noDesign.FormatHealthSummary());
        Assert.AreEqual("77 次循环 · 电池供电", noDesign.FormatCycleSummary());
    }
}
