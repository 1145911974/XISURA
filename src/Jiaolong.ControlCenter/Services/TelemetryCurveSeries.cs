namespace Jiaolong_ControlCenter.Services;

public readonly record struct TelemetryCurveSample(double Seconds, double Value, bool StartsSegment = false);

public sealed record TelemetryCurveFrame(IReadOnlyList<TelemetryCurveSample> Samples,
    double? HeadValue, double? HeadSeconds, double HeadOpacity);

public sealed class TelemetryCurveSeries(double windowSeconds)
{
    private const double HoldSeconds = 2;
    private const double SegmentGapSeconds = 3;
    private readonly List<TelemetryCurveSample> history = [];
    private readonly TelemetryTransition head = new();
    private double? target;
    private double lastSampleSeconds = double.NegativeInfinity;
    private DateTimeOffset? lastObservedAtUtc;
    private bool available;

    public bool UpdateSample(double? value, double now, bool animate, DateTimeOffset? observedAtUtc = null)
    {
        double sampleGap = available ? now - lastSampleSeconds : double.PositiveInfinity;
        if (observedAtUtc is { } observed)
        {
            if (lastObservedAtUtc is { } last)
            {
                sampleGap = (observed - last).TotalSeconds;
                if (sampleGap <= 0) return false;
            }
            lastObservedAtUtc = observed;
        }

        Advance(now, animate);
        if (head.Value is double visible && available)
            Commit(Math.Min(now, lastSampleSeconds + HoldSeconds), visible);

        if (value is not double next || !double.IsFinite(next))
        {
            target = head.Value;
            head.SetTarget(target, now, 0);
            available = false;
            return true;
        }

        bool startsSegment = !available || sampleGap > SegmentGapSeconds;
        if (startsSegment)
        {
            head.SetTarget(null, now, 0);
            Commit(now, next, true);
        }
        target = next;
        head.SetTarget(next, now, animate ? TelemetryTransition.LiveSampleDurationSeconds : 0);
        lastSampleSeconds = now;
        available = true;
        return true;
    }

    public TelemetryCurveFrame GetFrame(double now, bool animate) =>
        FillFrame(now, animate, new List<TelemetryCurveSample>(history.Count + 1));

    public TelemetryCurveFrame FillFrame(double now, bool animate, List<TelemetryCurveSample> destination)
    {
        Advance(now, animate);
        TelemetryCurveWindow.Trim(history, sample => sample.Seconds, now, windowSeconds, HoldSeconds);
        destination.Clear();
        int historyCount = history.Count;
        if (destination.Capacity < historyCount + 1)
            destination.Capacity = historyCount + 1;
        for (int i = 0; i < historyCount; i++)
            destination.Add(history[i]);

        double endSeconds = available ? Math.Min(now, lastSampleSeconds + HoldSeconds)
            : historyCount > 0 ? history[^1].Seconds : double.NegativeInfinity;
        if (head.Value is double value && endSeconds >= now - windowSeconds)
        {
            var end = new TelemetryCurveSample(endSeconds, value);
            if (destination.Count > 0 && endSeconds == destination[^1].Seconds)
                destination[^1] = end with { StartsSegment = destination[^1].StartsSegment };
            else if (destination.Count > 0)
                destination.Add(end);
        }
        double opacity = available ? Math.Clamp((HoldSeconds - (now - lastSampleSeconds)) / .5, 0, 1) : 0;
        return new(destination, available ? head.Value : null, available ? endSeconds : null, opacity);
    }

    public void HydrateHistory(
        IReadOnlyList<(DateTimeOffset CapturedAtUtc, double? Value)> samples,
        double now,
        DateTimeOffset nowUtc,
        double maxSegmentGapSeconds = 5.0)
    {
        history.Clear();
        target = null;
        available = false;
        lastObservedAtUtc = null;
        lastSampleSeconds = double.NegativeInfinity;
        head.SetTarget(null, now, 0);

        if (samples.Count == 0) return;
        var minUtc = nowUtc - TimeSpan.FromSeconds(windowSeconds + 2);
        var ordered = samples
            .Where(s => s.CapturedAtUtc >= minUtc && s.CapturedAtUtc <= nowUtc.AddSeconds(1))
            .OrderBy(s => s.CapturedAtUtc)
            .ToArray();

        foreach (var (capturedAtUtc, value) in ordered)
        {
            if (lastObservedAtUtc is { } prev && capturedAtUtc <= prev) continue;
            double sampleSeconds = now - (nowUtc - capturedAtUtc).TotalSeconds;
            if (value is not double next || !double.IsFinite(next))
            {
                available = false;
                lastObservedAtUtc = capturedAtUtc;
                continue;
            }

            bool startsSegment = !available ||
                (lastObservedAtUtc is { } prevValid && (capturedAtUtc - prevValid).TotalSeconds > maxSegmentGapSeconds);
            Commit(sampleSeconds, next, startsSegment);
            target = next;
            lastSampleSeconds = sampleSeconds;
            lastObservedAtUtc = capturedAtUtc;
            available = true;
        }

        if (available && target is double latest)
            head.SetTarget(latest, now, 0);
    }

    public double? SampleAtNormalizedPosition(double normalizedX, double now)
    {
        if (history.Count == 0 && head.Value is null) return null;
        double targetSeconds = (now - windowSeconds) + Math.Clamp(normalizedX, 0, 1) * windowSeconds;
        TelemetryCurveSample? closest = null;
        double bestDist = double.MaxValue;
        for (int i = 0; i < history.Count; i++)
        {
            var s = history[i];
            if (s.Seconds < now - windowSeconds - HoldSeconds) continue;
            double dist = Math.Abs(s.Seconds - targetSeconds);
            if (dist < bestDist)
            {
                bestDist = dist;
                closest = s;
            }
        }
        double endSeconds = available ? Math.Min(now, lastSampleSeconds + HoldSeconds)
            : history.Count > 0 ? history[^1].Seconds : double.NegativeInfinity;
        if (head.Value is double headVal && endSeconds >= now - windowSeconds)
        {
            double dist = Math.Abs(endSeconds - targetSeconds);
            if (dist <= bestDist)
            {
                bestDist = dist;
                closest = new TelemetryCurveSample(endSeconds, headVal);
            }
        }
        return bestDist <= 3.5 ? closest?.Value : null;
    }

    private void Advance(double now, bool animate)
    {
        if (!animate && target.HasValue) head.SetTarget(target, now, 0);
        else head.Advance(now);
    }

    private void Commit(double seconds, double value, bool startsSegment = false)
    {
        var sample = new TelemetryCurveSample(seconds, value, startsSegment);
        if (history.Count > 0 && history[^1].Seconds == seconds)
            history[^1] = sample with { StartsSegment = startsSegment || history[^1].StartsSegment };
        else history.Add(sample);
    }
}
