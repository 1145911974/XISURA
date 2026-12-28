using Jiaolong_ControlCenter.Services;

namespace Jiaolong.ControlCenter.Tests;

[TestClass]
public sealed class TelemetryCurveSmoothingTests
{
    [TestMethod]
    public void Monotone_cubic_spline_passes_through_points_without_overshoot_at_extrema()
    {
        var points = new TelemetryCurvePoint[]
        {
            new(0, 100),
            new(20, 100),
            new(40, 0),
            new(60, 0),
            new(80, 100),
            new(100, 100)
        };

        var segments = TelemetryCurveSmoothing.ComputeMonotoneCubicSegments(points, 0, 100);
        Assert.AreEqual(points.Length - 1, segments.Length);

        for (int i = 0; i < segments.Length; i++)
        {
            var seg = segments[i];
            Assert.AreEqual(points[i + 1].X, seg.End.X, 1e-9);
            Assert.AreEqual(points[i + 1].Y, seg.End.Y, 1e-9);
            Assert.IsTrue(seg.C1.Y is >= 0 and <= 100, $"Overshoot in C1 at span {i}: {seg.C1.Y}");
            Assert.IsTrue(seg.C2.Y is >= 0 and <= 100, $"Overshoot in C2 at span {i}: {seg.C2.Y}");
        }
    }

    [TestMethod]
    public void Gap_bridges_connect_disconnected_segments_and_extend_stale_tail_on_disconnect()
    {
        var samples = new TelemetryCurveSample[]
        {
            new(10, 40, StartsSegment: true),
            new(11, 55, StartsSegment: false),
            new(20, 65, StartsSegment: true),
            new(21, 70, StartsSegment: false)
        };

        var bridges = TelemetryCurveSmoothing.ComputeGapBridges(
            samples,
            now: 28,
            windowSeconds: 60,
            width: 300,
            height: 100,
            valueToY: v => 100 - v,
            holdSeconds: 2.0,
            out var tailStart,
            out var tailEnd);

        Assert.AreEqual(1, bridges.Length);
        Assert.IsTrue(bridges[0].To.X > bridges[0].From.X);
        Assert.IsNotNull(tailStart);
        Assert.IsNotNull(tailEnd);
        Assert.AreEqual(300d, tailEnd.Value.X, 1e-9);
        Assert.AreEqual(tailStart.Value.Y, tailEnd.Value.Y, 1e-9);
    }

    [TestMethod]
    public void Gap_bridges_emit_no_stale_tail_while_live_data_is_fresh()
    {
        var samples = new TelemetryCurveSample[]
        {
            new(26, 40, StartsSegment: true),
            new(27, 50, StartsSegment: false),
            new(28, 55, StartsSegment: false)
        };

        var bridges = TelemetryCurveSmoothing.ComputeGapBridges(
            samples,
            now: 29,
            windowSeconds: 60,
            width: 300,
            height: 100,
            valueToY: v => 100 - v,
            holdSeconds: 2.0,
            out var tailStart,
            out var tailEnd);

        Assert.AreEqual(0, bridges.Length);
        Assert.IsNull(tailStart);
        Assert.IsNull(tailEnd);
    }

    [TestMethod]
    public void Buffer_reusing_monotone_spline_matches_array_overload_exactly()
    {
        var cases = new TelemetryCurvePoint[][]
        {
            [new(0, 20), new(50, 80)],
            [new(0, 10), new(15, 45), new(30, 95), new(45, 5), new(60, 5), new(75, 70), new(90, 30)],
            [new(0, 100), new(20, 100), new(40, 0), new(60, 0), new(80, 100), new(100, 100)]
        };

        var output = new List<CubicBezierPoints>();
        double[] dx = Array.Empty<double>();
        double[] d = Array.Empty<double>();
        double[] m = Array.Empty<double>();

        foreach (var points in cases)
        {
            var expected = TelemetryCurveSmoothing.ComputeMonotoneCubicSegments(points, 0, 100);
            TelemetryCurveSmoothing.ComputeMonotoneCubicSegments(points, 0, 100, output, ref dx, ref d, ref m);
            Assert.AreEqual(expected.Length, output.Count);
            for (int i = 0; i < expected.Length; i++)
                Assert.AreEqual(expected[i], output[i]);
        }
    }

    [TestMethod]
    public void Buffer_reusing_gap_bridges_matches_array_overload_exactly()
    {
        var samples = new TelemetryCurveSample[]
        {
            new(5, 30, StartsSegment: true),
            new(6, 40, StartsSegment: false),
            new(15, 60, StartsSegment: true),
            new(16, 72, StartsSegment: false),
            new(25, 50, StartsSegment: true)
        };

        var expected = TelemetryCurveSmoothing.ComputeGapBridges(
            samples, 32, 60, 300, 100, v => 100 - v, 2.0, out var expStart, out var expEnd);

        var buffer = new List<CurveGapBridge>();
        TelemetryCurveSmoothing.ComputeGapBridges(
            samples, 32, 60, 300, 100, v => 100 - v, 2.0, buffer, out var actStart, out var actEnd);

        Assert.AreEqual(expected.Length, buffer.Count);
        for (int i = 0; i < expected.Length; i++)
            Assert.AreEqual(expected[i], buffer[i]);
        Assert.AreEqual(expStart, actStart);
        Assert.AreEqual(expEnd, actEnd);
    }

    [TestMethod]
    public void Adaptive_frame_interval_matches_active_motion_steady_scroll_and_stale_hold()
    {
        const double active = 1d / 30d;
        const double idle = 1d / 15d;

        Assert.AreEqual(active, TelemetryCurveSmoothing.ComputeAdaptiveFrameInterval(0.2, 260, 60, active, idle), 1e-9);
        Assert.AreEqual(active, TelemetryCurveSmoothing.ComputeAdaptiveFrameInterval(0.5, 260, 60, active, idle), 1e-9);
        Assert.AreEqual(active, TelemetryCurveSmoothing.ComputeAdaptiveFrameInterval(1.2, 720, 24, active, idle), 1e-9);
        Assert.AreEqual(1d / 20d, TelemetryCurveSmoothing.ComputeAdaptiveFrameInterval(1.2, 260, 60, active, idle), 1e-9);
        Assert.AreEqual(idle, TelemetryCurveSmoothing.ComputeAdaptiveFrameInterval(4.0, 260, 60, active, idle), 1e-9);
    }

    [TestMethod]
    public void Gap_bridges_emit_immediate_dashed_tail_when_head_is_unavailable()
    {
        var samples = new TelemetryCurveSample[]
        {
            new(28, 40, StartsSegment: true),
            new(29, 55, StartsSegment: false)
        };

        var bridges = TelemetryCurveSmoothing.ComputeGapBridges(
            samples,
            now: 29.5,
            windowSeconds: 60,
            width: 300,
            height: 100,
            valueToY: v => 100 - v,
            holdSeconds: 2.0,
            out var tailStart,
            out var tailEnd,
            headAvailable: false);

        Assert.AreEqual(0, bridges.Length);
        Assert.IsNotNull(tailStart);
        Assert.IsNotNull(tailEnd);
        Assert.AreEqual(300d, tailEnd.Value.X, 1e-9);
    }

    [TestMethod]
    public void Telemetry_curve_contains_no_reconnecting_badge_text()
    {
        var root = TestSourceRoot.Path;
        var xaml = File.ReadAllText(Path.Combine(root, "src", "Jiaolong.ControlCenter", "Controls", "TelemetryCurve.xaml"));
        var code = File.ReadAllText(Path.Combine(root, "src", "Jiaolong.ControlCenter", "Controls", "TelemetryCurve.xaml.cs"));
        Assert.IsFalse(xaml.Contains("重连中", StringComparison.Ordinal));
        Assert.IsFalse(xaml.Contains("StaleFallbackBadge", StringComparison.Ordinal));
        Assert.IsFalse(code.Contains("StaleFallbackBadge", StringComparison.Ordinal));
    }

    [TestMethod]
    public void Series_fill_frame_matches_get_frame_and_reuses_destination_list()
    {
        var series = new TelemetryCurveSeries(60);
        series.UpdateSample(42, 10, animate: false);
        series.UpdateSample(58, 11, animate: false);

        var buffer = new List<TelemetryCurveSample>(8);
        var filled = series.FillFrame(11.5, animate: false, buffer);
        var allocated = series.GetFrame(11.5, animate: false);

        Assert.AreSame(buffer, filled.Samples);
        Assert.AreEqual(allocated.HeadValue, filled.HeadValue);
        Assert.AreEqual(allocated.HeadSeconds, filled.HeadSeconds);
        Assert.AreEqual(allocated.HeadOpacity, filled.HeadOpacity);
        CollectionAssert.AreEqual(allocated.Samples.ToArray(), filled.Samples.ToArray());
    }
}
