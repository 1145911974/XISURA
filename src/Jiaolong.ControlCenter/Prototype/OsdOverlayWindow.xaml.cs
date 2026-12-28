using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.Foundation;
using Windows.Graphics;
using Windows.UI;
using Windows.UI.ViewManagement;
using WinRT.Interop;

namespace Jiaolong_ControlCenter.Prototype;

/// <summary>
/// Frameless, click-through, non-activating top-center Dynamic Island OSD pill for background,
/// tray, or hotkey confirmations when the main window is not in the foreground.
/// </summary>
public sealed partial class OsdOverlayWindow : Window
{
    private const int GwlStyle = -16;
    private const int GwlExStyle = -20;
    private const long WsFrameMask = 0x00C40000L;
    private const long WsExTransparent = 0x00000020L;
    private const long WsExToolWindow = 0x00000080L;
    private const long WsExLayered = 0x00080000L;
    private const long WsExNoActivate = 0x08000000L;
    private const long WsExTopmost = 0x00000008L;
    private const int SwShowNoActivate = 4;
    private const uint SwpNoSize = 0x0001;
    private const uint SwpNoMove = 0x0002;
    private const uint SwpNoActivate = 0x0010;
    private const uint SwpShowWindow = 0x0040;
    private const double MinPillWidthDip = 148;
    private const double MaxPillWidthDip = 560;
    private const double PillHeightDip = 40;
    private static readonly IntPtr HwndTopmost = new(-1);

    private readonly UISettings uiSettings = new();
    private readonly DispatcherTimer hideTimer = new() { Interval = TimeSpan.FromMilliseconds(2200) };
    private readonly Stopwatch motionClock = new();
    private readonly TextBlock titleProbe = new()
    {
        FontSize = 13,
        FontWeight = Microsoft.UI.Text.FontWeights.SemiBold
    };
    private readonly TextBlock subtitleProbe = new() { FontSize = 12 };

    private Storyboard? contentFadeStoryboard;
    private PointInt32 dockPosition;
    private double dpiScale = 1.0;
    private double fullWidthDip = MinPillWidthDip;
    private int fullWidthPx;
    private int fullHeightPx;
    private int lastRegionWidthPx = -1;
    private double visibilityProgress;
    private double transitionFrom;
    private int warmupFrames;
    private bool isVisible;
    private bool isClosing;
    private bool hasBeenShown;
    private bool allowClose;
    private bool configured;
    public bool ReducedMotion { get; set; }

    public OsdOverlayWindow()
    {
        InitializeComponent();
        ConfigureWindow();
        hideTimer.Tick += (_, _) =>
        {
            hideTimer.Stop();
            HideAnimated();
        };
        AppWindow.Closing += (_, args) =>
        {
            if (allowClose) return;
            args.Cancel = true;
            HideImmediately();
        };
        Closed += (_, _) =>
        {
            hideTimer.Stop();
            StopMotion();
            StopContentFade();
        };
    }

    public void ShowNotification(string title, string subtitle, Color? accentColor = null)
    {
        if (allowClose) return;
        try
        {
            ConfigureWindow();
            bool hasSubtitle = !string.IsNullOrWhiteSpace(subtitle);
            OsdTitleText.Text = title;
            OsdSubtitleText.Text = subtitle;
            OsdSeparatorText.Visibility = hasSubtitle ? Visibility.Visible : Visibility.Collapsed;
            OsdSubtitleText.Visibility = hasSubtitle ? Visibility.Visible : Visibility.Collapsed;

            if (accentColor is { } color)
            {
                var brush = new SolidColorBrush(color);
                OsdAccentDot.Fill = brush;
                OsdBorder.BorderBrush = brush;
            }

            bool wasVisible = isVisible && visibilityProgress > 0.25 && !isClosing;
            bool reduce = ReducedMotion || !uiSettings.AnimationsEnabled;

            StopMotion();
            var hwnd = WindowNative.GetWindowHandle(this);
            if (!wasVisible) SetWindowOpacity(hwnd, 0);
            if (hasBeenShown) AppWindow.Show(false);

            PositionAndResize(title, subtitle, out int widthPx, out int heightPx);
            ApplyWindowChrome(hwnd, widthPx, heightPx);

            isVisible = true;
            isClosing = false;

            AppWindow.Show(false);
            ShowWindow(hwnd, SwShowNoActivate);
            SetWindowPos(hwnd, HwndTopmost, 0, 0, 0, 0, SwpNoSize | SwpNoMove | SwpNoActivate | SwpShowWindow);
            hasBeenShown = true;

            if (reduce)
            {
                visibilityProgress = 1;
                OsdBorder.Width = fullWidthDip;
                OsdContentRow.Opacity = 1;
                AppWindow.Move(dockPosition);
                SetWindowOpacity(hwnd, 1);
            }
            else if (wasVisible)
            {
                visibilityProgress = 1;
                OsdBorder.Width = fullWidthDip;
                AppWindow.Move(dockPosition);
                SetWindowOpacity(hwnd, 1);
                PlayContentCrossfade();
            }
            else
            {
                StopContentFade();
                lastRegionWidthPx = -1;
                visibilityProgress = 0;
                transitionFrom = 0;
                warmupFrames = 2;
                ApplyMotionFrame(hwnd);
                SetWindowOpacity(hwnd, 0);
                motionClock.Restart();
                CompositionTarget.Rendering += OnMotionFrame;
            }

            hideTimer.Stop();
            hideTimer.Start();
        }
        catch
        {
            // OSD failures must never interrupt primary hardware or mode flows.
        }
    }

    public void HideImmediately()
    {
        hideTimer.Stop();
        StopMotion();
        StopContentFade();
        isVisible = false;
        isClosing = false;
        visibilityProgress = 0;
        lastRegionWidthPx = -1;
        OsdBorder.Width = double.NaN;
        OsdContentRow.Opacity = 1;
        var hwnd = WindowNative.GetWindowHandle(this);
        if (hwnd != 0) SetWindowOpacity(hwnd, 0);
        try { AppWindow?.Hide(); } catch { }
    }

    private void HideAnimated()
    {
        if (allowClose || !isVisible || isClosing) return;
        if (ReducedMotion || !uiSettings.AnimationsEnabled)
        {
            HideImmediately();
            return;
        }
        StopMotion();
        isClosing = true;
        transitionFrom = visibilityProgress;
        warmupFrames = 0;
        motionClock.Restart();
        CompositionTarget.Rendering += OnMotionFrame;
    }

    private void OnMotionFrame(object? sender, object args)
    {
        if (allowClose || !motionClock.IsRunning) return;
        if (ReducedMotion || !uiSettings.AnimationsEnabled)
        {
            if (isClosing) HideImmediately();
            else
            {
                StopMotion();
                visibilityProgress = 1;
                ApplyMotionFrame(WindowNative.GetWindowHandle(this));
            }
            return;
        }
        if (warmupFrames > 0)
        {
            warmupFrames--;
            motionClock.Restart();
            return;
        }

        double durationMs = isClosing ? 180d : 210d;
        double progress = Math.Clamp(motionClock.Elapsed.TotalMilliseconds / durationMs, 0, 1);
        double eased = isClosing ? progress * progress * progress : 1 - Math.Pow(1 - progress, 3);
        visibilityProgress = transitionFrom + ((isClosing ? 0 : 1) - transitionFrom) * eased;

        ApplyMotionFrame(WindowNative.GetWindowHandle(this));
        if (progress < 1) return;
        if (isClosing) HideImmediately();
        else StopMotion();
    }

    private void ApplyMotionFrame(IntPtr hwnd)
    {
        if (hwnd == 0 || allowClose || !isVisible || fullWidthPx <= 0 || fullHeightPx <= 0) return;
        var frame = ComputeHorizontalPillFrame(visibilityProgress, isClosing, PillHeightDip, fullWidthDip, dpiScale, fullWidthPx, fullHeightPx);
        OsdBorder.Width = frame.WidthDip;
        OsdContentRow.Opacity = frame.ContentOpacity;
        SetWindowOpacity(hwnd, frame.WindowOpacity);
        if (frame.RegionWidthPx != lastRegionWidthPx)
        {
            lastRegionWidthPx = frame.RegionWidthPx;
            nint region = CreateRoundRectRgn(frame.RegionLeftPx, 0, frame.RegionLeftPx + frame.RegionWidthPx + 1, fullHeightPx + 1, fullHeightPx, fullHeightPx);
            if (region != 0 && SetWindowRgn(hwnd, region, true) == 0)
                DeleteObject(region);
        }
    }

    internal readonly record struct HorizontalPillFrame(
        double WidthDip,
        double ContentOpacity,
        double WindowOpacity,
        int RegionLeftPx,
        int RegionWidthPx);

    internal static HorizontalPillFrame ComputeHorizontalPillFrame(
        double progress,
        bool closing,
        double minWidthDip,
        double fullWidthDip,
        double dpiScale,
        int fullWidthPx,
        int fullHeightPx)
    {
        double p = Math.Clamp(progress, 0, 1);
        double resolvedFullDip = Math.Max(minWidthDip, fullWidthDip);
        double widthDip = minWidthDip + (resolvedFullDip - minWidthDip) * p;
        double contentOpacity = closing
            ? Math.Clamp((p - 0.45) / 0.55, 0, 1)
            : Math.Clamp((p - 0.28) / 0.57, 0, 1);
        double windowOpacity = closing
            ? Math.Clamp(p / 0.40, 0, 1)
            : Math.Clamp(p / 0.35, 0, 1);
        int curWidthPx = fullWidthPx <= 0
            ? 0
            : Math.Clamp((int)Math.Round(widthDip * Math.Max(1.0, dpiScale)), Math.Min(fullHeightPx, fullWidthPx), fullWidthPx);
        int leftPx = Math.Max(0, (fullWidthPx - curWidthPx) / 2);
        return new HorizontalPillFrame(widthDip, contentOpacity, windowOpacity, leftPx, curWidthPx);
    }

    private void PlayContentCrossfade()
    {
        StopContentFade();
        OsdContentRow.Opacity = 0.35;
        var anim = new DoubleAnimation
        {
            To = 1,
            Duration = TimeSpan.FromMilliseconds(140),
            FillBehavior = FillBehavior.HoldEnd,
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        Storyboard.SetTarget(anim, OsdContentRow);
        Storyboard.SetTargetProperty(anim, "Opacity");
        var sb = new Storyboard();
        sb.Children.Add(anim);
        contentFadeStoryboard = sb;
        sb.Begin();
    }

    private void StopContentFade()
    {
        if (contentFadeStoryboard is null) return;
        double currentOpacity = OsdContentRow.Opacity;
        contentFadeStoryboard.Stop();
        OsdContentRow.Opacity = currentOpacity;
        contentFadeStoryboard = null;
    }

    private void StopMotion()
    {
        CompositionTarget.Rendering -= OnMotionFrame;
        motionClock.Reset();
    }

    public void CloseForExit()
    {
        allowClose = true;
        hideTimer.Stop();
        StopMotion();
        StopContentFade();
        try { Close(); } catch { }
    }

    private void ConfigureWindow()
    {
        if (configured) return;
        configured = true;
        if (AppWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.SetBorderAndTitleBar(false, false);
            presenter.IsAlwaysOnTop = true;
            presenter.IsResizable = false;
            presenter.IsMaximizable = false;
            presenter.IsMinimizable = false;
        }
        AppWindow.IsShownInSwitchers = false;

        var hwnd = WindowNative.GetWindowHandle(this);
        if (hwnd == 0) return;
        var current = GetWindowLongPtrCompat(hwnd, GwlExStyle).ToInt64();
        var updated = current | WsExTransparent | WsExToolWindow | WsExLayered | WsExNoActivate | WsExTopmost;
        SetWindowLongPtrCompat(hwnd, GwlExStyle, new IntPtr(updated));
        SetWindowOpacity(hwnd, 0);
    }

    private void ApplyWindowChrome(IntPtr hwnd, int widthPx, int heightPx)
    {
        if (hwnd == 0) return;
        long style = GetWindowLongPtrCompat(hwnd, GwlStyle).ToInt64();
        if ((style & WsFrameMask) != 0)
        {
            SetWindowLongPtrCompat(hwnd, GwlStyle, new IntPtr(style & ~WsFrameMask));
            SetWindowPos(hwnd, HwndTopmost, 0, 0, 0, 0, 0x37);
        }
        uint border = 0xFFFFFFFE;
        DwmSetWindowAttribute(hwnd, 34, ref border, sizeof(uint));
        uint corners = 1;
        DwmSetWindowAttribute(hwnd, 33, ref corners, sizeof(uint));
        uint dark = 1;
        DwmSetWindowAttribute(hwnd, 20, ref dark, sizeof(uint));

        nint region = CreateRoundRectRgn(0, 0, widthPx + 1, heightPx + 1, heightPx, heightPx);
        if (region != 0 && SetWindowRgn(hwnd, region, true) == 0)
            DeleteObject(region);
    }

    private void PositionAndResize(string title, string subtitle, out int widthPx, out int heightPx)
    {
        var hwnd = WindowNative.GetWindowHandle(this);
        double scale = hwnd == 0 ? 1.0 : Math.Max(1.0, GetDpiForWindow(hwnd) / 96.0);

        titleProbe.Text = title;
        titleProbe.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        double contentDip = 8 + 10 + Math.Ceiling(titleProbe.DesiredSize.Width) + 38;

        if (!string.IsNullOrWhiteSpace(subtitle))
        {
            subtitleProbe.Text = subtitle;
            subtitleProbe.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            contentDip += 24 + Math.Ceiling(subtitleProbe.DesiredSize.Width);
        }

        double widthDip = Math.Clamp(contentDip, MinPillWidthDip, MaxPillWidthDip);
        dpiScale = scale;
        fullWidthDip = widthDip;
        widthPx = (int)Math.Round(widthDip * scale);
        heightPx = (int)Math.Round(PillHeightDip * scale);
        fullWidthPx = widthPx;
        fullHeightPx = heightPx;
        lastRegionWidthPx = widthPx;

        var workArea = DisplayArea.Primary.WorkArea;
        int x = workArea.X + (workArea.Width - widthPx) / 2;
        int y = workArea.Y + (int)Math.Round(16 * scale);
        dockPosition = new PointInt32(x, y);

        AppWindow.MoveAndResize(new RectInt32(dockPosition.X, dockPosition.Y, widthPx, heightPx));
    }

    private static void SetWindowOpacity(IntPtr hwnd, double value) =>
        SetLayeredWindowAttributes(hwnd, 0, (byte)Math.Round(Math.Clamp(value, 0, 1) * 255), 2);

    private static IntPtr GetWindowLongPtrCompat(IntPtr hWnd, int nIndex) =>
        IntPtr.Size == 8 ? GetWindowLongPtr64(hWnd, nIndex) : new IntPtr(GetWindowLong32(hWnd, nIndex));

    private static IntPtr SetWindowLongPtrCompat(IntPtr hWnd, int nIndex, IntPtr dwNewLong) =>
        IntPtr.Size == 8 ? SetWindowLongPtr64(hWnd, nIndex, dwNewLong) : new IntPtr(SetWindowLong32(hWnd, nIndex, dwNewLong.ToInt32()));

    [DllImport("gdi32.dll")] private static extern nint CreateRoundRectRgn(int left, int top, int right, int bottom, int width, int height);
    [DllImport("gdi32.dll")] private static extern bool DeleteObject(nint handle);
    [DllImport("user32.dll")] private static extern int SetWindowRgn(IntPtr hWnd, nint hRgn, bool bRedraw);
    [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref uint value, int size);
    [DllImport("user32.dll")] private static extern bool SetLayeredWindowAttributes(IntPtr hwnd, uint crKey, byte bAlpha, uint dwFlags);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] private static extern IntPtr GetWindowLongPtr64(IntPtr hWnd, int nIndex);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] private static extern int GetWindowLong32(IntPtr hWnd, int nIndex);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] private static extern IntPtr SetWindowLongPtr64(IntPtr hWnd, int nIndex, IntPtr dwNewLong);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongW")] private static extern int SetWindowLong32(IntPtr hWnd, int nIndex, int dwNewLong);
    [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
    [DllImport("user32.dll")] private static extern uint GetDpiForWindow(IntPtr hwnd);
}
