using Jiaolong_ControlCenter.Services;

namespace Jiaolong.ControlCenter.Tests;

[TestClass]
public sealed class UiFrameTickerTests
{
    [TestMethod]
    public void ResolveInterval_picks_high_steady_or_stopped()
    {
        Assert.IsNull(UiFrameTicker.ResolveInterval(0, 0));
        Assert.AreEqual(UiFrameTicker.SteadyInterval, UiFrameTicker.ResolveInterval(0, 2));
        Assert.AreEqual(UiFrameTicker.HighInterval, UiFrameTicker.ResolveInterval(1, 0));
        Assert.AreEqual(UiFrameTicker.HighInterval, UiFrameTicker.ResolveInterval(1, 3));
        Assert.AreEqual(TimeSpan.FromMilliseconds(33), UiFrameTicker.HighInterval);
        Assert.AreEqual(TimeSpan.FromMilliseconds(66), UiFrameTicker.SteadyInterval);
    }

    [TestMethod]
    public void Telemetry_controls_route_frame_loops_through_UiFrameTicker()
    {
        var root = TestSourceRoot.Path;
        var paths = new[]
        {
            Path.Combine(root, "src", "Jiaolong.ControlCenter", "Controls", "TelemetryCurve.xaml.cs"),
            Path.Combine(root, "src", "Jiaolong.ControlCenter", "Controls", "CpuOperatingBoundaryV2.xaml.cs"),
            Path.Combine(root, "src", "Jiaolong.ControlCenter", "Prototype", "Controls", "HomeMonitorGrid.xaml.cs"),
            Path.Combine(root, "src", "Jiaolong.ControlCenter", "Prototype", "Controls", "MonitorPanel.xaml.cs"),
            Path.Combine(root, "src", "Jiaolong.ControlCenter", "Prototype", "Controls", "GpuWorkspaceV2.TelemetryMotion.cs"),
            Path.Combine(root, "src", "Jiaolong.ControlCenter", "Prototype", "Controls", "FanWorkspaceV2.xaml.cs")
        };

        foreach (var path in paths)
        {
            var code = File.ReadAllText(path);
            StringAssert.Contains(code, "UiFrameTicker.GetForQueue", Path.GetFileName(path));
        }

        // Only TelemetryCurve keeps a DispatcherQueue==null fallback to CompositionTarget.Rendering.
        foreach (var path in paths.Skip(1))
        {
            var code = File.ReadAllText(path);
            Assert.IsFalse(code.Contains("CompositionTarget.Rendering", StringComparison.Ordinal),
                $"{Path.GetFileName(path)} should not subscribe to CompositionTarget.Rendering");
        }
    }
}
