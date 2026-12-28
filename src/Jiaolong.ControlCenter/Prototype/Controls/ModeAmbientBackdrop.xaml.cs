using System.Diagnostics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Media.Imaging;

namespace Jiaolong_ControlCenter.Prototype.Controls;

public sealed partial class ModeAmbientBackdrop : UserControl
{
    private const int MaxPlateRetries = 3;

    private readonly Dictionary<string, CachedPlate> plates = [];
    private readonly Dictionary<string, int> plateRetryCounts = [];
    private Storyboard? backgroundStoryboard;
    private Storyboard? tierStoryboard;
    private ModeTransitionPlan? pendingPlan;
    private ModeVisualScene? activeScene;
    private TurboBackgroundIntensity turboIntensity = TurboBackgroundIntensity.Resolve("Normal");
    private long latestVersion;
    private long tierTransitionVersion;
    private bool motionPaused;
    private bool decorationsVisible = true;
    private Microsoft.UI.Dispatching.DispatcherQueueTimer? retryTimer;

    public ModeAmbientBackdrop()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    public void ApplyTransition(ModeTransitionPlan plan)
    {
        latestVersion = plan.Version;
        pendingPlan = plan;
        activeScene = plan.Target;

        if (CurrentPlate.Source is null)
            CurrentPlate.Source = Plate(plan.Current ?? plan.Target).Image;

        var target = Plate(plan.Target);
        PreserveVisiblePlate();
        TargetPlate.Source = target.Image;
        TargetPlate.Opacity = 0;
        TargetPlate.Visibility = Visibility.Visible;
        TrimPlateCache();
        if (!target.IsReady)
            return;

        if (plan.Snap || motionPaused || !decorationsVisible)
        {
            PromoteTarget(plan.Target);
            return;
        }

        StartTransition(plan, target);
    }

    private void StartTransition(ModeTransitionPlan plan, CachedPlate target)
    {
        PreserveVisiblePlate();
        TargetPlate.Source = target.Image;
        TargetPlate.Opacity = 0;
        TargetPlate.Visibility = Visibility.Visible;

        var duration = plan.Duration;
        backgroundStoryboard = new Storyboard();
        // Keep full coverage while the new plate is composited over the old one.
        CurrentPlate.Opacity = 1;
        AddOpacity(backgroundStoryboard, TargetPlate, 0, 1, duration);
        var version = plan.Version;
        var storyboard = backgroundStoryboard;
        storyboard.Completed += (_, _) =>
        {
            if (version != latestVersion || !ReferenceEquals(backgroundStoryboard, storyboard)) return;
            PromoteTarget(plan.Target);
        };
        storyboard.Begin();
    }

    private void PreserveVisiblePlate()
    {
        var visible = TargetPlate.Source is not null && TargetPlate.Opacity >= .5
            ? TargetPlate.Source
            : CurrentPlate.Source;
        backgroundStoryboard?.Stop();
        backgroundStoryboard = null;
        if (visible is not null) CurrentPlate.Source = visible;
        CurrentPlate.Opacity = 1;
        CurrentPlate.Visibility = Visibility.Visible;
        TargetPlate.Source = null;
        TargetPlate.Opacity = 0;
    }

    public void SetMotionPaused(bool paused)
    {
        if (motionPaused == paused) return;
        motionPaused = paused;
        if (paused && pendingPlan is { } plan && Plate(plan.Target).IsReady)
            PromoteTarget(plan.Target);
    }

    public void SetDecorationsVisible(bool visible)
    {
        decorationsVisible = visible;
        DecorativeRoot.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
        if (!visible && pendingPlan is { } plan && Plate(plan.Target).IsReady)
            PromoteTarget(plan.Target);
    }

    public void SetTurboTier(bool active, string tier, TimeSpan duration)
    {
        ++tierTransitionVersion;
        turboIntensity = TurboBackgroundIntensity.Resolve(tier);
        var shade = active ? turboIntensity.ShadeOpacity : 0;
        var glow = active ? turboIntensity.GlowOpacity : 0;
        var currentShade = TurboTierShade.Opacity;
        var currentGlow = TurboTierGlow.Opacity;
        tierStoryboard?.Stop();

        if (duration <= TimeSpan.Zero)
        {
            TurboTierShade.Opacity = shade;
            TurboTierGlow.Opacity = glow;
            return;
        }

        var version = tierTransitionVersion;
        tierStoryboard = new Storyboard();
        AddOpacity(tierStoryboard, TurboTierShade, currentShade, shade, duration);
        AddOpacity(tierStoryboard, TurboTierGlow, currentGlow, glow, duration);
        tierStoryboard.Completed += (_, _) =>
        {
            if (version != tierTransitionVersion) return;
            TurboTierShade.Opacity = shade;
            TurboTierGlow.Opacity = glow;
        };
        tierStoryboard.Begin();
    }

    private void PromoteTarget(ModeVisualScene target)
    {
        activeScene = target;
        backgroundStoryboard?.Stop();
        backgroundStoryboard = null;
        pendingPlan = null;
        CurrentPlate.Source = Plate(target).Image;
        CurrentPlate.Opacity = 1;
        CurrentPlate.Visibility = Visibility.Visible;
        TargetPlate.Source = null;
        TargetPlate.Opacity = 0;
        TargetPlate.Visibility = Visibility.Visible;
        TrimPlateCache();
    }

    /// <summary>
    /// Releases idle animations and unused cached plates when hidden in the tray while keeping
    /// the single active CurrentPlate intact so restoring the window can never flash black.
    /// </summary>
    public void ReleaseOffscreenSurfaces()
    {
        retryTimer?.Stop();
        backgroundStoryboard?.Stop();
        backgroundStoryboard = null;
        tierStoryboard?.Stop();
        tierStoryboard = null;
        if (pendingPlan is { } plan && plates.TryGetValue(plan.Target.Key, out var readyPlate) && readyPlate.IsReady && !readyPlate.Failed)
        {
            PromoteTarget(plan.Target);
            return;
        }
        pendingPlan = null;
        TargetPlate.Source = null;
        TargetPlate.Opacity = 0;
        CurrentPlate.Opacity = 1;
        CurrentPlate.Visibility = Visibility.Visible;
        TrimPlateCache();
    }

    public void RestoreOffscreenSurfaces()
    {
        DecorativeRoot.Visibility = decorationsVisible ? Visibility.Visible : Visibility.Collapsed;
        CurrentPlate.Opacity = 1;
        CurrentPlate.Visibility = Visibility.Visible;
        if (activeScene is not { } scene) return;

        bool missingOrFailed = CurrentPlate.Source is null ||
            !plates.TryGetValue(scene.Key, out var existing) ||
            existing.Failed;
        if (!missingOrFailed) return;

        var cached = Plate(scene, useLocalFileFallback: plateRetryCounts.GetValueOrDefault(scene.Key) > 0);
        CurrentPlate.Source = cached.Image;
        CurrentPlate.Opacity = 1;
        CurrentPlate.Visibility = Visibility.Visible;
    }

    private static void AddOpacity(Storyboard storyboard, DependencyObject target, double from, double to, TimeSpan duration)
    {
        var animation = new DoubleAnimation
        {
            From = from,
            To = to,
            Duration = duration,
            EnableDependentAnimation = false,
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
        };
        Storyboard.SetTarget(animation, target);
        Storyboard.SetTargetProperty(animation, "Opacity");
        storyboard.Children.Add(animation);
    }

    private CachedPlate Plate(ModeVisualScene scene, bool useLocalFileFallback = false)
    {
        if (plates.TryGetValue(scene.Key, out var cached))
        {
            if (!cached.Failed) return cached;
            DetachAndRemovePlate(scene.Key, cached);
        }

        var image = new BitmapImage
        {
            DecodePixelWidth = 1280,
            DecodePixelType = DecodePixelType.Logical
        };
        var plate = new CachedPlate(scene, image);
        plates.Add(scene.Key, plate);
        image.ImageOpened += OnPlateOpened;
        image.ImageFailed += OnPlateFailed;
        image.UriSource = ResolvePlateUri(scene, useLocalFileFallback);
        return plate;
    }

    private static Uri ResolvePlateUri(ModeVisualScene scene, bool useLocalFileFallback)
    {
        if (useLocalFileFallback)
        {
            try
            {
                var localPath = ModeSceneAssetPath.Resolve(scene.PlateAsset, AppContext.BaseDirectory);
                if (File.Exists(localPath)) return new Uri(localPath);
            }
            catch { }
        }
        return new Uri(scene.PlateAsset);
    }

    private void DetachAndRemovePlate(string key, CachedPlate plate)
    {
        plates.Remove(key);
        plate.Image.ImageOpened -= OnPlateOpened;
        plate.Image.ImageFailed -= OnPlateFailed;
    }

    private void TrimPlateCache()
    {
        // Keep displayed sources intact; a rapid retarget briefly admits a third plate.
        foreach (var pair in plates.Where(pair =>
                     pair.Value.Failed ||
                     (!ReferenceEquals(pair.Value.Image, CurrentPlate.Source) &&
                      !ReferenceEquals(pair.Value.Image, TargetPlate.Source))).ToArray())
        {
            DetachAndRemovePlate(pair.Key, pair.Value);
        }
    }

    private void OnPlateFailed(object sender, ExceptionRoutedEventArgs error)
    {
        var plate = plates.Values.FirstOrDefault(candidate => ReferenceEquals(candidate.Image, sender));
        if (plate is null) return;
        plate.Failed = true;
        bool wasCurrent = ReferenceEquals(CurrentPlate.Source, plate.Image);
        bool wasTarget = ReferenceEquals(TargetPlate.Source, plate.Image);
        DetachAndRemovePlate(plate.Scene.Key, plate);
        if (wasTarget)
        {
            TargetPlate.Source = null;
            TargetPlate.Opacity = 0;
        }
        if (wasCurrent)
            CurrentPlate.Source = null;

        Debug.WriteLine($"Mode background failed to decode '{plate.Scene.Key}': {error.ErrorMessage}");
        Services.AppRuntimeLog.Write($"[{DateTime.Now:O}] Mode background failed to decode '{plate.Scene.Key}': {error.ErrorMessage}\n");

        bool stillNeeded = wasCurrent || wasTarget || activeScene?.Key == plate.Scene.Key;
        if (!stillNeeded) return;

        int attempts = plateRetryCounts.GetValueOrDefault(plate.Scene.Key) + 1;
        plateRetryCounts[plate.Scene.Key] = attempts;
        if (attempts <= MaxPlateRetries)
            SchedulePlateRetry(attempts);
    }

    private void SchedulePlateRetry(int attempt)
    {
        if (DispatcherQueue is null) return;
        retryTimer ??= DispatcherQueue.CreateTimer();
        retryTimer.IsRepeating = false;
        retryTimer.Interval = TimeSpan.FromMilliseconds(Math.Min(600, 150 * attempt));
        retryTimer.Tick -= OnRetryTimerTick;
        retryTimer.Tick += OnRetryTimerTick;
        retryTimer.Stop();
        retryTimer.Start();
    }

    private void OnRetryTimerTick(Microsoft.UI.Dispatching.DispatcherQueueTimer sender, object args)
    {
        if (activeScene is not { } scene) return;
        var cached = Plate(scene, useLocalFileFallback: true);
        if (CurrentPlate.Source is null)
        {
            CurrentPlate.Source = cached.Image;
            CurrentPlate.Opacity = 1;
            CurrentPlate.Visibility = Visibility.Visible;
        }
        else if (pendingPlan is { } plan && plan.Target.Key == scene.Key)
        {
            TargetPlate.Source = cached.Image;
            TargetPlate.Opacity = 0;
            TargetPlate.Visibility = Visibility.Visible;
        }
    }

    private void OnPlateOpened(object sender, RoutedEventArgs args)
    {
        var plate = plates.Values.FirstOrDefault(candidate => ReferenceEquals(candidate.Image, sender));
        if (plate is null) return;
        plate.IsReady = true;
        plateRetryCounts.Remove(plate.Scene.Key);
        if (pendingPlan is not { } plan ||
            plan.Version != latestVersion ||
            plan.Target.Key != plate.Scene.Key)
            return;

        if (plan.Snap || motionPaused || !decorationsVisible)
            PromoteTarget(plan.Target);
        else
            StartTransition(plan, plate);
    }

    private void OnLoaded(object sender, RoutedEventArgs e) => RestoreOffscreenSurfaces();

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        retryTimer?.Stop();
        backgroundStoryboard?.Stop();
        tierStoryboard?.Stop();
        TrimPlateCache();
    }

    private sealed class CachedPlate(ModeVisualScene scene, BitmapImage image)
    {
        public ModeVisualScene Scene { get; } = scene;
        public BitmapImage Image { get; } = image;
        public bool IsReady { get; set; }
        public bool Failed { get; set; }
    }
}
