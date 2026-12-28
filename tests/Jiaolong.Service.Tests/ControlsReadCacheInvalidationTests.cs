using Jiaolong.Contracts.Models;
using Jiaolong.Service.Home;

namespace Jiaolong.Service.Tests;

[TestClass]
public sealed class ControlsReadCacheInvalidationTests
{
    [TestMethod]
    public void All_direct_restore_recovery_and_dynamics_paths_invalidate_controls_read_cache()
    {
        var dir = Path.Combine(TestSourceRoot.Path, "src", "Jiaolong.Service", "Home");
        string[] requiredFiles =
        [
            "WindowsHomeHardwareProvider.CpuRestore.cs",
            "WindowsHomeHardwareProvider.WindowsPowerRestore.cs",
            "WindowsHomeHardwareProvider.Fan.cs",
            "WindowsHomeHardwareProvider.FanRecovery.cs",
            "WindowsHomeHardwareProvider.StrongCooling.cs",
            "WindowsHomeHardwareProvider.Lighting.cs",
            "WindowsHomeHardwareProvider.GpuRecovery.cs",
            "WindowsHomeHardwareProvider.GpuVoltageBoost.cs",
            "WindowsHomeHardwareProvider.GpuVoltageLock.cs"
        ];

        foreach (var file in requiredFiles)
        {
            var path = Path.Combine(dir, file);
            Assert.IsTrue(File.Exists(path), $"Missing expected file: {path}");
            var text = File.ReadAllText(path);
            StringAssert.Contains(text, "InvalidateControlsReadCache()", $"{file} must invalidate controlsReadCache on direct mutation/recovery paths.");
        }
    }

    [TestMethod]
    public void InvalidateControlsReadCache_clears_fresh_cache_immediately()
    {
        using var provider = new WindowsHomeHardwareProvider(() => { }, () => { }, () => []);
        var state = new HomeControlState(null, null, []);
        provider.SeedControlsReadCacheForTest(state, DateTimeOffset.UtcNow);
        Assert.IsTrue(provider.HasControlsReadCacheForTest);

        provider.InvalidateControlsReadCache();
        Assert.IsFalse(provider.HasControlsReadCacheForTest);
    }
}
