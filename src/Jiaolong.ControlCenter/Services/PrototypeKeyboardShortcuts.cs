using Windows.System;

namespace Jiaolong_ControlCenter.Services;

public static class PrototypeKeyboardShortcuts
{
    public static string? ResolveNavigationPage(VirtualKey key, bool ctrlDown, bool altDown, bool shiftDown)
    {
        if (!ctrlDown || altDown || shiftDown) return null;
        return key switch
        {
            VirtualKey.Number1 or VirtualKey.NumberPad1 => "Home",
            VirtualKey.Number2 or VirtualKey.NumberPad2 => "Performance",
            VirtualKey.Number3 or VirtualKey.NumberPad3 => "Gpu",
            VirtualKey.Number4 or VirtualKey.NumberPad4 => "Fan",
            VirtualKey.Number5 or VirtualKey.NumberPad5 => "Lighting",
            VirtualKey.Number6 or VirtualKey.NumberPad6 => "Automation",
            VirtualKey.Number7 or VirtualKey.NumberPad7 => "Settings",
            _ => null
        };
    }

    public static bool IsRefreshShortcut(VirtualKey key, bool ctrlDown, bool altDown, bool shiftDown)
    {
        if (altDown || shiftDown) return false;
        if (key == VirtualKey.F5 && !ctrlDown) return true;
        return key == VirtualKey.R && ctrlDown;
    }
}
