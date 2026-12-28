using System.Diagnostics;
using Jiaolong_ControlCenter.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using Windows.UI.ViewManagement;

namespace Jiaolong_ControlCenter.Controls;

public sealed partial class TelemetryCurve : UserControl
{
    private const double HoldSeconds = 2.0;
    private const double ImmediateTailDelaySeconds = 1.4;
    private const double ActiveFrameInterval = 1d / 30d;
    private const double IdleFallbackFrameInterval = 1d / 15d;
    private const double VisibilityCheckIntervalSeconds = 0.25;

    private readonly Stopwatch clock = Stopwatch.StartNew();
    private readonly UISettings settings = new();
    private TelemetryCurveSeries series = new(60);
    private double windowSeconds = 60;
    private bool subscribed;
    private bool usingTicker;
    private UiFrameRate currentTickerRate = UiFrameRate.Steady;
    private bool reducedMotion;
    private double lastDrawSeconds = double.NegativeInfinity;
    private double lastSampleSeconds = double.NegativeInfinity;
    private double lastVisibilityCheckSeconds = double.NegativeInfinity;
    private bool cachedVisible;
    private double? hoveredNormalizedX;
    private bool isHoverInteractive;
    private readonly RectangleGeometry viewportClip = new();
    private readonly PathGeometry lineGeometry = new();
    private readonly PathGeometry areaGeometry = new();
    private readonly PathGeometry bridgeGeometry = new();
    private readonly List<TelemetryCurvePoint> segmentBuffer = new(64);
    private readonly List<TelemetryCurveSample> frameSampleBuffer = new(128);
    private readonly List<CubicBezierPoints> bezierBuffer = new(64);
    private readonly List<CurveGapBridge> bridgeBuffer = new(8);
    private double[] scratchDx = Array.Empty<double>();
    private double[] scratchD = Array.Empty<double>();
    private double[] scratchM = Array.Empty<double>();
    public double? DisplayedValue { get; private set; }
    public double HeadOpacity => HeadPoint.Opacity;
    public event EventHandler? FrameRendered;

    public TelemetryCurve()
    {
        InitializeComponent();
        Viewport.Clip = viewportClip;
        CurveLine.Data = lineGeometry;
        CurveArea.Data = areaGeometry;
        CurveGapBridge.Data = bridgeGeometry;
        Loaded += (_, _) => { InvalidateVisibilityCache(); Draw(); StartMotion(); };
        Unloaded += (_, _) => { InvalidateVisibilityCache(); StopMotion(); };
        SizeChanged += (_, _) => { InvalidateVisibilityCache(); Draw(); };
        PointerMoved += OnPointerMoved;
        PointerExited += OnPointerExited;
    }

    public static readonly DependencyProperty LineBrushProperty = DependencyProperty.Register(
        nameof(LineBrush), typeof(Brush), typeof(TelemetryCurve), new PropertyMetadata(null));
    public static readonly DependencyProperty AccentBrushProperty = DependencyProperty.Register(
        nameof(AccentBrush), typeof(Brush), typeof(TelemetryCurve), new PropertyMetadata(null));
    public static readonly DependencyProperty AreaBrushProperty = DependencyProperty.Register(
        nameof(AreaBrush), typeof(Brush), typeof(TelemetryCurve), new PropertyMetadata(null));
    public Brush? LineBrush { get => (Brush?)GetValue(LineBrushProperty); set => SetValue(LineBrushProperty, value); }
    public Brush? AccentBrush { get => (Brush?)GetValue(AccentBrushProperty); set => SetValue(AccentBrushProperty, value); }
    public Brush? AreaBrush { get => (Brush?)GetValue(AreaBrushProperty); set => SetValue(AreaBrushProperty, value); }
    public double MinimumValue { get; set; }
    public double MaximumValue { get; set; } = 100;
    public string HoverUnit { get; set; } = "";
    public string HoverFormat { get; set; } = "0";
    public bool IsHoverInteractive
    {
        get => isHoverInteractive;
        set
        {
            isHoverInteractive = value;
            IsHitTestVisible = value;
        }
    }
    public double WindowSeconds
    {
        get => windowSeconds;
        set
        {
            if (value <= 0 || !double.IsFinite(value)) throw new ArgumentOutOfRangeException(nameof(value));
            if (value == windowSeconds) return;
            windowSeconds = value;
            series = new(value);
        }
    }
    public bool ReducedMotion
    {
        get => reducedMotion;
        set { reducedMotion = value; Draw(); if (value) StopMotion(); else StartMotion(); }
    }

    public void HydrateHistory(IReadOnlyList<(DateTimeOffset CapturedAtUtc, double? Value)> samples)
    {
        if (samples.Count == 0) return;
        lastSampleSeconds = clock.Elapsed.TotalSeconds;
        series.HydrateHistory(samples, lastSampleSeconds, DateTimeOffset.UtcNow);
        Draw();
        EnsureDesiredMotionRate();
    }

    public void UpdateSample(double? value, DateTimeOffset? observedAtUtc = null)
    {
        double now = clock.Elapsed.TotalSeconds;
        if (!series.UpdateSample(value, now, CanAnimate, observedAtUtc)) return;
        lastSampleSeconds = now;
        Draw();
        EnsureDesiredMotionRate();
    }

    public double? GetSampleAtNormalizedX(double normalizedX) =>
        series.SampleAtNormalizedPosition(normalizedX, clock.Elapsed.TotalSeconds);

    public void SetExternalHover(double? normalizedX, bool showBadge = false)
    {
        hoveredNormalizedX = normalizedX is double x ? Math.Clamp(x, 0, 1) : null;
        if (!showBadge) HoverTooltip.Opacity = 0;
        UpdateHoverVisuals(clock.Elapsed.TotalSeconds, showBadge);
    }

    private void OnPointerMoved(object sender, PointerRoutedEventArgs e)
    {
        if (!isHoverInteractive || ActualWidth <= 0) return;
        var pos = e.GetCurrentPoint(this).Position;
        hoveredNormalizedX = Math.Clamp(pos.X / ActualWidth, 0, 1);
        UpdateHoverVisuals(clock.Elapsed.TotalSeconds, showBadge: true);
    }

    private void OnPointerExited(object sender, PointerRoutedEventArgs e)
    {
        hoveredNormalizedX = null;
        UpdateHoverVisuals(clock.Elapsed.TotalSeconds, showBadge: false);
    }

    private bool CanAnimate => !reducedMotion && settings.AnimationsEnabled;

    private void InvalidateVisibilityCache() => lastVisibilityCheckSeconds = double.NegativeInfinity;

    private bool Visible()
    {
        double now = clock.Elapsed.TotalSeconds;
        if (now - lastVisibilityCheckSeconds < VisibilityCheckIntervalSeconds)
            return cachedVisible;
        lastVisibilityCheckSeconds = now;
        if (!IsLoaded || XamlRoot?.IsHostVisible != true)
            return cachedVisible = false;
        for (DependencyObject? parent = this; parent is not null; parent = VisualTreeHelper.GetParent(parent))
        {
            if (parent is UIElement { Visibility: Visibility.Collapsed })
                return cachedVisible = false;
        }
        return cachedVisible = true;
    }

    private UiFrameRate DesiredTickerRate(double sinceSample)
    {
        if (sinceSample <= TelemetryTransition.LiveSampleDurationSeconds + 0.12)
            return UiFrameRate.High;
        double pxPerSec = ActualWidth > 0 && windowSeconds > 0 ? ActualWidth / windowSeconds : 0;
        return pxPerSec >= 24 ? UiFrameRate.High : UiFrameRate.Steady;
    }

    private void EnsureDesiredMotionRate()
    {
        if (!CanAnimate || !Visible()) { StopMotion(); return; }
        double sinceSample = double.IsNegativeInfinity(lastSampleSeconds)
            ? double.PositiveInfinity
            : clock.Elapsed.TotalSeconds - lastSampleSeconds;
        var desired = DesiredTickerRate(sinceSample);
        if (!subscribed)
        {
            StartMotion();
            return;
        }
        if (usingTicker && desired != currentTickerRate && DispatcherQueue is { } queue)
        {
            currentTickerRate = desired;
            UiFrameTicker.GetForQueue(queue).SetSubscription(this, OnTickFrame, desired);
        }
    }

    private void StartMotion()
    {
        if (subscribed || !CanAnimate || !Visible()) return;
        double sinceSample = double.IsNegativeInfinity(lastSampleSeconds)
            ? double.PositiveInfinity
            : clock.Elapsed.TotalSeconds - lastSampleSeconds;
        if (DispatcherQueue is { } queue)
        {
            currentTickerRate = DesiredTickerRate(sinceSample);
            UiFrameTicker.GetForQueue(queue).SetSubscription(this, OnTickFrame, currentTickerRate);
            usingTicker = true;
            subscribed = true;
            return;
        }
        CompositionTarget.Rendering += OnRendering;
        usingTicker = false;
        subscribed = true;
    }

    private void StopMotion()
    {
        if (!subscribed) return;
        if (usingTicker)
        {
            if (DispatcherQueue is { } queue)
                UiFrameTicker.GetForQueue(queue).Unsubscribe(this);
            usingTicker = false;
        }
        else
        {
            CompositionTarget.Rendering -= OnRendering;
        }
        subscribed = false;
    }

    private void OnTickFrame()
    {
        OnRendering(null, EventArgs.Empty);
        if (subscribed && usingTicker && DispatcherQueue is { } queue)
        {
            double sinceSample = double.IsNegativeInfinity(lastSampleSeconds)
                ? double.PositiveInfinity
                : clock.Elapsed.TotalSeconds - lastSampleSeconds;
            var desired = DesiredTickerRate(sinceSample);
            if (desired != currentTickerRate)
            {
                currentTickerRate = desired;
                UiFrameTicker.GetForQueue(queue).SetSubscription(this, OnTickFrame, desired);
            }
        }
    }

    private void OnRendering(object? sender, object args)
    {
        if (!Visible()) { StopMotion(); return; }
        double now = clock.Elapsed.TotalSeconds;
        double sinceSample = now - lastSampleSeconds;
        if (!double.IsNegativeInfinity(lastSampleSeconds) && sinceSample > windowSeconds + 2.0)
        {
            StopMotion();
            return;
        }
        double minInterval = TelemetryCurveSmoothing.ComputeAdaptiveFrameInterval(
            sinceSample, ActualWidth, windowSeconds, ActiveFrameInterval, IdleFallbackFrameInterval);
        if (now - lastDrawSeconds < minInterval) return;
        if (!CanAnimate) { Draw(); StopMotion(); return; }
        Draw();
    }

    private void Draw()
    {
        if (Viewport is null || ActualWidth <= 0 || ActualHeight <= 0) return;
        double now = clock.Elapsed.TotalSeconds;
        lastDrawSeconds = now;
        var frame = series.FillFrame(now, CanAnimate, frameSampleBuffer);
        var bounds = new Rect(0, 0, ActualWidth, ActualHeight);
        if (viewportClip.Rect != bounds) viewportClip.Rect = bounds;

        int figureCount = 0;
        int sampleCount = frame.Samples.Count;
        int idx = 0;
        while (idx < sampleCount)
        {
            segmentBuffer.Clear();
            var first = frame.Samples[idx];
            segmentBuffer.Add(new TelemetryCurvePoint(TelemetryCurveWindow.Position(first.Seconds, now, windowSeconds) * ActualWidth, Y(first.Value)));
            idx++;
            while (idx < sampleCount && !frame.Samples[idx].StartsSegment)
            {
                var s = frame.Samples[idx];
                segmentBuffer.Add(new TelemetryCurvePoint(TelemetryCurveWindow.Position(s.Seconds, now, windowSeconds) * ActualWidth, Y(s.Value)));
                idx++;
            }

            if (segmentBuffer.Count == 1)
            {
                var p = segmentBuffer[0];
                var anchor = new TelemetryCurvePoint(Math.Max(0, p.X - TelemetryCurveSmoothing.SinglePointAnchorSpanPx), p.Y);
                var fig = GetFigure(lineGeometry, figureCount, new Point(anchor.X, anchor.Y), false);
                var fill = GetFigure(areaGeometry, figureCount++, new Point(anchor.X, ActualHeight), true);
                SetLine(fig, 0, new Point(p.X, p.Y));
                SetLine(fill, 0, new Point(anchor.X, anchor.Y));
                SetLine(fill, 1, new Point(p.X, p.Y));
                SetLine(fill, 2, new Point(p.X, ActualHeight));
                TrimSegments(fig, 1);
                TrimSegments(fill, 3);
            }
            else
            {
                var start = segmentBuffer[0];
                var last = segmentBuffer[^1];
                var fig = GetFigure(lineGeometry, figureCount, new Point(start.X, start.Y), false);
                var fill = GetFigure(areaGeometry, figureCount++, new Point(start.X, ActualHeight), true);
                SetLine(fill, 0, new Point(start.X, start.Y));

                TelemetryCurveSmoothing.ComputeMonotoneCubicSegments(
                    segmentBuffer, 0, ActualHeight, bezierBuffer, ref scratchDx, ref scratchD, ref scratchM);
                for (int b = 0; b < bezierBuffer.Count; b++)
                {
                    var seg = bezierBuffer[b];
                    SetBezier(fig, b, seg);
                    SetBezier(fill, b + 1, seg);
                }
                SetLine(fill, bezierBuffer.Count + 1, new Point(last.X, ActualHeight));
                TrimSegments(fig, bezierBuffer.Count);
                TrimSegments(fill, bezierBuffer.Count + 2);
            }
        }

        while (lineGeometry.Figures.Count > figureCount) lineGeometry.Figures.RemoveAt(lineGeometry.Figures.Count - 1);
        while (areaGeometry.Figures.Count > figureCount) areaGeometry.Figures.RemoveAt(areaGeometry.Figures.Count - 1);

        // Build dashed bridges across telemetry gaps and an immediate dashed continuation tail on missing/stale data.
        TelemetryCurveSmoothing.ComputeGapBridges(
            frame.Samples, now, windowSeconds, ActualWidth, ActualHeight, Y, ImmediateTailDelaySeconds,
            bridgeBuffer, out var staleTailStart, out var staleTailEnd,
            headAvailable: frame.HeadOpacity > 0.05);
        int bridgeCount = 0;
        for (int i = 0; i < bridgeBuffer.Count; i++)
        {
            var bridge = bridgeBuffer[i];
            var fig = GetFigure(bridgeGeometry, bridgeCount++, new Point(bridge.From.X, bridge.From.Y), false);
            double midX = (bridge.From.X + bridge.To.X) * 0.5;
            SetBezier(fig, 0, new CubicBezierPoints(
                new TelemetryCurvePoint(midX, bridge.From.Y),
                new TelemetryCurvePoint(midX, bridge.To.Y),
                bridge.To));
            TrimSegments(fig, 1);
        }
        if (staleTailStart is { } tailStart && staleTailEnd is { } tailEnd)
        {
            var fig = GetFigure(bridgeGeometry, bridgeCount++, new Point(tailStart.X, tailStart.Y), false);
            SetLine(fig, 0, new Point(tailEnd.X, tailEnd.Y));
            TrimSegments(fig, 1);
        }
        while (bridgeGeometry.Figures.Count > bridgeCount) bridgeGeometry.Figures.RemoveAt(bridgeGeometry.Figures.Count - 1);

        // Update head dot smoothly (no text badge inside curves).
        if (frame.HeadValue is double value && frame.HeadSeconds is double seconds && frame.HeadOpacity > 0)
        {
            HeadPoint.Opacity = frame.HeadOpacity;
            HeadHalo.Opacity = frame.HeadOpacity * 0.24;
            double x = TelemetryCurveWindow.Position(seconds, now, windowSeconds) * ActualWidth;
            double y = Y(value);
            Canvas.SetLeft(HeadPoint, x - HeadPoint.Width / 2);
            Canvas.SetTop(HeadPoint, y - HeadPoint.Height / 2);
            Canvas.SetLeft(HeadHalo, x - HeadHalo.Width / 2);
            Canvas.SetTop(HeadHalo, y - HeadHalo.Height / 2);
        }
        else if (staleTailEnd is { } mutedEnd)
        {
            HeadPoint.Opacity = 0.42;
            HeadHalo.Opacity = 0.10;
            Canvas.SetLeft(HeadPoint, mutedEnd.X - HeadPoint.Width / 2);
            Canvas.SetTop(HeadPoint, mutedEnd.Y - HeadPoint.Height / 2);
            Canvas.SetLeft(HeadHalo, mutedEnd.X - HeadHalo.Width / 2);
            Canvas.SetTop(HeadHalo, mutedEnd.Y - HeadHalo.Height / 2);
        }
        else
        {
            HeadPoint.Opacity = 0;
            HeadHalo.Opacity = 0;
        }

        if (hoveredNormalizedX.HasValue)
            UpdateHoverVisuals(now, showBadge: isHoverInteractive);
        DisplayedValue = frame.HeadOpacity > 0 ? frame.HeadValue : null;
        FrameRendered?.Invoke(this, EventArgs.Empty);
        if (frame.Samples.Count == 0) StopMotion();
    }

    private void UpdateHoverVisuals(double now, bool showBadge)
    {
        if (ActualWidth <= 0 || ActualHeight <= 0 || hoveredNormalizedX is not double normX)
        {
            HoverLine.Opacity = 0;
            HoverPoint.Opacity = 0;
            HoverTooltip.Opacity = 0;
            return;
        }

        double x = normX * ActualWidth;
        HoverLine.X1 = HoverLine.X2 = x;
        HoverLine.Y1 = 0;
        HoverLine.Y2 = ActualHeight;
        HoverLine.Opacity = 1;

        var sampled = series.SampleAtNormalizedPosition(normX, now);
        if (sampled is not double value)
        {
            HoverPoint.Opacity = 0;
            HoverTooltip.Opacity = 0;
            return;
        }

        double y = Y(value);
        Canvas.SetLeft(HoverPoint, x - HoverPoint.Width / 2);
        Canvas.SetTop(HoverPoint, y - HoverPoint.Height / 2);
        HoverPoint.Opacity = 1;

        if (!showBadge)
        {
            HoverTooltip.Opacity = 0;
            return;
        }

        double secondsAgo = Math.Max(0, (1 - normX) * windowSeconds);
        string ageText = secondsAgo < 1 ? "现在" : $"{secondsAgo:0}秒前";
        string unit = string.IsNullOrEmpty(HoverUnit) ? string.Empty : $" {HoverUnit}";
        HoverTooltipText.Text = $"{value.ToString(HoverFormat)}{unit} · {ageText}";
        HoverTooltip.Measure(new Size(180, 40));
        double tipW = HoverTooltip.DesiredSize.Width;
        double tipH = HoverTooltip.DesiredSize.Height;
        double tipX = x + 10 + tipW > ActualWidth ? Math.Max(2, x - tipW - 10) : x + 10;
        double tipY = Math.Clamp(y - tipH - 6, 2, Math.Max(2, ActualHeight - tipH - 2));
        Canvas.SetLeft(HoverTooltip, tipX);
        Canvas.SetTop(HoverTooltip, tipY);
        HoverTooltip.Opacity = 1;
    }

    private double Y(double value) => ActualHeight * (1 - Math.Clamp(
        (value - MinimumValue) / Math.Max(1e-6, MaximumValue - MinimumValue), 0, 1));

    private static PathFigure GetFigure(PathGeometry geometry, int index, Point start, bool closed)
    {
        if (index == geometry.Figures.Count) geometry.Figures.Add(new PathFigure { IsClosed = closed });
        var figure = geometry.Figures[index];
        figure.StartPoint = start;
        return figure;
    }

    private static T Segment<T>(PathFigure figure, int index) where T : PathSegment, new()
    {
        if (index == figure.Segments.Count) figure.Segments.Add(new T());
        else if (figure.Segments[index] is not T) figure.Segments[index] = new T();
        return (T)figure.Segments[index];
    }

    private static void TrimSegments(PathFigure figure, int count)
    {
        while (figure.Segments.Count > count) figure.Segments.RemoveAt(figure.Segments.Count - 1);
    }

    private static void SetLine(PathFigure figure, int index, Point point) => Segment<LineSegment>(figure, index).Point = point;

    private static void SetBezier(PathFigure figure, int index, CubicBezierPoints seg)
    {
        var bezier = Segment<BezierSegment>(figure, index);
        bezier.Point1 = new Point(seg.C1.X, seg.C1.Y);
        bezier.Point2 = new Point(seg.C2.X, seg.C2.Y);
        bezier.Point3 = new Point(seg.End.X, seg.End.Y);
    }
}
