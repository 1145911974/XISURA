using System.Numerics;
using Microsoft.UI.Composition;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Input;
using Windows.UI;

namespace Jiaolong_ControlCenter.Prototype.Controls;

public sealed partial class HomeModeBar : UserControl
{
    private const double ExpandedIconY = 16;
    private const double ExpandedLabelY = -27;
    private const double CustomExpandedIconX = -36;
    private const double CustomExpandedLabelX = 24;
    private const double CustomExpandedLabelY = -27;
    private readonly Dictionary<PrototypePerformanceMode, Border> cards;
    private readonly Dictionary<PrototypePerformanceMode, Border> indicators;
    private readonly Dictionary<string, Border> childIndicators;
    private readonly Dictionary<string, Button> childButtons;
    private readonly Dictionary<Button, (ScaleTransform Scale, Canvas Glow)> modeIcons;
    private readonly Dictionary<Button, Storyboard> modeIconStoryboards = [];
    private Storyboard? indicatorStoryboard;
    private Storyboard? childIndicatorStoryboard;
    private Storyboard? turboIndicatorStoryboard;
    private Storyboard? expansionStoryboard;
    private Storyboard? cardSurfaceStoryboard;
    private long expansionTransitionVersion;
    private long cardSurfaceTransitionVersion;
    public bool IsCommandPending { get; set; }
    private PrototypePerformanceMode selectedMode = PrototypePerformanceMode.Office;
    private string selectedTurboTier = "Normal";
    private string selectedCustomProfile = "Profile1";
    private bool hasModeSelection;
    private readonly ModeIndicatorTransitionCoordinator indicatorTransitions = new();
    private PrototypeMotionTokens currentMotion = PrototypeMotionProfile.Resolve(reducedMotion: false);

    public event Action<PrototypePerformanceMode>? ModeRequested;
    public event Action<string>? CustomProfileRequested;
    public event Action<string>? TurboTierRequested;

    public void SetModeSelectionKnown(bool known)
    {
        hasModeSelection = known;
        foreach (var surface in cards.Values) surface.Visibility = known ? Visibility.Visible : Visibility.Collapsed;
        foreach (var indicator in indicators.Values) indicator.Visibility = known ? Visibility.Visible : Visibility.Collapsed;
        foreach (var button in modeIcons.Keys)
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetItemStatus(button,
                known && button.Tag?.ToString() == selectedMode.ToString() ? "Selected" : "Unselected");
    }

    public void SetHardwareAvailability(bool available)
    {
        _ = available;
        ModeOffice.IsEnabled = true;
        ModeGaming.IsEnabled = true;
        ModeTurbo.IsEnabled = true;
        ModeCustom.IsEnabled = true;
        foreach (var button in childButtons.Values) button.IsEnabled = true;
    }

    public HomeModeBar()
    {
        InitializeComponent();
        cards = new()
        {
            [PrototypePerformanceMode.Office] = OfficeSelectionSurface,
            [PrototypePerformanceMode.Gaming] = GamingSelectionSurface,
            [PrototypePerformanceMode.Turbo] = TurboSelectionSurface,
            [PrototypePerformanceMode.Custom] = CustomSelectionSurface,
        };
        indicators = new()
        {
            [PrototypePerformanceMode.Office] = OfficeIndicator,
            [PrototypePerformanceMode.Gaming] = GamingIndicator,
        };
        childIndicators = new()
        {
            ["Normal"] = TurboNormalIndicator,
            ["Quiet"] = TurboQuietIndicator,
            ["Extreme"] = TurboExtremeIndicator,
            ["Profile1"] = CustomProfile1Indicator,
            ["Profile2"] = CustomProfile2Indicator,
            ["Profile3"] = CustomProfile3Indicator,
        };
        childButtons = new()
        {
            ["Normal"] = TurboHeaderButton,
            ["Quiet"] = TurboQuietButton,
            ["Extreme"] = TurboExtremeButton,
        };
        modeIcons = new()
        {
            [ModeOffice] = (ModeIconScale, OfficeIconGlowHost),
            [ModeGaming] = (GamingIconScale, GamingIconGlowHost),
            [ModeTurbo] = (TurboIconScale, TurboIconGlowHost),
            [ModeCustom] = (CustomIconScale, CustomIconGlowHost),
        };
        InitializeIconGlow(OfficeIconGlowHost, Color.FromArgb(255, 0x16, 0x77, 0xFF), PrototypePerformanceMode.Office);
        InitializeIconGlow(GamingIconGlowHost, Color.FromArgb(255, 0xFF, 0x8A, 0x1F), PrototypePerformanceMode.Gaming);
        InitializeIconGlow(TurboIconGlowHost, Color.FromArgb(255, 0xFF, 0x31, 0x41), PrototypePerformanceMode.Turbo);
        InitializeIconGlow(CustomIconGlowHost, Color.FromArgb(255, 0x9A, 0x5C, 0xFF), PrototypePerformanceMode.Custom);
        foreach (var button in modeIcons.Keys)
        {
            button.PointerEntered += OnModePointerEntered;
            button.PointerExited += OnModePointerExited;
            button.PointerPressed += OnModePointerPressed;
            button.PointerReleased += OnModePointerReleased;
            button.PointerCanceled += OnModePointerExited;
        }
    }

    public void ApplyMode(
        PrototypeModeTheme theme,
        bool animate,
        PrototypeMotionTokens motion,
        TimeSpan cardDuration)
    {
        currentMotion = motion;
        var mode = theme.Mode;
        foreach (var button in modeIcons.Keys)
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetItemStatus(button,
                hasModeSelection && button.Tag?.ToString() == mode.ToString() ? "Selected" : "Unselected");
        var plan = indicatorTransitions.BeginMode(mode, motion, animate);
        TransitionCardSurfaces(theme, !plan.Snap, cardDuration);
        TransitionModeIcons(mode, !plan.Snap);
        ApplyPersistedChildSelections(plan);
        TransitionTurboIndicator(mode, !plan.Snap);
        TransitionExpandedCards(mode, !plan.Snap, cardDuration);

        if (plan.Snap)
        {
            SetMainIndicators(mode);
            return;
        }

        StartMainExit(plan);
    }

    private void TransitionModeIcons(PrototypePerformanceMode mode, bool animate)
    {
        bool reduced = ReducedMotion();
        OfficeModeIcon.SetActive(mode == PrototypePerformanceMode.Office, animate, reduced);
        GamingModeIcon.SetActive(mode == PrototypePerformanceMode.Gaming, animate, reduced);
        var turboKind = mode == PrototypePerformanceMode.Turbo ? ResolveTurboIconKind(selectedTurboTier) : KineticIconKind.ModeTurbo;
        var customKind = mode == PrototypePerformanceMode.Custom ? ResolveCustomIconKind(selectedCustomProfile) : KineticIconKind.ModeCustom;
        UpdateTurboGlow(mode == PrototypePerformanceMode.Turbo ? selectedTurboTier : "Normal");
        UpdateCustomGlow(mode == PrototypePerformanceMode.Custom ? selectedCustomProfile : null);
        TurboMotionIcon.TransitionToKind(turboKind, mode == PrototypePerformanceMode.Turbo, animate, reduced);
        CustomMotionIcon.TransitionToKind(customKind, mode == PrototypePerformanceMode.Custom, animate, reduced);
    }

    private static KineticIconKind ResolveTurboIconKind(string tier) => tier switch
    {
        "Quiet" => KineticIconKind.ModeTurboQuiet,
        "Extreme" => KineticIconKind.ModeTurboExtreme,
        _ => KineticIconKind.ModeTurbo,
    };

    private static KineticIconKind ResolveCustomIconKind(string profile) => profile switch
    {
        "Profile1" => KineticIconKind.ModeCustom1,
        "Profile2" => KineticIconKind.ModeCustom2,
        "Profile3" => KineticIconKind.ModeCustom3,
        _ => KineticIconKind.ModeCustom,
    };

    private void UpdateTurboGlow(string tier)
    {
        var host = TurboIconGlowHost;
        host.Children.Clear();
        double w = host.Width > 0 ? host.Width : 36;
        double h = host.Height > 0 ? host.Height : 36;
        double scale = w / 24.0;
        switch (tier)
        {
            case "Quiet":
                var qColor = Color.FromArgb(255, 0xFF, 0x6B, 0x73);
                AddShapedAmbient(host, qColor, w * 1.12, h * 1.04, w * 0.50, h * 0.50, 0x66, 0x22, 0.50, 0.50);
                AddSilhouetteGlow(host,
                    "M 10.6,4.2 L 5.1,12.1 Q 4.6,12.8 5.5,12.8 H 9.1 L 8.5,18.9 Q 8.4,19.9 9.1,19.1 L 14.8,11.5 Q 15.3,10.8 14.4,10.8 H 10.8 L 11.4,4.8 Q 11.5,3.8 10.6,4.2 Z M 19.6,10.6 A 3.5,3.5 0 1 1 16.9,4.8 A 2.8,2.8 0 0 0 19.6,10.6 Z",
                    qColor, scale);
                break;
            case "Extreme":
                var eColor = Color.FromArgb(255, 0xFF, 0x31, 0x41);
                AddShapedAmbient(host, eColor, w * 1.24, h * 1.24, w * 0.50, h * 0.50, 0x8A, 0x34, 0.52, 0.52);
                AddSilhouetteGlow(host,
                    "M 12.7,3.8 L 6.3,12.2 Q 5.7,13.0 6.7,13.0 H 11.1 L 10.4,19.6 Q 10.25,20.7 11.05,19.8 L 17.7,11.6 Q 18.3,10.8 17.3,10.8 H 12.9 L 13.55,4.4 Q 13.7,3.3 12.7,3.8 Z M 4.7,6.6 A 8.8,8.8 0 0 0 3.3,14.6 M 19.3,17.4 A 8.8,8.8 0 0 0 20.7,9.4",
                    eColor, scale);
                break;
            default:
                InitializeIconGlow(host, Color.FromArgb(255, 0xFF, 0x31, 0x41), PrototypePerformanceMode.Turbo);
                break;
        }
    }

    private void UpdateCustomGlow(string? profile)
    {
        var host = CustomIconGlowHost;
        if (profile is null)
        {
            InitializeIconGlow(host, Color.FromArgb(255, 0x9A, 0x5C, 0xFF), PrototypePerformanceMode.Custom);
            return;
        }
        host.Children.Clear();
        double w = host.Width > 0 ? host.Width : 36;
        double h = host.Height > 0 ? host.Height : 36;
        double scale = w / 24.0;
        Color color = profile switch
        {
            "Profile1" => Color.FromArgb(255, 0x8C, 0x94, 0x9F),
            "Profile2" => Color.FromArgb(255, 0x27, 0xD9, 0x80),
            _ => Color.FromArgb(255, 0x9A, 0x5C, 0xFF),
        };
        AddShapedAmbient(host, color, w * 1.18, h * 0.96, w * 0.50, h * 0.50, 0x6E, 0x26, 0.54, 0.46);
        AddSilhouetteGlow(host, "M 3.4,6.5 H 20.6 M 3.4,12.0 H 20.6 M 3.4,17.5 H 20.6", color, scale);
    }

    private void StartMainExit(ModeIndicatorTransitionPlan plan)
    {
        var mode = plan.TargetMode!.Value;
        var current = indicators.ToDictionary(pair => pair.Key, pair => Capture(pair.Value));
        indicatorStoryboard?.Stop();
        foreach (var pair in indicators) SetVisual(pair.Value, current[pair.Key]);

        var exit = new Storyboard();
        foreach (var pair in indicators.Where(pair => pair.Key != mode)) AddScaleAndOpacity(exit, pair.Value, current[pair.Key], 0, 0, plan.PhaseDuration);
        exit.Completed += (_, _) =>
        {
            var enterPlan = indicatorTransitions.CompleteMainExit(plan.Version);
            if (enterPlan is null) return;
            foreach (var pair in indicators.Where(pair => pair.Key != mode)) SetVisual(pair.Value, (0, 0));
            if (!indicators.TryGetValue(mode, out var target))
            {
                indicatorTransitions.CompleteMainEnter(enterPlan.Version);
                return;
            }
            var targetCurrent = Capture(target);
            var enter = new Storyboard();
            AddScaleAndOpacity(enter, target, targetCurrent, 1, 1, enterPlan.PhaseDuration);
            enter.Completed += (_, _) =>
            {
                if (indicatorTransitions.CompleteMainEnter(enterPlan.Version)) SetVisual(target, (1, 1));
            };
            indicatorStoryboard = enter;
            enter.Begin();
        };
        indicatorStoryboard = exit;
        exit.Begin();
    }

    private void OnModeClick(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string tag } || !Enum.TryParse(tag, out PrototypePerformanceMode mode)) return;
        if (!IsCommandPending && mode == selectedMode && mode == PrototypePerformanceMode.Turbo)
        {
            RequestChild("Normal");
            return;
        }
        ModeRequested?.Invoke(mode);
    }

    private static void InitializeIconGlow(Canvas host, Color color, PrototypePerformanceMode mode)
    {
        host.Children.Clear();
        double w = host.Width > 0 ? host.Width : 36;
        double h = host.Height > 0 ? host.Height : 36;
        double scale = w / 24.0;

        switch (mode)
        {
            case PrototypePerformanceMode.Office:
                // Wide horizontal laptop-centered ambient bloom + exact ultrabook lid & tapered base silhouette halo
                AddShapedAmbient(host, color, w * 1.24, h * 0.88, w * 0.50, h * (11.8 / 24.0), 0x6E, 0x26, 0.55, 0.45);
                AddSilhouetteGlow(host,
                    "M 5.6,3.8 H 18.4 Q 20.6,3.8 20.6,6.0 V 13.6 Q 20.6,15.8 18.4,15.8 H 5.6 Q 3.4,15.8 3.4,13.6 V 6.0 Q 3.4,3.8 5.6,3.8 Z M 2.0,17.3 H 22.0 Q 22.5,17.3 22.1,18.3 C 21.7,19.4 20.6,19.9 19.1,19.9 H 4.9 C 3.4,19.9 2.3,19.4 1.9,18.3 Q 1.5,17.3 2.0,17.3 Z",
                    color, scale);
                break;

            case PrototypePerformanceMode.Gaming:
                // Wide twin-lobe horizontal controller bloom + exact ergonomic gamepad silhouette halo
                AddShapedAmbient(host, color, w * 1.26, h * 0.80, w * 0.50, h * (12.3 / 24.0), 0x74, 0x28, 0.56, 0.46);
                AddSilhouetteGlow(host,
                    "M 6.8,6.0 H 17.2 C 19.7,6.0 21.4,7.8 21.8,10.5 L 22.3,15.2 C 22.5,17.2 21.0,18.6 19.1,18.6 C 17.6,18.6 16.5,17.6 15.7,16.2 L 15.0,15.0 H 9.0 L 8.3,16.2 C 7.5,17.6 6.4,18.6 4.9,18.6 C 3.0,18.6 1.5,17.2 1.7,15.2 L 2.2,10.5 C 2.6,7.8 4.3,6.0 6.8,6.0 Z",
                    color, scale);
                break;

            case PrototypePerformanceMode.Turbo:
                // Narrow tall vertical energy bloom tightly hugging the lightning bolt silhouette
                AddShapedAmbient(host, color, w * 0.80, h * 1.20, w * 0.50, h * 0.50, 0x7E, 0x2C, 0.46, 0.54);
                AddSilhouetteGlow(host,
                    "M 12.7,3.8 L 6.3,12.2 Q 5.7,13.0 6.7,13.0 H 11.1 L 10.4,19.6 Q 10.25,20.7 11.05,19.8 L 17.7,11.6 Q 18.3,10.8 17.3,10.8 H 12.9 L 13.55,4.4 Q 13.7,3.3 12.7,3.8 Z",
                    color, scale);
                break;

            case PrototypePerformanceMode.Custom:
                // Annular crown bloom around the gear teeth ring (hollow center bore stays crisp)
                var ringBrush = new RadialGradientBrush
                {
                    GradientStops =
                    {
                        new GradientStop { Color = Color.FromArgb(0x16, color.R, color.G, color.B), Offset = 0.0 },
                        new GradientStop { Color = Color.FromArgb(0x78, color.R, color.G, color.B), Offset = 0.44 },
                        new GradientStop { Color = Color.FromArgb(0x00, color.R, color.G, color.B), Offset = 1.0 },
                    }
                };
                var ring = new Microsoft.UI.Xaml.Shapes.Ellipse
                {
                    Width = w * 1.16,
                    Height = h * 1.16,
                    Fill = ringBrush,
                    IsHitTestVisible = false
                };
                Canvas.SetLeft(ring, (w - ring.Width) / 2.0);
                Canvas.SetTop(ring, (h - ring.Height) / 2.0);
                host.Children.Add(ring);
                AddSilhouetteGlow(host,
                    "M 10.8,3.2 Q 12,2.9 13.2,3.2 L 13.9,5.3 C 14.5,5.5 15.0,5.8 15.5,6.1 L 17.5,5.1 Q 18.6,5.8 19.2,6.8 L 18.1,8.7 C 18.4,9.2 18.7,9.8 18.9,10.3 L 20.9,10.9 Q 21.1,12 20.9,13.1 L 18.9,13.7 C 18.7,14.3 18.4,14.8 18.1,15.3 L 19.2,17.2 Q 18.5,18.3 17.5,18.9 L 15.5,17.9 C 15.0,18.2 14.5,18.5 13.9,18.7 L 13.2,20.8 Q 12,21.1 10.8,20.8 L 10.1,18.7 C 9.5,18.5 9.0,18.2 8.5,17.9 L 6.5,18.9 Q 5.4,18.2 4.8,17.2 L 5.9,15.3 C 5.6,14.8 5.3,14.3 5.1,13.7 L 3.1,13.1 Q 2.9,12 3.1,10.9 L 5.1,10.3 C 5.3,9.7 5.6,9.2 5.9,8.7 L 4.8,6.8 Q 5.5,5.7 6.5,5.1 L 8.5,6.1 C 9.0,5.8 9.5,5.5 10.1,5.3 Z",
                    color, scale);
                break;
        }
    }

    private static void AddShapedAmbient(Canvas host, Color color, double width, double height, double centerX, double centerY, byte innerAlpha, byte midAlpha, double radiusX, double radiusY)
    {
        var brush = new RadialGradientBrush
        {
            RadiusX = radiusX,
            RadiusY = radiusY,
            GradientStops =
            {
                new GradientStop { Color = Color.FromArgb(innerAlpha, color.R, color.G, color.B), Offset = 0.0 },
                new GradientStop { Color = Color.FromArgb(midAlpha, color.R, color.G, color.B), Offset = 0.55 },
                new GradientStop { Color = Color.FromArgb(0x00, color.R, color.G, color.B), Offset = 1.0 },
            }
        };
        var ellipse = new Microsoft.UI.Xaml.Shapes.Ellipse
        {
            Width = width,
            Height = height,
            Fill = brush,
            IsHitTestVisible = false
        };
        Canvas.SetLeft(ellipse, centerX - width / 2.0);
        Canvas.SetTop(ellipse, centerY - height / 2.0);
        host.Children.Add(ellipse);
    }

    private static void AddSilhouetteGlow(Canvas host, string pathData, Color color, double scale)
    {
        (double Thickness, byte Alpha)[] layers =
        [
            (5.6 * scale, 0x22),
            (3.2 * scale, 0x3E),
            (1.8 * scale, 0x58),
        ];
        foreach (var (thickness, alpha) in layers)
        {
            var path = (Microsoft.UI.Xaml.Shapes.Path)Microsoft.UI.Xaml.Markup.XamlReader.Load(
                $"<Path xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" Data=\"{pathData}\"/>");
            path.Stroke = new SolidColorBrush(Color.FromArgb(alpha, color.R, color.G, color.B));
            path.StrokeThickness = thickness / scale;
            path.StrokeStartLineCap = PenLineCap.Round;
            path.StrokeEndLineCap = PenLineCap.Round;
            path.StrokeLineJoin = PenLineJoin.Round;
            path.IsHitTestVisible = false;
            path.RenderTransform = new ScaleTransform { ScaleX = scale, ScaleY = scale };
            host.Children.Add(path);
        }
    }

    private void OnModePointerEntered(object sender, PointerRoutedEventArgs e)
    {
        if (sender is Button button) AnimateModeIcon(button, 1, 0.7, 120);
    }

    private void OnModePointerExited(object sender, PointerRoutedEventArgs e)
    {
        if (sender is Button button) AnimateModeIcon(button, 1, 0, 120);
    }

    private void OnModePointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (sender is Button button) AnimateModeIcon(button, 0.94, 0.82, 70);
    }

    private void OnModePointerReleased(object sender, PointerRoutedEventArgs e)
    {
        if (sender is Button button) AnimateModeIcon(button, 1, 0.7, 110);
    }

    private void AnimateModeIcon(Button button, double scale, double glow, int milliseconds)
    {
        if (!modeIcons.TryGetValue(button, out var visual)) return;
        var currentScale = visual.Scale.ScaleX;
        var currentGlow = visual.Glow.Opacity;
        if (modeIconStoryboards.Remove(button, out var running)) running.Stop();
        visual.Scale.ScaleX = visual.Scale.ScaleY = currentScale;
        visual.Glow.Opacity = currentGlow;
        if (ReducedMotion())
        {
            visual.Scale.ScaleX = visual.Scale.ScaleY = scale;
            visual.Glow.Opacity = glow;
            return;
        }

        var duration = TimeSpan.FromMilliseconds(milliseconds);
        var storyboard = new Storyboard();
        AddDouble(storyboard, visual.Scale, "ScaleX", currentScale, scale, duration);
        AddDouble(storyboard, visual.Scale, "ScaleY", currentScale, scale, duration);
        AddDouble(storyboard, visual.Glow, "Opacity", currentGlow, glow, duration);
        modeIconStoryboards[button] = storyboard;
        storyboard.Completed += (_, _) =>
        {
            if (modeIconStoryboards.TryGetValue(button, out var current) && ReferenceEquals(current, storyboard))
            {
                visual.Scale.ScaleX = visual.Scale.ScaleY = scale;
                visual.Glow.Opacity = glow;
                storyboard.Stop();
                modeIconStoryboards.Remove(button);
            }
        };
        storyboard.Begin();
    }

    private bool ReducedMotion() => currentMotion.IndicatorExit <= TimeSpan.Zero;

    private void OnChildOptionClick(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string option } || !childIndicators.ContainsKey(option)) return;
        RequestChild(option);
    }

    public void SetConfirmedTurboTier(string tier)
    {
        if (tier is not ("Normal" or "Quiet" or "Extreme")) return;
        selectedTurboTier = tier;
        childIndicatorStoryboard?.Stop();
        indicatorTransitions.BeginChild(tier, currentMotion, animate: false);
        SetChildStatuses(ChildGroup(tier), tier);
        SetChildIndicators(ChildGroup(tier), tier);
        if (selectedMode == PrototypePerformanceMode.Turbo)
        {
            UpdateTurboGlow(tier);
            TurboMotionIcon.TransitionToKind(ResolveTurboIconKind(tier), active: true, animate: !ReducedMotion(), reducedMotion: ReducedMotion());
        }
    }

    public void SetConfirmedCustomProfile(string profile)
    {
        if (profile is not ("Profile1" or "Profile2" or "Profile3")) return;
        selectedCustomProfile = profile;
        childIndicatorStoryboard?.Stop();
        indicatorTransitions.BeginChild(profile, currentMotion, animate: false);
        SetChildStatuses(ChildGroup(profile), profile);
        SetChildIndicators(ChildGroup(profile), profile);
        if (selectedMode == PrototypePerformanceMode.Custom)
        {
            UpdateCustomGlow(profile);
            CustomMotionIcon.TransitionToKind(ResolveCustomIconKind(profile), active: true, animate: !ReducedMotion(), reducedMotion: ReducedMotion());
        }
    }

    private void RequestChild(string option)
    {
        if (IsCommandPending)
        {
            if (option.StartsWith("Profile", StringComparison.Ordinal)) CustomProfileRequested?.Invoke(option);
            else TurboTierRequested?.Invoke(option);
            return;
        }
        bool isProfile = option.StartsWith("Profile", StringComparison.Ordinal);
        if (isProfile)
        {
            selectedCustomProfile = option;
            if (selectedMode == PrototypePerformanceMode.Custom)
            {
                UpdateCustomGlow(option);
                CustomMotionIcon.TransitionToKind(ResolveCustomIconKind(option), active: true, animate: !ReducedMotion(), reducedMotion: ReducedMotion());
            }
        }
        else
        {
            selectedTurboTier = option;
            if (selectedMode == PrototypePerformanceMode.Turbo)
            {
                UpdateTurboGlow(option);
                TurboMotionIcon.TransitionToKind(ResolveTurboIconKind(option), active: true, animate: !ReducedMotion(), reducedMotion: ReducedMotion());
            }
        }
        SetChildStatuses(ChildGroup(option), option);
        var plan = indicatorTransitions.BeginChild(option, currentMotion, animate: HasMotion(currentMotion));
        if (plan.Snap) SetChildIndicators(ChildGroup(option), option);
        else StartChildExit(plan);
        if (isProfile) CustomProfileRequested?.Invoke(option);
        else TurboTierRequested?.Invoke(option);
    }

    private void TransitionCardSurfaces(PrototypeModeTheme theme, bool animate, TimeSpan duration)
    {
        var version = ++cardSurfaceTransitionVersion;
        var plan = ModeCardSurfacePlan.Begin(selectedMode, theme.Mode, animate, duration);
        var current = cards.ToDictionary(pair => pair.Key, pair => pair.Value.Opacity);
        cardSurfaceStoryboard?.Stop();
        foreach (var pair in cards) pair.Value.Opacity = current[pair.Key];

        selectedMode = theme.Mode;
        if (plan.Snap)
        {
            foreach (var pair in cards) pair.Value.Opacity = plan.TargetOpacity(pair.Key);
            return;
        }

        var storyboard = new Storyboard();
        foreach (var pair in cards)
        {
            var target = plan.TargetOpacity(pair.Key);
            AddDouble(storyboard, pair.Value, "Opacity", current[pair.Key], target, plan.Duration);
        }
        storyboard.Completed += (_, _) =>
        {
            if (version != cardSurfaceTransitionVersion) return;
            foreach (var pair in cards) pair.Value.Opacity = plan.TargetOpacity(pair.Key);
        };
        cardSurfaceStoryboard = storyboard;
        storyboard.Begin();
    }

    private void TransitionTurboIndicator(PrototypePerformanceMode mode, bool animate)
    {
        var targetVisible = mode == PrototypePerformanceMode.Turbo && TurboNormalIndicator.Opacity > 0;
        var targetOpacity = targetVisible ? 1d : 0d;
        var targetScale = targetVisible ? 1d : 0d;
        var currentOpacity = TurboNormalIndicator.Opacity;
        var currentScale = ((ScaleTransform)TurboNormalIndicator.RenderTransform).ScaleX;
        var wasVisible = TurboNormalIndicator.Visibility == Visibility.Visible;
        turboIndicatorStoryboard?.Stop();

        if (!targetVisible && !wasVisible)
        {
            TurboNormalIndicator.Visibility = Visibility.Collapsed;
            return;
        }

        TurboNormalIndicator.Visibility = Visibility.Visible;
        if (targetVisible && !wasVisible)
        {
            currentOpacity = 0;
            currentScale = 0;
            SetVisual(TurboNormalIndicator, (0, 0));
        }

        if (!animate || currentMotion.IndicatorEnter <= TimeSpan.Zero || currentMotion.IndicatorExit <= TimeSpan.Zero)
        {
            SetVisual(TurboNormalIndicator, (targetScale, targetOpacity));
            if (!targetVisible) TurboNormalIndicator.Visibility = Visibility.Collapsed;
            return;
        }

        var duration = targetVisible ? currentMotion.IndicatorEnter : currentMotion.IndicatorExit;
        var storyboard = new Storyboard();
        AddDouble(storyboard, (ScaleTransform)TurboNormalIndicator.RenderTransform, "ScaleX", currentScale, targetScale, duration);
        AddDouble(storyboard, TurboNormalIndicator, "Opacity", currentOpacity, targetOpacity, duration);
        storyboard.Completed += (_, _) =>
        {
            if (!ReferenceEquals(turboIndicatorStoryboard, storyboard)) return;
            SetVisual(TurboNormalIndicator, (targetScale, targetOpacity));
            if (!targetVisible) TurboNormalIndicator.Visibility = Visibility.Collapsed;
            turboIndicatorStoryboard = null;
        };
        turboIndicatorStoryboard = storyboard;
        storyboard.Begin();
    }

    private void TransitionExpandedCards(PrototypePerformanceMode mode, bool animate, TimeSpan duration)
    {
        var version = ++expansionTransitionVersion;
        var targets = new[]
        {
            (Parts: new CardMotionParts(TurboIconTransform, TurboLabelTransform, TurboOptions, TurboOptionsTransform, TurboHeaderButton, TurboNormalIndicator, -32, 18, ExpandedLabelY), Expanded: mode == PrototypePerformanceMode.Turbo),
            (Parts: new CardMotionParts(CustomIconTransform, CustomLabelTransform, CustomOptions, CustomOptionsTransform, null, null, CustomExpandedIconX, CustomExpandedLabelX, CustomExpandedLabelY), Expanded: mode == PrototypePerformanceMode.Custom),
        };
        var current = targets.Select(target => CardMotionState.Capture(target.Parts)).ToArray();
        expansionStoryboard?.Stop();
        for (var index = 0; index < targets.Length; index++) current[index].Restore(targets[index].Parts);
        foreach (var target in targets) PrepareCardHitTargets(target.Parts, target.Expanded);

        if (!animate)
        {
            foreach (var target in targets) SetCardLayout(target.Parts, target.Expanded);
            return;
        }

        var storyboard = new Storyboard();
        foreach (var target in targets)
        {
            AddDouble(storyboard, target.Parts.Icon, "X", target.Parts.Icon.X, target.Expanded ? target.Parts.ExpandedIconX : 0, duration);
            AddDouble(storyboard, target.Parts.Icon, "Y", target.Parts.Icon.Y, target.Expanded ? ExpandedIconY : 0, duration);
            AddDouble(storyboard, target.Parts.Label, "X", target.Parts.Label.X, target.Expanded ? target.Parts.ExpandedLabelX : 0, duration);
            AddDouble(storyboard, target.Parts.Label, "Y", target.Parts.Label.Y, target.Expanded ? target.Parts.ExpandedLabelY : 0, duration);
            AddDouble(storyboard, target.Parts.OptionsTransform, "Y", target.Parts.OptionsTransform.Y, target.Expanded ? 0 : 12, duration);
            AddOptionsOpacity(storyboard, target.Parts.Options, target.Expanded, duration);
        }
        storyboard.Completed += (_, _) =>
        {
            if (version != expansionTransitionVersion) return;
            foreach (var target in targets) SetCardLayout(target.Parts, target.Expanded);
        };
        expansionStoryboard = storyboard;
        storyboard.Begin();
    }

    private static void PrepareCardHitTargets(CardMotionParts parts, bool expanded)
    {
        parts.Options.IsHitTestVisible = expanded;
        if (parts.Header is not null) parts.Header.IsHitTestVisible = expanded;
        if (expanded && parts.ExpandedIndicator is not null) parts.ExpandedIndicator.Visibility = Visibility.Visible;
    }

    private static void SetCardLayout(CardMotionParts parts, bool expanded)
    {
        parts.Icon.X = expanded ? parts.ExpandedIconX : 0;
        parts.Icon.Y = expanded ? ExpandedIconY : 0;
        parts.Label.X = expanded ? parts.ExpandedLabelX : 0;
        parts.Label.Y = expanded ? parts.ExpandedLabelY : 0;
        parts.OptionsTransform.Y = expanded ? 0 : 12;
        parts.Options.Opacity = expanded ? 1 : 0;
        parts.Options.IsHitTestVisible = expanded;
        if (parts.Header is not null) parts.Header.IsHitTestVisible = expanded;
        if (parts.ExpandedIndicator is not null) parts.ExpandedIndicator.Visibility = expanded ? Visibility.Visible : Visibility.Collapsed;
    }

    private static void AddOptionsOpacity(Storyboard storyboard, FrameworkElement options, bool expanded, TimeSpan duration)
    {
        if (!expanded)
        {
            AddDouble(storyboard, options, "Opacity", options.Opacity, 0, duration);
            return;
        }

        AddDouble(storyboard, options, "Opacity", options.Opacity, 1, duration);
    }

    private sealed record CardMotionParts(
        TranslateTransform Icon,
        TranslateTransform Label,
        FrameworkElement Options,
        TranslateTransform OptionsTransform,
        FrameworkElement? Header,
        FrameworkElement? ExpandedIndicator,
        double ExpandedIconX,
        double ExpandedLabelX,
        double ExpandedLabelY);

    private readonly record struct CardMotionState(double IconX, double IconY, double LabelX, double LabelY, double OptionsY, double OptionsOpacity)
    {
        public static CardMotionState Capture(CardMotionParts parts) =>
            new(parts.Icon.X, parts.Icon.Y, parts.Label.X, parts.Label.Y, parts.OptionsTransform.Y, parts.Options.Opacity);

        public void Restore(CardMotionParts parts)
        {
            parts.Icon.X = IconX;
            parts.Icon.Y = IconY;
            parts.Label.X = LabelX;
            parts.Label.Y = LabelY;
            parts.OptionsTransform.Y = OptionsY;
            parts.Options.Opacity = OptionsOpacity;
        }
    }

    private void StartChildExit(ModeIndicatorTransitionPlan plan)
    {
        var selected = plan.SelectedChild!;
        var group = ChildGroup(selected);
        var current = group.ToDictionary(pair => pair.Key, pair => Capture(pair.Value));
        childIndicatorStoryboard?.Stop();
        foreach (var pair in group) SetVisual(pair.Value, current[pair.Key]);
        var exit = new Storyboard();
        foreach (var pair in group.Where(pair => pair.Key != selected)) AddScaleAndOpacity(exit, pair.Value, current[pair.Key], 0, 0, plan.PhaseDuration);
        exit.Completed += (_, _) =>
        {
            var enterPlan = indicatorTransitions.CompleteChildExit(plan.Version);
            if (enterPlan is null) return;
            foreach (var pair in group.Where(pair => pair.Key != selected)) SetVisual(pair.Value, (0, 0));
            var target = childIndicators[selected];
            var enter = new Storyboard();
            AddScaleAndOpacity(enter, target, Capture(target), 1, 1, enterPlan.PhaseDuration);
            enter.Completed += (_, _) => { if (indicatorTransitions.CompleteChildEnter(enterPlan.Version)) SetVisual(target, (1, 1)); };
            childIndicatorStoryboard = enter;
            enter.Begin();
        };
        childIndicatorStoryboard = exit;
        exit.Begin();
    }

    private void SetMainIndicators(PrototypePerformanceMode mode)
    {
        indicatorStoryboard?.Stop();
        foreach (var pair in indicators) SetVisual(pair.Value, pair.Key == mode ? (1, 1) : (0, 0));
    }

    private void SetChildIndicators(IEnumerable<KeyValuePair<string, Border>> group, string selected)
    {
        childIndicatorStoryboard?.Stop();
        foreach (var pair in group)
        {
            SetVisual(pair.Value, pair.Key == selected ? (1, 1) : (0, 0));
        }
        SetChildStatuses(group, selected);
    }

    private void SetChildStatuses(IEnumerable<KeyValuePair<string, Border>> group, string selected)
    {
        foreach (var pair in group)
            if (childButtons.TryGetValue(pair.Key, out var button))
                AutomationProperties.SetItemStatus(button, pair.Key == selected ? "Selected" : string.Empty);
    }

    private void ApplyPersistedChildSelections(ModeIndicatorTransitionPlan plan)
    {
        SetChildIndicators(ChildGroup(plan.TurboTier), plan.TurboTier);
        SetChildIndicators(ChildGroup(plan.CustomProfile), plan.CustomProfile);
    }

    private IEnumerable<KeyValuePair<string, Border>> ChildGroup(string selected) =>
        childIndicators.Where(pair => pair.Key.StartsWith("Profile", StringComparison.Ordinal) == selected.StartsWith("Profile", StringComparison.Ordinal));

    private static bool HasMotion(PrototypeMotionTokens motion) => motion.IndicatorExit > TimeSpan.Zero && motion.IndicatorEnter > TimeSpan.Zero;
    private static (double Scale, double Opacity) Capture(Border indicator) => (((ScaleTransform)indicator.RenderTransform).ScaleX, indicator.Opacity);
    private static void SetVisual(Border indicator, (double Scale, double Opacity) value)
    {
        ((ScaleTransform)indicator.RenderTransform).ScaleX = value.Scale;
        indicator.Opacity = value.Opacity;
    }

    private static void AddScaleAndOpacity(Storyboard storyboard, Border indicator, (double Scale, double Opacity) from, double scale, double opacity, TimeSpan duration)
    {
        AddDouble(storyboard, (ScaleTransform)indicator.RenderTransform, "ScaleX", from.Scale, scale, duration);
        AddDouble(storyboard, indicator, "Opacity", from.Opacity, opacity, duration);
    }

    private static void AddDouble(Storyboard storyboard, DependencyObject target, string property, double from, double to, TimeSpan duration)
    {
        var animation = new DoubleAnimation { From = from, To = to, Duration = new Duration(duration), EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } };
        Storyboard.SetTarget(animation, target);
        Storyboard.SetTargetProperty(animation, property);
        storyboard.Children.Add(animation);
    }

}
