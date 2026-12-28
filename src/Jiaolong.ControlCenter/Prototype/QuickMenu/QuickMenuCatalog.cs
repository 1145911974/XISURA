using Jiaolong.Contracts.Models;

namespace Jiaolong_ControlCenter.Prototype.QuickMenu;

public static class QuickMenuCatalog
{
    public static bool IsLocal(QuickSettingKind kind) => kind is QuickSettingKind.WinKey
        or QuickSettingKind.NumLock
        or QuickSettingKind.CapsLock
        or QuickSettingKind.DisplayOff
        or QuickSettingKind.RefreshRate
        or QuickSettingKind.SystemMute
        or QuickSettingKind.MicrophoneMute
        or QuickSettingKind.KeepAwake
        or QuickSettingKind.AlwaysOnTop
        or QuickSettingKind.Screenshot
        or QuickSettingKind.LockScreen;

    public static bool IsInteractiveRadioAvailable(QuickSettingKind kind, bool sessionReadOnly, bool capabilityAvailable) =>
        sessionReadOnly && capabilityAvailable && kind is QuickSettingKind.Wifi or QuickSettingKind.Bluetooth;

    public static string UnavailableMessage(string? reason, bool disconnected) => reason switch
    {
        "clientSessionRecoveryRequired" => "上次控制恢复未完成，此功能暂时无法调整。",
        "dependencyMissing" => "此功能所需的驱动未就绪。",
        string value when value.StartsWith("pawnIoDependencyDiagnosis:", StringComparison.Ordinal) => "此功能所需的驱动未就绪。",
        "systemOsdServiceNotInstalled" => "未检测到电脑 OSD 热键服务（BLDHotKeyService）。",
        _ when disconnected => "后台服务未连接，此功能暂时无法调整。",
        _ => "当前设备未提供此功能所需的接口。"
    };

    public static bool IsAvailable(QuickMenuItem item, HomeStateSnapshot? snapshot) =>
        IsLocal(item.Kind) || item.IsAction || snapshot?.Capabilities.IsAvailable(item.CapabilityKey) == true;

    public static IReadOnlyList<QuickMenuItem> CreateDefault() =>
    [
        Item(QuickSettingKind.Wifi, "Wi-Fi", "ms-appx:///Assets/QuickMenu/QuickWifi.png"),
        Item(QuickSettingKind.Bluetooth, "蓝牙", "ms-appx:///Assets/QuickMenu/QuickBluetooth.png"),
        Item(QuickSettingKind.Touchpad, "触控板", "ms-appx:///Assets/QuickMenu/QuickTouchpad.png"),
        Item(QuickSettingKind.FnLock, "Fn", "ms-appx:///Assets/QuickMenu/QuickFn.png"),
        Item(QuickSettingKind.LidLogo, "背板灯", "ms-appx:///Assets/QuickMenu/QuickBackplate.png"),
        Item(QuickSettingKind.StrongCooling, "一键强冷", "ms-appx:///Assets/QuickMenu/QuickStrongCooling.png", "strongCooling"),
        Item(QuickSettingKind.NumLock, "NumLock", "ms-appx:///Assets/QuickMenu/QuickNumLock.png"),
        Item(QuickSettingKind.CapsLock, "CapsLock", "ms-appx:///Assets/QuickMenu/QuickCapsLock.png"),
        Item(QuickSettingKind.WinKey, "Win键", "ms-appx:///Assets/QuickMenu/QuickWinKey.png"),
        Item(QuickSettingKind.Osd, "OSD 提示", "ms-appx:///Assets/QuickMenu/QuickOsd.png"),
        Item(QuickSettingKind.RefreshRate, "高刷切换", "ms-appx:///Assets/QuickMenu/QuickRefreshRate.png", "system:refreshRate"),
        Item(QuickSettingKind.AdaptiveMode, "自动调度", "ms-appx:///Assets/QuickMenu/QuickAdaptiveMode.png", "performanceMode"),
        Item(QuickSettingKind.KeyboardBacklight, "键盘背光", "ms-appx:///Assets/QuickMenu/QuickKeyboardBacklight.png", "keyboardLighting"),
        Item(QuickSettingKind.SystemMute, "系统静音", "ms-appx:///Assets/QuickMenu/QuickSystemMute.png", "system:mute"),
        Item(QuickSettingKind.MicrophoneMute, "麦克风静音", "ms-appx:///Assets/QuickMenu/QuickMicrophoneMute.png", "system:micMute"),
        Item(QuickSettingKind.KeepAwake, "防休眠", "ms-appx:///Assets/QuickMenu/QuickKeepAwake.png", "system:keepAwake"),
        Item(QuickSettingKind.AlwaysOnTop, "窗口置顶", "ms-appx:///Assets/QuickMenu/QuickAlwaysOnTop.png", "system:alwaysOnTop"),
        Item(QuickSettingKind.DisplayOff, "显示器息屏", "ms-appx:///Assets/QuickMenu/QuickDisplayOff.png", "system:displayOff", QuickMenuInteraction.Action),
        Item(QuickSettingKind.Screenshot, "快捷截图", "ms-appx:///Assets/QuickMenu/QuickScreenshot.png", "system:screenshot", QuickMenuInteraction.Action),
        Item(QuickSettingKind.LockScreen, "一键锁屏", "ms-appx:///Assets/QuickMenu/QuickLockScreen.png", "system:lockScreen", QuickMenuInteraction.Action)
    ];

    private static QuickMenuItem Item(
        QuickSettingKind kind,
        string label,
        string icon,
        string? capabilityKey = null,
        QuickMenuInteraction interaction = QuickMenuInteraction.Toggle) =>
        new(kind, label, icon, capabilityKey ?? $"quickSetting:{ToLowerCamel(kind.ToString())}", interaction);

    private static string ToLowerCamel(string value) =>
        value.Length == 0 ? value : char.ToLowerInvariant(value[0]) + value[1..];
}
