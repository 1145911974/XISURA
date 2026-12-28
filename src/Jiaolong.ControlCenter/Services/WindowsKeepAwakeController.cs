using System.Runtime.InteropServices;

namespace Jiaolong_ControlCenter.Services;

/// <summary>
/// Manages per-process Windows display and system sleep inhibition via SetThreadExecutionState.
/// </summary>
public sealed class WindowsKeepAwakeController
{
    private const uint EsSystemRequired = 0x00000001;
    private const uint EsDisplayRequired = 0x00000002;
    private const uint EsContinuous = 0x80000000;

    public bool IsEnabled { get; private set; }

    public bool TrySetEnabled(bool enabled)
    {
        uint flags = enabled ? (EsContinuous | EsDisplayRequired | EsSystemRequired) : EsContinuous;
        if (SetThreadExecutionState(flags) == 0) return false;
        IsEnabled = enabled;
        return true;
    }

    public void Release()
    {
        if (!IsEnabled) return;
        SetThreadExecutionState(EsContinuous);
        IsEnabled = false;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern uint SetThreadExecutionState(uint esFlags);
}
