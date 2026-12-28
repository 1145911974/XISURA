using System.Numerics;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Hosting;
using Windows.UI.ViewManagement;

namespace Jiaolong_ControlCenter.Services;

public enum MotionSpringPreset
{
    Snappy,
    Bouncy,
    Smooth
}

public static class MotionSpringHelper
{
    private static readonly UISettings SystemUiSettings = new();

    public static bool ShouldReduceMotion(bool localReducedMotion) =>
        localReducedMotion || !SystemUiSettings.AnimationsEnabled;

    public static void AnimateTranslation(
        UIElement element,
        Vector3 targetTranslation,
        MotionSpringPreset preset = MotionSpringPreset.Smooth,
        bool reducedMotion = false)
    {
        try
        {
            ElementCompositionPreview.SetIsTranslationEnabled(element, true);
            var visual = ElementCompositionPreview.GetElementVisual(element);
            if (ShouldReduceMotion(reducedMotion))
            {
                visual.StopAnimation("Translation");
                visual.Properties.InsertVector3("Translation", targetTranslation);
                return;
            }

            var (dampingRatio, periodMs) = ResolveSpring(preset);
            var spring = visual.Compositor.CreateSpringVector3Animation();
            spring.Target = "Translation";
            spring.FinalValue = targetTranslation;
            spring.DampingRatio = dampingRatio;
            spring.Period = TimeSpan.FromMilliseconds(periodMs);
            spring.StopBehavior = AnimationStopBehavior.SetToFinalValue;
            visual.StartAnimation("Translation", spring);
        }
        catch
        {
            // Composition animations require an active visual tree; skip cleanly in headless/test runs.
        }
    }

    public static void SnapTranslation(UIElement element, Vector3 translation) =>
        AnimateTranslation(element, translation, MotionSpringPreset.Snappy, reducedMotion: true);

    public static void AnimateScale(
        FrameworkElement element,
        Vector3 targetScale,
        MotionSpringPreset preset = MotionSpringPreset.Bouncy,
        bool reducedMotion = false)
    {
        try
        {
            var visual = ElementCompositionPreview.GetElementVisual(element);
            if (element.ActualWidth > 0 && element.ActualHeight > 0)
                visual.CenterPoint = new Vector3((float)(element.ActualWidth / 2d), (float)(element.ActualHeight / 2d), 0f);

            if (ShouldReduceMotion(reducedMotion))
            {
                visual.StopAnimation("Scale");
                visual.Scale = targetScale;
                return;
            }

            var (dampingRatio, periodMs) = ResolveSpring(preset);
            var spring = visual.Compositor.CreateSpringVector3Animation();
            spring.Target = "Scale";
            spring.FinalValue = targetScale;
            spring.DampingRatio = dampingRatio;
            spring.Period = TimeSpan.FromMilliseconds(periodMs);
            spring.StopBehavior = AnimationStopBehavior.SetToFinalValue;
            visual.StartAnimation("Scale", spring);
        }
        catch
        {
        }
    }

    public static void AnimateOpacity(
        UIElement element,
        float targetOpacity,
        int durationMs = 180,
        bool reducedMotion = false,
        float? fromOpacity = null)
    {
        try
        {
            if (targetOpacity > 0f || fromOpacity is > 0f)
                element.Opacity = 1;
            var visual = ElementCompositionPreview.GetElementVisual(element);
            if (ShouldReduceMotion(reducedMotion) || durationMs <= 0)
            {
                visual.StopAnimation("Opacity");
                visual.Opacity = targetOpacity;
                return;
            }

            if (fromOpacity is float start)
                visual.Opacity = start;

            var compositor = visual.Compositor;
            var anim = compositor.CreateScalarKeyFrameAnimation();
            if (fromOpacity is float keyStart)
                anim.InsertKeyFrame(0f, keyStart);
            anim.InsertKeyFrame(1f, targetOpacity, compositor.CreateCubicBezierEasingFunction(new Vector2(0.16f, 1f), new Vector2(0.3f, 1f)));
            anim.Duration = TimeSpan.FromMilliseconds(durationMs);
            anim.StopBehavior = AnimationStopBehavior.SetToFinalValue;
            visual.StartAnimation("Opacity", anim);
        }
        catch
        {
        }
    }

    public static void SnapScale(FrameworkElement element, Vector3 scale) =>
        AnimateScale(element, scale, MotionSpringPreset.Snappy, reducedMotion: true);

    public static void AnimateScaleFrom(
        FrameworkElement element,
        Vector3 fromScale,
        Vector3 targetScale,
        MotionSpringPreset preset = MotionSpringPreset.Smooth,
        bool reducedMotion = false)
    {
        try
        {
            if (ShouldReduceMotion(reducedMotion))
            {
                SnapScale(element, targetScale);
                return;
            }
            var visual = ElementCompositionPreview.GetElementVisual(element);
            if (element.ActualWidth > 0 && element.ActualHeight > 0)
                visual.CenterPoint = new Vector3((float)(element.ActualWidth / 2d), (float)(element.ActualHeight / 2d), 0f);
            visual.StopAnimation("Scale");
            visual.Scale = fromScale;
            AnimateScale(element, targetScale, preset, reducedMotion: false);
        }
        catch
        {
        }
    }

    public static void AttachPressScaleMotion(FrameworkElement element, float pressScale = 0.965f)
    {
        element.AddHandler(UIElement.PointerPressedEvent, new Microsoft.UI.Xaml.Input.PointerEventHandler((_, _) =>
        {
            if (element is not Microsoft.UI.Xaml.Controls.Control control || control.IsEnabled)
                AnimateScale(element, new Vector3(pressScale, pressScale, 1f), MotionSpringPreset.Snappy);
        }), handledEventsToo: true);
        void Release() => AnimateScale(element, Vector3.One, MotionSpringPreset.Bouncy);
        element.AddHandler(UIElement.PointerReleasedEvent, new Microsoft.UI.Xaml.Input.PointerEventHandler((_, _) => Release()), handledEventsToo: true);
        element.AddHandler(UIElement.PointerExitedEvent, new Microsoft.UI.Xaml.Input.PointerEventHandler((_, _) => Release()), handledEventsToo: true);
        element.AddHandler(UIElement.PointerCaptureLostEvent, new Microsoft.UI.Xaml.Input.PointerEventHandler((_, _) => Release()), handledEventsToo: true);
    }

    private static (float DampingRatio, int PeriodMs) ResolveSpring(MotionSpringPreset preset) => preset switch
    {
        MotionSpringPreset.Snappy => (0.86f, 28),
        MotionSpringPreset.Bouncy => (0.76f, 40),
        _ => (0.90f, 34)
    };
}
