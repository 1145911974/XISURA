using System.Runtime.InteropServices;

namespace Jiaolong_ControlCenter.Services;

public enum WindowsPowerMode
{
    BestPowerEfficiency,
    Balanced,
    BestPerformance
}

/// <summary>
/// Controls Windows 11 Power Mode overlay scheme via powrprof.dll without modifying base power plans.
/// </summary>
public static class WindowsPowerModeService
{
    public static readonly Guid BestPowerEfficiencyGuid = new("961cc777-2547-4f9d-8174-7d86181b8a7a");
    public static readonly Guid BalancedOverlayGuid = Guid.Empty;
    public static readonly Guid BalancedSchemeGuid = new("381b4222-f694-41f0-9685-ff5bb260df2e");
    public static readonly Guid BestPerformanceGuid = new("ded574b5-45a0-4f42-8737-46345c09c238");

    public static Guid ToOverlayGuid(WindowsPowerMode mode) => mode switch
    {
        WindowsPowerMode.BestPowerEfficiency => BestPowerEfficiencyGuid,
        WindowsPowerMode.BestPerformance => BestPerformanceGuid,
        _ => BalancedOverlayGuid
    };

    public static WindowsPowerMode ResolveMode(Guid overlayGuid)
    {
        if (overlayGuid == BestPowerEfficiencyGuid) return WindowsPowerMode.BestPowerEfficiency;
        if (overlayGuid == BestPerformanceGuid) return WindowsPowerMode.BestPerformance;
        return WindowsPowerMode.Balanced;
    }

    public static string DisplayName(WindowsPowerMode mode) => mode switch
    {
        WindowsPowerMode.BestPowerEfficiency => "最佳能效",
        WindowsPowerMode.BestPerformance => "最佳性能",
        _ => "平衡"
    };

    public static WindowsPowerMode? ReadCurrentMode()
    {
        try
        {
            uint status = PowerGetEffectiveOverlayScheme(out Guid activeOverlay);
            return status == 0 ? ResolveMode(activeOverlay) : null;
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException or SEHException)
        {
            return null;
        }
    }

    public static bool TrySetMode(WindowsPowerMode mode, out string? error)
    {
        error = null;
        try
        {
            Guid target = ToOverlayGuid(mode);
            uint status = PowerSetActiveOverlayScheme(target);
            if (status == 0)
                return true;

            error = $"系统拒绝切换 Windows 电源模式（代码 {status}）";
            return false;
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException or SEHException)
        {
            error = "当前系统不支持 Windows 电源模式覆盖接口";
            return false;
        }
        catch (Exception ex)
        {
            error = $"切换 Windows 电源模式失败：{ex.Message}";
            return false;
        }
    }

    [DllImport("powrprof.dll", ExactSpelling = true)]
    private static extern uint PowerGetEffectiveOverlayScheme(out Guid activeOverlayPolicyGuid);

    [DllImport("powrprof.dll", ExactSpelling = true)]
    private static extern uint PowerSetActiveOverlayScheme(Guid overlaySchemeGuid);
}
