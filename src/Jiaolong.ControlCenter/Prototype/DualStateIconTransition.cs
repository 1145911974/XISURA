using Jiaolong_ControlCenter.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;

namespace Jiaolong_ControlCenter.Prototype;

internal static class DualStateIconTransition
{
    private static readonly Dictionary<FrameworkElement, Storyboard> ActiveStoryboards = [];
    private static readonly Dictionary<FrameworkElement, Storyboard> PulseStoryboards = [];

    public static void Transition(
        FrameworkElement inactiveLayer,
        FrameworkElement activeLayer,
        bool active,
        bool animate,
        bool reducedMotion)
    {
        var inactiveScale = EnsureScale(inactiveLayer);
        var activeScale = EnsureScale(activeLayer);

        if (ActiveStoryboards.Remove(activeLayer, out var previous))
        {
            var curInOp = inactiveLayer.Opacity;
            var curActOp = activeLayer.Opacity;
            var curInSc = inactiveScale.ScaleX;
            var curActSc = activeScale.ScaleX;
            previous.Stop();
            inactiveLayer.Opacity = curInOp;
            activeLayer.Opacity = curActOp;
            inactiveScale.ScaleX = inactiveScale.ScaleY = curInSc;
            activeScale.ScaleX = activeScale.ScaleY = curActSc;
        }

        var targetInOp = active ? 0.0 : 0.84;
        var targetActOp = active ? 1.0 : 0.0;
        if (!animate || reducedMotion || MotionSpringHelper.ShouldReduceMotion(reducedMotion))
        {
            inactiveLayer.Opacity = targetInOp;
            activeLayer.Opacity = targetActOp;
            inactiveScale.ScaleX = inactiveScale.ScaleY = 1.0;
            activeScale.ScaleX = activeScale.ScaleY = 1.0;
            return;
        }

        var storyboard = new Storyboard();
        if (active)
        {
            AddAnim(storyboard, inactiveLayer, "Opacity", inactiveLayer.Opacity, 0.0, 180, new CubicEase { EasingMode = EasingMode.EaseOut });
            AddAnim(storyboard, inactiveScale, "ScaleX", inactiveScale.ScaleX, 0.84, 180, new CubicEase { EasingMode = EasingMode.EaseOut });
            AddAnim(storyboard, inactiveScale, "ScaleY", inactiveScale.ScaleY, 0.84, 180, new CubicEase { EasingMode = EasingMode.EaseOut });

            var fromActScale = activeLayer.Opacity < 0.08 ? 0.62 : activeScale.ScaleX;
            AddAnim(storyboard, activeLayer, "Opacity", activeLayer.Opacity, 1.0, 210, new CubicEase { EasingMode = EasingMode.EaseOut });
            AddAnim(storyboard, activeScale, "ScaleX", fromActScale, 1.0, 320, new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.60 });
            AddAnim(storyboard, activeScale, "ScaleY", fromActScale, 1.0, 320, new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.60 });
        }
        else
        {
            AddAnim(storyboard, activeLayer, "Opacity", activeLayer.Opacity, 0.0, 210, new CubicEase { EasingMode = EasingMode.EaseOut });
            AddAnim(storyboard, activeScale, "ScaleX", activeScale.ScaleX, 0.68, 210, new CubicEase { EasingMode = EasingMode.EaseOut });
            AddAnim(storyboard, activeScale, "ScaleY", activeScale.ScaleY, 0.68, 210, new CubicEase { EasingMode = EasingMode.EaseOut });

            var fromInScale = inactiveLayer.Opacity < 0.08 ? 0.82 : inactiveScale.ScaleX;
            AddAnim(storyboard, inactiveLayer, "Opacity", inactiveLayer.Opacity, 0.84, 220, new CubicEase { EasingMode = EasingMode.EaseOut });
            AddAnim(storyboard, inactiveScale, "ScaleX", fromInScale, 1.0, 260, new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.25 });
            AddAnim(storyboard, inactiveScale, "ScaleY", fromInScale, 1.0, 260, new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.25 });
        }

        ActiveStoryboards[activeLayer] = storyboard;
        storyboard.Completed += (_, _) =>
        {
            if (ActiveStoryboards.TryGetValue(activeLayer, out var running) && ReferenceEquals(running, storyboard))
            {
                ActiveStoryboards.Remove(activeLayer);
                inactiveLayer.Opacity = targetInOp;
                activeLayer.Opacity = targetActOp;
                inactiveScale.ScaleX = inactiveScale.ScaleY = 1.0;
                activeScale.ScaleX = activeScale.ScaleY = 1.0;
            }
        };
        storyboard.Begin();
    }

    public static void TriggerPulse(FrameworkElement target, bool reducedMotion)
    {
        if (reducedMotion || MotionSpringHelper.ShouldReduceMotion(reducedMotion)) return;
        var scale = EnsureScale(target);
        if (PulseStoryboards.Remove(target, out var prev))
            prev.Stop();

        var storyboard = new Storyboard();
        AddAnim(storyboard, scale, "ScaleX", 0.82, 1.0, 260, new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.55 });
        AddAnim(storyboard, scale, "ScaleY", 0.82, 1.0, 260, new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.55 });
        PulseStoryboards[target] = storyboard;
        storyboard.Completed += (_, _) =>
        {
            if (PulseStoryboards.TryGetValue(target, out var running) && ReferenceEquals(running, storyboard))
            {
                PulseStoryboards.Remove(target);
                scale.ScaleX = scale.ScaleY = 1.0;
            }
        };
        storyboard.Begin();
    }

    private static ScaleTransform EnsureScale(FrameworkElement element)
    {
        element.RenderTransformOrigin = new Windows.Foundation.Point(0.5, 0.5);
        if (element.RenderTransform is ScaleTransform existing) return existing;
        var scale = new ScaleTransform { ScaleX = 1.0, ScaleY = 1.0 };
        element.RenderTransform = scale;
        return scale;
    }

    private static void AddAnim(
        Storyboard storyboard,
        DependencyObject target,
        string property,
        double from,
        double to,
        int durationMs,
        EasingFunctionBase easing)
    {
        var anim = new DoubleAnimation
        {
            From = from,
            To = to,
            Duration = new Duration(TimeSpan.FromMilliseconds(durationMs)),
            EasingFunction = easing
        };
        Storyboard.SetTarget(anim, target);
        Storyboard.SetTargetProperty(anim, property);
        storyboard.Children.Add(anim);
    }
}
