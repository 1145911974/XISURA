using Jiaolong.Contracts.Models;
using Jiaolong_ControlCenter.Prototype.QuickMenu;

namespace Jiaolong.ControlCenter.Tests;

[TestClass]
public sealed class QuickMenuEditorTests
{
    [TestMethod]
    public void Unavailable_shortcut_explains_recovery_or_missing_dependency()
    {
        Assert.AreEqual("上次控制恢复未完成，此功能暂时无法调整。", QuickMenuCatalog.UnavailableMessage("clientSessionRecoveryRequired", false));
        Assert.AreEqual("此功能所需的驱动未就绪。", QuickMenuCatalog.UnavailableMessage("dependencyMissing", false));
        Assert.AreEqual("此功能所需的驱动未就绪。", QuickMenuCatalog.UnavailableMessage("pawnIoDependencyDiagnosis:missing", false));
        Assert.AreEqual("后台服务未连接，此功能暂时无法调整。", QuickMenuCatalog.UnavailableMessage(null, true));
        Assert.AreEqual("当前设备未提供此功能所需的接口。", QuickMenuCatalog.UnavailableMessage(null, false));
    }
    [TestMethod]
    public void Interactive_radios_remain_available_during_unrelated_session_recovery_only_with_capability()
    {
        foreach (var kind in new[] { QuickSettingKind.Wifi, QuickSettingKind.Bluetooth })
        {
            Assert.IsTrue(QuickMenuCatalog.IsInteractiveRadioAvailable(kind, true, true));
            Assert.IsFalse(QuickMenuCatalog.IsInteractiveRadioAvailable(kind, false, true));
            Assert.IsFalse(QuickMenuCatalog.IsInteractiveRadioAvailable(kind, true, false));
        }
        Assert.IsFalse(QuickMenuCatalog.IsInteractiveRadioAvailable(QuickSettingKind.Touchpad, true, true));
    }
    [TestMethod]
    public void Windows_local_shortcuts_can_be_added_without_hardware_service_capabilities()
    {
        foreach (var item in QuickMenuCatalog.CreateDefault())
        {
            bool expected = QuickMenuCatalog.IsLocal(item.Kind) || item.IsAction;
            Assert.AreEqual(expected, QuickMenuCatalog.IsAvailable(item, null), item.Label);
        }
    }
    [TestMethod]
    public void Present_but_unavailable_hardware_shortcuts_remain_disabled()
    {
        var item = QuickMenuCatalog.CreateDefault().Single(value => value.Kind == QuickSettingKind.StrongCooling);
        var unavailable = new HomeStateSnapshot(
            new CapabilitySnapshot([new("strongCooling", CapabilityState.Unavailable, "dependencyMissing")]),
            null, null!);
        Assert.IsFalse(QuickMenuCatalog.IsAvailable(item, unavailable));
    }
    [TestMethod]
    public void Catalog_contains_expanded_shortcuts_and_matching_dark_and_light_icons()
    {
        var items = QuickMenuCatalog.CreateDefault();

        Assert.AreEqual(20, items.Count);
        Assert.IsTrue(items.Any(item => item.Kind == QuickSettingKind.LidLogo));
        CollectionAssert.IsSubsetOf(
            new[] { "背板灯", "NumLock", "CapsLock", "Win键", "OSD 提示", "高刷切换", "自动调度", "键盘背光", "系统静音", "麦克风静音", "防休眠", "窗口置顶", "显示器息屏", "快捷截图", "一键锁屏" },
            items.Select(item => item.Label).ToArray());
        Assert.IsTrue(items.Any(item => item.Kind == QuickSettingKind.Osd));
        Assert.IsTrue(items.Any(item => item.Kind == QuickSettingKind.DisplayOff && item.Interaction == QuickMenuInteraction.Action));
        Assert.IsTrue(items.Any(item => item.Kind == QuickSettingKind.Screenshot && item.Interaction == QuickMenuInteraction.Action));
        Assert.IsTrue(items.Any(item => item.Kind == QuickSettingKind.LockScreen && item.Interaction == QuickMenuInteraction.Action));
        Assert.IsTrue(items.All(item => item.IconSource.Contains("Assets/QuickMenu/", StringComparison.Ordinal)));

        var root = TestSourceRoot.Path;
        foreach (var item in items)
        {
            string relative = item.IconSource.Replace("ms-appx:///", "", StringComparison.Ordinal).Replace('/', Path.DirectorySeparatorChar);
            string darkPath = Path.Combine(root, "src", "Jiaolong.ControlCenter", relative);
            string lightPath = Path.ChangeExtension(darkPath, null) + "Light.png";
            Assert.IsTrue(File.Exists(darkPath), $"Missing dark icon: {darkPath}");
            Assert.IsTrue(File.Exists(lightPath), $"Missing light icon: {lightPath}");
        }
    }

    [TestMethod]
    public void Layout_toggle_and_reorder_keep_unique_enabled_items()
    {
        var layout = QuickMenuLayout.Default;

        Assert.AreEqual(9, layout.EnabledOrder.Count);

        var changed = layout.Toggle(QuickSettingKind.LidLogo, true)
            .Toggle(QuickSettingKind.Wifi, false)
            .Reorder(QuickSettingKind.LidLogo, 0);

        CollectionAssert.AreEqual(
            new[]
            {
                QuickSettingKind.LidLogo,
                QuickSettingKind.Bluetooth,
                QuickSettingKind.Touchpad,
                QuickSettingKind.FnLock,
                QuickSettingKind.NumLock,
                QuickSettingKind.CapsLock,
                QuickSettingKind.WinKey,
                QuickSettingKind.DisplayOff
            },
            changed.EnabledOrder.ToArray());
        Assert.AreEqual(changed.EnabledOrder.Count, changed.EnabledOrder.Distinct().Count());
    }

    [TestMethod]
    public void Reordering_visible_shortcuts_keeps_hidden_shortcut_position()
    {
        var layout = QuickMenuLayout.FromPersisted(
            ["Touchpad", "LidLogo"],
            ["Touchpad", "FnLock", "LidLogo"],
            maxItems: 6);

        var reordered = layout.Reorder(QuickSettingKind.LidLogo, 0);

        CollectionAssert.AreEqual(
            new[] { QuickSettingKind.LidLogo, QuickSettingKind.FnLock, QuickSettingKind.Touchpad },
            reordered.Order.ToArray());
        CollectionAssert.AreEqual(
            new[] { QuickSettingKind.LidLogo, QuickSettingKind.FnLock, QuickSettingKind.Touchpad },
            reordered.Toggle(QuickSettingKind.FnLock, true, 6).EnabledOrder.ToArray());

        var dragged = layout.WithReorderedEnabled([QuickSettingKind.LidLogo, QuickSettingKind.Touchpad]);
        CollectionAssert.AreEqual(reordered.Order.ToArray(), dragged.Order.ToArray());
    }

    [TestMethod]
    public void Layout_adds_a_new_shortcut_when_fewer_than_nine_are_selected()
    {
        var layout = new QuickMenuLayout(QuickMenuLayout.Default.EnabledOrder.Take(6).ToArray());

        var changed = layout.Toggle(QuickSettingKind.DisplayOff, true);

        Assert.AreEqual(7, changed.EnabledOrder.Count);
        Assert.IsTrue(changed.EnabledOrder.Contains(QuickSettingKind.DisplayOff));
    }

    [TestMethod]
    public void Preview_layout_always_returns_nine_fixed_slots()
    {
        var options = QuickMenuCatalog.CreateDefault()
            .Take(6)
            .Select(item => new QuickMenuOption(item))
            .ToArray();
        var layout = new QuickMenuLayout(options.Select(option => option.Item.Kind).ToArray());

        var slots = QuickMenuPreviewLayout.Create(layout, options);

        Assert.AreEqual(QuickMenuLayout.MaxEnabledItems, slots.Count);
        Assert.AreEqual(6, slots.Count(slot => slot.IsFilled));
        Assert.AreEqual(3, slots.Count(slot => !slot.IsFilled));
        var traySlots = QuickMenuPreviewLayout.Create(layout, options, maxItems: 6);
        Assert.AreEqual(6, traySlots.Count);
        Assert.IsTrue(traySlots.All(slot => slot.IsFilled));
        var emptyTray = QuickMenuPreviewLayout.Create(new QuickMenuLayout([]), options, maxItems: 6);
        Assert.AreEqual(6, emptyTray.Count);
        Assert.IsTrue(emptyTray.All(slot => !slot.IsFilled));
        var reorderedTray = QuickMenuPreviewLayout.ToLayout(traySlots.Reverse(), maxItems: 6);
        CollectionAssert.AreEqual(options.Select(option => option.Item.Kind).Reverse().ToArray(), reorderedTray.EnabledOrder.ToArray());
    }

    [TestMethod]
    public void Layout_round_trip_ignores_unknown_or_duplicate_ids()
    {
        var layout = QuickMenuLayout.FromPersisted(
            ["wifi", "lidLogo", "lidLogo", "unknown"],
            ["lidLogo", "wifi", "unknown"]);

        CollectionAssert.AreEqual(
            new[] { QuickSettingKind.LidLogo, QuickSettingKind.Wifi },
            layout.EnabledOrder.ToArray());
    }

    [TestMethod]
    public void Hidden_quick_item_recovers_its_prior_position_after_reopen()
    {
        var original = QuickMenuLayout.FromPersisted(
            ["Touchpad", "FnLock", "LidLogo"], ["Touchpad", "FnLock", "LidLogo"], maxItems: 6);
        var hidden = original.Toggle(QuickSettingKind.Touchpad, false, maxItems: 6);
        CollectionAssert.AreEqual(new[] { "Touchpad", "FnLock", "LidLogo" }, hidden.ToPersistedOrder());
        var reopened = QuickMenuLayout.FromPersisted(hidden.ToPersistedEnabled(), hidden.ToPersistedOrder(), maxItems: 6);
        var restored = reopened.Toggle(QuickSettingKind.Touchpad, true, maxItems: 6);
        CollectionAssert.AreEqual(original.EnabledOrder.ToArray(), restored.EnabledOrder.ToArray());
    }

    [TestMethod]
    public void Layout_caps_enabled_items_at_the_three_by_three_grid_limit()
    {
        var layout = QuickMenuLayout.Default
            .Toggle(QuickSettingKind.StrongCooling, true);

        Assert.AreEqual(QuickMenuLayout.MaxEnabledItems, layout.EnabledOrder.Count);
        Assert.IsFalse(layout.EnabledOrder.Contains(QuickSettingKind.StrongCooling));
        var tray = QuickMenuLayout.FromPersisted(QuickMenuLayout.Default.ToPersistedEnabled(),
            QuickMenuLayout.Default.ToPersistedOrder(), maxItems: 6);
        Assert.AreEqual(6, tray.EnabledOrder.Count);
        Assert.AreEqual(6, tray.Toggle(QuickSettingKind.StrongCooling, true, maxItems: 6).EnabledOrder.Count);
        Assert.IsFalse(tray.Toggle(QuickSettingKind.StrongCooling, true, maxItems: 6).EnabledOrder.Contains(QuickSettingKind.StrongCooling));
        var replaced = tray.Toggle(QuickSettingKind.Wifi, false, maxItems: 6)
            .Toggle(QuickSettingKind.StrongCooling, true, maxItems: 6);
        Assert.AreEqual(6, replaced.EnabledOrder.Count);
        Assert.IsTrue(replaced.EnabledOrder.Contains(QuickSettingKind.StrongCooling));
        Assert.AreEqual(0, QuickMenuLayout.FromPersisted([], [], maxItems: 6, useDefaultWhenEmpty: false).EnabledOrder.Count);
        Assert.AreEqual(9, QuickMenuLayout.Default.EnabledOrder.Count);
    }

    [TestMethod]
    public void Layout_can_remove_every_item_without_creating_a_placeholder()
    {
        var layout = QuickMenuLayout.Default;

        foreach (var kind in layout.EnabledOrder.ToArray())
            layout = layout.Toggle(kind, false);

        Assert.AreEqual(0, layout.EnabledOrder.Count);
        CollectionAssert.AreEqual(Array.Empty<QuickSettingKind>(), layout.EnabledOrder.ToArray());
    }

    [TestMethod]
    public void Persisted_win_key_layout_keeps_the_new_shortcut()
    {
        var layout = QuickMenuLayout.FromPersisted(
            ["wifi", "bluetooth", "touchpad", "winKey", "lidLogo", "fnLock"],
            ["wifi", "bluetooth", "touchpad", "winKey", "lidLogo", "fnLock"]);

        CollectionAssert.AreEqual(
            new[]
            {
                QuickSettingKind.Wifi,
                QuickSettingKind.Bluetooth,
                QuickSettingKind.Touchpad,
                QuickSettingKind.WinKey,
                QuickSettingKind.LidLogo,
                QuickSettingKind.FnLock
            },
            layout.EnabledOrder.ToArray());
    }

    [TestMethod]
    public void Preview_grid_hit_testing_and_drop_index_work_for_both_six_and_nine_item_grids()
    {
        var hit = typeof(Jiaolong_ControlCenter.Prototype.Controls.QuickMenuEditor).GetMethod(
            "HitTestSlotIndex", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)!;
        var drop = typeof(Jiaolong_ControlCenter.Prototype.Controls.QuickMenuEditor).GetMethod(
            "ResolveDropSlotIndex", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)!;

        // 9-grid: 238x238 surface (3 columns x 3 rows of 68x72, left=17, top=11)
        Assert.AreEqual(0, (int)hit.Invoke(null, [50d, 40d, 238d, 238d, 9])!);
        Assert.AreEqual(4, (int)hit.Invoke(null, [119d, 119d, 238d, 238d, 9])!);
        Assert.AreEqual(8, (int)hit.Invoke(null, [190d, 200d, 238d, 238d, 9])!);
        Assert.AreEqual(-1, (int)hit.Invoke(null, [5d, 5d, 238d, 238d, 9])!);

        // 6-grid: 238x164 surface (3 columns x 2 rows of 68x72, left=17, top=10)
        Assert.AreEqual(0, (int)hit.Invoke(null, [50d, 40d, 238d, 164d, 6])!);
        Assert.AreEqual(5, (int)hit.Invoke(null, [190d, 120d, 238d, 164d, 6])!);
        Assert.AreEqual(-1, (int)hit.Invoke(null, [119d, 200d, 238d, 164d, 6])!);

        // Drop resolution clamps cleanly to filled items
        Assert.AreEqual(3, (int)drop.Invoke(null, [190d, 200d, 238d, 238d, 9, 4])!);
        Assert.AreEqual(5, (int)drop.Invoke(null, [235d, 160d, 238d, 164d, 6, 6])!);
        Assert.AreEqual(0, (int)drop.Invoke(null, [0d, 0d, 238d, 164d, 6, 6])!);
    }

    [TestMethod]
    public void Grab_offset_is_preserved_and_availability_visibility_collapses_when_available()
    {
        var topLeft = Jiaolong_ControlCenter.Prototype.Controls.QuickMenuEditor.ComputeGhostTopLeft(
            new Windows.Foundation.Point(100, 120),
            new Windows.Foundation.Point(52, 54),
            61, 61, 238, 238);
        Assert.AreEqual(48d, topLeft.X);
        Assert.AreEqual(66d, topLeft.Y);

        var option = new QuickMenuOption(new QuickMenuItem(QuickSettingKind.Wifi, "Wi-Fi", "ms-appx:///Assets/QuickMenu/QuickWifi.png", "wifi"))
        {
            IsAvailable = true
        };
        Assert.AreEqual(Microsoft.UI.Xaml.Visibility.Collapsed, option.AvailabilityVisibility);
        option.IsAvailable = false;
        Assert.AreEqual(Microsoft.UI.Xaml.Visibility.Visible, option.AvailabilityVisibility);
    }

    [TestMethod]
    public void Preview_tile_and_editor_entrance_do_not_leave_xaml_opacity_stuck_at_zero()
    {
        var root = TestSourceRoot.Path;
        var editorCode = File.ReadAllText(Path.Combine(root, "src", "Jiaolong.ControlCenter", "Prototype", "Controls", "QuickMenuEditor.xaml.cs"));
        var editorXaml = File.ReadAllText(Path.Combine(root, "src", "Jiaolong.ControlCenter", "Prototype", "Controls", "QuickMenuEditor.xaml"));
        var sidebarCode = File.ReadAllText(Path.Combine(root, "src", "Jiaolong.ControlCenter", "Prototype", "Controls", "HomeSidebar.xaml.cs"));
        var helperCode = File.ReadAllText(Path.Combine(root, "src", "Jiaolong.ControlCenter", "Services", "MotionSpringHelper.cs"));

        Assert.IsFalse(editorCode.Contains("tile.Opacity = 0;", StringComparison.Ordinal));
        Assert.IsFalse(sidebarCode.Contains("editor.Opacity = 0;", StringComparison.Ordinal));
        StringAssert.Contains(helperCode, "float? fromOpacity = null");
        StringAssert.Contains(helperCode, "element.Opacity = 1;");
        Assert.IsFalse(editorXaml.Contains("x:Name=\"DropTargetIndicator\"", StringComparison.Ordinal) &&
                       editorXaml.Split("x:Name=\"DropTargetIndicator\"")[1].Split("/>")[0].Contains("Opacity=\"0\"", StringComparison.Ordinal));
    }

    [TestMethod]
    public void Osd_quick_setting_routes_to_service_system_osd_capability()
    {
        var osd = QuickMenuCatalog.CreateDefault().Single(item => item.Kind == QuickSettingKind.Osd);
        Assert.IsFalse(QuickMenuCatalog.IsLocal(QuickSettingKind.Osd));
        Assert.AreEqual("quickSetting:osd", osd.CapabilityKey);
        Assert.AreEqual("未检测到电脑 OSD 热键服务（BLDHotKeyService）。",
            QuickMenuCatalog.UnavailableMessage("systemOsdServiceNotInstalled", false));
    }
}
