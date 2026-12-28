using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Jiaolong_ControlCenter.Services;

/// <summary>
/// One-shot Windows desktop utility actions invoked from quick shortcuts.
/// </summary>
public static class WindowsSystemActions
{
    public static bool TryLockWorkStation()
    {
        try { return LockWorkStation(); }
        catch { return false; }
    }

    public static bool TryOpenScreenshot()
    {
        try
        {
            Process.Start(new ProcessStartInfo("ms-screenclip:") { UseShellExecute = true });
            return true;
        }
        catch
        {
            return false;
        }
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool LockWorkStation();
}
