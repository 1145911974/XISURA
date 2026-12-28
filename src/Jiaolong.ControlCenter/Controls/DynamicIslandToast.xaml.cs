using System.Numerics;
using Jiaolong_ControlCenter.Services;
using Microsoft.UI;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using Windows.UI;
using Windows.UI.ViewManagement;

namespace Jiaolong_ControlCenter.Controls;

public sealed partial class DynamicIslandToast : UserControl
{
    private const double HostWidth = 780;
    private const double HostHeight = 84;
    private const double MinPillWidth = 116;
    private const double MaxPillWidth = 760;
    private const double MinPillHeight = 38;
    private const double HorizontalPadding = 38;
    private const double VerticalPadding = 16;
    private const double DotAndGapWidth = 18;
    private const double MaxTextColumnWidthWithAction = 520;
    private const double MaxTextColumnWidth = 640;

    private readonly UISettings uiSettings = new();
    private readonly TextBlock measureProbe = new()
    {
        FontSize = 13,
        FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
        MaxLines = 2,
        TextWrapping = TextWrapping.Wrap,
        TextAlignment = TextAlignment.Center
    };

    private Compositor? compositor;
    private Visual? rootVisual;
    private Visual? slotsHostVisual;
    private Visual? primarySlotVisual;
    private Visual? secondarySlotVisual;
    private Visual? primaryDotVisual;
    private Visual? secondaryDotVisual;
    private CompositionRoundedRectangleGeometry? pillGeometry;
    private CompositionSpriteShape? capsuleShape;
    private CompositionColorBrush? borderBrush;
    private readonly SolidColorBrush primaryDotBrush = new();
    private readonly SolidColorBrush secondaryDotBrush = new();

    private int displayVersion;
    private bool isOpen;
    private bool useSecondaryAsActive;
    private string activeText = string.Empty;
    private StatusIslandTone activeTone = StatusIslandTone.Info;
    private string? activeActionLabel;
    private Action? activeAction;
    private float lastTargetWidth = (float)MinPillWidth;
    private float lastTargetHeight = (float)MinPillHeight;

    public bool ReducedMotion { get; set; }

    public DynamicIslandToast()
    {
        InitializeComponent();
        Loaded += (_, _) => EnsureComposition();
        Unloaded += (_, _) =>
        {
            ++displayVersion;
            isOpen = false;
            activeText = string.Empty;
            activeAction = null;
            activeActionLabel = null;
            StopAllAnimations();
            IslandPill.Visibility = Visibility.Collapsed;
            SlotPrimary.Opacity = 0;
            SlotSecondary.Opacity = 0;
        };
    }

    public void Show(string text, bool autoHide = true, TimeSpan? duration = null) =>
        Show(text, StatusIslandTone.Info, autoHide, duration);

    public void Show(
        string text,
        StatusIslandTone tone,
        bool autoHide = true,
        TimeSpan? duration = null,
        string? actionLabel = null,
        Action? action = null)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            Hide();
            return;
        }

        string? normalizedAction = string.IsNullOrWhiteSpace(actionLabel) || action is null ? null : actionLabel;
        int version = ++displayVersion;
        bool wasOpen = isOpen && IslandPill.Visibility == Visibility.Visible;

        // Avoid restarting crossfade or spring jolt if the exact same message is refreshed.
        if (wasOpen &&
            string.Equals(activeText, text, StringComparison.Ordinal) &&
            activeTone == tone &&
            string.Equals(activeActionLabel, normalizedAction, StringComparison.Ordinal))
        {
            activeAction = action;
            ApplyToneAppearance(tone, IslandPill, null);
            if (autoHide)
                _ = AutoHideAfterDelayAsync(version, duration ?? StatusIslandHub.DefaultDurationFor(text, tone));
            return;
        }

        activeText = text;
        activeTone = tone;
        activeActionLabel = normalizedAction;
        activeAction = action;

        float prevW = lastTargetWidth;
        float prevH = lastTargetHeight;
        var (desiredW, desiredH, measuredTextW) = MeasureTargetSize(text, normalizedAction);
        lastTargetWidth = (float)desiredW;
        lastTargetHeight = (float)desiredH;

        isOpen = true;
        IslandPill.Visibility = Visibility.Visible;
        AutomationProperties.SetName(IslandPill, text);

        bool reduce = !IsLoaded || ReducedMotion || !uiSettings.AnimationsEnabled;
        bool hasComposition = EnsureComposition();

        if (reduce || !hasComposition)
        {
            StopAllAnimations();
            ConfigureSlotImmediate(text, measuredTextW, tone, normalizedAction);
            ApplyCapsuleGeometry(lastTargetWidth, lastTargetHeight);
            if (capsuleShape is not null)
                capsuleShape.Scale = Vector2.One;
            if (rootVisual is not null)
                rootVisual.Opacity = 1f;
            IslandPill.Opacity = 1;
        }
        else if (wasOpen)
        {
            ApplyToneColor(tone);
            MorphOpenCapsule(version, text, measuredTextW, tone, normalizedAction, prevW, prevH, lastTargetWidth, lastTargetHeight);
        }
        else
        {
            ApplyToneColor(tone);
            OpenCapsuleFromCenter(version, text, measuredTextW, tone, normalizedAction, lastTargetWidth, lastTargetHeight);
        }

        if (autoHide)
            _ = AutoHideAfterDelayAsync(version, duration ?? StatusIslandHub.DefaultDurationFor(text, tone));
    }

    public void Hide() => HideForVersion(++displayVersion);

    private async Task AutoHideAfterDelayAsync(int version, TimeSpan delay)
    {
        try { await Task.Delay(delay); }
        catch { return; }
        if (version == displayVersion)
            HideForVersion(version);
    }

    private void HideForVersion(int version)
    {
        if (version != displayVersion) return;
        if (!isOpen && IslandPill.Visibility == Visibility.Collapsed) return;

        isOpen = false;
        activeText = string.Empty;
        activeAction = null;
        activeActionLabel = null;
        StopDotPulse();

        if (!IsLoaded || ReducedMotion || !uiSettings.AnimationsEnabled || compositor is null || capsuleShape is null || rootVisual is null)
        {
            StopAllAnimations();
            SnapToClosed();
            return;
        }

        var c = compositor;
        var activeVisual = useSecondaryAsActive ? secondarySlotVisual : primarySlotVisual;
        if (activeVisual is not null)
        {
            var fadeOut = c.CreateScalarKeyFrameAnimation();
            fadeOut.Duration = TimeSpan.FromMilliseconds(80);
            fadeOut.InsertKeyFrame(1f, 0f, c.CreateCubicBezierEasingFunction(new Vector2(0.4f, 0f), new Vector2(1f, 1f)));
            activeVisual.StartAnimation("Opacity", fadeOut);

            var scaleDown = c.CreateVector3KeyFrameAnimation();
            scaleDown.Duration = TimeSpan.FromMilliseconds(95);
            scaleDown.InsertKeyFrame(1f, new Vector3(0.88f, 0.88f, 1f));
            activeVisual.StartAnimation("Scale", scaleDown);
        }

        // Symmetrical horizontal contraction toward center via GPU sprite scale (zero geometry re-tessellation).
        var shrink = c.CreateVector2KeyFrameAnimation();
        shrink.Duration = TimeSpan.FromMilliseconds(170);
        shrink.InsertKeyFrame(1f, new Vector2(0.14f, 0.72f), c.CreateCubicBezierEasingFunction(new Vector2(0.42f, 0f), new Vector2(0.20f, 1f)));
        capsuleShape.StartAnimation("Scale", shrink);

        var pillFade = c.CreateScalarKeyFrameAnimation();
        pillFade.DelayTime = TimeSpan.FromMilliseconds(85);
        pillFade.Duration = TimeSpan.FromMilliseconds(85);
        pillFade.InsertKeyFrame(1f, 0f, c.CreateCubicBezierEasingFunction(new Vector2(0.4f, 0f), new Vector2(1f, 1f)));
        rootVisual.StartAnimation("Opacity", pillFade);

        _ = FinishCloseAsync(version);
    }

    private async Task FinishCloseAsync(int version)
    {
        try { await Task.Delay(190); }
        catch { return; }
        if (version != displayVersion || isOpen) return;
        SnapToClosed();
    }

    private void OpenCapsuleFromCenter(
        int version,
        string text,
        double measuredTextW,
        StatusIslandTone tone,
        string? actionLabel,
        float targetW,
        float targetH)
    {
        var c = compositor!;
        useSecondaryAsActive = false;
        ApplySlotContent(SlotPrimary, StatusDotPrimary, primaryDotBrush, MessageTextPrimary, ActionButtonPrimary, text, measuredTextW, tone, actionLabel);
        ClearSlotVisual(SlotSecondary, MessageTextSecondary, ActionButtonSecondary, secondarySlotVisual);

        ApplyCapsuleGeometry(targetW, targetH);
        capsuleShape!.StopAnimation("Scale");
        capsuleShape.Scale = new Vector2(0.24f, 0.76f);

        SpringVector2NaturalMotionAnimation spring = c.CreateSpringVector2Animation();
        spring.Target = "Scale";
        spring.InitialValue = new Vector2(0.24f, 0.76f);
        spring.FinalValue = Vector2.One;
        spring.DampingRatio = 0.88f;
        spring.Period = TimeSpan.FromMilliseconds(42);
        capsuleShape.StartAnimation("Scale", spring);

        rootVisual!.StopAnimation("Opacity");
        var rootFade = c.CreateScalarKeyFrameAnimation();
        rootFade.Duration = TimeSpan.FromMilliseconds(95);
        rootFade.InsertKeyFrame(0f, 0f);
        rootFade.InsertKeyFrame(1f, 1f, c.CreateCubicBezierEasingFunction(new Vector2(0.2f, 0f), new Vector2(0f, 1f)));
        rootVisual.StartAnimation("Opacity", rootFade);

        if (primarySlotVisual is not null)
        {
            SlotPrimary.Opacity = 1;
            primarySlotVisual.StopAnimation("Opacity");
            primarySlotVisual.StopAnimation("Scale");
            primarySlotVisual.Opacity = 0f;
            primarySlotVisual.Scale = new Vector3(0.94f, 0.94f, 1f);

            var textFade = c.CreateScalarKeyFrameAnimation();
            textFade.DelayTime = TimeSpan.FromMilliseconds(25);
            textFade.Duration = TimeSpan.FromMilliseconds(140);
            textFade.InsertKeyFrame(1f, 1f, c.CreateCubicBezierEasingFunction(new Vector2(0.2f, 0f), new Vector2(0f, 1f)));
            primarySlotVisual.StartAnimation("Opacity", textFade);

            var textScale = c.CreateVector3KeyFrameAnimation();
            textScale.DelayTime = TimeSpan.FromMilliseconds(25);
            textScale.Duration = TimeSpan.FromMilliseconds(160);
            textScale.InsertKeyFrame(1f, Vector3.One, c.CreateCubicBezierEasingFunction(new Vector2(0.22f, 1f), new Vector2(0.36f, 1f)));
            primarySlotVisual.StartAnimation("Scale", textScale);
        }

        UpdateDotPulse(tone == StatusIslandTone.Progress, primaryDotVisual);
        _ = version;
    }

    private void MorphOpenCapsule(
        int version,
        string newText,
        double measuredTextW,
        StatusIslandTone tone,
        string? actionLabel,
        float prevW,
        float prevH,
        float targetW,
        float targetH)
    {
        var c = compositor!;
        bool nextSecondary = !useSecondaryAsActive;

        var outgoingSlot = useSecondaryAsActive ? SlotSecondary : SlotPrimary;
        var outgoingText = useSecondaryAsActive ? MessageTextSecondary : MessageTextPrimary;
        var outgoingAction = useSecondaryAsActive ? ActionButtonSecondary : ActionButtonPrimary;
        var outgoingVisual = useSecondaryAsActive ? secondarySlotVisual : primarySlotVisual;

        var incomingSlot = nextSecondary ? SlotSecondary : SlotPrimary;
        var incomingDot = nextSecondary ? StatusDotSecondary : StatusDotPrimary;
        var incomingDotBrush = nextSecondary ? secondaryDotBrush : primaryDotBrush;
        var incomingText = nextSecondary ? MessageTextSecondary : MessageTextPrimary;
        var incomingAction = nextSecondary ? ActionButtonSecondary : ActionButtonPrimary;
        var incomingVisual = nextSecondary ? secondarySlotVisual : primarySlotVisual;

        useSecondaryAsActive = nextSecondary;

        // Pre-hide incoming slot cleanly BEFORE updating its text so zero flash occurs.
        incomingSlot.Opacity = 1;
        if (incomingVisual is not null)
        {
            incomingVisual.StopAnimation("Opacity");
            incomingVisual.StopAnimation("Scale");
            incomingVisual.Opacity = 0f;
            incomingVisual.Scale = new Vector3(0.94f, 0.94f, 1f);
        }
        ApplySlotContent(incomingSlot, incomingDot, incomingDotBrush, incomingText, incomingAction, newText, measuredTextW, tone, actionLabel);

        // Animate outgoing slot out cleanly without mutating its text until after fade completes.
        outgoingAction.IsHitTestVisible = false;
        if (outgoingVisual is not null)
        {
            outgoingVisual.StopAnimation("Opacity");
            outgoingVisual.StopAnimation("Scale");
            var fadeOut = c.CreateScalarKeyFrameAnimation();
            fadeOut.Duration = TimeSpan.FromMilliseconds(85);
            fadeOut.InsertKeyFrame(1f, 0f, c.CreateCubicBezierEasingFunction(new Vector2(0.4f, 0f), new Vector2(1f, 1f)));
            outgoingVisual.StartAnimation("Opacity", fadeOut);

            var scaleOut = c.CreateVector3KeyFrameAnimation();
            scaleOut.Duration = TimeSpan.FromMilliseconds(90);
            scaleOut.InsertKeyFrame(1f, new Vector3(0.94f, 0.94f, 1f));
            outgoingVisual.StartAnimation("Scale", scaleOut);
        }

        if (incomingVisual is not null)
        {
            var fadeIn = c.CreateScalarKeyFrameAnimation();
            fadeIn.DelayTime = TimeSpan.FromMilliseconds(45);
            fadeIn.Duration = TimeSpan.FromMilliseconds(145);
            fadeIn.InsertKeyFrame(1f, 1f, c.CreateCubicBezierEasingFunction(new Vector2(0.2f, 0f), new Vector2(0f, 1f)));
            incomingVisual.StartAnimation("Opacity", fadeIn);

            var scaleIn = c.CreateVector3KeyFrameAnimation();
            scaleIn.DelayTime = TimeSpan.FromMilliseconds(45);
            scaleIn.Duration = TimeSpan.FromMilliseconds(165);
            scaleIn.InsertKeyFrame(1f, Vector3.One, c.CreateCubicBezierEasingFunction(new Vector2(0.22f, 1f), new Vector2(0.36f, 1f)));
            incomingVisual.StartAnimation("Scale", scaleIn);
        }

        ApplyCapsuleGeometry(targetW, targetH);
        var startScale = new Vector2(
            Math.Clamp(prevW / Math.Max(1f, targetW), 0.25f, 3.0f),
            Math.Clamp(prevH / Math.Max(1f, targetH), 0.5f, 2.0f));
        SpringVector2NaturalMotionAnimation spring = c.CreateSpringVector2Animation();
        spring.Target = "Scale";
        spring.InitialValue = startScale;
        spring.FinalValue = Vector2.One;
        spring.DampingRatio = 0.88f;
        spring.Period = TimeSpan.FromMilliseconds(42);
        capsuleShape!.StartAnimation("Scale", spring);

        rootVisual!.StopAnimation("Opacity");
        rootVisual.Opacity = 1f;

        UpdateDotPulse(tone == StatusIslandTone.Progress, nextSecondary ? secondaryDotVisual : primaryDotVisual);
        _ = CleanupOutgoingSlotAsync(version, outgoingSlot, outgoingText, outgoingAction);
    }

    private async Task CleanupOutgoingSlotAsync(int version, Grid slot, TextBlock textBlock, Button actionButton)
    {
        try { await Task.Delay(120); }
        catch { return; }
        if (version != displayVersion) return;
        textBlock.Text = string.Empty;
        actionButton.Content = null;
        actionButton.Visibility = Visibility.Collapsed;
        slot.Opacity = 0;
    }

    private bool EnsureComposition()
    {
        if (compositor is not null) return true;
        try
        {
            var visual = ElementCompositionPreview.GetElementVisual(IslandPill);
            var c = visual.Compositor;

            pillGeometry = c.CreateRoundedRectangleGeometry();
            var shape = c.CreateShapeVisual();
            shape.Size = new Vector2((float)HostWidth, (float)HostHeight);

            borderBrush = c.CreateColorBrush(ResolveToneColor(StatusIslandTone.Info));
            capsuleShape = c.CreateSpriteShape(pillGeometry);
            capsuleShape.FillBrush = c.CreateColorBrush(Color.FromArgb(0xEE, 0x10, 0x14, 0x1D));
            capsuleShape.StrokeBrush = borderBrush;
            capsuleShape.StrokeThickness = 1.25f;

            shape.Shapes.Add(capsuleShape);
            ElementCompositionPreview.SetElementChildVisual(PillShapeHost, shape);

            ElementCompositionPreview.SetIsTranslationEnabled(ContentSlotsHost, true);
            slotsHostVisual = ElementCompositionPreview.GetElementVisual(ContentSlotsHost);
            slotsHostVisual.Properties.InsertVector3("Translation", Vector3.Zero);

            primarySlotVisual = ElementCompositionPreview.GetElementVisual(SlotPrimary);
            primarySlotVisual.CenterPoint = new Vector3((float)(HostWidth * 0.5), (float)(HostHeight * 0.5), 0f);
            secondarySlotVisual = ElementCompositionPreview.GetElementVisual(SlotSecondary);
            secondarySlotVisual.CenterPoint = new Vector3((float)(HostWidth * 0.5), (float)(HostHeight * 0.5), 0f);

            primaryDotVisual = ElementCompositionPreview.GetElementVisual(StatusDotPrimary);
            primaryDotVisual.CenterPoint = new Vector3(4f, 4f, 0f);
            secondaryDotVisual = ElementCompositionPreview.GetElementVisual(StatusDotSecondary);
            secondaryDotVisual.CenterPoint = new Vector3(4f, 4f, 0f);

            StatusDotPrimary.Fill = primaryDotBrush;
            StatusDotSecondary.Fill = secondaryDotBrush;

            ApplyCapsuleGeometry((float)MinPillWidth, (float)MinPillHeight);

            rootVisual = visual;
            compositor = c;
            return true;
        }
        catch
        {
            return false;
        }
    }

    private void ApplyCapsuleGeometry(float w, float h)
    {
        if (pillGeometry is not null)
        {
            pillGeometry.Size = new Vector2(w, h);
            pillGeometry.CornerRadius = new Vector2(h * 0.5f, h * 0.5f);
            pillGeometry.Offset = new Vector2((float)((HostWidth - w) * 0.5), 2f);
        }
        if (capsuleShape is not null)
            capsuleShape.CenterPoint = new Vector2((float)(HostWidth * 0.5), 2f + h * 0.5f);
        if (slotsHostVisual is not null)
            slotsHostVisual.Properties.InsertVector3("Translation", new Vector3(0f, 2f + ((h - (float)HostHeight) * 0.5f), 0f));
    }

    private (double Width, double Height, double TextWidth) MeasureTargetSize(string text, string? actionLabel)
    {
        double maxTextW = actionLabel is null ? MaxTextColumnWidth : MaxTextColumnWidthWithAction;
        measureProbe.Width = double.NaN;
        measureProbe.MaxWidth = maxTextW;
        measureProbe.Text = text;
        measureProbe.Measure(new Size(maxTextW, double.PositiveInfinity));
        var textSize = measureProbe.DesiredSize;

        double textW = Math.Clamp(Math.Ceiling(textSize.Width) + 2, 24, maxTextW);
        double actionExtra = actionLabel is null ? 0d : Math.Ceiling((actionLabel.Length * 13d) + 32d);
        double w = Math.Clamp(Math.Ceiling(textW + DotAndGapWidth + HorizontalPadding + actionExtra), MinPillWidth, MaxPillWidth);
        double h = Math.Max(MinPillHeight, Math.Ceiling(textSize.Height + VerticalPadding));
        return (w, h, textW);
    }

    private void ApplySlotContent(
        Grid slot,
        FrameworkElement dot,
        SolidColorBrush dotBrush,
        TextBlock textBlock,
        Button actionButton,
        string text,
        double measuredTextW,
        StatusIslandTone tone,
        string? actionLabel)
    {
        textBlock.Width = measuredTextW;
        textBlock.Text = text;
        dotBrush.Color = ResolveToneColor(tone);
        if (dot is Microsoft.UI.Xaml.Shapes.Ellipse ellipse && !ReferenceEquals(ellipse.Fill, dotBrush))
            ellipse.Fill = dotBrush;

        if (!string.IsNullOrWhiteSpace(actionLabel) && activeAction is not null)
        {
            actionButton.Content = actionLabel;
            actionButton.Visibility = Visibility.Visible;
            actionButton.IsHitTestVisible = true;
            slot.IsHitTestVisible = true;
        }
        else
        {
            actionButton.Content = null;
            actionButton.Visibility = Visibility.Collapsed;
            actionButton.IsHitTestVisible = false;
            slot.IsHitTestVisible = false;
        }
    }

    private static void ClearSlotVisual(Grid slot, TextBlock textBlock, Button actionButton, Visual? visual)
    {
        slot.Opacity = 0;
        slot.IsHitTestVisible = false;
        textBlock.Text = string.Empty;
        actionButton.Content = null;
        actionButton.Visibility = Visibility.Collapsed;
        actionButton.IsHitTestVisible = false;
        if (visual is not null)
        {
            visual.StopAnimation("Opacity");
            visual.StopAnimation("Scale");
            visual.Opacity = 0f;
            visual.Scale = Vector3.One;
        }
    }

    private void ConfigureSlotImmediate(string text, double measuredTextW, StatusIslandTone tone, string? actionLabel)
    {
        useSecondaryAsActive = false;
        ApplySlotContent(SlotPrimary, StatusDotPrimary, primaryDotBrush, MessageTextPrimary, ActionButtonPrimary, text, measuredTextW, tone, actionLabel);
        SlotPrimary.Opacity = 1;
        if (primarySlotVisual is not null)
        {
            primarySlotVisual.Opacity = 1f;
            primarySlotVisual.Scale = Vector3.One;
        }
        ClearSlotVisual(SlotSecondary, MessageTextSecondary, ActionButtonSecondary, secondarySlotVisual);
        ApplyToneColor(tone);
        UpdateDotPulse(false, null);
    }

    private void SnapToClosed()
    {
        StopAllAnimations();
        if (capsuleShape is not null)
            capsuleShape.Scale = Vector2.One;
        IslandPill.Visibility = Visibility.Collapsed;
        if (rootVisual is not null) rootVisual.Opacity = 0f;
        ClearSlotVisual(SlotPrimary, MessageTextPrimary, ActionButtonPrimary, primarySlotVisual);
        ClearSlotVisual(SlotSecondary, MessageTextSecondary, ActionButtonSecondary, secondarySlotVisual);
    }

    private void ApplyToneColor(StatusIslandTone tone)
    {
        if (borderBrush is not null)
            borderBrush.Color = ResolveToneColor(tone);
    }

    private void ApplyToneAppearance(StatusIslandTone tone, UIElement _, Visual? dot)
    {
        var color = ResolveToneColor(tone);
        if (borderBrush is not null)
            borderBrush.Color = color;
        var activeBrush = useSecondaryAsActive ? secondaryDotBrush : primaryDotBrush;
        activeBrush.Color = color;
        UpdateDotPulse(tone == StatusIslandTone.Progress, dot ?? (useSecondaryAsActive ? secondaryDotVisual : primaryDotVisual));
    }

    private static Color ResolveToneColor(StatusIslandTone tone)
    {
        switch (tone)
        {
            case StatusIslandTone.Warning:
                return Color.FromArgb(0xFF, 0xF5, 0x9E, 0x0B);
            case StatusIslandTone.Error:
                return Color.FromArgb(0xFF, 0xEF, 0x44, 0x44);
            default:
                if (Application.Current?.Resources.TryGetValue("ModeAccentBrush", out var res) == true &&
                    res is SolidColorBrush brush)
                    return brush.Color;
                return Color.FromArgb(0xFF, 0x3B, 0x82, 0xF6);
        }
    }

    private void UpdateDotPulse(bool active, Visual? activeDotVisual)
    {
        StopDotPulse();
        if (!active || activeDotVisual is null || compositor is null || ReducedMotion || !uiSettings.AnimationsEnabled)
            return;

        try
        {
            var c = compositor;
            var scaleAnim = c.CreateVector3KeyFrameAnimation();
            scaleAnim.Duration = TimeSpan.FromMilliseconds(1040);
            scaleAnim.IterationBehavior = AnimationIterationBehavior.Forever;
            scaleAnim.InsertKeyFrame(0f, new Vector3(0.86f, 0.86f, 1f));
            scaleAnim.InsertKeyFrame(0.5f, new Vector3(1.24f, 1.24f, 1f));
            scaleAnim.InsertKeyFrame(1f, new Vector3(0.86f, 0.86f, 1f));
            activeDotVisual.StartAnimation("Scale", scaleAnim);

            var opAnim = c.CreateScalarKeyFrameAnimation();
            opAnim.Duration = TimeSpan.FromMilliseconds(1040);
            opAnim.IterationBehavior = AnimationIterationBehavior.Forever;
            opAnim.InsertKeyFrame(0f, 0.55f);
            opAnim.InsertKeyFrame(0.5f, 1.0f);
            opAnim.InsertKeyFrame(1f, 0.55f);
            activeDotVisual.StartAnimation("Opacity", opAnim);
        }
        catch
        {
        }
    }

    private void StopDotPulse()
    {
        try
        {
            if (primaryDotVisual is not null)
            {
                primaryDotVisual.StopAnimation("Scale");
                primaryDotVisual.StopAnimation("Opacity");
                primaryDotVisual.Scale = Vector3.One;
                primaryDotVisual.Opacity = 1f;
            }
            if (secondaryDotVisual is not null)
            {
                secondaryDotVisual.StopAnimation("Scale");
                secondaryDotVisual.StopAnimation("Opacity");
                secondaryDotVisual.Scale = Vector3.One;
                secondaryDotVisual.Opacity = 1f;
            }
        }
        catch
        {
        }
    }

    private void StopAllAnimations()
    {
        try
        {
            capsuleShape?.StopAnimation("Scale");
            rootVisual?.StopAnimation("Opacity");
            primarySlotVisual?.StopAnimation("Opacity");
            primarySlotVisual?.StopAnimation("Scale");
            secondarySlotVisual?.StopAnimation("Opacity");
            secondarySlotVisual?.StopAnimation("Scale");
            StopDotPulse();
        }
        catch
        {
        }
    }

    private void OnActionButtonClick(object sender, RoutedEventArgs e)
    {
        var callback = activeAction;
        Hide();
        callback?.Invoke();
    }
}
