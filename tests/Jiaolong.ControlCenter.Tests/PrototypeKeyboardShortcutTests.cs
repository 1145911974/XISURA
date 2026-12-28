using Jiaolong_ControlCenter.Services;
using Windows.System;

namespace Jiaolong.ControlCenter.Tests;

[TestClass]
public sealed class PrototypeKeyboardShortcutTests
{
    [TestMethod]
    public void Ctrl_number_and_numpad_keys_resolve_all_seven_pages()
    {
        var expected = new[]
        {
            (VirtualKey.Number1, VirtualKey.NumberPad1, "Home"),
            (VirtualKey.Number2, VirtualKey.NumberPad2, "Performance"),
            (VirtualKey.Number3, VirtualKey.NumberPad3, "Gpu"),
            (VirtualKey.Number4, VirtualKey.NumberPad4, "Fan"),
            (VirtualKey.Number5, VirtualKey.NumberPad5, "Lighting"),
            (VirtualKey.Number6, VirtualKey.NumberPad6, "Automation"),
            (VirtualKey.Number7, VirtualKey.NumberPad7, "Settings")
        };

        foreach (var (topRow, numPad, page) in expected)
        {
            Assert.AreEqual(page, PrototypeKeyboardShortcuts.ResolveNavigationPage(topRow, ctrlDown: true, altDown: false, shiftDown: false));
            Assert.AreEqual(page, PrototypeKeyboardShortcuts.ResolveNavigationPage(numPad, ctrlDown: true, altDown: false, shiftDown: false));
            Assert.IsNull(PrototypeKeyboardShortcuts.ResolveNavigationPage(topRow, ctrlDown: false, altDown: false, shiftDown: false));
            Assert.IsNull(PrototypeKeyboardShortcuts.ResolveNavigationPage(topRow, ctrlDown: true, altDown: true, shiftDown: false));
            Assert.IsNull(PrototypeKeyboardShortcuts.ResolveNavigationPage(topRow, ctrlDown: true, altDown: false, shiftDown: true));
        }

        Assert.IsNull(PrototypeKeyboardShortcuts.ResolveNavigationPage(VirtualKey.Number8, ctrlDown: true, altDown: false, shiftDown: false));
    }

    [TestMethod]
    public void Refresh_shortcut_accepts_f5_and_ctrl_r_and_rejects_extra_modifiers()
    {
        Assert.IsTrue(PrototypeKeyboardShortcuts.IsRefreshShortcut(VirtualKey.F5, ctrlDown: false, altDown: false, shiftDown: false));
        Assert.IsTrue(PrototypeKeyboardShortcuts.IsRefreshShortcut(VirtualKey.R, ctrlDown: true, altDown: false, shiftDown: false));

        Assert.IsFalse(PrototypeKeyboardShortcuts.IsRefreshShortcut(VirtualKey.F5, ctrlDown: true, altDown: false, shiftDown: false));
        Assert.IsFalse(PrototypeKeyboardShortcuts.IsRefreshShortcut(VirtualKey.F5, ctrlDown: false, altDown: true, shiftDown: false));
        Assert.IsFalse(PrototypeKeyboardShortcuts.IsRefreshShortcut(VirtualKey.R, ctrlDown: false, altDown: false, shiftDown: false));
        Assert.IsFalse(PrototypeKeyboardShortcuts.IsRefreshShortcut(VirtualKey.R, ctrlDown: true, altDown: false, shiftDown: true));
    }
}
