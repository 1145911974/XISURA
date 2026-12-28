using Jiaolong_ControlCenter.Services;

namespace Jiaolong.ControlCenter.Tests;

[TestClass]
public sealed class DisplayRefreshRateServiceTests
{
    [TestMethod]
    public void SelectPowerRefreshRate_chooses_highest_on_ac_and_60hz_or_lowest_on_dc()
    {
        Assert.AreEqual(240, DisplayRefreshRateService.SelectPowerRefreshRate([60, 120, 240], onAcPower: true));
        Assert.AreEqual(60, DisplayRefreshRateService.SelectPowerRefreshRate([240, 60, 120], onAcPower: false));
        Assert.AreEqual(48, DisplayRefreshRateService.SelectPowerRefreshRate([48, 165], onAcPower: false));
        Assert.AreEqual(165, DisplayRefreshRateService.SelectPowerRefreshRate([48, 165], onAcPower: true));
    }

    [TestMethod]
    public void SelectPowerRefreshRate_returns_null_when_fewer_than_two_distinct_rates()
    {
        Assert.IsNull(DisplayRefreshRateService.SelectPowerRefreshRate([], onAcPower: true));
        Assert.IsNull(DisplayRefreshRateService.SelectPowerRefreshRate([60], onAcPower: true));
        Assert.IsNull(DisplayRefreshRateService.SelectPowerRefreshRate([60, 60], onAcPower: false));
    }
}
