using Jiaolong_ControlCenter.Prototype.Controls;

namespace Jiaolong.ControlCenter.Tests;

[TestClass]
public sealed class IconAndSettingsDesignTests
{
    [TestMethod]
    public void Straightened_icons_have_zero_rotation_in_both_states()
    {
        var mic = KineticIconRegistry.Get(KineticIconKind.QuickMicrophoneMute);
        var micBody = mic.Parts.Single(p => p.Name == "mic");
        Assert.AreEqual(0, micBody.InactivePose.Rotation);
        Assert.AreEqual(0, micBody.ActivePose.Rotation);
        var slash = mic.Parts.Single(p => p.Name == "slash");
        Assert.AreEqual(0, slash.InactiveLayers.Count, "Unmuted mic must not draw a tilted residual slash");
        Assert.IsTrue(slash.AccentOnlyLayers.Count > 0);

        foreach (var kind in new[] { KineticIconKind.ModeGaming, KineticIconKind.TargetGame })
        {
            var body = KineticIconRegistry.Get(kind).Parts.Single(p => p.Name == "body");
            Assert.AreEqual(0, body.InactivePose.Rotation, $"{kind} must stay upright when inactive");
            Assert.AreEqual(0, body.ActivePose.Rotation, $"{kind} must stay upright when active");
        }

        var btRune = KineticIconRegistry.Get(KineticIconKind.QuickBluetooth).Parts.Single(p => p.Name == "rune");
        Assert.AreEqual(0, btRune.InactivePose.Rotation);
        Assert.AreEqual(0, btRune.ActivePose.Rotation);
    }

    [TestMethod]
    public void Office_osd_and_refresh_rate_icons_express_explicit_semantics()
    {
        var office = KineticIconRegistry.Get(KineticIconKind.ModeOffice);
        CollectionAssert.IsSubsetOf(
            new[] { "lid", "base", "standbyBar", "rail", "docLines" },
            office.Parts.Select(p => p.Name).ToArray());

        var osd = KineticIconRegistry.Get(KineticIconKind.QuickOsd);
        Assert.IsTrue(osd.Parts.Any(p => p.Name == "osdToastFrame"));
        var osdLetters = osd.Parts.Single(p => p.Name == "osdLetters");
        Assert.IsTrue(osdLetters.InactivePose.Y - osdLetters.ActivePose.Y >= 3.0);

        var rr = KineticIconRegistry.Get(KineticIconKind.QuickRefreshRate);
        var rate60 = rr.Parts.Single(p => p.Name == "rate60");
        var rate240 = rr.Parts.Single(p => p.Name == "rate240");
        Assert.IsTrue(rr.Parts.Any(p => p.Name == "speedBar"));
        Assert.IsTrue(rate60.InactiveLayers.Count > 0);
        Assert.IsTrue(rate240.ActiveStrokeLayers.Count > 0);
        Assert.IsTrue(rate60.ActivePose.Y - rate60.InactivePose.Y >= 5.0);
        Assert.IsTrue(rate240.ActivePose.Y - rate240.InactivePose.Y >= 5.0);

        var gamingBody = KineticIconRegistry.Get(KineticIconKind.ModeGaming).Parts.Single(p => p.Name == "body");
        Assert.IsTrue(gamingBody.ActiveFillLayers.Any(l => l.Data.StartsWith("F0 ", StringComparison.Ordinal)));

        var officeLid = office.Parts.Single(p => p.Name == "lid");
        var officeBase = office.Parts.Single(p => p.Name == "base");
        var officeStandby = office.Parts.Single(p => p.Name == "standbyBar");
        var officeRail = office.Parts.Single(p => p.Name == "rail");
        var officeDoc = office.Parts.Single(p => p.Name == "docLines");
        Assert.AreEqual(0, officeLid.InactivePose.Rotation);
        Assert.AreEqual(0, officeLid.ActivePose.Rotation);
        Assert.AreEqual(0, officeBase.InactivePose.Rotation);
        Assert.AreEqual(0, officeBase.ActivePose.Rotation);
        Assert.IsTrue(officeLid.ActiveFillLayers.Any(l => l.Data.StartsWith("F0 ", StringComparison.Ordinal)),
            "ModeOffice lid must cut out the inner screen via F0 so the split-view lines stay sharp.");
        Assert.IsTrue(officeStandby.InactiveLayers.Count > 0 && officeStandby.ActiveStrokeLayers.Count == 0,
            "ModeOffice standby bar must only show while inactive.");
        Assert.IsTrue(officeRail.InactiveLayers.Count == 0 && officeRail.ActiveStrokeLayers.Count > 0 && officeRail.InactivePose.X < -1.0,
            "ModeOffice rail must slide in from the left on activation.");
        Assert.IsTrue(officeDoc.InactiveLayers.Count == 0 && officeDoc.ActiveStrokeLayers.Count > 0 && officeDoc.InactivePose.X > 1.0,
            "ModeOffice split-view lines must sweep in from the right on activation.");
    }

    [TestMethod]
    public void Turbo_tiers_and_custom_profiles_have_distinct_kinetic_icons_and_transitions()
    {
        var turboNormal = KineticIconRegistry.Get(KineticIconKind.ModeTurbo);
        CollectionAssert.IsSubsetOf(new[] { "bolt", "surgeArcs", "spark" }, turboNormal.Parts.Select(p => p.Name).ToArray());
        Assert.IsTrue(turboNormal.Parts.Single(p => p.Name == "surgeArcs").AccentOnlyLayers.Count > 0);

        var turboQuiet = KineticIconRegistry.Get(KineticIconKind.ModeTurboQuiet);
        CollectionAssert.IsSubsetOf(new[] { "bolt", "quietMoon", "hushWave" }, turboQuiet.Parts.Select(p => p.Name).ToArray());

        var turboExtreme = KineticIconRegistry.Get(KineticIconKind.ModeTurboExtreme);
        CollectionAssert.IsSubsetOf(new[] { "bolt", "overdriveArcs", "afterburner" }, turboExtreme.Parts.Select(p => p.Name).ToArray());

        var c1 = KineticIconRegistry.Get(KineticIconKind.ModeCustom1);
        var c2 = KineticIconRegistry.Get(KineticIconKind.ModeCustom2);
        var c3 = KineticIconRegistry.Get(KineticIconKind.ModeCustom3);
        Assert.IsTrue(c1.Parts.Single(p => p.Name == "knobTop").PivotX < c2.Parts.Single(p => p.Name == "knobTop").PivotX);
        Assert.IsTrue(c2.Parts.Single(p => p.Name == "knobTop").PivotX < c3.Parts.Single(p => p.Name == "knobTop").PivotX);
        Assert.IsTrue(c3.Parts.Any(p => p.Name == "boostDot"));
        foreach (var def in new[] { c1, c2, c3 })
            Assert.IsTrue(Math.Abs(def.Parts.Single(p => p.Name == "knobMid").InactivePose.X) >= 2.0);
    }

    [TestMethod]
    public void Native_mode_acknowledgment_and_custom_out_of_box_routing_work_without_setup()
    {
        var now = DateTimeOffset.UtcNow;
        var ackEvidence = new Jiaolong.Contracts.Commands.PerformanceModeEvidence(now, "MI/19", 4, "01", 1,
            Jiaolong.Contracts.Models.PerformanceMode.Turbo, Jiaolong.Contracts.Models.PerformanceMode.Turbo, "InterfaceAcknowledged");
        var applied = new Jiaolong.Contracts.Commands.CommandResult(
            Guid.NewGuid(), Jiaolong.Contracts.Commands.CommandState.Applied, null,
            Jiaolong.Contracts.Commands.RequiredUserAction.None, null, false)
        { ModeEvidence = ackEvidence };
        Assert.IsTrue(Jiaolong_ControlCenter.Prototype.PrototypeWindow.IsNativeModeAcknowledged(applied, Jiaolong.Contracts.Models.PerformanceMode.Turbo));
        Assert.IsFalse(Jiaolong_ControlCenter.Prototype.PrototypeWindow.IsNativeModeAcknowledged(applied, Jiaolong.Contracts.Models.PerformanceMode.Quiet));
        Assert.IsFalse(Jiaolong_ControlCenter.Prototype.PrototypeWindow.IsNativeModeAcknowledged(
            applied with { Error = Jiaolong.Contracts.Errors.ServiceError.Create(Jiaolong.Contracts.Errors.ErrorCode.HardwareWriteFailed, applied.OperationId, false) },
            Jiaolong.Contracts.Models.PerformanceMode.Turbo));

        var controls = new Jiaolong.Contracts.Models.HomeControlState(Jiaolong.Contracts.Models.PerformanceMode.Quiet, false, [])
        {
            ModeEvidence = ackEvidence with { ParsedMode = Jiaolong.Contracts.Models.PerformanceMode.Quiet, RequestedMode = Jiaolong.Contracts.Models.PerformanceMode.Quiet },
            ExecutionState = new(1, 1, 1, Jiaolong.Contracts.Models.ControlModeId.Custom1, Jiaolong.Contracts.Models.PerformanceMode.Quiet, [], [])
            { NativeModeApplyState = Jiaolong.Contracts.Models.ApplyState.SubmittedUnverified }
        };
        Assert.AreEqual(Jiaolong.Contracts.Models.ControlModeId.Custom1,
            Jiaolong_ControlCenter.Services.TrayIconAssetCatalog.DisplayMode(controls, true, now, Jiaolong.Contracts.Models.ControlModeId.Office));
        controls = controls with { ExecutionState = controls.ExecutionState! with { NativeMode = Jiaolong.Contracts.Models.PerformanceMode.Turbo } };
        Assert.AreEqual(Jiaolong.Contracts.Models.ControlModeId.Office,
            Jiaolong_ControlCenter.Services.TrayIconAssetCatalog.DisplayMode(controls, true, now, Jiaolong.Contracts.Models.ControlModeId.Custom1));

        var root = TestSourceRoot.Path;
        var windowCode = File.ReadAllText(Path.Combine(root, "src", "Jiaolong.ControlCenter", "Prototype", "PrototypeWindow.xaml.cs"));
        int start = windowCode.IndexOf("private void OnCustomProfileRequested(", StringComparison.Ordinal);
        int end = windowCode.IndexOf("\n    private ", start + 10, StringComparison.Ordinal);
        Assert.IsTrue(start >= 0 && end > start);
        var handler = windowCode[start..end];
        Assert.IsFalse(handler.Contains("ManagePerformancePresets(", StringComparison.Ordinal),
            "Clicking Custom 1/2/3 must apply immediately out-of-the-box instead of redirecting to preset setup.");
        StringAssert.Contains(handler, "ApplyCatalogModeAsync(");

        Assert.AreEqual(1, Jiaolong_ControlCenter.Services.PresetCatalogController.DefaultSlotForMode(Jiaolong.Contracts.Models.ControlModeId.Custom1));
        Assert.AreEqual(2, Jiaolong_ControlCenter.Services.PresetCatalogController.DefaultSlotForMode(Jiaolong.Contracts.Models.ControlModeId.Custom2));
        Assert.AreEqual(3, Jiaolong_ControlCenter.Services.PresetCatalogController.DefaultSlotForMode(Jiaolong.Contracts.Models.ControlModeId.Custom3));
    }

    [TestMethod]
    public void Mode_switch_suppresses_in_app_dynamic_island_and_toast_avoids_geometric_clip_stutter()
    {
        var root = TestSourceRoot.Path;
        var windowCode = File.ReadAllText(Path.Combine(root, "src", "Jiaolong.ControlCenter", "Prototype", "PrototypeWindow.xaml.cs"));
        var turboCode = File.ReadAllText(Path.Combine(root, "src", "Jiaolong.ControlCenter", "Prototype", "PrototypeWindow.Turbo.cs"));
        var islandCode = File.ReadAllText(Path.Combine(root, "src", "Jiaolong.ControlCenter", "Controls", "DynamicIslandToast.xaml.cs"));

        StringAssert.Contains(windowCode, "suppressInAppIsland: true");
        StringAssert.Contains(turboCode, "suppressInAppIsland: true");

        int osdStart = windowCode.IndexOf("private void ShowOsd(", StringComparison.Ordinal);
        int osdEnd = windowCode.IndexOf("internal static Color ResolveOsdAccentColor", osdStart, StringComparison.Ordinal);
        Assert.IsTrue(osdStart >= 0 && osdEnd > osdStart);
        var osdBody = windowCode[osdStart..osdEnd];
        int suppressIdx = osdBody.IndexOf("mainWindowActive && suppressInAppIsland", StringComparison.Ordinal);
        int prefsIdx = osdBody.IndexOf("preferences.Load().ShowOsdNotifications", StringComparison.Ordinal);
        int hubIdx = osdBody.IndexOf("StatusIslandHub.Show(", StringComparison.Ordinal);
        Assert.IsTrue(suppressIdx >= 0 && prefsIdx > suppressIdx && hubIdx > prefsIdx);

        Assert.IsFalse(islandCode.Contains("CreateGeometricClip", StringComparison.Ordinal));
        Assert.IsFalse(islandCode.Contains("CreateExpressionAnimation", StringComparison.Ordinal));
        StringAssert.Contains(islandCode, "capsuleShape.StartAnimation(\"Scale\", spring)");
        StringAssert.Contains(islandCode, "SpringVector2NaturalMotionAnimation");

        StringAssert.Contains(windowCode, "(elapsedMs - lastModeColorSampleMs) < 33.0");
    }

    [TestMethod]
    public void Settings_tray_notice_uses_uniform_border_and_automation_temp_uses_10s_freshness()
    {
        var root = TestSourceRoot.Path;
        var settingsXaml = File.ReadAllText(Path.Combine(root, "src", "Jiaolong.ControlCenter", "Prototype", "Controls", "PrototypePageWorkspace.xaml"));
        int noticeIdx = settingsXaml.IndexOf("托盘驻留规则", StringComparison.Ordinal);
        Assert.IsTrue(noticeIdx > 0);
        var noticeRegion = settingsXaml.Substring(Math.Max(0, noticeIdx - 800), 900);
        Assert.IsFalse(noticeRegion.Contains("BorderThickness=\"2,0,0,0\"", StringComparison.Ordinal));
        StringAssert.Contains(noticeRegion, "CornerRadius=\"10\"");

        var autoService = File.ReadAllText(Path.Combine(root, "src", "Jiaolong.ControlCenter", "Prototype", "Controls", "AutomationWorkspaceV2.Service.cs"));
        Assert.IsFalse(autoService.Contains("TimeSpan.FromSeconds(3)", StringComparison.Ordinal));
        StringAssert.Contains(autoService, "TimeSpan.FromSeconds(10)");
    }

    [TestMethod]
    public void Mode_hover_glows_are_mode_specific_and_settings_layout_avoids_nested_cards_and_stretched_boxes()
    {
        var root = TestSourceRoot.Path;
        var modeBarCode = File.ReadAllText(Path.Combine(root, "src", "Jiaolong.ControlCenter", "Prototype", "Controls", "HomeModeBar.xaml.cs"));
        foreach (var mode in new[] { "Office", "Gaming", "Turbo", "Custom" })
            StringAssert.Contains(modeBarCode, $"case PrototypePerformanceMode.{mode}:");
        StringAssert.Contains(modeBarCode, "AddSilhouetteGlow(");

        var settingsXaml = File.ReadAllText(Path.Combine(root, "src", "Jiaolong.ControlCenter", "Prototype", "Controls", "PrototypePageWorkspace.xaml"));
        int runtimeStart = settingsXaml.IndexOf("x:Name=\"SettingsRuntimeCard\"", StringComparison.Ordinal);
        int band2Start = settingsXaml.IndexOf("Band 2:", runtimeStart, StringComparison.Ordinal);
        Assert.IsTrue(runtimeStart >= 0 && band2Start > runtimeStart);
        var runtimeSegment = settingsXaml[runtimeStart..band2Start];
        Assert.IsFalse(runtimeSegment.Contains("CornerRadius=\"12\"", StringComparison.Ordinal),
            "SettingsRuntimeCard must use flat hairline dividers instead of nested KPI cards.");

        StringAssert.Contains(settingsXaml, "x:Name=\"SettingsRefreshRateSelector\" Grid.Column=\"1\" Width=\"136\"");
        StringAssert.Contains(settingsXaml, "x:Name=\"SettingsPowerModeSelector\" Grid.Column=\"1\" Width=\"148\"");
        StringAssert.Contains(settingsXaml, "x:Name=\"SettingsLogoStyleSelector\" Grid.Column=\"1\" Width=\"154\"");
        StringAssert.Contains(settingsXaml, "x:Name=\"SettingsTrayThemeSelector\" Grid.Column=\"1\" Width=\"154\"");
    }
}
