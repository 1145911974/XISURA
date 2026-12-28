using Jiaolong_ControlCenter.Services;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Errors;
using Jiaolong.Contracts.Models;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml.Input;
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
    private readonly HomeControlSession homeSession = new(manageClientSession: true, autoSelfHeal: true);
    private bool sessionRecoveryCompleted;
    private readonly KeyboardIndicatorService keyboardIndicators = new();
    private readonly WindowsKeyLockController windowsKeyLock = new();
    private readonly WindowsAudioMuteController audioMute = new();
    private readonly WindowsKeepAwakeController keepAwake = new();
    private KeyboardLightingPlan? rememberedNonZeroLighting;
    private int localShortcutPollCounter;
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
    private IReadOnlyList<HardwareSnapshot> latestTelemetryHistory = [];
    private DateTimeOffset lastHistoryRequestUtc = DateTimeOffset.MinValue;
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
    private DispatcherQueueTimer? trayMemoryTrimTimer;
    private TrayQuickConsoleWindow? trayQuickConsole;
    private TrayContextMenuWindow? trayContextMenu;
    private OsdOverlayWindow? osdOverlay;
    private bool isMainWindowVisible = true;
    private bool isTrayConsoleVisible;
    private readonly Dictionary<QuickSettingKind, bool?> lastPolledLocalStates = new();
    private bool allowClose;
    private bool exitPending;
    private Task? shutdownTask;
    private bool? lastRefreshRateAcState;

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
        PageWorkspace.TrayThemeChanged += OnSettingsTrayThemeChanged;
        PageWorkspace.PowerModeChanged += _ => trayQuickConsole?.RefreshPowerModeLabel();
        PageWorkspace.SetAutomaticPresetReader(presetCatalog.ReadAutomaticServicePresetsAsync);
        PageWorkspace.StrongCoolingRequested += OnStrongCoolingChanged;
        PageWorkspace.LidLogoRequested += enabled => OnQuickSettingChanged(QuickSettingKind.LidLogo, enabled);
        PageWorkspace.RememberWindowSizeChanged += OnRememberWindowSizeChanged;
        PageWorkspace.QuickMenuEditorRequested += Sidebar.OpenQuickMenuEditor;
        PerformanceWorkspaceV2Preview.ReducedMotion = reduceMotion;
        GpuWorkspaceV2.ReducedMotion = reduceMotion;
        PageWorkspace.SetReducedMotion(reduceMotion);
        StatusIsland.ReducedMotion = reduceMotion;
        StatusIslandHub.MessagePublished += OnStatusIslandMessage;
        StatusIslandHub.DismissRequested += OnStatusIslandDismissRequested;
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
        homeSession.TelemetryHistoryHydrated += OnTelemetryHistoryHydrated;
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
        UpdateForegroundVisibility(false);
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
        if (AppWindow.IsVisible)
            StartKeyboardStatePolling();
        homeSessionTask = StartHomeSessionAsync();
    }

    public void EnsureVisible()
    {
        AppWindow.Show();
        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
        if (hwnd != IntPtr.Zero) ShowWindow(hwnd, SwShownormal);
        Activate();
        UpdateForegroundVisibility(true);
        ModeAmbientBackdrop.RestoreOffscreenSurfaces();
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
        AppWindow.Changed += OnAppWindowChanged;
        WindowRootGrid.PreviewKeyDown += OnWindowPreviewKeyDown;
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
        AppWindow.Changed -= OnAppWindowChanged;
        WindowRootGrid.PreviewKeyDown -= OnWindowPreviewKeyDown;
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
            if (!isDeactivated) ModeAmbientBackdrop.RestoreOffscreenSurfaces();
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
        if (message == 0x0011) // WM_QUERYENDSESSION: never block Windows shutdown/reboot
            return new IntPtr(1);
        if (message == 0x0016 && wParam != IntPtr.Zero) // WM_ENDSESSION: best-effort fast clean close
        {
            try
            {
                _ = Task.Run(async () =>
                {
                    try { await presetCatalog.FlushAsync(); } catch { }
                    using var deadline = new CancellationTokenSource(TimeSpan.FromMilliseconds(2200));
                    try { await homeSession.EndControlSessionAsync(deadline.Token, keepChanges: true); } catch { }
                }).Wait(TimeSpan.FromMilliseconds(2500));
            }
            catch { }
            return IntPtr.Zero;
        }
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
        await Jiaolong_ControlCenter.Services.AsyncUiGuard.RunAsync(async () =>
        {
            await ShutdownSessionAsync();
        }, "PrototypeWindow.OnWindowClosed", null);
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
        homeSession.TelemetryHistoryHydrated -= OnTelemetryHistoryHydrated;
        try
        {
            AppRuntimeLog.Write($"[{DateTime.Now:O}] Shutdown started; process={Environment.ProcessId}\n");
        }
        catch { }
        DetachChromeHandlers();
        tray.Dispose();
        runtimeWindowIcon.Dispose();
        keepAwake.Release();
        StopModeColorTransition();
        keyboardStateTimer?.Stop();
        connectionAvailabilityTimer?.Stop();
        trayMemoryTrimTimer?.Stop();
        connectionAvailabilityTimer = null;
        lifetimeCancellation.Cancel();
        homeSession.RestoreWarning -= OnRestoreWarning;
        homeSession.PreviousRestorationWarning -= OnPreviousRestorationWarning;
        homeSession.NotificationRequested -= OnHardwareOperationNotification;
        StatusIslandHub.MessagePublished -= OnStatusIslandMessage;
        StatusIslandHub.DismissRequested -= OnStatusIslandDismissRequested;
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

    private void OnStatusIslandMessage(StatusIslandMessage message)
    {
        if (DispatcherQueue.HasThreadAccess)
            StatusIsland.Show(message.Text, message.Tone, message.AutoHide, message.Duration, message.ActionLabel, message.Action);
        else
            DispatcherQueue.TryEnqueue(() => StatusIsland.Show(message.Text, message.Tone, message.AutoHide, message.Duration, message.ActionLabel, message.Action));
    }

    private void OnStatusIslandDismissRequested()
    {
        if (DispatcherQueue.HasThreadAccess)
            StatusIsland.Hide();
        else
            DispatcherQueue.TryEnqueue(() => StatusIsland.Hide());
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
            UpdateForegroundVisibility(false);
        });
    }

    private void OnAppWindowChanged(AppWindow sender, AppWindowChangedEventArgs args)
    {
        if (allowClose) return;
        if (args.DidPresenterChange || args.DidVisibilityChange)
        {
            bool visible = sender.IsVisible &&
                sender.Presenter is not OverlappedPresenter { State: OverlappedPresenterState.Minimized };
            UpdateForegroundVisibility(visible);
            QueueBackdropActivityRefresh();
        }
    }

    private void UpdateForegroundVisibility(bool visible)
    {
        isMainWindowVisible = visible;
        SyncEffectiveForegroundVisibility();
    }

    internal static bool ComputeEffectiveForegroundVisibility(bool mainWindowVisible, bool trayConsoleVisible) =>
        mainWindowVisible || trayConsoleVisible;

    private void SyncEffectiveForegroundVisibility()
    {
        bool effectiveVisible = ComputeEffectiveForegroundVisibility(isMainWindowVisible, isTrayConsoleVisible);
        homeSession.SetForegroundVisible(effectiveVisible);
        if (effectiveVisible)
        {
            trayMemoryTrimTimer?.Stop();
            ModeAmbientBackdrop.RestoreOffscreenSurfaces();
            if (keyboardStateTimer is null && serviceConnectionStarted)
                StartKeyboardStatePolling();
            else
                keyboardStateTimer?.Start();
            connectionAvailabilityTimer?.Start();
            ApplyKeyboardIndicatorStates(forceNotify: true);
            if (isMainWindowVisible) RequestTelemetryHistoryIfNeeded();
        }
        else
        {
            keyboardStateTimer?.Stop();
            connectionAvailabilityTimer?.Stop();
            ScheduleTrayMemoryTrim();
        }
        RefreshLocalShortcutStates();
    }

    private void ScheduleTrayMemoryTrim()
    {
        if (allowClose || exitPending) return;
        if (trayMemoryTrimTimer is null)
        {
            trayMemoryTrimTimer = DispatcherQueue.CreateTimer();
            trayMemoryTrimTimer.Interval = TimeSpan.FromSeconds(4);
            trayMemoryTrimTimer.IsRepeating = false;
            trayMemoryTrimTimer.Tick += (_, _) =>
            {
                if (allowClose || exitPending || isMainWindowVisible || isTrayConsoleVisible) return;
                ModeAmbientBackdrop.ReleaseOffscreenSurfaces();
                _ = Task.Run(() =>
                {
                    try
                    {
                        System.Runtime.GCSettings.LargeObjectHeapCompactionMode = System.Runtime.GCLargeObjectHeapCompactionMode.CompactOnce;
                        GC.Collect(2, GCCollectionMode.Optimized, blocking: false, compacting: true);
                        const nint trimWorkingSet = -1;
                        SetProcessWorkingSetSizeEx(GetCurrentProcess(), trimWorkingSet, trimWorkingSet, 0);
                    }
                    catch { }
                });
            };
        }
        trayMemoryTrimTimer.Stop();
        trayMemoryTrimTimer.Start();
    }

    private void RequestTelemetryHistoryIfNeeded()
    {
        if (allowClose || !serviceConnectionStarted) return;
        if (DateTimeOffset.UtcNow - lastHistoryRequestUtc < TimeSpan.FromSeconds(1.5)) return;
        lastHistoryRequestUtc = DateTimeOffset.UtcNow;
        _ = homeSession.HydrateTelemetryHistoryAsync(60, lifetimeCancellation.Token);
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
        UpdateForegroundVisibility(true);
        ModeAmbientBackdrop.RestoreOffscreenSurfaces();
        homeSession.RequestImmediateRefresh();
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
            RefreshLocalShortcutStates();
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
            (setting, enabled) => OnQuickSettingChanged(setting, enabled),
            OnQuickActionRequested);
        window.ReducedMotion = motion.Translation <= 0;
        window.ConfigureSelection(
            key => { if (!allowClose) customActivationTask = ApplyPerformancePresetAsync(key); },
            RememberedPerformancePreset, TrayPresetInfo, OnTrayStrategyRequested, ShowMainPage, ManagePerformancePresets);
        window.ApplyTheme(userPreferences.TrayTheme);
        window.ApplyQuickMenuLayout(userPreferences.ResolveTrayQuickMenuLayout());
        window.ThemeChanged += OnTrayThemeChanged;
        window.RefreshRateChanged += hz =>
        {
            PageWorkspace.RefreshDisplayRefreshRateSettings();
            RefreshRefreshRateShortcutState();
            ShowOsd($"刷新率 · {hz} Hz", "屏幕刷新率已切换");
        };
        window.PowerModeChanged += mode =>
        {
            PageWorkspace.RefreshPowerModeSettings();
            ShowOsd($"Windows 电源模式 · {WindowsPowerModeService.DisplayName(mode)}", "电源模式已切换");
        };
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
        window.ApplyQuickSettingState(QuickSettingKind.AdaptiveMode, adaptiveModeEnabled);
        window.ApplyQuickSettingState(QuickSettingKind.SystemMute, audioMute.ReadMute(false));
        window.ApplyQuickSettingState(QuickSettingKind.MicrophoneMute, audioMute.ReadMute(true));
        window.ApplyQuickSettingState(QuickSettingKind.KeepAwake, keepAwake.IsEnabled);
        window.ApplyQuickSettingState(QuickSettingKind.AlwaysOnTop, (AppWindow.Presenter as OverlappedPresenter)?.IsAlwaysOnTop ?? false);
        var refreshRates = DisplayRefreshRateService.ReadSupportedRefreshRates();
        if (refreshRates.Count >= 2 && DisplayRefreshRateService.ReadCurrentRefreshRate() is int currentHz)
            window.ApplyQuickSettingState(QuickSettingKind.RefreshRate, currentHz > refreshRates.Min());
        window.ConsoleVisibilityChanged += visible =>
        {
            isTrayConsoleVisible = visible;
            SyncEffectiveForegroundVisibility();
        };
        window.Closed += OnTrayQuickConsoleClosed;
        return window;
    }

    private void OnTrayQuickConsoleClosed(object sender, WindowEventArgs args)
    {
        if (sender is not TrayQuickConsoleWindow window) return;
        window.Closed -= OnTrayQuickConsoleClosed;
        if (ReferenceEquals(trayQuickConsole, window))
        {
            trayQuickConsole = null;
            isTrayConsoleVisible = false;
            SyncEffectiveForegroundVisibility();
        }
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
            using var exitDeadline = new CancellationTokenSource(TimeSpan.FromSeconds(4));
            var restored = await ClientSessionExitRecovery.RunAsync(
                !keepChanges && turboBranch is not null ? () => turboBranch.ReleaseAsync(exitDeadline.Token) : null,
                () => homeSession.EndControlSessionAsync(exitDeadline.Token, keepChanges),
                error => AppRuntimeLog.Write($"Turbo branch exit release unconfirmed; continuing session recovery: {error}"));
            if (!ClientSessionExitRecovery.CanCloseGui(restored) && !keepChanges)
            {
                using var keepDeadline = new CancellationTokenSource(TimeSpan.FromSeconds(3));
                try
                {
                    restored = await homeSession.EndControlSessionAsync(keepDeadline.Token, keepChanges: true);
                }
                catch (Exception keepError)
                {
                    AppRuntimeLog.Write($"Exit keepChanges fallback failed: {keepError.Message}\n");
                }
            }
            if (!ClientSessionExitRecovery.CanCloseGui(restored))
                AppRuntimeLog.Write($"Exit closing GUI despite unconfirmed session end: state={restored?.State}, error={restored?.Error?.Code}\n");
            sessionRecoveryCompleted = true;
        }
        catch (Exception error)
        {
            AppRuntimeLog.Write($"Session exit recovery failed; allowing GUI to close cleanly: {error}\n");
            sessionRecoveryCompleted = true;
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
        homeSession.TelemetryHistoryHydrated -= OnTelemetryHistoryHydrated;
        keyboardStateTimer?.Stop();
        connectionAvailabilityTimer?.Stop();
        trayMemoryTrimTimer?.Stop();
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
            osdOverlay?.CloseForExit();
            osdOverlay = null;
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
        keyboardStateTimer.Interval = TimeSpan.FromMilliseconds(500);
        keyboardStateTimer.Tick += (_, _) =>
        {
            ApplyKeyboardIndicatorStates(forceNotify: false);
            if (++localShortcutPollCounter >= 6)
            {
                localShortcutPollCounter = 0;
                PollAudioMuteState(QuickSettingKind.SystemMute, capture: false);
                PollAudioMuteState(QuickSettingKind.MicrophoneMute, capture: true);
            }
        };
        keyboardStateTimer.Start();
        ApplyKeyboardIndicatorStates(forceNotify: true);
    }

    private void PollAudioMuteState(QuickSettingKind setting, bool capture)
    {
        bool? current = audioMute.ReadMute(capture);
        if (lastPolledLocalStates.TryGetValue(setting, out var previous) && previous == current)
            return;
        lastPolledLocalStates[setting] = current;
        ApplyLocalQuickSettingState(setting, current);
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

    private void ApplyKeyboardIndicatorStates(bool forceNotify = false)
    {
        ApplyKeyboardIndicatorState(QuickSettingKind.NumLock, forceNotify);
        ApplyKeyboardIndicatorState(QuickSettingKind.CapsLock, forceNotify);
    }

    private void ApplyKeyboardIndicatorState(QuickSettingKind setting, bool forceNotify = false)
    {
        var enabled = keyboardIndicators.Read(setting);
        if (pendingQuickSettings.ShouldPreserve(setting, enabled)) return;
        pendingQuickSettings.TryConfirm(setting, enabled);
        trayQuickConsole?.SetQuickSettingBusy(setting, false);
        if (!forceNotify && lastPolledLocalStates.TryGetValue(setting, out var previous) && previous == enabled)
            return;
        lastPolledLocalStates[setting] = enabled;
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

    private void ApplyPowerRefreshRatePolicyIfNeeded(bool? acPower)
    {
        if (acPower is not bool onAc || lastRefreshRateAcState == onAc)
            return;

        lastRefreshRateAcState = onAc;
        if (!preferences.Load().AutoSwitchRefreshRateOnPowerChange)
            return;

        _ = Task.Run(() =>
        {
            var rates = DisplayRefreshRateService.ReadSupportedRefreshRates();
            if (DisplayRefreshRateService.SelectPowerRefreshRate(rates, onAc) is int target &&
                DisplayRefreshRateService.TrySetRefreshRate(target, out _))
            {
                DispatcherQueue.TryEnqueue(() =>
                {
                    PageWorkspace.RefreshDisplayRefreshRateSettings();
                    trayQuickConsole?.RefreshDisplayRefreshRateLabel();
                    RefreshRefreshRateShortcutState();
                    ShowOsd($"刷新率 · {target} Hz", onAc ? "电源已接入 · 已切换高刷" : "电池供电 · 已切换节能刷新率");
                });
            }
        });
    }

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

    private void OnTelemetryHistoryHydrated(IReadOnlyList<HardwareSnapshot> history) =>
        DispatcherQueue.TryEnqueue(() =>
        {
            if (allowClose || history.Count == 0) return;
            latestTelemetryHistory = history;
            ApplyPageTelemetryHistory(history, activePage);
        });

    private void ApplyPageTelemetryHistory(IReadOnlyList<HardwareSnapshot> history, string page)
    {
        if (history.Count == 0) return;
        switch (page)
        {
            case "Home":
                HomeMonitorGrid.HydrateTelemetryHistory(history);
                break;
            case "Performance":
            case "PerformanceV2":
            case "PerformanceV2Preset":
            case "PerformanceV2Advanced":
                PerformanceWorkspaceV2Preview.HydrateTelemetryHistory(history);
                break;
            case "Gpu":
            case "GpuAdvanced":
                GpuWorkspaceV2.HydrateTelemetryHistory(history);
                break;
        }
    }

    private void OnHomeTelemetryUpdated(HardwareSnapshot snapshot) =>
        DispatcherQueue.TryEnqueue(() =>
        {
            try
            {
                if (allowClose) return;
                latestTelemetry = snapshot;
                ApplyPowerRefreshRatePolicyIfNeeded(snapshot.AcPowerConnected);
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
            case "Fan":
            case "Automation":
                PageWorkspace.ApplyTelemetry(snapshot);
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
        ApplyPowerRefreshRatePolicyIfNeeded(telemetry?.AcPowerConnected ?? snapshot.Capabilities.IsOnAcPower);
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
            ApplySharedQuickSettingState(QuickSettingKind.AdaptiveMode, adaptiveModeEnabled, available);
        }
        if (snapshot.Controls.KeyboardLighting is { } currentLighting)
        {
            if (currentLighting.BrightnessLevel > 0)
                rememberedNonZeroLighting = currentLighting;
            if (ShouldApplyQuickSettingState(QuickSettingKind.KeyboardBacklight, currentLighting.BrightnessLevel > 0))
                ApplySharedQuickSettingState(QuickSettingKind.KeyboardBacklight, currentLighting.BrightnessLevel > 0, HasCapability(snapshot, "keyboardLighting"));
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

    private static string CapabilityKey(QuickSettingKind setting) => setting switch
    {
        QuickSettingKind.StrongCooling => "strongCooling",
        QuickSettingKind.AdaptiveMode => "performanceMode",
        QuickSettingKind.KeyboardBacklight => "keyboardLighting",
        _ => $"quickSetting:{ToLowerCamel(setting.ToString())}"
    };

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

    private void OnWindowPreviewKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (allowClose || WindowRootGrid.XamlRoot is not { } root) return;
        if (IsTextInputFocused(root)) return;

        bool ctrl = InputKeyboardSource.GetKeyStateForCurrentThread(Windows.System.VirtualKey.Control).HasFlag(Windows.UI.Core.CoreVirtualKeyStates.Down);
        bool alt = InputKeyboardSource.GetKeyStateForCurrentThread(Windows.System.VirtualKey.Menu).HasFlag(Windows.UI.Core.CoreVirtualKeyStates.Down);
        bool shift = InputKeyboardSource.GetKeyStateForCurrentThread(Windows.System.VirtualKey.Shift).HasFlag(Windows.UI.Core.CoreVirtualKeyStates.Down);

        if (PrototypeKeyboardShortcuts.ResolveNavigationPage(e.Key, ctrl, alt, shift) is { } targetPage)
        {
            OnNavigationRequested(this, targetPage);
            e.Handled = true;
            return;
        }

        if (PrototypeKeyboardShortcuts.IsRefreshShortcut(e.Key, ctrl, alt, shift))
        {
            homeSession.RequestImmediateRefresh();
            RefreshLocalShortcutStates();
            if (activePage == "Settings")
            {
                PageWorkspace.RefreshDisplayRefreshRateSettings();
                _ = PageWorkspace.RefreshBatteryHealthAsync(force: true);
            }
            StatusIslandHub.Show("已刷新实时硬件状态", StatusIslandTone.Info, autoHide: true);
            e.Handled = true;
        }
    }

    private static bool IsTextInputFocused(XamlRoot root)
    {
        var focused = FocusManager.GetFocusedElement(root);
        if (focused is TextBox or PasswordBox or RichEditBox or NumberBox) return true;
        for (var node = focused as DependencyObject; node is not null; node = VisualTreeHelper.GetParent(node))
        {
            if (node is TextBox or PasswordBox or RichEditBox or NumberBox) return true;
        }
        return false;
    }

    private async void OnNavigationRequested(object? sender, string destination)
    {
        if (presetCatalog.HasPendingSaves)
        {
            try { await presetCatalog.FlushAsync(lifetimeCancellation.Token); }
            catch (Exception error)
            { AppRuntimeLog.Write($"Preset flush: {error}"); homeSession.ReportOperationFailure("预设未能保存，请重试"); return; }
        }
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
            foreach (var element in incoming)
            {
                MotionSpringHelper.SnapTranslation(element, Vector3.Zero);
                MotionSpringHelper.SnapScale(element, Vector3.One);
            }
            activePage = destination;
            if (latestTelemetryHistory.Count > 0) ApplyPageTelemetryHistory(latestTelemetryHistory, destination);
            if (latestTelemetry is { } telemetry) ApplyPageTelemetry(telemetry, destination);
            RequestTelemetryHistoryIfNeeded();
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

    private static int PageOrderIndex(string page) => page switch
    {
        "Home" => 0,
        "Performance" or "PerformanceV2" or "PerformanceV2Preset" or "PerformanceV2Advanced" => 1,
        "Gpu" or "GpuAdvanced" => 2,
        "Fan" => 3,
        "Lighting" => 4,
        "Automation" => 5,
        _ => 6
    };

    private void BeginPageExitTransition(
        IReadOnlyList<FrameworkElement> outgoing,
        IReadOnlyList<FrameworkElement> incoming,
        string destination,
        PrototypePageTransitionPlan plan)
    {
        int dir = Math.Sign(PageOrderIndex(destination) - PageOrderIndex(activePage));
        var exitDuration = TimeSpan.FromMilliseconds(Math.Min(55, plan.ExitDuration.TotalMilliseconds));
        var storyboard = new Storyboard();
        foreach (var element in outgoing)
        {
            AddPageAnimation(storyboard, element, opacity: 0, duration: exitDuration);
            if (dir != 0)
            {
                MotionSpringHelper.AnimateTranslation(element, new Vector3(0f, -dir * 12f, 0f), MotionSpringPreset.Snappy, reducedMotion: false);
                MotionSpringHelper.AnimateScale(element, new Vector3(0.992f, 0.992f, 1f), MotionSpringPreset.Snappy, reducedMotion: false);
            }
        }

        pageTransitionStoryboard = storyboard;
        storyboard.Completed += (_, _) =>
        {
            if (!ReferenceEquals(pageTransitionStoryboard, storyboard)) return;
            foreach (var element in outgoing)
            {
                MotionSpringHelper.SnapTranslation(element, Vector3.Zero);
                MotionSpringHelper.SnapScale(element, Vector3.One);
            }
            BeginPageEnterTransition(outgoing, incoming, destination, plan, dir);
        };
        storyboard.Begin();
    }

    private void BeginPageEnterTransition(
        IReadOnlyList<FrameworkElement> outgoing,
        IReadOnlyList<FrameworkElement> incoming,
        string destination,
        PrototypePageTransitionPlan plan,
        int dir = 0)
    {
        ShowPageContent(destination);
        SetPageLayer(outgoing, visible: false, hitTestVisible: false);
        SetPageLayer(incoming, visible: true, opacity: 0, hitTestVisible: false);
        if (latestTelemetryHistory.Count > 0) ApplyPageTelemetryHistory(latestTelemetryHistory, destination);
        if (latestTelemetry is { } preTelemetry) ApplyPageTelemetry(preTelemetry, destination);
        RequestTelemetryHistoryIfNeeded();

        var storyboard = new Storyboard();
        foreach (var element in incoming)
        {
            if (dir != 0)
            {
                MotionSpringHelper.SnapTranslation(element, new Vector3(0f, dir * 18f, 0f));
                MotionSpringHelper.AnimateTranslation(element, Vector3.Zero, MotionSpringPreset.Smooth, reducedMotion: false);
                MotionSpringHelper.AnimateScaleFrom(element, new Vector3(0.988f, 0.988f, 1f), Vector3.One, MotionSpringPreset.Smooth, reducedMotion: false);
            }
            AddPageAnimation(storyboard, element, opacity: 1, duration: TimeSpan.FromMilliseconds(Math.Min(155, plan.EnterDuration.TotalMilliseconds)));
        }

        pageTransitionStoryboard = storyboard;
        storyboard.Completed += (_, _) =>
        {
            if (!ReferenceEquals(pageTransitionStoryboard, storyboard)) return;
            SetPageLayer(incoming, visible: true, opacity: 1, hitTestVisible: true);
            foreach (var element in incoming)
            {
                MotionSpringHelper.SnapTranslation(element, Vector3.Zero);
                MotionSpringHelper.SnapScale(element, Vector3.One);
            }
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
            MotionSpringHelper.SnapTranslation(element, Vector3.Zero);
            MotionSpringHelper.SnapScale(element, Vector3.One);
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
        await Jiaolong_ControlCenter.Services.AsyncUiGuard.RunAsync(async () =>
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
            bool appliedStarted = false;
            try
            {
                PreviewModeVisuals(logical);
                HomeModeBar.IsCommandPending = true;
                trayQuickConsole?.SetModeBusy(true);
                modeCommandTask = ApplyCatalogModeAsync(logical, revision);
                appliedStarted = true;
                await modeCommandTask;
            }
            finally
            {
                if ((!appliedStarted || !isModeCommandPending) && revision == manualModeRevision)
                {
                    HomeModeBar.IsCommandPending = false;
                    trayQuickConsole?.SetModeBusy(false);
                    RestoreConfirmedModeVisuals();
                }
            }
        }, "PrototypeWindow.OnModeRequested", "切换性能模式时发生异常，请重试或查看诊断日志。");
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
            bool confirmed = result.ExecutionState is { NativeModeApplyState: Jiaolong.Contracts.Models.ApplyState.Confirmed } &&
                result.VerifiedPerformanceMode == native;
            if (confirmed || IsNativeModeAcknowledged(result, native))
            {
                var execution = result.ExecutionState;
                state.Mode = PrototypeModeCommandCoordinator.Map(AdaptiveTargetMap.PerformanceModeFor(PresetKey.Create(logical, 2)));
                appliedMode.Confirm(state.Mode);
                if (logical is ControlModeId.Custom1 or ControlModeId.Custom2 or ControlModeId.Custom3)
                {
                    customProfile = $"Profile{(int)logical - (int)ControlModeId.Custom1 + 1}";
                    HomeModeBar.SetConfirmedCustomProfile(customProfile);
                }
                var cpu = execution?.Pages.FirstOrDefault(p => p.Page == ControlPageId.Performance);
                PublishConfirmedMode(logical, cpu?.State == Jiaolong.Contracts.Models.ApplyState.Confirmed ? cpu.Key : null, true);
                if (explicitPreset is { } pendingPreset && cpu?.State != Jiaolong.Contracts.Models.ApplyState.Confirmed)
                    PerformanceWorkspaceV2Preview.SetSubmittedPreset(pendingPreset);
                RequestModeVisuals(state.Mode, true, logical is ControlModeId.Custom1 or ControlModeId.Custom2 or ControlModeId.Custom3 ? customProfile : null);
                var followNote = FormatModePageFollowStatus(execution);
                trayQuickConsole?.ShowStatus(followNote ?? "");
                ShowOsd($"性能模式 · {OsdModeLabel(logical)}", followNote ?? "已切换并生效", logical, suppressInAppIsland: true);
            }
            else
            {
                confirmedModeHold = null;
                if (explicitPreset is { } submitted) PerformanceWorkspaceV2Preview.SetSubmittedPreset(submitted);
                trayQuickConsole?.ShowStatus(result.Error is null ? "已提交，实际生效未确认" : "模式切换未完成，已保留确认状态");
            }
            return result.State == Jiaolong.Contracts.Commands.CommandState.Applied && result.Error is null;
        }
        catch (OperationCanceledException) { return false; }
        catch (Exception error)
        {
            confirmedModeHold = null;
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
        if (plan.Target.Mode == PrototypePerformanceMode.Custom && plan.Target.CustomProfile is { } targetProfile)
            HomeModeBar.SetConfirmedCustomProfile(targetProfile);
        HomeModeBar.ApplyMode(plan.Target.Theme, plan.ShouldAnimateVisuals, motion, motionProfile.CardDuration);
        ModeAmbientBackdrop.SetTurboTier(
            plan.Target.Mode == PrototypePerformanceMode.Turbo,
            turboTier,
            plan.ShouldAnimateVisuals && motion.Translation > 0 ? TimeSpan.FromMilliseconds(220) : TimeSpan.Zero);
        Hero.ApplyMode(plan.Target.Theme, turboTier, plan.Target.CustomProfile, plan.ShouldAnimateVisuals ? motion.Mode : TimeSpan.Zero);
        HomeMonitorGrid.ApplyTemperatureWall(plan.Target.Theme.TemperatureWallC);
        StartModeColorTransition(plan);
    }

    private double lastModeColorSampleMs = -1000;

    private void StartModeColorTransition(ModeTransitionPlan plan)
    {
        StopModeColorTransition();
        lastModeColorSampleMs = -1000;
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
        double elapsedMs = modeColorClock.Elapsed.TotalMilliseconds;
        var progress = Math.Clamp(elapsedMs / modeColorDuration.TotalMilliseconds, 0, 1);
        if (progress < 1 && (elapsedMs - lastModeColorSampleMs) < 33.0) return;
        lastModeColorSampleMs = elapsedMs;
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
        customProfile = profile;
        HomeModeBar.SetConfirmedCustomProfile(profile);
        var key = RememberedPerformancePreset(mode.Value);
        PresetKey? readyPreset = key is { } k && (k.Slot != 2 || homeSession.SchedulingBaseline is not null) ? k : null;
        int revision = ++manualModeRevision;
        PreviewModeVisuals(mode.Value);
        HomeModeBar.IsCommandPending = true;
        trayQuickConsole?.SetModeBusy(true);
        customActivationTask = ApplyCatalogModeAsync(mode.Value, revision, readyPreset);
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

    private void OnHardwareOperationNotification(string message)
    {
        var notificationRevision = manualModeRevision;
        DispatcherQueue.TryEnqueue(() =>
        {
            if (allowClose || string.IsNullOrWhiteSpace(message) || notificationRevision != manualModeRevision) return;
            StatusIslandHub.Show(message, StatusIslandTone.Error, autoHide: true);
            if (trayQuickConsole is { } popup && popup.AppWindow.IsVisible)
                popup.ShowStatus(message);
        });
    }

    private void OnRestoreWarning(string message) => DispatcherQueue.TryEnqueue(() =>
    {
        if (allowClose || lifetimeCancellation.IsCancellationRequested || string.IsNullOrWhiteSpace(message)) return;
        StatusIslandHub.Show(message, StatusIslandTone.Warning, autoHide: true);
    });

    private void OnPreviousRestorationWarning(string message) => DispatcherQueue.TryEnqueue(() =>
    {
        if (allowClose || lifetimeCancellation.IsCancellationRequested || string.IsNullOrWhiteSpace(message)) return;
        StatusIslandHub.Show(message, StatusIslandTone.Warning, autoHide: true);
    });

    private void ShowQuickActionFeedback(string message, StatusIslandTone tone = StatusIslandTone.Warning)
    {
        trayQuickConsole?.ShowStatus(message);
        if (!allowClose && !exitPending && isMainWindowVisible && !string.IsNullOrWhiteSpace(message))
            StatusIslandHub.Show(message, tone, autoHide: true);
    }

    private void OnStrongCoolingChanged(bool enabled)
    {
        if (trayFanCommandPending)
        {
            ShowQuickActionFeedback("正在调整风扇，请稍后切换强冷");
            if (homeSession.State is { } state) ApplyHomeState(state);
            return;
        }
        var requestVersion = pendingQuickSettings.Set(QuickSettingKind.StrongCooling, enabled);
        trayQuickConsole?.SetQuickSettingBusy(QuickSettingKind.StrongCooling, true);
        strongCoolingCommandTask = strongCoolingCommands.RequestAsync(enabled, lifetimeCancellation.Token);
        _ = ObserveStrongCoolingCommandAsync(strongCoolingCommandTask, requestVersion, enabled);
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
            if (windowsKeyLock.IsEnabled == enabled)
            {
                trayQuickConsole?.ShowStatus("");
                ShowOsd(enabled ? "Win 键锁 · 已开启" : "Win 键锁 · 已关闭", "游戏防误触已更新");
            }
            else
            {
                ShowQuickActionFeedback("Win 键未应用，已保留原状态");
            }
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

        if (setting == QuickSettingKind.RefreshRate)
        {
            var rates = DisplayRefreshRateService.ReadSupportedRefreshRates();
            if (rates.Count < 2)
            {
                ApplyLocalQuickSettingState(QuickSettingKind.RefreshRate, false, available: false);
                ShowQuickActionFeedback("当前显示器仅支持单一刷新率");
                return;
            }
            int target = enabled ? rates.Max() : rates.Min();
            if (DisplayRefreshRateService.TrySetRefreshRate(target, out string? error))
            {
                PageWorkspace.RefreshDisplayRefreshRateSettings();
                trayQuickConsole?.RefreshDisplayRefreshRateLabel();
                ApplyLocalQuickSettingState(QuickSettingKind.RefreshRate, target > rates.Min());
                ShowOsd($"刷新率 · {target} Hz", "屏幕刷新率已切换");
            }
            else
            {
                RefreshRefreshRateShortcutState();
                ShowQuickActionFeedback(error ?? "刷新率切换失败");
            }
            return;
        }

        if (setting == QuickSettingKind.AdaptiveMode)
        {
            OnAdaptiveModeChanged(enabled);
            return;
        }

        if (setting == QuickSettingKind.KeyboardBacklight)
        {
            if (pendingQuickSettings.ShouldPreserve(setting, null)) return;
            var requestVersion = pendingQuickSettings.Set(setting, enabled);
            trayQuickConsole?.SetQuickSettingBusy(setting, true);
            _ = ApplyKeyboardBacklightToggleAsync(enabled, requestVersion);
            return;
        }

        if (setting is QuickSettingKind.SystemMute or QuickSettingKind.MicrophoneMute)
        {
            bool capture = setting == QuickSettingKind.MicrophoneMute;
            if (!audioMute.TrySetMute(capture, enabled))
            {
                ApplyLocalQuickSettingState(setting, audioMute.ReadMute(capture), available: false);
                ShowQuickActionFeedback(capture ? "未找到默认麦克风设备" : "未找到默认扬声器设备");
                return;
            }
            bool actual = audioMute.ReadMute(capture) ?? enabled;
            ApplyLocalQuickSettingState(setting, actual);
            ShowOsd(capture ? (actual ? "麦克风 · 已闭麦" : "麦克风 · 已开启") : (actual ? "扬声器 · 已静音" : "扬声器 · 已取消静音"), "系统音频状态已更新");
            return;
        }

        if (setting == QuickSettingKind.KeepAwake)
        {
            if (!keepAwake.TrySetEnabled(enabled))
            {
                ApplyLocalQuickSettingState(setting, keepAwake.IsEnabled, available: false);
                ShowQuickActionFeedback("防休眠设置未成功");
                return;
            }
            ApplyLocalQuickSettingState(setting, keepAwake.IsEnabled);
            ShowOsd(keepAwake.IsEnabled ? "防休眠常亮 · 已开启" : "防休眠常亮 · 已关闭", keepAwake.IsEnabled ? "保持屏幕与系统唤醒中" : "已恢复系统默认电源休眠");
            return;
        }

        if (setting == QuickSettingKind.AlwaysOnTop)
        {
            if (AppWindow.Presenter is OverlappedPresenter presenter)
                presenter.IsAlwaysOnTop = enabled;
            bool actual = (AppWindow.Presenter as OverlappedPresenter)?.IsAlwaysOnTop ?? false;
            ApplyLocalQuickSettingState(setting, actual);
            ShowOsd(actual ? "窗口置顶 · 已开启" : "窗口置顶 · 已关闭", actual ? "主窗口将保持最前显示" : "已取消主窗口置顶");
            return;
        }

        if (pendingQuickSettings.ShouldPreserve(setting, null)) return;
        var version = pendingQuickSettings.Set(setting, enabled);
        trayQuickConsole?.SetQuickSettingBusy(setting, true);
        if (setting == QuickSettingKind.LidLogo)
            ApplySharedQuickSettingState(setting, enabled, available: false);
        _ = ApplyQuickSettingAsync(setting, enabled, version);
    }

    private void OnQuickActionRequested(QuickSettingKind setting)
    {
        switch (setting)
        {
            case QuickSettingKind.DisplayOff:
                displayPowerController.TryTurnOff();
                break;
            case QuickSettingKind.Screenshot:
                if (!WindowsSystemActions.TryOpenScreenshot())
                    StatusIslandHub.Show("无法启动系统截图工具", autoHide: true);
                break;
            case QuickSettingKind.LockScreen:
                _ = WindowsSystemActions.TryLockWorkStation();
                break;
        }
    }

    private void ApplyLocalQuickSettingState(QuickSettingKind setting, bool? enabled, bool available = true)
    {
        Sidebar.ApplyQuickSettingState(setting, enabled, available);
        trayQuickConsole?.ApplyQuickSettingState(setting, enabled);
    }

    private void RefreshLocalShortcutStates()
    {
        RefreshRefreshRateShortcutState();
        ApplyLocalQuickSettingState(QuickSettingKind.AdaptiveMode, adaptiveModeEnabled, homeSession.Status == HomeSessionStatus.Connected);
        bool? speakerMute = audioMute.ReadMute(false);
        bool? micMute = audioMute.ReadMute(true);
        lastPolledLocalStates[QuickSettingKind.SystemMute] = speakerMute;
        lastPolledLocalStates[QuickSettingKind.MicrophoneMute] = micMute;
        ApplyLocalQuickSettingState(QuickSettingKind.SystemMute, speakerMute);
        ApplyLocalQuickSettingState(QuickSettingKind.MicrophoneMute, micMute);
        ApplyLocalQuickSettingState(QuickSettingKind.KeepAwake, keepAwake.IsEnabled);
        ApplyLocalQuickSettingState(QuickSettingKind.AlwaysOnTop, (AppWindow.Presenter as OverlappedPresenter)?.IsAlwaysOnTop ?? false);
        ApplyLocalQuickSettingState(QuickSettingKind.WinKey, windowsKeyLock.IsEnabled);
    }

    private void RefreshRefreshRateShortcutState()
    {
        var rates = DisplayRefreshRateService.ReadSupportedRefreshRates();
        if (rates.Count < 2)
        {
            ApplyLocalQuickSettingState(QuickSettingKind.RefreshRate, false, available: false);
            return;
        }
        var current = DisplayRefreshRateService.ReadCurrentRefreshRate();
        ApplyLocalQuickSettingState(QuickSettingKind.RefreshRate, current is int hz && hz > rates.Min());
    }

    private async Task ApplyKeyboardBacklightToggleAsync(bool enabled, long requestVersion)
    {
        bool confirmed = false;
        try
        {
            var current = homeSession.State?.Controls.KeyboardLighting;
            if (current is not null && current.BrightnessLevel > 0)
                rememberedNonZeroLighting = current;

            KeyboardLightingPlan target;
            if (!enabled)
            {
                var basePlan = current ?? rememberedNonZeroLighting ?? new KeyboardLightingPlan("Fixed", 0)
                {
                    Red = 255,
                    Green = 255,
                    Blue = 255,
                    BrightnessLevel = 0,
                    LogoEnabled = true,
                    Speed = 1
                };
                target = basePlan with { Brightness = 0, BrightnessLevel = 0 };
            }
            else if (rememberedNonZeroLighting is { BrightnessLevel: > 0 } restored)
            {
                target = restored;
            }
            else if (current is { } cur)
            {
                bool hasColor = cur.Red > 0 || cur.Green > 0 || cur.Blue > 0;
                target = cur with
                {
                    Effect = string.Equals(cur.Effect, "Off", StringComparison.OrdinalIgnoreCase) ? "Fixed" : cur.Effect,
                    Brightness = 100,
                    BrightnessLevel = 3,
                    Red = hasColor ? cur.Red : (byte)255,
                    Green = hasColor ? cur.Green : (byte)255,
                    Blue = hasColor ? cur.Blue : (byte)255
                };
            }
            else
            {
                target = new KeyboardLightingPlan("Fixed", 100)
                {
                    Red = 255,
                    Green = 255,
                    Blue = 255,
                    BrightnessLevel = 3,
                    LogoEnabled = true,
                    Speed = 1
                };
            }

            var result = await homeSession.ExecuteAsync(new SetKeyboardLightingCommand(Guid.NewGuid(), target), lifetimeCancellation.Token);
            confirmed = result.State == CommandState.Applied && result.Error is null;
        }
        catch (OperationCanceledException) when (lifetimeCancellation.IsCancellationRequested) { }
        catch (Exception error) { AppRuntimeLog.Write($"[{DateTimeOffset.Now:O}] KeyboardBacklight toggle: {error}\n"); }
        finally
        {
            DispatcherQueue.TryEnqueue(() =>
            {
                if (!pendingQuickSettings.Clear(QuickSettingKind.KeyboardBacklight, requestVersion)) return;
                trayQuickConsole?.SetQuickSettingBusy(QuickSettingKind.KeyboardBacklight, false);
                var snapshot = homeSession.State;
                bool? actual = snapshot?.Controls.KeyboardLighting is { } light ? light.BrightnessLevel > 0 : null;
                ApplySharedQuickSettingState(QuickSettingKind.KeyboardBacklight, actual, snapshot is not null && HasCapability(snapshot, "keyboardLighting"));
                if (!allowClose)
                {
                    if (confirmed)
                    {
                        trayQuickConsole?.ShowStatus("");
                        ShowOsd(enabled ? "键盘背光 · 已开启" : "键盘背光 · 已关闭", "硬件状态已确认");
                    }
                    else
                    {
                        ShowQuickActionFeedback("键盘背光未应用，已保留原状态");
                    }
                }
            });
        }
    }

    private async Task ObserveStrongCoolingCommandAsync(Task commandTask, long requestVersion, bool enabled)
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
            if (!allowClose)
            {
                if (confirmed)
                {
                    trayQuickConsole?.ShowStatus("");
                    ShowOsd(enabled ? "强冷散热 · 已开启" : "强冷散热 · 已关闭", enabled ? "双风扇全速散热中" : "已恢复默认风扇策略");
                }
                else
                {
                    ShowQuickActionFeedback("强冷未应用，已保留原状态");
                }
            }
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
            confirmed = result.State == CommandState.Applied && result.Error is null;
        }
        catch (OperationCanceledException) when (lifetimeCancellation.IsCancellationRequested) { }
        catch (Exception error) { AppRuntimeLog.Write($"[{DateTimeOffset.Now:O}] Quick setting {setting}: {error}\n"); }
        finally { DispatcherQueue.TryEnqueue(() =>
        {
            RestoreQuickSettingState(setting, requestVersion);
            if (!allowClose)
            {
                if (confirmed)
                {
                    trayQuickConsole?.ShowStatus("");
                    string subtitle = setting == QuickSettingKind.Osd
                        ? (enabled ? "系统热键 OSD 服务已启动" : "系统热键 OSD 服务已停止")
                        : "硬件状态已确认";
                    ShowOsd($"{OsdQuickSettingLabel(setting)} · {(enabled ? "已开启" : "已关闭")}", subtitle);
                }
                else
                {
                    ShowQuickActionFeedback($"{OsdQuickSettingLabel(setting)} 未应用，已保留原状态");
                }
            }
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

    private void ShowOsd(string title, string subtitle, ControlModeId? accentMode = null, bool suppressInAppIsland = false)
    {
        if (allowClose || exitPending) return;
        try
        {
            var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
            bool mainWindowActive = hwnd != IntPtr.Zero && AppWindow.IsVisible && !IsIconic(hwnd) && GetForegroundWindow() == hwnd;
            if (mainWindowActive && suppressInAppIsland)
            {
                osdOverlay?.HideImmediately();
                return;
            }
            if (!preferences.Load().ShowOsdNotifications) return;
            if (mainWindowActive)
            {
                osdOverlay?.HideImmediately();
                StatusIslandHub.Show(CombineOsdIslandMessage(title, subtitle), StatusIslandTone.Info, autoHide: true, duration: TimeSpan.FromSeconds(2.6));
                return;
            }
            osdOverlay ??= new OsdOverlayWindow();
            osdOverlay.ReducedMotion = motion.Translation <= 0;
            var mode = accentMode ?? confirmedControlMode;
            var accent = ResolveOsdAccentColor(mode);
            osdOverlay.ShowNotification(title, subtitle, accent);
        }
        catch (Exception error)
        {
            AppRuntimeLog.Write($"OSD overlay skipped: {error}");
        }
    }

    internal static Color ResolveOsdAccentColor(ControlModeId? mode) => mode switch
    {
        ControlModeId.Office => ParseHex(PrototypeModePalette.Get(PrototypePerformanceMode.Office).AccentHex),
        ControlModeId.Gaming => ParseHex(PrototypeModePalette.Get(PrototypePerformanceMode.Gaming).AccentHex),
        ControlModeId.Turbo => ParseHex(PrototypeModePalette.Get(PrototypePerformanceMode.Turbo).AccentHex),
        ControlModeId.Custom1 or ControlModeId.Custom2 or ControlModeId.Custom3 =>
            ParseHex(PrototypeModePalette.Get(PrototypePerformanceMode.Custom).AccentHex),
        _ => ParseHex("#1677FF")
    };

    private static string CombineOsdIslandMessage(string title, string subtitle)
    {
        if (string.IsNullOrWhiteSpace(subtitle)) return title;
        string normalizedTitle = title.Replace(" · ", string.Empty, StringComparison.Ordinal);
        return $"{normalizedTitle} · {subtitle}";
    }

    private static string OsdModeLabel(ControlModeId mode) => mode switch
    {
        ControlModeId.Office => "办公",
        ControlModeId.Gaming => "游戏",
        ControlModeId.Turbo => "狂飙",
        ControlModeId.Custom1 => "自定义 1 · 静音",
        ControlModeId.Custom2 => "自定义 2 · 均衡",
        ControlModeId.Custom3 => "自定义 3 · 性能",
        _ => mode.ToString()
    };

    private static string OsdQuickSettingLabel(QuickSettingKind setting) => setting switch
    {
        QuickSettingKind.Wifi => "Wi-Fi",
        QuickSettingKind.Bluetooth => "蓝牙",
        QuickSettingKind.Touchpad => "触控板",
        QuickSettingKind.WinKey => "Win 键锁",
        QuickSettingKind.Fn or QuickSettingKind.FnLock => "Fn 锁",
        QuickSettingKind.LidLogo => "A 面标志",
        QuickSettingKind.StrongCooling => "强冷散热",
        QuickSettingKind.Osd => "电脑 OSD",
        QuickSettingKind.RefreshRate => "高刷切换",
        QuickSettingKind.AdaptiveMode => "自动调度",
        QuickSettingKind.KeyboardBacklight => "键盘背光",
        QuickSettingKind.SystemMute => "系统静音",
        QuickSettingKind.MicrophoneMute => "麦克风静音",
        QuickSettingKind.KeepAwake => "防休眠",
        QuickSettingKind.AlwaysOnTop => "窗口置顶",
        QuickSettingKind.DisplayOff => "显示器息屏",
        QuickSettingKind.Screenshot => "快捷截图",
        QuickSettingKind.LockScreen => "一键锁屏",
        _ => setting.ToString()
    };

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

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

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

    [DllImport("kernel32.dll")]
    private static extern IntPtr GetCurrentProcess();

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetProcessWorkingSetSizeEx(IntPtr hProcess, IntPtr dwMinimumWorkingSetSize, IntPtr dwMaximumWorkingSetSize, uint flags);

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
