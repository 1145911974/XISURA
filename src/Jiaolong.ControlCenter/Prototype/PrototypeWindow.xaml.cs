using Jiaolong_ControlCenter.Services;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Errors;
using Jiaolong.Contracts.Models;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using System.Diagnostics;
using System.Numerics;
using System.Runtime.InteropServices;
using Windows.Graphics;
using Windows.System.Power;
using Windows.UI;
using Windows.UI.ViewManagement;

namespace Jiaolong_ControlCenter.Prototype;

public sealed partial class PrototypeWindow : Window
{
    private readonly PrototypeState state = new();
    private readonly PrototypeMotionTokens motion;
    private readonly ModeMotionProfile motionProfile = ModeMotionProfile.Final;
    private readonly ModeTransitionController transitions;
    private readonly ModeBackgroundSelector backgrounds = new();
    private readonly WindowChromeSubscription chromeSubscription = new();
    private readonly AccessibilitySettings accessibilitySettings = new();
    private readonly HomeControlSession homeSession = new(manageClientSession: true);
    private bool sessionRecoveryCompleted;
    private readonly KeyboardIndicatorService keyboardIndicators = new();
    private readonly WindowsKeyLockController windowsKeyLock = new();
    private readonly IDisplayPowerController displayPowerController = new WindowsDisplayPowerController();
    private readonly PrototypeAppliedModeState appliedMode = new();
    private readonly PrototypeModeReconciliation modeReconciliation = new();
    private readonly PrototypeStrongCoolingCommandCoordinator strongCoolingCommands;
    private readonly PresetCatalogController presetCatalog;
    private readonly PendingQuickSettingStates pendingQuickSettings = new();
    private readonly CancellationTokenSource lifetimeCancellation = new();
    private readonly TrayIconService tray;
    private readonly UserPreferencesStore preferences = new();
    private UserPreferences userPreferences = new(false, "system", false);
    private readonly string? acceptancePage;
    private readonly bool acceptanceSecondaryDisplay;
    private bool adaptiveModeEnabled;
    private bool adaptiveActivationPending;
    private readonly ModeColorTransitionController modeColorTransition = new();
    private readonly PrototypePageTransitionController pageTransitions = new();
    private readonly PrototypePageNavigationState pageNavigation = new("Home");
    private readonly Stopwatch modeColorClock = new();
    private string[] modeColorKeys = [];
    private TimeSpan modeColorDuration;
    private bool modeColorRenderingSubscribed;
    private ModeVisualScene? activeScene;
    private string turboTier = "Normal";
    private string customProfile = "Profile1";
    private bool isDeactivated;
    private bool isModeCommandPending;
    private PrototypePerformanceMode? queuedModeRequest;
    private string? queuedTurboTier;
    private bool customActivationPending => isModeCommandPending;
    private Task? customActivationTask;
    private bool serviceConnectionStarted;
    private bool fittedToWorkArea;
    private readonly WorkAreaFitSizingSession fitSizingSession = new();
    private string activePage = "Home";
    private HardwareSnapshot? latestTelemetry;
    private Storyboard? pageTransitionStoryboard;
    private WindowSizePreference restoredClientSize;
    private PointInt32 restoredPosition;
    private WindowProcedure? sizingWindowProcedure;
    private IntPtr sizingWindowHandle;
    private Task? modeCommandTask;
    private Task? homeSessionTask;
    private Task? strongCoolingCommandTask;
    private DispatcherQueueTimer? keyboardStateTimer;
    private DispatcherQueueTimer? connectionAvailabilityTimer;
    private DispatcherQueueTimer? restoreWarningTimer;
    private TrayQuickConsoleWindow? trayQuickConsole;
    private TrayContextMenuWindow? trayContextMenu;
    private bool allowClose;
    private bool exitPending;
    private Task? shutdownTask;

    public PrototypeWindow(string? acceptancePage = null, bool acceptanceSecondaryDisplay = false)
    {
        this.acceptancePage = acceptancePage;
        this.acceptanceSecondaryDisplay = acceptanceSecondaryDisplay || PrototypeWindowChrome.IsCandidateBuild;
        transitions = new ModeTransitionController(motionProfile);
        strongCoolingCommands = new(ApplyStrongCoolingAsync);
        try { InitializeComponent(); }
        catch (Exception error) { Jiaolong_ControlCenter.Services.AppRuntimeLog.Write($"PrototypeWindow XAML initialization failed (0x{error.HResult:X8}): {error}"); throw; }
        presetCatalog = new(homeSession);
        presetCatalog.Saved += (page, key) =>
        { if (page == ControlPageId.Performance) InvalidateSavedPerformancePreset(key); };
        tray = new TrayIconService(HandleTrayCommand, action => DispatcherQueue.TryEnqueue(() => action()));
        tray.ContextMenuRequested += ShowTrayContextMenu;
        tray.QuickConsoleRequested += point => ShowTrayQuickConsole(point);
        userPreferences = preferences.Load();
        var reduceMotion = userPreferences.ReduceMotion ||
            new MotionSettingsService().IsReducedMotionEnabled || !new UISettings().AnimationsEnabled;
        Application.Current.Resources["ControlStateTransitionDuration"] =
            new Duration(reduceMotion ? TimeSpan.Zero : TimeSpan.FromMilliseconds(180));
        motion = PrototypeMotionProfile.Resolve(reduceMotion);
        Sidebar.ReducedMotion = motion.Translation <= 0;
        Sidebar.NavigationDuration = motion.Page;
        Hero.ReducedMotion = motion.Translation <= 0;
        HomeMonitorGrid.ReducedMotion = motion.Translation <= 0;
        PerformanceWorkspace.AttachSession(homeSession);
        PerformanceWorkspaceV2Preview.AttachSession(homeSession);
        PerformanceWorkspaceV2Preview.Catalog = presetCatalog;
        PerformanceWorkspaceV2Preview.SetPresetActivator(key => ApplyPerformancePresetAsync(key));
        GpuWorkspaceV2.Catalog = presetCatalog;
        PageWorkspace.AttachPresetCatalog(presetCatalog);
        GpuWorkspaceV2.AttachSession(homeSession);
        PageWorkspace.AttachSession(homeSession, this);
        PageWorkspace.TrayQuickMenuChanged += () =>
        {
            userPreferences = preferences.Load();
            trayQuickConsole?.ApplyQuickMenuLayout(userPreferences.ResolveTrayQuickMenuLayout());
        };
        PerformanceWorkspaceV2Preview.PrepareManualControlAsync = async () =>
        {
            if (turboBranch?.ActiveTier is not null)
            {
                _ = PerformanceWorkspaceV2Preview.ShowPresetStatusAsync("内置狂飙策略正在控制 CPU；切回普通狂飙后可实时调节");
                return false;
            }
            return await PauseAdaptiveForManualControlAsync();
        };
        PerformanceWorkspaceV2Preview.PresetSaved += InvalidateSavedPerformancePreset;
        PerformanceWorkspaceV2Preview.SetConfirmedActivePreset(null);

        PageWorkspace.LogoStyleChanged += ApplyLogoStyle;
        PageWorkspace.SetAutomaticPresetReader(presetCatalog.ReadAutomaticServicePresetsAsync);
        PageWorkspace.StrongCoolingRequested += OnStrongCoolingChanged;
        PageWorkspace.LidLogoRequested += enabled => OnQuickSettingChanged(QuickSettingKind.LidLogo, enabled);
        PageWorkspace.RememberWindowSizeChanged += OnRememberWindowSizeChanged;
        PageWorkspace.QuickMenuEditorRequested += Sidebar.OpenQuickMenuEditor;
        PerformanceWorkspaceV2Preview.ReducedMotion = reduceMotion;
        GpuWorkspaceV2.ReducedMotion = reduceMotion;
        PageWorkspace.SetReducedMotion(reduceMotion);
        HomeModeBar.SetHardwareAvailability(false);
        Hero.ApplyAdaptiveModeState(false, available: false);
        PageWorkspace.SetAutomationEnabled(userPreferences.AdaptiveModeEnabled);

        ConfigureWindow();
        Sidebar.NavigationRequested += OnNavigationRequested;
        Sidebar.QuickSettingChanged += OnQuickSettingChanged;
        Sidebar.QuickActionRequested += OnQuickActionRequested;
        HomeModeBar.ModeRequested += OnModeRequested;
        HomeModeBar.CustomProfileRequested += OnCustomProfileRequested;
        HomeModeBar.TurboTierRequested += OnTurboTierRequested;
        Hero.AdaptiveModeChanged += OnAdaptiveModeChanged;
        homeSession.StateChanged += OnHomeStateChanged;
        homeSession.ModeReadbackObserved += OnModeReadback;
        homeSession.TelemetryUpdated += OnHomeTelemetryUpdated;
        homeSession.RestoreWarning += OnRestoreWarning;
        homeSession.PreviousRestorationWarning += OnPreviousRestorationWarning;
        homeSession.NotificationRequested += OnHardwareOperationNotification;
        StartConnectionAvailabilityTimer();
        RequestModeVisuals(PrototypePerformanceMode.Office, animate: false);
        HomeModeBar.SetModeSelectionKnown(false);
        Hero.SetBrandingState(userPreferences.LogoStyle, null, animate: false);
        _ = RefreshTrayPresetCatalogAsync();
    }

    public void StartInTray()
    {
        AppWindow.Hide();
        InitializeBackgroundSession();
    }

    private void InitializeBackgroundSession()
    {
        if (serviceConnectionStarted) return;
        serviceConnectionStarted = true;
        InstallSizingHook();
        var trayRegistered = tray.Show(
            WinRT.Interop.WindowNative.GetWindowHandle(this),
            TrayIconAssetCatalog.ResolveAbsolute(AppContext.BaseDirectory, userPreferences.LogoStyle, confirmedControlMode));
        if (!trayRegistered) Debug.WriteLine("托盘图标注册失败");
        PublishSystemIcons();
        StartKeyboardStatePolling();
        homeSessionTask = StartHomeSessionAsync();
    }

    public void EnsureVisible()
    {
        AppWindow.Show();
        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
        if (hwnd != IntPtr.Zero) ShowWindow(hwnd, SwShownormal);
        Activate();
    }

    private void ConfigureWindow()
    {
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(WindowTitleBar);
        var iconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "Brand", "JiaolongWaveApp.ico");
        if (!File.Exists(iconPath)) iconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "AppIcon.ico");
        if (File.Exists(iconPath)) AppWindow.SetIcon(iconPath);
        if (AppWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.IsResizable = true;
            presenter.IsMaximizable = true;
        }
        if (AppWindowTitleBar.IsCustomizationSupported())
        {
            var titleBar = AppWindow.TitleBar;
            titleBar.ButtonBackgroundColor = Windows.UI.Color.FromArgb(0, 0, 0, 0);
            titleBar.ButtonInactiveBackgroundColor = Windows.UI.Color.FromArgb(0, 0, 0, 0);
            titleBar.BackgroundColor = Windows.UI.Color.FromArgb(0, 0, 0, 0);
            titleBar.InactiveBackgroundColor = Windows.UI.Color.FromArgb(0, 0, 0, 0);
        }
        // Place before the first Activate so secondary launches cannot flash on primary.
        if (acceptanceSecondaryDisplay) MoveToSecondaryDisplay();
        else ResizeToPrimaryDisplayAtStartup();
        AttachChromeHandlers();
        ReapplyWindowChrome();
    }

    private void AttachChromeHandlers()
    {
        if (!chromeSubscription.TryAttach()) return;

        Activated += OnWindowActivated;
        WindowSurface.Loaded += OnWindowSurfaceLoaded;
        AppWindow.Closing += OnAppWindowClosing;
        InstallSizingHook();
        PowerManager.EnergySaverStatusChanged += OnEnergySaverStatusChanged;
        Closed += OnWindowClosed;
    }

    private void DetachChromeHandlers()
    {
        if (!chromeSubscription.TryDetach()) return;

        Activated -= OnWindowActivated;
        WindowSurface.Loaded -= OnWindowSurfaceLoaded;
        PageWorkspace.RememberWindowSizeChanged -= OnRememberWindowSizeChanged;
        AppWindow.Closing -= OnAppWindowClosing;
        PowerManager.EnergySaverStatusChanged -= OnEnergySaverStatusChanged;
        RemoveSizingHook();
        Closed -= OnWindowClosed;
    }

    private void ReapplyWindowChrome()
    {
        var result = ApplyDwmChrome();
        if (!result.Succeeded) Debug.WriteLine(result.Diagnostic);
    }

    private DwmChromeApplyResult ApplyDwmChrome()
    {
        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
        if (hwnd == IntPtr.Zero) return PrototypeWindowChrome.NoWindowHandle();

        var chrome = PrototypeWindowChrome.RequiredDwmAttributes;
        var borderColor = chrome.BorderColor;
        var borderColorResult = DwmSetWindowAttribute(hwnd, chrome.BorderColorAttribute, ref borderColor, sizeof(uint));

        var cornerPreference = (uint)chrome.CornerPreference;
        var cornerPreferenceResult = DwmSetWindowAttribute(hwnd, chrome.CornerPreferenceAttribute, ref cornerPreference, sizeof(uint));

        return PrototypeWindowChrome.EvaluateDwmResults(borderColorResult, cornerPreferenceResult);
    }

    private void OnWindowActivated(object sender, WindowActivatedEventArgs args)
    {
        if (allowClose) return;
        isDeactivated = args.WindowActivationState == WindowActivationState.Deactivated;
        // Finish native activation before touching the XAML island or window chrome.
        DispatcherQueue.TryEnqueue(() =>
        {
            if (allowClose) return;
            ReapplyWindowChrome();
            RefreshBackdropActivity();
        });
    }

    private void InstallSizingHook()
    {
        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
        if (hwnd == IntPtr.Zero || sizingWindowHandle != IntPtr.Zero) return;
        sizingWindowProcedure ??= SizingWindowProcedure;
        if (SetWindowSubclass(hwnd, sizingWindowProcedure, 1, 0))
            sizingWindowHandle = hwnd;
    }

    private void RemoveSizingHook()
    {
        if (sizingWindowHandle == IntPtr.Zero || sizingWindowProcedure is null) return;
        if (RemoveWindowSubclass(sizingWindowHandle, sizingWindowProcedure, 1))
            sizingWindowHandle = IntPtr.Zero;
    }

    private IntPtr SizingWindowProcedure(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam, nuint subclassId, nuint referenceData)
    {
        if (message == 0x0082) // WM_NCDESTROY: remove only our callback, preserving WinUI's chain.
            RemoveSizingHook();
        if (allowClose) return DefSubclassProc(hwnd, message, wParam, lParam);
        if (message == 0x0218) // WM_POWERBROADCAST: queue work, never block the native callback.
            homeSession.HandlePowerEvent(wParam.ToInt32());
        // Tray callbacks belong to its message-only window; WM_APP here is owned by WinUI.

        if (message == PrototypeWindowChrome.WmSysCommand &&
            (unchecked((uint)wParam.ToInt64()) & PrototypeWindowChrome.SysCommandMask) == PrototypeWindowChrome.ScMaximize)
        {
            DispatcherQueue.TryEnqueue(() => { if (!allowClose) ToggleFitToWorkArea(); });
            return IntPtr.Zero;
        }

        if (message == 0x0231) // WM_ENTERSIZEMOVE
        {
            fitSizingSession.Begin(fittedToWorkArea && GetClientRect(hwnd, out var initialClient) &&
                initialClient.Width > 0 && initialClient.Height > 0
                ? WindowSizePersistence.FromPixels(new SizeInt32(initialClient.Width, initialClient.Height), GetWindowDpi())
                : null);
        }
        if (message == 0x0232) // WM_EXITSIZEMOVE: cancelled sizing and pure movement keep the fit cache.
        {
            var finalSize = GetClientRect(hwnd, out var finalClient) && finalClient.Width > 0 && finalClient.Height > 0
                ? WindowSizePersistence.FromPixels(new SizeInt32(finalClient.Width, finalClient.Height), GetWindowDpi())
                : default;
            if (fitSizingSession.Complete(finalSize)) fittedToWorkArea = false;
        }

        if (message == PrototypeWindowChrome.WmSizing && lParam != IntPtr.Zero &&
            Enum.IsDefined(typeof(WindowSizingEdge), wParam.ToInt32()) &&
            GetWindowRect(hwnd, out var outer) && GetClientRect(hwnd, out var client))
        {
            var proposed = Marshal.PtrToStructure<NativeRect>(lParam);
            var constrained = PrototypeWindowChrome.ConstrainSizingRect(
                new WindowSizingRect(proposed.Left, proposed.Top, proposed.Right, proposed.Bottom),
                (WindowSizingEdge)wParam.ToInt32(),
                Math.Max(0, outer.Width - client.Width),
                Math.Max(0, outer.Height - client.Height));
            Marshal.StructureToPtr(
                new NativeRect(constrained.Left, constrained.Top, constrained.Right, constrained.Bottom),
                lParam,
                false);
            fitSizingSession.RecordSizing();
            return new IntPtr(1);
        }

        return DefSubclassProc(hwnd, message, wParam, lParam);
    }

    private void ResizeToWorkArea(double occupancy)
    {
        var display = DisplayArea.GetFromWindowId(AppWindow.Id, DisplayAreaFallback.Primary);
        var displayWorkArea = display.WorkArea;
        ResizeToWorkArea(occupancy, new NativeRect(
            displayWorkArea.X,
            displayWorkArea.Y,
            displayWorkArea.X + displayWorkArea.Width,
            displayWorkArea.Y + displayWorkArea.Height));
    }

    private void ResizeToPrimaryDisplayAtStartup()
    {
        if (TryGetPrimaryWorkArea(out var workArea))
        {
            ResizeToWorkArea(GetStartupClientSize(), workArea);
            return;
        }

        ResizeToWorkArea(PrototypeWindowChrome.DefaultOccupancy);
    }

    private SizeInt32 GetStartupClientSize()
    {
        var reference = WindowSizePersistence.FromPixels(
            PrototypeWindowChrome.DefaultClientSize,
            PrototypeWindowChrome.ReferenceDpi);
        if (userPreferences.RememberWindowSize)
        {
            var saved = new WindowSizePreference(userPreferences.WindowWidthDip, userPreferences.WindowHeightDip);
            if (WindowSizePersistence.IsUsable(saved))
                reference = saved;
        }

        return WindowSizePersistence.ToPixels(reference, GetWindowDpi());
    }

    private void MoveToSecondaryDisplay()
    {
        if (TryGetSecondaryWorkArea(out var workArea))
        {
            // Move before resizing so the window has the target monitor DPI. Resizing
            // while still on the 144-DPI primary display makes Windows preserve the
            // logical size and shrink the physical client area again on the 96-DPI
            // 1920x1080 secondary display.
            AppWindow.Move(new PointInt32(workArea.Left + 1, workArea.Top + 1));
            if (userPreferences.RememberWindowSize && WindowSizePersistence.IsUsable(
                    new WindowSizePreference(userPreferences.WindowWidthDip, userPreferences.WindowHeightDip)))
                ResizeToWorkArea(GetStartupClientSize(), workArea);
            else
                ResizeToWorkArea(.96, workArea);
        }
        else ResizeToPrimaryDisplayAtStartup();
    }

    private void MoveToPrimaryDisplay()
    {
        if (TryGetPrimaryWorkArea(out var workArea))
            ResizeToWorkArea(PrototypeWindowChrome.DefaultOccupancy, workArea);
    }

    private static bool TryGetPrimaryWorkArea(out NativeRect workArea)
    {
        var candidate = default(NativeRect);
        var found = false;
        MonitorEnumProcedure callback = (monitor, _, _, _) =>
        {
            var info = new NativeMonitorInfo { Size = Marshal.SizeOf<NativeMonitorInfo>() };
            if (GetMonitorInfo(monitor, ref info) && (info.Flags & MonitorInfofPrimary) != 0)
            {
                candidate = info.WorkArea;
                found = true;
                return false;
            }

            return true;
        };

        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, callback, IntPtr.Zero);
        workArea = candidate;
        return found;
    }

    internal static RectInt32? SecondaryDisplayWorkArea() => TryGetSecondaryWorkArea(out var area)
        ? new RectInt32(area.Left, area.Top, area.Width, area.Height) : null;

    private static bool TryGetSecondaryWorkArea(out NativeRect workArea)
    {
        var candidate = default(NativeRect);
        var found = false;
        MonitorEnumProcedure callback = (monitor, _, _, _) =>
        {
            var info = new NativeMonitorInfo { Size = Marshal.SizeOf<NativeMonitorInfo>() };
            if (GetMonitorInfo(monitor, ref info) && (info.Flags & MonitorInfofPrimary) == 0)
            {
                candidate = info.WorkArea;
                found = true;
                return false;
            }

            return true;
        };

        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, callback, IntPtr.Zero);
        workArea = candidate;
        return found;
    }

    private void ResizeToWorkArea(double occupancy, NativeRect workArea)
    {
        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
        var frameWidth = 0;
        var frameHeight = 0;
        if (hwnd != IntPtr.Zero && GetWindowRect(hwnd, out var outer) && GetClientRect(hwnd, out var client))
        {
            frameWidth = Math.Max(0, outer.Width - client.Width);
            frameHeight = Math.Max(0, outer.Height - client.Height);
        }
        var preferred = PrototypeWindowChrome.DefaultClientSize;
        var size = occupancy >= 0.99
            ? PrototypeWindowChrome.FitClientSizeForWorkArea(
                workArea.Width, workArea.Height, frameWidth, frameHeight, 1.0)
            : (preferred.Width + frameWidth <= workArea.Width &&
               preferred.Height + frameHeight <= workArea.Height
                ? preferred
                : PrototypeWindowChrome.FitClientSizeForWorkArea(
                    workArea.Width, workArea.Height, frameWidth, frameHeight, occupancy));
        AppWindow.ResizeClient(size);
        AppWindow.Move(new PointInt32(
            workArea.Left + Math.Max(0, (workArea.Width - size.Width - frameWidth) / 2),
            workArea.Top + Math.Max(0, (workArea.Height - size.Height - frameHeight) / 2)));
        NormalizeClientAspect();
    }

    private void ResizeToWorkArea(SizeInt32 preferred, NativeRect workArea)
    {
        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
        var frameWidth = 0;
        var frameHeight = 0;
        if (hwnd != IntPtr.Zero && GetWindowRect(hwnd, out var outer) && GetClientRect(hwnd, out var client))
        {
            frameWidth = Math.Max(0, outer.Width - client.Width);
            frameHeight = Math.Max(0, outer.Height - client.Height);
        }

        var size = preferred.Width + frameWidth <= workArea.Width &&
                   preferred.Height + frameHeight <= workArea.Height
            ? preferred
            : PrototypeWindowChrome.FitClientSizeForWorkArea(
                workArea.Width, workArea.Height, frameWidth, frameHeight, PrototypeWindowChrome.DefaultOccupancy);

        AppWindow.ResizeClient(size);
        var position = WindowPlacement.CenterClient(
            new WindowWorkArea(workArea.Left, workArea.Top, workArea.Width, workArea.Height),
            size,
            frameWidth,
            frameHeight);
        AppWindow.Move(position);
        NormalizeClientAspect();
    }

    private uint GetWindowDpi()
    {
        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
        return hwnd == IntPtr.Zero ? PrototypeWindowChrome.ReferenceDpi : Math.Max(96u, GetDpiForWindow(hwnd));
    }

    private void OnRememberWindowSizeChanged(bool enabled) =>
        userPreferences = userPreferences with { RememberWindowSize = enabled };

    private void SaveWindowSizeIfEnabled()
    {
        if (!userPreferences.RememberWindowSize) return;

        var saved = restoredClientSize;
        if (!fittedToWorkArea || !WindowSizePersistence.IsUsable(saved))
        {
            var size = AppWindow.ClientSize;
            if (size.Width <= 0 || size.Height <= 0) return;
            saved = WindowSizePersistence.FromPixels(size, GetWindowDpi());
        }
        try
        {
            userPreferences = preferences.Update(current => current.RememberWindowSize ? current with
            {
                WindowWidthDip = saved.WidthDip,
                WindowHeightDip = saved.HeightDip
            } : current);
        }
        catch (Exception exception)
        {
            Debug.WriteLine($"保存窗口尺寸失败：{exception.Message}");
        }
    }

    private void NormalizeClientAspect()
    {
        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
        if (hwnd == IntPtr.Zero || !GetWindowRect(hwnd, out var outer) || !GetClientRect(hwnd, out var client)) return;

        var corrected = PrototypeWindowChrome.ConstrainClientSize(client.Width, client.Height);
        if (corrected.Width == client.Width && corrected.Height == client.Height) return;

        var widthDelta = corrected.Width - client.Width;
        var heightDelta = corrected.Height - client.Height;
        SetWindowPos(
            hwnd,
            IntPtr.Zero,
            outer.Left,
            outer.Top,
            outer.Width + widthDelta,
            outer.Height + heightDelta,
            SwpNoZOrder | SwpNoActivate | SwpFrameChanged);
    }

    private void OnWindowSurfaceLoaded(object sender, RoutedEventArgs args)
    {
        // Re-apply the final 16:10 client size after WinUI has created the native window.
        // This also repairs a stale 16:9 size left by an older capture/build helper.
        InstallSizingHook();
        if (acceptanceSecondaryDisplay)
            MoveToSecondaryDisplay();
        else
            ResizeToPrimaryDisplayAtStartup();
        NormalizeClientAspect();
        ReapplyWindowChrome();
        InitializeBackgroundSession();
        // Apply DWM border/corner attributes after the presenter has settled.
        DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, ReapplyWindowChrome);
        // Startup placement is intentionally independent of the last window position:
        // every launch returns to the primary work area center.
        if (acceptancePage is not null)
        {
            DispatcherQueue.TryEnqueue(
                Microsoft.UI.Dispatching.DispatcherQueuePriority.Low,
                () => DispatcherQueue.TryEnqueue(
                    Microsoft.UI.Dispatching.DispatcherQueuePriority.Low,
                    () =>
                    {
                        RequestModeVisuals(PrototypePerformanceMode.Turbo, animate: false);
                        PerformanceWorkspaceV2Preview.ApplyAcceptancePreview();
                        ShowPage(acceptancePage);
                    }));
        }
        RefreshBackdropActivity();
    }

    private async void OnWindowClosed(object sender, WindowEventArgs args)
    {
        await ShutdownSessionAsync();
    }

    private Task ShutdownSessionAsync() => shutdownTask ??= CompleteShutdownAsync();

    private async Task CompleteShutdownAsync()
    {
        allowClose = true;
        await presetCatalog.StopModeFollowAsync();
        try { await presetCatalog.FlushAsync(); }
        catch (Exception error) { AppRuntimeLog.Write($"Preset shutdown flush: {error}"); }
        allowClose = true;
        PerformanceWorkspace.Shutdown();
        homeSession.StateChanged -= OnHomeStateChanged;
        homeSession.ModeReadbackObserved -= OnModeReadback;
        homeSession.TelemetryUpdated -= OnHomeTelemetryUpdated;
        try
        {
            AppRuntimeLog.Write($"[{DateTime.Now:O}] Shutdown started; process={Environment.ProcessId}\n");
        }
        catch { }
        DetachChromeHandlers();
        tray.Dispose();
        runtimeWindowIcon.Dispose();
        StopModeColorTransition();
        keyboardStateTimer?.Stop();
        connectionAvailabilityTimer?.Stop();
        connectionAvailabilityTimer = null;
        restoreWarningTimer?.Stop();
        restoreWarningTimer = null;
        lifetimeCancellation.Cancel();
        homeSession.RestoreWarning -= OnRestoreWarning;
        homeSession.PreviousRestorationWarning -= OnPreviousRestorationWarning;
        homeSession.NotificationRequested -= OnHardwareOperationNotification;
        PageWorkspace.StopAutomationClient();
        var pendingTasks = new[] { modeCommandTask, customActivationTask, homeSessionTask, strongCoolingCommandTask }
            .Where(task => task is not null)
            .Cast<Task>()
            .ToArray();
        try { await Task.WhenAll(pendingTasks); } catch { }
        AppRuntimeLog.Write($"[{DateTime.Now:O}] Shutdown operations settled; process={Environment.ProcessId}\n");
        try { if (!sessionRecoveryCompleted && turboBranch is not null) await turboBranch.ReleaseAsync(CancellationToken.None); }
        catch (Exception error) { AppRuntimeLog.Write($"[{DateTimeOffset.Now:O}] Turbo branch shutdown restore: {error}\n"); }
        await homeSession.DisposeAsync();
        AppRuntimeLog.Write($"[{DateTime.Now:O}] Shutdown session disposed; process={Environment.ProcessId}\n");
        windowsKeyLock.Dispose();
        lifetimeCancellation.Dispose();
    }

    private void OnEnergySaverStatusChanged(object? sender, object args) => QueueBackdropActivityRefresh();

    private void OnAppWindowClosing(AppWindow sender, AppWindowClosingEventArgs args)
    {
        if (allowClose) return;
        try
        {
            Jiaolong_ControlCenter.Services.AppRuntimeLog.Write($"[{DateTime.Now:O}] OnAppWindowClosing called (allowClose={allowClose})\n");
        }
        catch { }
        args.Cancel = true;
        // Hide only after the native closing callback has unwound.
        DispatcherQueue.TryEnqueue(() =>
        {
            if (allowClose) return;
            SaveWindowSizeIfEnabled();
            _ = PageWorkspace.RestoreLightingPreviewAsync();
            AppWindow.Hide();
        });
    }

    private void HandleTrayCommand(TrayCommand command)
    {
        switch (command)
        {
            case TrayCommand.Open:
                ShowMainWindow();
                break;
            case TrayCommand.ShowQuickConsole:
                ShowTrayQuickConsole();
                break;
            case TrayCommand.Exit:
                ExitFromTray();
                break;
        }
    }

    private void ShowMainWindow() => ShowMainPage("Home");

    public void RestoreExistingWindow()
    {
        if (allowClose) return;
        trayQuickConsole?.HideImmediately();
        trayContextMenu?.HideImmediately();
        RestoreMainWindowIfMinimized();
        AppWindow.Show();
        Activate();
    }

    private void CenterCurrentWindowOnPrimary()
    {
        if (acceptanceSecondaryDisplay && TryGetSecondaryWorkArea(out var secondaryArea))
        {
            ResizeToWorkArea(AppWindow.ClientSize, secondaryArea);
            return;
        }
        if (!TryGetPrimaryWorkArea(out var workArea)) return;
        var size = AppWindow.ClientSize;
        if (size.Width <= 0 || size.Height <= 0) size = GetStartupClientSize();
        ResizeToWorkArea(size, workArea);
    }

    private void ShowTrayContextMenu(PointInt32 cursor)
    {
        trayQuickConsole?.HideImmediately();
        trayContextMenu ??= new TrayContextMenuWindow(ShowMainWindow, ExitFromTray);
        trayContextMenu.ShowNearCursor(cursor);
    }

    private void ShowTrayQuickConsole(PointInt32? anchor = null)
    {
        try
        {
            trayContextMenu?.HideImmediately();
            userPreferences = preferences.Load();
            trayQuickConsole ??= CreateTrayQuickConsole();
            trayQuickConsole.ApplyTheme(userPreferences.TrayTheme);
            trayQuickConsole.ApplyQuickMenuLayout(userPreferences.ResolveTrayQuickMenuLayout());
            trayQuickConsole.ApplyLogoStyle(userPreferences.LogoStyle);
            trayQuickConsole.ApplyAdaptiveStrategy(userPreferences.ActiveAdaptiveStrategy);
            bool reduceMotion = userPreferences.ReduceMotion || new MotionSettingsService().IsReducedMotionEnabled || !new UISettings().AnimationsEnabled;
            Hero.ReducedMotion = reduceMotion;
            trayQuickConsole.ReducedMotion = reduceMotion;
            _ = RefreshTrayPresetCatalogAsync();
            if (homeSession.State is { } snapshot) trayQuickConsole.ApplyState(snapshot);
            RefreshTrayFanState(homeSession.State);
            trayQuickConsole.ShowDocked(anchor);
        }
        catch (Exception error)
        {
            AppRuntimeLog.Write($"[{DateTimeOffset.Now:O}] Show tray console: {error}\n");
            OnRestoreWarning("快捷控制台打开失败，请重试");
        }
    }

    private TrayQuickConsoleWindow CreateTrayQuickConsole()
    {
        userPreferences = preferences.Load();
        var window = new TrayQuickConsoleWindow(
            mode => OnModeRequested(mode),
            profile => OnCustomProfileRequested(profile),
            () => { ShowMainPage("Settings"); DispatcherQueue.TryEnqueue(() => { if (!allowClose) PageWorkspace.OpenTrayQuickMenuEditor(); }); },
            enabled => OnAdaptiveModeChanged(enabled),
            () => OnStrongCoolingChanged(!state.StrongCooling),
            () => displayPowerController.TryTurnOff(),
            ShowMainWindow,
            (setting, enabled) => OnQuickSettingChanged(setting, enabled));
        window.ReducedMotion = motion.Translation <= 0;
        window.ConfigureSelection(
            key => { if (!allowClose) customActivationTask = ApplyPerformancePresetAsync(key); },
            RememberedPerformancePreset, TrayPresetInfo, OnTrayStrategyRequested, ShowMainPage, ManagePerformancePresets);
        window.ApplyTheme(userPreferences.TrayTheme);
        window.ApplyQuickMenuLayout(userPreferences.ResolveTrayQuickMenuLayout());
        window.ThemeChanged += OnTrayThemeChanged;
        window.ConfigureFanActions(
            ceiling => _ = ApplyTrayFanAsync(ceiling),
            rpm => _ = ApplyTrayFanAsync(null, rpm),
            enabled => OnStrongCoolingChanged(enabled));
        window.ApplyLogoStyle(userPreferences.LogoStyle);
        window.ApplyAdaptiveStrategy(userPreferences.ActiveAdaptiveStrategy);
        window.SetConfirmedSelection(confirmedControlMode, confirmedPerformancePreset, animate: false);
        window.ApplyAvailability(homeSession.Status == HomeSessionStatus.Connected, readOnly: homeSession.Status == HomeSessionStatus.ReadOnly && !homeSession.IsRecoveryOnly);
        window.ApplyAdaptiveState(adaptiveModeEnabled, available: homeSession.Status == HomeSessionStatus.Connected);
        if (homeSession.State is { } snapshot)
        {
            window.ApplyState(snapshot);
            if (snapshot.Telemetry is { } telemetry) window.ApplyTelemetry(telemetry);
        }
        window.ApplyQuickSettingState(QuickSettingKind.NumLock, keyboardIndicators.Read(QuickSettingKind.NumLock));
        window.ApplyQuickSettingState(QuickSettingKind.CapsLock, keyboardIndicators.Read(QuickSettingKind.CapsLock));
        window.ApplyQuickSettingState(QuickSettingKind.WinKey, windowsKeyLock.IsEnabled);
        window.Closed += OnTrayQuickConsoleClosed;
        return window;
    }

    private void OnTrayQuickConsoleClosed(object sender, WindowEventArgs args)
    {
        if (sender is not TrayQuickConsoleWindow window) return;
        window.Closed -= OnTrayQuickConsoleClosed;
        if (ReferenceEquals(trayQuickConsole, window)) trayQuickConsole = null;
    }

    private async Task<bool> ConfirmRestrictedOcExitAsync(RestrictedOcExitPreview preview)
    {
        RestoreExistingWindow();
        if (Content is not FrameworkElement { XamlRoot: { } root }) return false;
        string keepChoice = preview.KeepChanges ? "保留其它本次更改" : "恢复其它本次更改";
        var acknowledgement = new CheckBox
        {
            Content = $"我已理解 CPU OC 将保持 Unknown 并保留当前 OC，且选择{keepChoice}",
            IsChecked = false
        };
        var body = new StackPanel { Spacing = 12 };
        body.Children.Add(new TextBlock
        {
            Text = "检测到 CPU OC 恢复索引冲突。CPU OC 状态为 Unknown，无法验证或恢复；退出将保留当前 OC，不会应用 CO 退出默认值。\n" +
                $"其它更改的退出选择：{keepChoice}。取消将继续动态控制。",
            TextWrapping = TextWrapping.Wrap
        });
        body.Children.Add(acknowledgement);
        var dialog = new ContentDialog
        {
            XamlRoot = root, Title = "确认受限 CPU OC 退出", Content = body,
            PrimaryButtonText = "确认并退出", CloseButtonText = "取消",
            DefaultButton = ContentDialogButton.Close, IsPrimaryButtonEnabled = false
        };
        acknowledgement.Checked += (_, _) => dialog.IsPrimaryButtonEnabled = true;
        acknowledgement.Unchecked += (_, _) => dialog.IsPrimaryButtonEnabled = false;
        return await ContentDialogCoordinator.ShowAsync(dialog) == ContentDialogResult.Primary && acknowledgement.IsChecked == true;
    }

    private async void ExitFromTray()
    {
        if (allowClose || exitPending) return;
        exitPending = true;
        bool keepChanges;
        try
        {
            keepChanges = preferences.Load().KeepChangesOnExit;
            // Consent precedes every stop/freeze; cancelling leaves dynamic control running.
            if (!await homeSession.PrepareControlSessionExitAsync(keepChanges, ConfirmRestrictedOcExitAsync, CancellationToken.None))
            {
                exitPending = false;
                return;
            }
        }
        catch (Exception error)
        {
            exitPending = false;
            AppRuntimeLog.Write($"Restricted OC exit inspection: {error}");
            RestoreExistingWindow();
            homeSession.ReportOperationFailure(error.Message);
            return;
        }
        try { await presetCatalog.StopModeFollowAsync(); await presetCatalog.FlushAsync(); }
        catch (Exception error)
        {
            exitPending = false;
            AppRuntimeLog.Write($"Preset exit flush: {error}");
            await homeSession.CancelEmptyExitPreparationAsync(CancellationToken.None);
            RestoreExistingWindow();
            homeSession.ReportOperationFailure("预设未能保存，已取消退出；请检查存储后重试");
            return;
        }
        try
        {
            PageWorkspace.StopAutomationClient();
            var restored = await ClientSessionExitRecovery.RunAsync(
                !keepChanges && turboBranch is not null ? () => turboBranch.ReleaseAsync(CancellationToken.None) : null,
                () => homeSession.EndControlSessionAsync(CancellationToken.None, keepChanges),
                error => AppRuntimeLog.Write($"Turbo branch exit release unconfirmed; continuing session recovery: {error}"));
            if (!ClientSessionExitRecovery.CanCloseGui(restored))
                throw new InvalidOperationException("退出收尾尚未完成，请检查后重试退出。");
            sessionRecoveryCompleted = true;
        }
        catch (Exception error)
        {
            exitPending = false;
            AppRuntimeLog.Write($"Session exit recovery: {error}");
            RestoreExistingWindow();
            homeSession.ReportOperationFailure("退出收尾未完成，已保留记录；请重试退出。");
            return;
        }
        // Normalize while every island is alive; a minimized window cannot safely
        // regain focus when WinUI later destroys its retained popup windows.
        try
        {
            Jiaolong_ControlCenter.Services.AppRuntimeLog.Write($"[{DateTime.Now:O}] ExitFromTray called\n");
        }
        catch { }
        allowClose = true;
        exitPending = false;
        SaveWindowSizeIfEnabled();
        homeSession.StateChanged -= OnHomeStateChanged;
        homeSession.ModeReadbackObserved -= OnModeReadback;
        homeSession.TelemetryUpdated -= OnHomeTelemetryUpdated;
        keyboardStateTimer?.Stop();
        connectionAvailabilityTimer?.Stop();
        restoreWarningTimer?.Stop();
        StopModeColorTransition();
        // End already restores the captured lighting plan and cancels its preview.
        await ShutdownSessionAsync();
        // Leave the input callback before closing all retained WinUI windows.
        var queued = DispatcherQueue.TryEnqueue(() =>
        {
            AppRuntimeLog.Write($"[{DateTime.Now:O}] Shutdown closing windows; process={Environment.ProcessId}\n");
            AppRuntimeLog.Write($"[{DateTime.Now:O}] Shutdown quick begin; hwnd={trayQuickConsole?.AppWindow.Id.Value}\n");
            trayQuickConsole?.CloseForExit();
            AppRuntimeLog.Write($"[{DateTime.Now:O}] Shutdown quick end\n");
            trayQuickConsole = null;
            AppRuntimeLog.Write($"[{DateTime.Now:O}] Shutdown menu begin; hwnd={trayContextMenu?.AppWindow.Id.Value}\n");
            trayContextMenu?.CloseForExit();
            AppRuntimeLog.Write($"[{DateTime.Now:O}] Shutdown menu end\n");
            trayContextMenu = null;
            AppRuntimeLog.Write($"[{DateTime.Now:O}] Shutdown main begin; hwnd={AppWindow.Id.Value}\n");
            // Close the final XAML window so its island unloads before the dispatcher exits.
            Close();
            AppRuntimeLog.Write($"[{DateTime.Now:O}] Shutdown main end\n");
        });
        AppRuntimeLog.Write($"[{DateTime.Now:O}] Shutdown close queued={queued}; process={Environment.ProcessId}\n");
    }

    private void StartKeyboardStatePolling()
    {
        if (keyboardStateTimer is not null) return;
        keyboardStateTimer = DispatcherQueue.CreateTimer();
        keyboardStateTimer.Interval = TimeSpan.FromMilliseconds(100);
        keyboardStateTimer.Tick += (_, _) => ApplyKeyboardIndicatorStates();
        keyboardStateTimer.Start();
        ApplyKeyboardIndicatorStates();
    }

    private void StartConnectionAvailabilityTimer()
    {
        connectionAvailabilityTimer = DispatcherQueue.CreateTimer();
        connectionAvailabilityTimer.Interval = TimeSpan.FromSeconds(1);
        connectionAvailabilityTimer.Tick += (_, _) => RefreshConnectionAvailability();
        connectionAvailabilityTimer.Start();
    }

    private void RefreshConnectionAvailability()
    {
        RefreshReadbackBranding();
        if (homeSession.Status != HomeSessionStatus.Connected)
        {
            HomeModeBar.SetHardwareAvailability(false);
            trayQuickConsole?.ApplyAvailability(false, readOnly: homeSession.Status == HomeSessionStatus.ReadOnly && !homeSession.IsRecoveryOnly);
            trayQuickConsole?.ApplyAdaptiveState(adaptiveModeEnabled, available: false);
        }
    }

    private void ApplyKeyboardIndicatorStates()
    {
        ApplyKeyboardIndicatorState(QuickSettingKind.NumLock);
        ApplyKeyboardIndicatorState(QuickSettingKind.CapsLock);
    }

    private void ApplyKeyboardIndicatorState(QuickSettingKind setting)
    {
        var enabled = keyboardIndicators.Read(setting);
        if (pendingQuickSettings.ShouldPreserve(setting, enabled)) return;
        pendingQuickSettings.TryConfirm(setting, enabled);
        trayQuickConsole?.SetQuickSettingBusy(setting, false);
        Sidebar.ApplyQuickSettingState(setting, enabled, enabled.HasValue);
        trayQuickConsole?.ApplyQuickSettingState(setting, enabled);
    }

    private async Task StartHomeSessionAsync()
    {
        try
        {
            await Sidebar.InitializeQuickMenuAsync(lifetimeCancellation.Token);
            await homeSession.StartAsync(lifetimeCancellation.Token);
            await InspectRecoveryOfferNoticeAsync();
        }
        catch (OperationCanceledException) when (lifetimeCancellation.IsCancellationRequested) { }
        catch (Exception error) { AppRuntimeLog.Write($"[{DateTimeOffset.Now:O}] Home session startup: {error}\n"); }
    }

    private void OnModeReadback(HomeStateSnapshot snapshot, long connectionGeneration) =>
        DispatcherQueue.TryEnqueue(async () =>
        {
            try
            {
                if (allowClose || exitPending) return;
                await presetCatalog.ObserveModeAsync(snapshot, connectionGeneration, lifetimeCancellation.Token,
                    () => !allowClose && !exitPending);
            }
            catch (OperationCanceledException) when (lifetimeCancellation.IsCancellationRequested) { }
            catch (Exception error) { AppRuntimeLog.Write($"Preset mode follow observation: {error}"); }
        });

    private void OnHomeStateChanged(HomeStateSnapshot snapshot) =>
        DispatcherQueue.TryEnqueue(() =>
        {
            try
            {
                if (allowClose) return;
                ApplyHomeState(snapshot);
            }
            catch (Exception ex)
            {
                try
                {
                    Jiaolong_ControlCenter.Services.AppRuntimeLog.Write($"[{DateTime.Now:O}] ApplyHomeState exception: {ex}\n");
                }
                catch { }
            }
        });

    private void OnHomeTelemetryUpdated(HardwareSnapshot snapshot) =>
        DispatcherQueue.TryEnqueue(() =>
        {
            try
            {
                if (allowClose) return;
                latestTelemetry = snapshot;
                if (Content?.XamlRoot?.IsHostVisible == true) ApplyPageTelemetry(snapshot, activePage);
                PageWorkspace.ApplyTelemetry(snapshot);
                trayQuickConsole?.ApplyModeReadback(homeSession.State?.Controls);
                trayQuickConsole?.ApplyTelemetry(snapshot);
            }
            catch (Exception ex)
            {
                try
                {
                    Jiaolong_ControlCenter.Services.AppRuntimeLog.Write($"[{DateTime.Now:O}] ApplyTelemetry exception: {ex}\n");
                }
                catch { }
            }
        });

    private void ApplyPageTelemetry(HardwareSnapshot snapshot, string page)
    {
        switch (page)
        {
            case "Home":
                HomeMonitorGrid.ApplyTelemetry(HomeTelemetrySnapshot.FromHardwareSnapshot(snapshot));
                break;
            case "Performance":
            case "PerformanceV2":
            case "PerformanceV2Preset":
            case "PerformanceV2Advanced":
                PerformanceWorkspaceV2Preview.ApplyTelemetry(snapshot);
                break;
            case "Gpu":
            case "GpuAdvanced":
                GpuWorkspaceV2.ApplyTelemetry(snapshot);
                break;
        }
    }

    private void ApplyHomeState(HomeStateSnapshot snapshot)
    {
        if (homeSession.State is { } current) snapshot = current;
        ReconcileConfirmedBranding(snapshot, animate: true);
        var identity = snapshot.Capabilities.Identity ?? new HardwareIdentity("未知", "未知", "未知", "未知");
        Hero.ApplyHardwareIdentity(identity);
        var telemetry = snapshot.Telemetry;
        if (telemetry is not null)
        {
            latestTelemetry = telemetry;
            if (Content?.XamlRoot?.IsHostVisible == true) ApplyPageTelemetry(telemetry, activePage);
            PageWorkspace.ApplyTelemetry(telemetry);
            trayQuickConsole?.ApplyTelemetry(telemetry);
        }
        foreach (var setting in snapshot.Controls.QuickSettings)
        {
            if (ShouldApplyQuickSettingState(setting.Setting, setting.Enabled))
                ApplySharedQuickSettingState(setting.Setting, setting.Enabled, HasCapability(snapshot, CapabilityKey(setting.Setting)));
        }
        PageWorkspace.SetConfirmedPerformanceTarget(customActivationPending || HasConfirmedPerformanceIdentity(snapshot) ? confirmedPerformancePreset : null);
        PageWorkspace.ApplyState(snapshot);
        PerformanceWorkspace.ApplyState(snapshot);
        PerformanceWorkspaceV2Preview.ApplyState(snapshot);
        GpuWorkspaceV2.ApplyState(snapshot);
        trayQuickConsole?.ApplyState(snapshot);
        RefreshTrayFanState(snapshot);

        if (queuedModeRequest is null && !customActivationPending && !isModeCommandPending && snapshot.Controls.PerformanceMode is PerformanceMode hardwareMode &&
            (snapshot.Controls.ExecutionState?.NativeModeApplyState == Jiaolong.Contracts.Models.ApplyState.Confirmed ||
             snapshot.Controls.ModeEvidence?.VerificationLevel == "EffectiveStateConfirmed"))
        {
            var actualMode = PrototypeModeCommandCoordinator.Map(snapshot.Controls.ExecutionState is { NativeModeApplyState: Jiaolong.Contracts.Models.ApplyState.Confirmed } execution
                ? AdaptiveTargetMap.PerformanceModeFor(PresetKey.Create(execution.LogicalMode, 2))
                : HasConfirmedPerformanceIdentity(snapshot) ? AdaptiveTargetMap.PerformanceModeFor(confirmedPerformancePreset!.Value) : hardwareMode);
            if (modeReconciliation.AcceptObservation(actualMode) &&
                (state.Mode != actualMode || appliedMode.AppliedMode != actualMode))
            {
                var animate = appliedMode.AppliedMode is not null;
                state.Mode = actualMode;
                appliedMode.Confirm(actualMode);
                RequestModeVisuals(actualMode, animate);
            }
        }
        if (!customActivationPending && !isModeCommandPending && turboBranch?.InvalidateIfChanged(snapshot) == true)
        {
            SetTurboTierVisual("Normal");
            modeCommandTask = ReleaseInvalidatedTurboBranchAsync();
        }
        if (!adaptiveActivationPending && snapshot.Controls.AdaptiveAutomation is { } automation)
        {
            adaptiveModeEnabled = automation.Enabled;
            bool available = homeSession.Status == HomeSessionStatus.Connected;
            Hero.ApplyAdaptiveModeState(adaptiveModeEnabled, available);
            trayQuickConsole?.ApplyAdaptiveState(adaptiveModeEnabled, available);
        }
        trayQuickConsole?.ApplyAvailability(homeSession.Status == HomeSessionStatus.Connected,
            Enum.GetValues<QuickSettingKind>().Where(setting => HasCapability(snapshot, CapabilityKey(setting))).ToHashSet(),
            readOnly: homeSession.Status == HomeSessionStatus.ReadOnly && !homeSession.IsRecoveryOnly);
        RefreshTrayPresetAvailability(snapshot);

        var performanceAvailable = HasCapability(snapshot, "performanceMode");
        HomeModeBar.SetHardwareAvailability(performanceAvailable && homeSession.Status == HomeSessionStatus.Connected);
        if (ShouldApplyQuickSettingState(QuickSettingKind.StrongCooling, snapshot.Controls.StrongCooling))
        {
            ApplySharedQuickSettingState(QuickSettingKind.StrongCooling, snapshot.Controls.StrongCooling, HasCapability(snapshot, "strongCooling"));
        }
        Sidebar.ApplyQuickSettingState(QuickSettingKind.WinKey, windowsKeyLock.IsEnabled, true);
        trayQuickConsole?.ApplyQuickSettingState(QuickSettingKind.WinKey, windowsKeyLock.IsEnabled);
        ApplyKeyboardIndicatorStates();
    }

    private bool ShouldApplyQuickSettingState(QuickSettingKind setting, bool? hardwareEnabled)
    {
        if (pendingQuickSettings.ShouldPreserve(setting, hardwareEnabled)) return false;
        pendingQuickSettings.TryConfirm(setting, hardwareEnabled);
        trayQuickConsole?.SetQuickSettingBusy(setting, false);
        return true;
    }

    private static bool HasCapability(HomeStateSnapshot snapshot, string key) =>
        snapshot.Capabilities.IsAvailable(key);

    private void ApplySharedQuickSettingState(QuickSettingKind setting, bool? enabled, bool available)
    {
        Sidebar.ApplyQuickSettingState(setting, enabled, available);
        trayQuickConsole?.ApplyQuickSettingState(setting, enabled);
        if (setting == QuickSettingKind.StrongCooling)
        {
            state.StrongCooling = enabled == true;
            PageWorkspace.ApplyStrongCoolingState(enabled, available);
        }
        else if (setting == QuickSettingKind.LidLogo)
            PageWorkspace.ApplyLidLogoState(enabled, available);
    }

    private static string CapabilityKey(QuickSettingKind setting) =>
        setting == QuickSettingKind.StrongCooling
            ? "strongCooling"
            : $"quickSetting:{ToLowerCamel(setting.ToString())}";

    private static string ToLowerCamel(string value) => value.Length == 0 ? value : char.ToLowerInvariant(value[0]) + value[1..];

    private void QueueBackdropActivityRefresh()
    {
        if (DispatcherQueue.HasThreadAccess) RefreshBackdropActivity();
        else DispatcherQueue.TryEnqueue(RefreshBackdropActivity);
    }

    private void RefreshBackdropActivity()
    {
        if (allowClose) return;
        var minimized = AppWindow.Presenter is OverlappedPresenter { State: OverlappedPresenterState.Minimized };
        var savingPower = PowerManager.EnergySaverStatus == EnergySaverStatus.On;
        var highContrast = accessibilitySettings.HighContrast;
        ModeAmbientBackdrop.SetMotionPaused(ModeAmbientActivityPolicy.ShouldPause(isDeactivated, minimized, savingPower));
        ModeAmbientBackdrop.SetDecorationsVisible(ModeAmbientActivityPolicy.DecorationsVisible(highContrast));
        Hero.SetAdaptiveEffectsVisible(!highContrast);
        Hero.SetHighContrast(highContrast);
    }

    private async void OnNavigationRequested(object? sender, string destination)
    {
        try { await presetCatalog.FlushAsync(lifetimeCancellation.Token); }
        catch (Exception error)
        { AppRuntimeLog.Write($"Preset flush: {error}"); homeSession.ReportOperationFailure("预设未能保存，请重试"); return; }
        if (destination == "Home")
        {
            ShowPage("Home");
            return;
        }

        if (destination == "Performance")
        {
            ShowPage("Performance");
            return;
        }

        if (destination is "Gpu" or "Fan" or "Lighting" or "Automation" or "Settings")
            ShowPage(destination);
    }

    private void ShowPage(string destination)
    {
        if (destination is not ("Home" or "Performance" or "PerformanceV2" or "PerformanceV2Preset" or "PerformanceV2Advanced" or "Gpu" or "GpuAdvanced" or "Fan" or "Lighting" or "Automation" or "Settings")) return;
        if (!pageNavigation.TryRequest(destination)) return;

        ClosePageToolTips();
        SetPageFadeMasksVisible(destination != "Home");
        Sidebar.SelectNavigation(destination is "PerformanceV2" or "PerformanceV2Preset" or "PerformanceV2Advanced" ? "Performance" : destination == "GpuAdvanced" ? "Gpu" : destination);
        var plan = pageTransitions.Begin(activePage, destination, motion, animate: true);
        pageTransitionStoryboard?.Stop();
        pageTransitionStoryboard = null;
        ShowPageContent(activePage);
        NormalizePageLayers(activePage);

        var outgoing = PageElements(activePage).ToArray();
        var incoming = PageElements(destination).ToArray();
        if (plan.Snap)
        {
            ShowPageContent(destination);
            SetPageLayer(outgoing, visible: false, hitTestVisible: false);
            SetPageLayer(incoming, visible: true, hitTestVisible: true);
            activePage = destination;
            if (latestTelemetry is { } telemetry) ApplyPageTelemetry(telemetry, destination);
            return;
        }

        SetPageLayer(outgoing, visible: true, opacity: 1, hitTestVisible: false);
        SetPageLayer(incoming.Except(outgoing), visible: true, opacity: 0, hitTestVisible: false);
        BeginPageExitTransition(outgoing, incoming, destination, plan);
    }

    private void ClosePageToolTips()
    {
        if (Content?.XamlRoot is not { } root) return;
        // Popup surfaces survive a collapsed owner; dismiss them before its page fades out.
        foreach (var popup in VisualTreeHelper.GetOpenPopupsForXamlRoot(root).ToArray())
            if (popup.Child is ToolTip tooltip) tooltip.IsOpen = false;
    }

    private void BeginPageExitTransition(
        IReadOnlyList<FrameworkElement> outgoing,
        IReadOnlyList<FrameworkElement> incoming,
        string destination,
        PrototypePageTransitionPlan plan)
    {
        var storyboard = new Storyboard();
        foreach (var element in outgoing)
            AddPageAnimation(storyboard, element, opacity: 0, duration: plan.ExitDuration);

        pageTransitionStoryboard = storyboard;
        storyboard.Completed += (_, _) =>
        {
            if (!ReferenceEquals(pageTransitionStoryboard, storyboard)) return;
            BeginPageEnterTransition(outgoing, incoming, destination, plan);
        };
        storyboard.Begin();
    }

    private void BeginPageEnterTransition(
        IReadOnlyList<FrameworkElement> outgoing,
        IReadOnlyList<FrameworkElement> incoming,
        string destination,
        PrototypePageTransitionPlan plan)
    {
        ShowPageContent(destination);
        SetPageLayer(outgoing, visible: false, hitTestVisible: false);
        SetPageLayer(incoming, visible: true, opacity: 0, hitTestVisible: false);

        var storyboard = new Storyboard();
        foreach (var element in incoming)
            AddPageAnimation(storyboard, element, opacity: 1, duration: plan.EnterDuration);

        pageTransitionStoryboard = storyboard;
        storyboard.Completed += (_, _) =>
        {
            if (!ReferenceEquals(pageTransitionStoryboard, storyboard)) return;
            SetPageLayer(incoming, visible: true, opacity: 1, hitTestVisible: true);
            activePage = destination;
            if (latestTelemetry is { } telemetry) ApplyPageTelemetry(telemetry, destination);
            pageTransitionStoryboard = null;
        };
        storyboard.Begin();
    }

    private IReadOnlyList<FrameworkElement> PageElements(string page) => page switch
    {
        "Home" => [Hero, HomeMonitorGrid, HomeModeBar],
        "Performance" or "PerformanceV2" or "PerformanceV2Preset" or "PerformanceV2Advanced" => [PerformanceWorkspaceV2Preview],
        "Gpu" or "GpuAdvanced" => [GpuWorkspaceV2],
        _ => [PageWorkspace]
    };

    private IReadOnlyList<FrameworkElement> AllPageElements() =>
        [Hero, HomeMonitorGrid, HomeModeBar, PerformanceWorkspace, PerformanceWorkspaceV2Preview, GpuWorkspaceV2, PageWorkspace];

    private void SetPageFadeMasksVisible(bool visible)
    {
        var visibility = visible ? Visibility.Visible : Visibility.Collapsed;
        TopPageFadeMask.Visibility = visibility;
        BottomPageFadeMask.Visibility = visibility;
    }

    private void NormalizePageLayers(string currentPage)
    {
        var current = PageElements(currentPage);
        foreach (var element in AllPageElements())
        {
            var isCurrent = current.Contains(element);
            element.Visibility = isCurrent ? Visibility.Visible : Visibility.Collapsed;
            element.Opacity = isCurrent ? 1 : 0;
            element.IsHitTestVisible = isCurrent;
        }
    }

    private void ShowPageContent(string page)
    {
        if (page == "PerformanceV2Preset")
            PerformanceWorkspaceV2Preview.ShowPresetPreview();
        if (page == "PerformanceV2Advanced")
            PerformanceWorkspaceV2Preview.ShowAdvancedPreview();
        if (page == "GpuAdvanced")
            GpuWorkspaceV2.ShowAdvancedPreview();
        PageWorkspace.Show(page);
    }

    private static void SetPageLayer(
        IEnumerable<FrameworkElement> elements,
        bool visible,
        double opacity = 1,
        bool hitTestVisible = false)
    {
        foreach (var element in elements)
        {
            element.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
            element.Opacity = opacity;
            element.IsHitTestVisible = hitTestVisible;
        }
    }

    private static void AddPageAnimation(
        Storyboard storyboard,
        FrameworkElement element,
        double opacity,
        TimeSpan duration)
    {
        var opacityAnimation = new DoubleAnimation
        {
            To = opacity,
            Duration = duration,
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        Storyboard.SetTarget(opacityAnimation, element);
        Storyboard.SetTargetProperty(opacityAnimation, "Opacity");
        storyboard.Children.Add(opacityAnimation);
    }

    private async void OnModeRequested(PrototypePerformanceMode mode)
    {
        if (allowClose) return;
        var logical = mode switch
        {
            PrototypePerformanceMode.Office => ControlModeId.Office,
            PrototypePerformanceMode.Turbo => ControlModeId.Turbo,
            PrototypePerformanceMode.Custom => customProfile switch
            { "Profile2" => ControlModeId.Custom2, "Profile3" => ControlModeId.Custom3, _ => ControlModeId.Custom1 },
            _ => ControlModeId.Gaming
        };
        int revision = ++manualModeRevision;
        PreviewModeVisuals(logical);
        HomeModeBar.IsCommandPending = true;
        trayQuickConsole?.SetModeBusy(true);
        modeCommandTask = ApplyCatalogModeAsync(logical, revision);
        await modeCommandTask;
    }

    private void ResumeQueuedModeRequest()
    {
        if (queuedModeRequest is null && queuedTurboTier is null || customActivationPending || isModeCommandPending || allowClose) return;
        DispatcherQueue.TryEnqueue(() =>
        {
            if (customActivationPending || isModeCommandPending || allowClose) return;
            if (queuedTurboTier is { } tier)
            {
                queuedTurboTier = null;
                queuedModeRequest = null;
                OnTurboTierRequested(tier);
            }
            else if (queuedModeRequest is { } mode)
            {
                queuedModeRequest = null;
                OnModeRequested(mode);
            }
        });
    }

    private async Task<bool> ApplyCatalogModeAsync(ControlModeId logical, int revision, PresetKey? explicitPreset = null,
        CancellationToken token = default)
    {
        isModeCommandPending = true;
        try
        {
            if (turboBranch?.ActiveTier is not null) await ExitTurboBranchAsync(lifetimeCancellation.Token);
            if (revision != manualModeRevision) return false;
            var native = presetCatalog.NativeModeForSelection(logical, explicitPreset);
            var result = await presetCatalog.ApplyAsync(logical, native,
                explicitPreset is null ? ControlOrigin.ManualMode : ControlOrigin.PresetUse,
                explicitPreset is null ? null : ControlPageId.Performance, explicitPreset,
                token == default ? lifetimeCancellation.Token : token, () => revision == manualModeRevision);
            if (revision != manualModeRevision || result is null) return false;
            if (result.ExecutionState is { NativeModeApplyState: Jiaolong.Contracts.Models.ApplyState.Confirmed } execution &&
                result.VerifiedPerformanceMode == native)
            {
                state.Mode = PrototypeModeCommandCoordinator.Map(AdaptiveTargetMap.PerformanceModeFor(PresetKey.Create(logical, 2)));
                appliedMode.Confirm(state.Mode);
                var cpu = execution.Pages.FirstOrDefault(p => p.Page == ControlPageId.Performance);
                PublishConfirmedMode(logical, cpu?.State == Jiaolong.Contracts.Models.ApplyState.Confirmed ? cpu.Key : null, true);
                if (explicitPreset is { } pendingPreset && cpu?.State != Jiaolong.Contracts.Models.ApplyState.Confirmed)
                    PerformanceWorkspaceV2Preview.SetSubmittedPreset(pendingPreset);
                RequestModeVisuals(state.Mode, true);
                trayQuickConsole?.ShowStatus(FormatModePageFollowStatus(execution) ?? "");
            }
            else
            {
                if (explicitPreset is { } submitted) PerformanceWorkspaceV2Preview.SetSubmittedPreset(submitted);
                trayQuickConsole?.ShowStatus(result.Error is null ? "已提交，实际生效未确认" : "模式切换未完成，已保留确认状态");
            }
            return result.State == Jiaolong.Contracts.Commands.CommandState.Applied && result.Error is null;
        }
        catch (OperationCanceledException) { return false; }
        catch (Exception error)
        {
            if (revision == manualModeRevision) homeSession.ReportOperationFailure("模式切换未完成，请重试");
            AppRuntimeLog.Write($"Catalog mode request: {error}");
            return false;
        }
        finally
        {
            if (revision == manualModeRevision)
            {
                isModeCommandPending = false;
                HomeModeBar.IsCommandPending = false;
                trayQuickConsole?.SetModeBusy(false);
                RestoreConfirmedModeVisuals();
            }
        }
    }

    internal static string? FormatModePageFollowStatus(Jiaolong.Contracts.Models.ControlExecutionState? execution)
    {
        if (execution?.Pages is not { Length: > 0 } pages) return null;
        var details = new List<string>(pages.Length);
        foreach (var page in pages)
        {
            string label = page.Page switch
            {
                Jiaolong.Contracts.Models.ControlPageId.Performance => "性能",
                Jiaolong.Contracts.Models.ControlPageId.Gpu => "GPU",
                Jiaolong.Contracts.Models.ControlPageId.Fan => "风扇",
                Jiaolong.Contracts.Models.ControlPageId.Lighting => "灯光",
                _ => page.Page.ToString()
            };
            string? note = page.State switch
            {
                Jiaolong.Contracts.Models.ApplyState.Confirmed when page.SkippedFields is { Length: > 0 } => $"{label}预设已确认（跳过 {page.SkippedFields.Length} 项不可写字段）",
                Jiaolong.Contracts.Models.ApplyState.Confirmed => null,
                Jiaolong.Contracts.Models.ApplyState.SubmittedUnverified => $"{label}预设已提交但实际生效未确认",
                Jiaolong.Contracts.Models.ApplyState.Partial => $"{label}预设部分未应用",
                Jiaolong.Contracts.Models.ApplyState.Failed => $"{label}预设未应用",
                Jiaolong.Contracts.Models.ApplyState.Unknown => $"{label}预设结果未确认",
                Jiaolong.Contracts.Models.ApplyState.Superseded => $"{label}预设已被新请求替代",
                _ => $"{label}预设未完成"
            };
            if (note is not null) details.Add(note);
        }
        return details.Count == 0 ? null : $"模式已确认；{string.Join("，", details)}";
    }

    private void PreviewModeVisuals(ControlModeId mode)
    {
        requestedDisplayMode = mode;
        RefreshReadbackBranding(animate: true);
        trayQuickConsole?.PreviewSelection(mode);
    }

    private void RestoreConfirmedModeVisuals()
    {
        if (queuedModeRequest is { } queued)
        {
            PreviewModeVisuals(queued switch
            {
                PrototypePerformanceMode.Office => ControlModeId.Office,
                PrototypePerformanceMode.Turbo => ControlModeId.Turbo,
                PrototypePerformanceMode.Custom => customProfile switch
                {
                    "Profile2" => ControlModeId.Custom2,
                    "Profile3" => ControlModeId.Custom3,
                    _ => ControlModeId.Custom1
                },
                _ => ControlModeId.Gaming
            });
            return;
        }
        requestedDisplayMode = null;
        RefreshReadbackBranding(animate: true);
        trayQuickConsole?.PreviewSelection(null);
    }

    private void RequestModeVisuals(PrototypePerformanceMode mode, bool animate, string? profile = null)
    {
        var selectedProfile = profile ?? customProfile;
        var scene = activeScene is { } current && current.Mode == mode &&
            (mode != PrototypePerformanceMode.Custom || current.CustomProfile == selectedProfile)
            ? current
            : backgrounds.Select(mode, selectedProfile);
        // Confirmation must neither choose another plate nor snap an in-flight preview.
        if (animate && activeScene?.Key == scene.Key) return;
        var plan = transitions.Begin(activeScene, scene, motion, animate);
        activeScene = scene;

        ApplyModeTransitionPlan(plan);
    }

    private void ApplyModeTransitionPlan(ModeTransitionPlan plan)
    {
        ModeAmbientBackdrop.ApplyTransition(plan);
        HomeModeBar.ApplyMode(plan.Target.Theme, plan.ShouldAnimateVisuals, motion, motionProfile.CardDuration);
        ModeAmbientBackdrop.SetTurboTier(
            plan.Target.Mode == PrototypePerformanceMode.Turbo,
            turboTier,
            plan.ShouldAnimateVisuals && motion.Translation > 0 ? TimeSpan.FromMilliseconds(220) : TimeSpan.Zero);
        Hero.ApplyMode(plan.Target.Theme, turboTier, plan.Target.CustomProfile, plan.ShouldAnimateVisuals ? motion.Mode : TimeSpan.Zero);
        HomeMonitorGrid.ApplyTemperatureWall(plan.Target.Theme.TemperatureWallC);
        StartModeColorTransition(plan);
    }

    private void StartModeColorTransition(ModeTransitionPlan plan)
    {
        StopModeColorTransition();
        var targets = plan.BrushTargets
            .Select(target => (target.Key, Color: WithAlpha(ParseHex(target.Hex), target.Alpha)))
            .ToArray();
        modeColorKeys = targets.Select(target => target.Key).ToArray();
        modeColorTransition.Begin(
            targets.Select(target => Brush(target.Key).Color).ToArray(),
            targets.Select(target => target.Color).ToArray());

        if (!plan.ShouldAnimateVisuals || motion.Mode <= TimeSpan.Zero)
        {
            ApplyModeColors(modeColorTransition.Sample(1));
            return;
        }

        modeColorDuration = userPreferences.LogoStyle == "explore" ? TimeSpan.FromMilliseconds(220) : motion.Mode;
        modeColorClock.Restart();
        CompositionTarget.Rendering += OnModeColorRendering;
        modeColorRenderingSubscribed = true;
    }

    private void OnModeColorRendering(object? sender, object args)
    {
        if (!modeColorRenderingSubscribed || modeColorDuration <= TimeSpan.Zero) return;
        var progress = Math.Clamp(modeColorClock.Elapsed.TotalMilliseconds / modeColorDuration.TotalMilliseconds, 0, 1);
        var eased = 1 - Math.Pow(1 - progress, 3);
        ApplyModeColors(modeColorTransition.Sample(eased));
        if (progress >= 1)
        {
            ApplyModeColors(modeColorTransition.Sample(1));
            StopModeColorTransition();
        }
    }

    private void ApplyModeColors(IReadOnlyList<Color> colors)
    {
        for (var index = 0; index < modeColorKeys.Length; index++)
            Brush(modeColorKeys[index]).Color = colors[index];
    }

    private void StopModeColorTransition()
    {
        if (modeColorRenderingSubscribed)
        {
            CompositionTarget.Rendering -= OnModeColorRendering;
            modeColorRenderingSubscribed = false;
        }
        modeColorClock.Stop();
    }

    private void OnCustomProfileRequested(string profile)
    {
        if (allowClose) return;
        ControlModeId? mode = profile switch { "Profile1" => ControlModeId.Custom1, "Profile2" => ControlModeId.Custom2, "Profile3" => ControlModeId.Custom3, _ => null };
        if (mode is null) return;
        var key = RememberedPerformancePreset(mode.Value);
        if (key is null) { ManagePerformancePresets(mode.Value); return; }
        customActivationTask = ApplyPerformancePresetAsync(key.Value);
    }

    private async Task<bool> ApplyPerformancePresetAsync(PresetKey key, Func<bool>? isCurrentRequest = null,
        CancellationToken queueCancellationToken = default)
    {
        if (allowClose || isCurrentRequest?.Invoke() == false) return false;
        int revision = ++manualModeRevision;
        PreviewModeVisuals(key.Mode);
        HomeModeBar.IsCommandPending = true;
        trayQuickConsole?.SetModeBusy(true);
        return await ApplyCatalogModeAsync(key.Mode, revision, key, queueCancellationToken);
    }

    private async Task ShowCustomProfileStatusAsync(string message, XamlRoot root)
    {
        if (trayQuickConsole is { } popup && popup.AppWindow.IsVisible)
        {
            popup.ShowStatus(message);
            return;
        }
        if (!allowClose)
            await PerformanceWorkspaceV2Preview.ShowPresetStatusAsync(message);
    }

    private void OnTurboTierRequested(string tier)
    {
        if (allowClose || tier is not ("Normal" or "Quiet" or "Extreme")) return;
        ++manualModeRevision;
        queuedModeRequest = null;
        if (customActivationPending || isModeCommandPending)
        {
            queuedTurboTier = tier;
            HomeModeBar.SetConfirmedTurboTier(turboTier);
            return;
        }
        queuedTurboTier = null;
        modeCommandTask = ApplyTurboTierAsync(tier);
    }

    private int manualModeRevision;
    private Task<bool>? manualPauseTask;
    private Task<bool> PauseAdaptiveForManualControlAsync()
    {
        if (manualPauseTask is { IsCompleted: false } pending) return pending;
        return manualPauseTask = PauseAdaptiveAsync();
    }

    private async Task<bool> PauseAdaptiveAsync()
    {
        while (adaptiveActivationPending || strategyActivationPending)
        {
            if (allowClose) return false;
            await Task.Delay(40);
        }
        if (!adaptiveModeEnabled) return true;
        adaptiveActivationPending = true;
        Hero.ApplyAdaptiveModeState(false, available: true, pending: true);
        trayQuickConsole?.ApplyAdaptiveState(false, available: true, pending: true);
        try
        {
            homeSession.SupersedeAutomaticRestore();
            if (!await PageWorkspace.SetAutomationEnabledConfirmedAsync(false))
            {
                OnRestoreWarning("自适应未能暂停，手动调整未提交；请检查连接");
                return false;
            }
            userPreferences = preferences.Load();
            adaptiveModeEnabled = false;
            return true;
        }
        catch (Exception error)
        {
            AppRuntimeLog.Write($"[{DateTimeOffset.Now:O}] Pause adaptive for manual control: {error}\n");
            OnRestoreWarning("自适应暂停结果未知，手动调整未提交");
            return false;
        }
        finally
        {
            adaptiveActivationPending = false;
            bool available = homeSession.Status == HomeSessionStatus.Connected;
            Hero.ApplyAdaptiveModeState(adaptiveModeEnabled, available);
            trayQuickConsole?.ApplyAdaptiveState(adaptiveModeEnabled, available);
        }
    }

    private async void OnAdaptiveModeChanged(bool enabled)
    {
        if (adaptiveActivationPending || strategyActivationPending) return;
        if (isModeCommandPending || customActivationPending)
        {
            Hero.ApplyAdaptiveModeState(adaptiveModeEnabled, available: true);
            trayQuickConsole?.ApplyAdaptiveState(adaptiveModeEnabled, available: true);
            OnRestoreWarning("正在切换模式，请稍后启用自适应");
            return;
        }
        adaptiveActivationPending = true;
        Hero.ApplyAdaptiveModeState(enabled, available: true, pending: true);
        trayQuickConsole?.ApplyAdaptiveState(enabled, available: true, pending: true);
        try
        {
            if (enabled && turboBranch?.ActiveTier is not null)
                await ExitTurboBranchAsync(lifetimeCancellation.Token);
            if (await PageWorkspace.SetAutomationEnabledConfirmedAsync(enabled))
            {
                userPreferences = preferences.Load();
                adaptiveModeEnabled = enabled;
                trayQuickConsole?.ShowStatus("");
            }
            else
            {
                trayQuickConsole?.ShowStatus("自适应配置未确认，已保留原状态");
                OnRestoreWarning("自适应配置未确认，已保留原状态");
            }
        }
        catch (Exception error)
        {
            AppRuntimeLog.Write($"[{DateTimeOffset.Now:O}] Adaptive toggle: {error}\n");
            trayQuickConsole?.ShowStatus("自适应配置未确认，已保留原状态");
            OnRestoreWarning("自适应配置未确认，已保留原状态");
        }
        finally
        {
            adaptiveActivationPending = false;
            bool available = homeSession.Status == HomeSessionStatus.Connected;
            Hero.ApplyAdaptiveModeState(adaptiveModeEnabled, available);
            trayQuickConsole?.ApplyAdaptiveState(adaptiveModeEnabled, available);
        }
    }

    private bool hardwareDialogOpen;

    private void OnHardwareOperationNotification(string message)
    {
        var notificationRevision = manualModeRevision;
        DispatcherQueue.TryEnqueue(async () =>
        {
        if (allowClose || hardwareDialogOpen || string.IsNullOrWhiteSpace(message) || notificationRevision != manualModeRevision) return;
        var root = Content is FrameworkElement { XamlRoot.IsHostVisible: true } main ? main.XamlRoot :
            trayQuickConsole?.Content is FrameworkElement { XamlRoot.IsHostVisible: true } popup ? popup.XamlRoot : null;
        if (root is null) return;
        hardwareDialogOpen = true;
        try
        {
            await Jiaolong_ControlCenter.Services.ContentDialogCoordinator.ShowAsync(
                new ContentDialog { XamlRoot = root, Title = "操作未完成", Content = message, CloseButtonText = "知道了" },
                lifetimeCancellation.Token, isCurrent: () => notificationRevision == manualModeRevision && !allowClose);
        }
        catch (Exception error) { AppRuntimeLog.Write($"Hardware operation dialog: {error.Message}\n"); }
        finally { hardwareDialogOpen = false; }
        });
    }

    private void OnRestoreWarning(string message) => DispatcherQueue.TryEnqueue(() =>
    {
        if (allowClose || lifetimeCancellation.IsCancellationRequested || string.IsNullOrWhiteSpace(message)) return;
        restoreWarningTimer ??= DispatcherQueue.CreateTimer();
        restoreWarningTimer.IsRepeating = false;
        restoreWarningTimer.Interval = TimeSpan.FromSeconds(8);
        restoreWarningTimer.Tick -= DismissRestoreWarning;
        restoreWarningTimer.Tick += DismissRestoreWarning;
        restoreWarningTimer.Stop();
        RestoreInfo.Message = message;
        RestoreInfo.IsOpen = true;
        restoreWarningTimer.Start();
    });

    private void DismissRestoreWarning(DispatcherQueueTimer sender, object args) => RestoreInfo.IsOpen = false;

    private void OnPreviousRestorationWarning(string message) => DispatcherQueue.TryEnqueue(() =>
    {
        if (allowClose || lifetimeCancellation.IsCancellationRequested) return;
        PreviousRestorationInfo.Message = message;
        PreviousRestorationInfo.IsOpen = true;
    });

    private void OnStrongCoolingChanged(bool enabled)
    {
        if (trayFanCommandPending)
        {
            trayQuickConsole?.ShowStatus("正在调整风扇，请稍后切换强冷");
            if (homeSession.State is { } state) ApplyHomeState(state);
            return;
        }
        var requestVersion = pendingQuickSettings.Set(QuickSettingKind.StrongCooling, enabled);
        trayQuickConsole?.SetQuickSettingBusy(QuickSettingKind.StrongCooling, true);
        strongCoolingCommandTask = strongCoolingCommands.RequestAsync(enabled, lifetimeCancellation.Token);
        _ = ObserveStrongCoolingCommandAsync(strongCoolingCommandTask, requestVersion);
    }

    private void OnQuickSettingChanged(QuickSettingKind setting, bool enabled)
    {
        if (setting == QuickSettingKind.WinKey)
        {
            if (!windowsKeyLock.TrySetEnabled(enabled))
            {
                Sidebar.ApplyQuickSettingState(setting, windowsKeyLock.IsEnabled, true);
            }
            else
            {
                Sidebar.ApplyQuickSettingState(setting, windowsKeyLock.IsEnabled, true);
            }
            trayQuickConsole?.ApplyQuickSettingState(setting, windowsKeyLock.IsEnabled);
            trayQuickConsole?.SetQuickSettingBusy(setting, false);
            trayQuickConsole?.ShowStatus(windowsKeyLock.IsEnabled == enabled ? "" : "Win 键未应用，已保留原状态");
            return;
        }

        if (setting is QuickSettingKind.NumLock or QuickSettingKind.CapsLock)
        {
            pendingQuickSettings.Set(setting, enabled);
            if (!keyboardIndicators.TryToggle(setting))
            {
                pendingQuickSettings.Clear(setting);
                ApplyKeyboardIndicatorState(setting);
            }
            else
                DispatcherQueue.TryEnqueue(() => ApplyKeyboardIndicatorState(setting));
            return;
        }

        if (setting == QuickSettingKind.StrongCooling)
        {
            OnStrongCoolingChanged(enabled);
            return;
        }

        if (pendingQuickSettings.ShouldPreserve(setting, null)) return;
        var requestVersion = pendingQuickSettings.Set(setting, enabled);
        trayQuickConsole?.SetQuickSettingBusy(setting, true);
        if (setting == QuickSettingKind.LidLogo)
            ApplySharedQuickSettingState(setting, enabled, available: false);
        _ = ApplyQuickSettingAsync(setting, enabled, requestVersion);
    }

    private void OnQuickActionRequested(QuickSettingKind setting)
    {
        if (setting != QuickSettingKind.DisplayOff) return;
        displayPowerController.TryTurnOff();
    }

    private async Task ObserveStrongCoolingCommandAsync(Task commandTask, long requestVersion)
    {
        bool confirmed = false;
        try
        {
            await commandTask;
            confirmed = true;
        }
        catch (OperationCanceledException) when (lifetimeCancellation.IsCancellationRequested)
        {
        }
        catch { }
        finally { DispatcherQueue.TryEnqueue(() =>
        {
            RestoreStrongCoolingState(requestVersion);
            if (!allowClose) trayQuickConsole?.ShowStatus(confirmed ? "" : "强冷未应用，已保留原状态");
        }); }
    }

    private async Task ApplyStrongCoolingAsync(bool enabled, CancellationToken cancellationToken)
    {
        var result = await homeSession.ExecuteAsync(
            new SetStrongCoolingCommand(Guid.NewGuid(), enabled),
            cancellationToken);
        if (result.State == CommandState.Applied && result.Error is null && homeSession.State?.Controls.StrongCooling == enabled) return;
        throw new InvalidOperationException("Strong cooling command was not applied.");
    }

    private void RestoreStrongCoolingState(long requestVersion)
    {
        if (!pendingQuickSettings.Clear(QuickSettingKind.StrongCooling, requestVersion)) return;
        trayQuickConsole?.SetQuickSettingBusy(QuickSettingKind.StrongCooling, false);
        var snapshot = homeSession.State;
        var enabled = snapshot?.Controls.StrongCooling;
        var available = snapshot is not null && HasCapability(snapshot, "strongCooling");
        ApplySharedQuickSettingState(QuickSettingKind.StrongCooling, enabled, available);
    }

    private async Task ApplyQuickSettingAsync(QuickSettingKind setting, bool enabled, long requestVersion)
    {
        bool confirmed = false;
        try
        {
            var hardwareEnabled = HomeQuickSettingSemantics.ToHardwareEnabled(setting, enabled);
            var result = await homeSession.ExecuteAsync(new SetQuickSettingCommand(Guid.NewGuid(), setting, hardwareEnabled), lifetimeCancellation.Token);
            confirmed = result.State == CommandState.Applied && result.Error is null &&
                homeSession.State?.Controls.QuickSettings.FirstOrDefault(item => item.Setting == setting)?.Enabled == hardwareEnabled;
        }
        catch (OperationCanceledException) when (lifetimeCancellation.IsCancellationRequested) { }
        catch (Exception error) { AppRuntimeLog.Write($"[{DateTimeOffset.Now:O}] Quick setting {setting}: {error}\n"); }
        finally { DispatcherQueue.TryEnqueue(() =>
        {
            RestoreQuickSettingState(setting, requestVersion);
            if (!allowClose) trayQuickConsole?.ShowStatus(confirmed ? "" : "快捷操作未应用，已保留原状态");
        }); }
    }

    private void RestoreQuickSettingState(QuickSettingKind setting, long requestVersion)
    {
        if (!pendingQuickSettings.Clear(setting, requestVersion)) return;
        trayQuickConsole?.SetQuickSettingBusy(setting, false);
        var snapshot = homeSession.State;
        var status = snapshot?.Controls.QuickSettings.FirstOrDefault(item => item.Setting == setting);
        var available = snapshot is not null && HasCapability(snapshot, CapabilityKey(setting));
        ApplySharedQuickSettingState(setting, status?.Enabled, available);
    }

    private static SolidColorBrush Brush(string key) => (SolidColorBrush)Application.Current.Resources[key];

    private static Color ParseHex(string hex)
    {
        var value = Convert.ToUInt32(hex.TrimStart('#'), 16);
        return Color.FromArgb(0xFF, (byte)(value >> 16), (byte)(value >> 8), (byte)value);
    }

    private static Color WithAlpha(Color color, byte alpha) => Color.FromArgb(alpha, color.R, color.G, color.B);

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref uint value, int size);

    [DllImport("comctl32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowSubclass(IntPtr hwnd, WindowProcedure callback, nuint id, nuint data);

    [DllImport("comctl32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RemoveWindowSubclass(IntPtr hwnd, WindowProcedure callback, nuint id);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hwnd, IntPtr insertAfter, int x, int y, int width, int height, uint flags);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hwnd, int command);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsIconic(IntPtr hwnd);

    private void RestoreMainWindowIfMinimized()
    {
        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
        if (hwnd != IntPtr.Zero && IsIconic(hwnd)) ShowWindow(hwnd, 9); // SW_RESTORE
    }

    private const uint SwpNoZOrder = 0x0004;
    private const uint SwpNoActivate = 0x0010;
    private const uint SwpFrameChanged = 0x0020;
    private const uint MonitorInfofPrimary = 1;
    private const int SwShownormal = 1;

    [DllImport("comctl32.dll")]
    private static extern IntPtr DefSubclassProc(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hwnd, out NativeRect rect);

    [DllImport("user32.dll")]
    private static extern bool GetClientRect(IntPtr hwnd, out NativeRect rect);

    [DllImport("user32.dll")]
    private static extern bool EnumDisplayMonitors(
        IntPtr hdc,
        IntPtr clip,
        MonitorEnumProcedure callback,
        IntPtr data);

    [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW", CharSet = CharSet.Unicode)]
    private static extern bool GetMonitorInfo(IntPtr monitor, ref NativeMonitorInfo info);

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(IntPtr hwnd);

    private delegate IntPtr WindowProcedure(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam, nuint subclassId, nuint referenceData);

    private delegate bool MonitorEnumProcedure(IntPtr monitor, IntPtr hdc, IntPtr monitorRect, IntPtr data);

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeMonitorInfo
    {
        public int Size;
        public NativeRect Monitor;
        public NativeRect WorkArea;
        public uint Flags;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
        public NativeRect(int left, int top, int right, int bottom) => (Left, Top, Right, Bottom) = (left, top, right, bottom);
        public int Width => Right - Left;
        public int Height => Bottom - Top;
    }

    private void ToggleFitToWorkArea()
    {
        if (!fittedToWorkArea)
        {
            restoredClientSize = WindowSizePersistence.FromPixels(AppWindow.ClientSize, GetWindowDpi());
            restoredPosition = AppWindow.Position;
            ResizeToWorkArea(1);
            fittedToWorkArea = true;
            return;
        }

        AppWindow.Move(restoredPosition);
        AppWindow.ResizeClient(WindowSizePersistence.ToPixels(restoredClientSize, GetWindowDpi()));
        NormalizeClientAspect();
        fittedToWorkArea = false;
    }

}
