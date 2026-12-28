namespace Jiaolong_ControlCenter.Services;

public readonly record struct TelemetryCurvePoint(double X, double Y);

public readonly record struct CubicBezierPoints(TelemetryCurvePoint C1, TelemetryCurvePoint C2, TelemetryCurvePoint End);

public readonly record struct CurveGapBridge(TelemetryCurvePoint From, TelemetryCurvePoint To);

/// <summary>
/// Pure math helpers for silky monotone-cubic Hermite curve interpolation (zero overshoot)
/// and graceful dashed bridge / stale hold-tail fallbacks during telemetry gaps or disconnects.
/// </summary>
public static class TelemetryCurveSmoothing
{
    public const double SinglePointAnchorSpanPx = 6.0;

    public static CubicBezierPoints[] ComputeMonotoneCubicSegments(
        IReadOnlyList<TelemetryCurvePoint> points,
        double minY,
        double maxY)
    {
        if (points.Count < 2) return [];
        var output = new List<CubicBezierPoints>(points.Count - 1);
        double[] dx = Array.Empty<double>();
        double[] d = Array.Empty<double>();
        double[] m = Array.Empty<double>();
        ComputeMonotoneCubicSegments(points, minY, maxY, output, ref dx, ref d, ref m);
        return output.ToArray();
    }

    public static void ComputeMonotoneCubicSegments(
        IReadOnlyList<TelemetryCurvePoint> points,
        double minY,
        double maxY,
        List<CubicBezierPoints> output,
        ref double[] scratchDx,
        ref double[] scratchD,
        ref double[] scratchM)
    {
        output.Clear();
        int count = points.Count;
        if (count < 2) return;

        double lo = Math.Min(minY, maxY);
        double hi = Math.Max(minY, maxY);

        if (count == 2)
        {
            var p0 = points[0];
            var p1 = points[1];
            double midX = (p0.X + p1.X) * 0.5;
            output.Add(new(
                new TelemetryCurvePoint(midX, Math.Clamp(p0.Y, lo, hi)),
                new TelemetryCurvePoint(midX, Math.Clamp(p1.Y, lo, hi)),
                new TelemetryCurvePoint(p1.X, Math.Clamp(p1.Y, lo, hi))));
            return;
        }

        int spans = count - 1;
        if (scratchDx.Length < spans) scratchDx = new double[Math.Max(spans, 64)];
        if (scratchD.Length < spans) scratchD = new double[Math.Max(spans, 64)];
        if (scratchM.Length < count) scratchM = new double[Math.Max(count, 64)];

        var dx = scratchDx;
        var d = scratchD;
        for (int i = 0; i < spans; i++)
        {
            double spanX = points[i + 1].X - points[i].X;
            dx[i] = spanX;
            d[i] = Math.Abs(spanX) > 1e-6 ? (points[i + 1].Y - points[i].Y) / spanX : 0;
        }

        var m = scratchM;
        m[0] = d[0];
        m[count - 1] = d[spans - 1];
        for (int i = 1; i < count - 1; i++)
        {
            if (d[i - 1] == 0 || d[i] == 0 || Math.Sign(d[i - 1]) != Math.Sign(d[i]))
                m[i] = 0;
            else
                m[i] = (d[i - 1] + d[i]) * 0.5;
        }

        // Fritsch-Carlson monotonicity constraint: guarantees zero overshoot at sharp steps.
        for (int i = 0; i < spans; i++)
        {
            if (Math.Abs(d[i]) <= 1e-9)
            {
                m[i] = 0;
                m[i + 1] = 0;
                continue;
            }
            double alpha = m[i] / d[i];
            double beta = m[i + 1] / d[i];
            double sq = alpha * alpha + beta * beta;
            if (sq > 9.0)
            {
                double tau = 3.0 / Math.Sqrt(sq);
                m[i] = tau * alpha * d[i];
                m[i + 1] = tau * beta * d[i];
            }
        }

        for (int i = 0; i < spans; i++)
        {
            var p0 = points[i];
            var p1 = points[i + 1];
            double thirdDx = dx[i] / 3.0;
            double c1y = Math.Clamp(p0.Y + m[i] * thirdDx, lo, hi);
            double c2y = Math.Clamp(p1.Y - m[i + 1] * thirdDx, lo, hi);
            output.Add(new(
                new TelemetryCurvePoint(p0.X + thirdDx, c1y),
                new TelemetryCurvePoint(p1.X - thirdDx, c2y),
                new TelemetryCurvePoint(p1.X, Math.Clamp(p1.Y, lo, hi))));
        }
    }

    public static CurveGapBridge[] ComputeGapBridges(
        IReadOnlyList<TelemetryCurveSample> samples,
        double now,
        double windowSeconds,
        double width,
        double height,
        Func<double, double> valueToY,
        double holdSeconds,
        out TelemetryCurvePoint? staleTailStart,
        out TelemetryCurvePoint? staleTailEnd,
        bool headAvailable = true)
    {
        var output = new List<CurveGapBridge>(4);
        ComputeGapBridges(samples, now, windowSeconds, width, height, valueToY, holdSeconds, output, out staleTailStart, out staleTailEnd, headAvailable);
        return output.Count == 0 ? [] : output.ToArray();
    }

    public static void ComputeGapBridges(
        IReadOnlyList<TelemetryCurveSample> samples,
        double now,
        double windowSeconds,
        double width,
        double height,
        Func<double, double> valueToY,
        double holdSeconds,
        List<CurveGapBridge> output,
        out TelemetryCurvePoint? staleTailStart,
        out TelemetryCurvePoint? staleTailEnd,
        bool headAvailable = true)
    {
        output.Clear();
        staleTailStart = null;
        staleTailEnd = null;
        if (samples.Count == 0 || width <= 0 || height <= 0 || windowSeconds <= 0)
            return;

        for (int i = 1; i < samples.Count; i++)
        {
            if (!samples[i].StartsSegment) continue;
            var prev = samples[i - 1];
            var curr = samples[i];
            var from = new TelemetryCurvePoint(
                TelemetryCurveWindow.Position(prev.Seconds, now, windowSeconds) * width,
                Math.Clamp(valueToY(prev.Value), 0, height));
            var to = new TelemetryCurvePoint(
                TelemetryCurveWindow.Position(curr.Seconds, now, windowSeconds) * width,
                Math.Clamp(valueToY(curr.Value), 0, height));
            if (to.X >= 0 && from.X <= width && Math.Abs(to.X - from.X) > 0.5)
                output.Add(new CurveGapBridge(from, to));
        }

        var last = samples[^1];
        if ((!headAvailable || now - last.Seconds > holdSeconds) && last.Seconds >= now - windowSeconds)
        {
            double xLast = TelemetryCurveWindow.Position(last.Seconds, now, windowSeconds) * width;
            double yLast = Math.Clamp(valueToY(last.Value), 0, height);
            if (xLast < width - 0.5)
            {
                staleTailStart = new TelemetryCurvePoint(Math.Max(0, xLast), yLast);
                staleTailEnd = new TelemetryCurvePoint(width, yLast);
            }
        }
    }

    /// <summary>
    /// Selects a sub-pixel-aware frame interval: full active cadence during live sample transitions
    /// and on fast-scrolling windows, smooth 20–60fps matched to actual horizontal pixel motion
    /// between samples, and low idle cadence during stale reconnect holds.
    /// </summary>
    public static double ComputeAdaptiveFrameInterval(
        double sinceSampleSeconds,
        double viewportWidthPx,
        double windowSeconds,
        double activeInterval,
        double idleInterval)
    {
        if (sinceSampleSeconds <= TelemetryTransition.LiveSampleDurationSeconds + 0.12)
            return activeInterval;
        if (sinceSampleSeconds > 3.0)
            return idleInterval;
        double pxPerSec = viewportWidthPx > 0 && windowSeconds > 0 ? viewportWidthPx / windowSeconds : 0;
        if (pxPerSec <= 0)
            return activeInterval;
        return Math.Clamp(0.5 / pxPerSec, activeInterval, 1d / 20d);
    }
}
