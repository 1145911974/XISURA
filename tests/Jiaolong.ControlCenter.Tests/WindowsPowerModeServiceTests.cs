using Jiaolong_ControlCenter.Services;

namespace Jiaolong.ControlCenter.Tests;

[TestClass]
public sealed class WindowsPowerModeServiceTests
{
    [TestMethod]
    public void Overlay_guid_round_trips_all_supported_modes()
    {
        Assert.AreEqual(WindowsPowerMode.BestPowerEfficiency,
            WindowsPowerModeService.ResolveMode(WindowsPowerModeService.ToOverlayGuid(WindowsPowerMode.BestPowerEfficiency)));
        Assert.AreEqual(WindowsPowerMode.Balanced,
            WindowsPowerModeService.ResolveMode(WindowsPowerModeService.ToOverlayGuid(WindowsPowerMode.Balanced)));
        Assert.AreEqual(WindowsPowerMode.BestPerformance,
            WindowsPowerModeService.ResolveMode(WindowsPowerModeService.ToOverlayGuid(WindowsPowerMode.BestPerformance)));
    }

    [TestMethod]
    public void Balanced_and_unknown_guids_resolve_safely_to_balanced()
    {
        Assert.AreEqual(WindowsPowerMode.Balanced, WindowsPowerModeService.ResolveMode(Guid.Empty));
        Assert.AreEqual(WindowsPowerMode.Balanced, WindowsPowerModeService.ResolveMode(WindowsPowerModeService.BalancedSchemeGuid));
        Assert.AreEqual(WindowsPowerMode.Balanced, WindowsPowerModeService.ResolveMode(Guid.NewGuid()));
    }

    [TestMethod]
    public void Display_names_are_localized_chinese()
    {
        Assert.AreEqual("最佳能效", WindowsPowerModeService.DisplayName(WindowsPowerMode.BestPowerEfficiency));
        Assert.AreEqual("平衡", WindowsPowerModeService.DisplayName(WindowsPowerMode.Balanced));
        Assert.AreEqual("最佳性能", WindowsPowerModeService.DisplayName(WindowsPowerMode.BestPerformance));
    }
}
