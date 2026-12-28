using System.IO;
using System.Linq;
using System.Xml.Linq;
using Jiaolong.Contracts.Models;
using Jiaolong_ControlCenter.Services;

namespace Jiaolong.ControlCenter.Tests;

[TestClass]
public sealed class NeverGreyUiContractTests
{
    private static readonly XNamespace Ui = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2006/xaml";

    [TestMethod]
    public void Active_theme_and_v2_resources_never_dim_disabled_visual_states()
    {
        foreach (string relative in new[]
        {
            "src/Jiaolong.ControlCenter/Prototype/PrototypeThemeResources.xaml",
            "src/Jiaolong.ControlCenter/Prototype/PerformanceV2Resources.xaml",
            "src/Jiaolong.ControlCenter/Prototype/Controls/AutomationWorkspaceV2.xaml"
        })
        {
            var doc = XDocument.Load(Path.Combine(FindRoot(), relative));
            var disabledStates = doc.Descendants(Ui + "VisualState")
                .Where(state => (string?)state.Attribute(X + "Name") is "Disabled" or "CheckedDisabled");
            foreach (var state in disabledStates)
            {
                foreach (var setter in state.Descendants(Ui + "Setter"))
                {
                    string? target = (string?)setter.Attribute("Target");
                    string? value = (string?)setter.Attribute("Value");
                    if (target?.EndsWith(".Opacity", StringComparison.Ordinal) == true &&
                        double.TryParse(value, System.Globalization.CultureInfo.InvariantCulture, out double opacity))
                    {
                        Assert.IsGreaterThanOrEqualTo(0.75, opacity,
                            $"{relative} visual state '{state.Attribute(X + "Name")?.Value}' must not dim {target} to {opacity}.");
                    }
                }
            }
        }
    }

    [TestMethod]
    public void Active_v2_workspaces_have_no_disabled_xaml_defaults_or_opacity_dimming()
    {
        string root = FindRoot();
        foreach (string xamlFile in new[]
        {
            "src/Jiaolong.ControlCenter/Prototype/Controls/PerformanceWorkspaceV2.xaml",
            "src/Jiaolong.ControlCenter/Prototype/Controls/AdvancedCpuTuningWorkspaceV2.xaml",
            "src/Jiaolong.ControlCenter/Prototype/Controls/GpuWorkspaceV2.xaml",
            "src/Jiaolong.ControlCenter/Prototype/Controls/FanWorkspaceV2.xaml",
            "src/Jiaolong.ControlCenter/Prototype/Controls/LightingWorkspaceV2.xaml"
        })
        {
            string xaml = File.ReadAllText(Path.Combine(root, xamlFile));
            Assert.IsFalse(xaml.Contains("IsEnabled=\"False\"", StringComparison.OrdinalIgnoreCase),
                $"{xamlFile} must not statically disable controls with IsEnabled=\"False\".");
        }

        foreach (string codeFile in new[]
        {
            "src/Jiaolong.ControlCenter/Controls/PerformanceParameterRowV2.xaml.cs",
            "src/Jiaolong.ControlCenter/Controls/AdvancedCpuFieldRowV2.xaml.cs",
            "src/Jiaolong.ControlCenter/Controls/PagePresetToolbar.xaml.cs",
            "src/Jiaolong.ControlCenter/Prototype/Controls/PerformanceWorkspaceV2.xaml.cs",
            "src/Jiaolong.ControlCenter/Prototype/Controls/AdvancedCpuTuningWorkspaceV2.xaml.cs",
            "src/Jiaolong.ControlCenter/Prototype/Controls/GpuWorkspaceV2.xaml.cs",
            "src/Jiaolong.ControlCenter/Prototype/Controls/GpuWorkspaceV2.Clock.cs",
            "src/Jiaolong.ControlCenter/Prototype/Controls/GpuWorkspaceV2.Presets.cs",
            "src/Jiaolong.ControlCenter/Prototype/Controls/GpuWorkspaceV2.VoltageBoost.cs",
            "src/Jiaolong.ControlCenter/Prototype/Controls/GpuWorkspaceV2.VoltageLock.cs",
            "src/Jiaolong.ControlCenter/Prototype/Controls/FanWorkspaceV2.xaml.cs",
            "src/Jiaolong.ControlCenter/Prototype/Controls/FanCurveWorkspaceV2.xaml.cs",
            "src/Jiaolong.ControlCenter/Prototype/Controls/LightingWorkspaceV2.xaml.cs",
            "src/Jiaolong.ControlCenter/Prototype/Controls/HomeModeBar.xaml.cs",
            "src/Jiaolong.ControlCenter/Prototype/Controls/HomeHero.xaml.cs",
            "src/Jiaolong.ControlCenter/Prototype/TrayQuickConsoleWindow.xaml.cs",
            "src/Jiaolong.ControlCenter/Prototype/TrayQuickConsoleWindow.Fan.cs",
            "src/Jiaolong.ControlCenter/Prototype/TrayQuickConsoleWindow.Selection.cs"
        })
        {
            string code = File.ReadAllText(Path.Combine(root, codeFile));
            Assert.IsFalse(code.Contains("IsEnabled = false", StringComparison.Ordinal),
                $"{codeFile} must not disable controls with IsEnabled = false.");
            foreach (string dimPattern in new[] { "0.45d", "0.48", "0.58", ".42" })
                Assert.IsFalse(code.Contains(dimPattern, StringComparison.Ordinal),
                    $"{codeFile} must not dim control opacity with '{dimPattern}'.");
        }
    }

    [TestMethod]
    public void Interaction_gate_explains_session_power_and_capability_conditions()
    {
        var readyCaps = new CapabilitySnapshot([
            new("cpuTuning", CapabilityState.Available, null),
            new("fanControl", CapabilityState.ReadOnly, "bldingFanMappingNotConfirmed")
        ]) { SupportState = DeviceSupportState.Ready, IsOnAcPower = true };

        Assert.IsTrue(InteractionGate.Evaluate(HomeSessionStatus.Connected, false, readyCaps, "cpuTuning", requireAcPower: true, acPowerConnected: true).CanWrite);

        var dcBlocked = InteractionGate.Evaluate(HomeSessionStatus.Connected, false, readyCaps, "cpuTuning", requireAcPower: true, acPowerConnected: false);
        Assert.AreEqual(InteractionGateStatus.AcPowerRequired, dcBlocked.Status);
        StringAssert.Contains(dcBlocked.Message, "交流电源");

        var fanBlocked = InteractionGate.Evaluate(HomeSessionStatus.Connected, false, readyCaps, "fanControl");
        Assert.AreEqual(InteractionGateStatus.CapabilityUnavailable, fanBlocked.Status);
        StringAssert.Contains(fanBlocked.Message, "EC 风扇映射位未确认");

        var recoveryBlocked = InteractionGate.Evaluate(HomeSessionStatus.ReadOnly, true, readyCaps, "cpuTuning");
        Assert.AreEqual(InteractionGateStatus.RecoveryOnly, recoveryBlocked.Status);
    }

    [TestMethod]
    public void Advanced_cpu_balances_columns_and_uses_unified_sliders_and_exclusive_curve_modes()
    {
        string root = FindRoot();
        string xaml = File.ReadAllText(Path.Combine(root, "src/Jiaolong.ControlCenter/Prototype/Controls/AdvancedCpuTuningWorkspaceV2.xaml"));
        string code = File.ReadAllText(Path.Combine(root, "src/Jiaolong.ControlCenter/Prototype/Controls/AdvancedCpuTuningWorkspaceV2.xaml.cs"));

        int leftSmuIdx = xaml.IndexOf("x:Name=\"AdvancedSmuPanel\"", StringComparison.Ordinal);
        int rightPboIdx = xaml.IndexOf("x:Name=\"AdvancedPboPanel\"", StringComparison.Ordinal);
        int tempIdx = xaml.IndexOf("x:Name=\"TemperatureBoundaryHelp\"", StringComparison.Ordinal);
        Assert.IsTrue(leftSmuIdx >= 0 && tempIdx > leftSmuIdx && tempIdx < rightPboIdx,
            "Temperature boundary must reside in the left column to balance left/right card heights.");

        StringAssert.Contains(xaml, "<ToggleSwitch x:Name=\"OcEnabledToggle\"");
        StringAssert.Contains(xaml, "shared:AdvancedCpuFieldRowV2 x:Name=\"BootProcessorRow\"");
        StringAssert.Contains(xaml, "shared:AdvancedCpuFieldRowV2 x:Name=\"AllCoreCurveRow\"");
        StringAssert.Contains(xaml, "shared:AdvancedCpuFieldRowV2 x:Name=\"OcClockInput\"");
        StringAssert.Contains(xaml, "shared:AdvancedCpuFieldRowV2 x:Name=\"OcClockOffsetInput\"");
        StringAssert.Contains(xaml, "shared:AdvancedCpuFieldRowV2 x:Name=\"OcVoltageInput\"");
        StringAssert.Contains(code, "AllCoreCurveRow.Visibility = isAllCore ? Visibility.Visible : Visibility.Collapsed;");
        StringAssert.Contains(code, "PerCoreCurvePanel.Visibility = isPerCore ? Visibility.Visible : Visibility.Collapsed;");
        StringAssert.Contains(xaml, "x:Name=\"OcContentHost\"");
        StringAssert.Contains(xaml, "x:Name=\"OneWaySmuContentHost\"");
        Assert.IsFalse(xaml.Contains("x:Name=\"OcExpandButton\"", StringComparison.Ordinal));
        Assert.IsFalse(xaml.Contains("x:Name=\"OneWaySmuExpandButton\"", StringComparison.Ordinal));
        Assert.IsFalse(code.Contains("ToggleAccordionVisual(", StringComparison.Ordinal));

        string fieldRow = File.ReadAllText(Path.Combine(root, "src/Jiaolong.ControlCenter/Controls/AdvancedCpuFieldRowV2.xaml.cs"));
        StringAssert.Contains(fieldRow, "public double? DisplayedValue");
        StringAssert.Contains(fieldRow, "Rail.SetValue(railValue);");
        StringAssert.Contains(fieldRow, "SetSynchronizedText(railValue is double actual ? Format(actual) : string.Empty);");
        StringAssert.Contains(code, "OcClockInput.Value ?? OcClockInput.DisplayedValue");

        string settings = File.ReadAllText(Path.Combine(root, "src/Jiaolong.ControlCenter/Prototype/Controls/PrototypePageWorkspace.xaml"));
        StringAssert.Contains(settings, "x:Name=\"SettingsAppVersionBadge\"");
        StringAssert.Contains(settings, "x:Name=\"SettingsClientVersionText\"");
        StringAssert.Contains(settings, "x:Name=\"SettingsServiceVersionText\"");
    }

    [TestMethod]
    public void Console_is_out_of_box_ready_with_draggable_sliders_clean_tray_highlight_and_inline_fan_notice()
    {
        string root = FindRoot();

        string rail = File.ReadAllText(Path.Combine(root, "src/Jiaolong.ControlCenter/Controls/PerformanceTuningRailV2.xaml.cs"));
        Assert.IsFalse(rail.Contains("InputSlider.IsEnabled = currentValue.HasValue", StringComparison.Ordinal));
        StringAssert.Contains(rail, "InputSlider.IsEnabled = true;");
        Assert.IsFalse(rail.Contains("if (!IsEnabled || !InputSlider.IsEnabled", StringComparison.Ordinal));

        string tray = File.ReadAllText(Path.Combine(root, "src/Jiaolong.ControlCenter/Prototype/TrayQuickConsoleWindow.Selection.cs"));
        Assert.IsFalse(tray.Contains("if ((previewMode ?? confirmedMode) == mode)", StringComparison.Ordinal));
        StringAssert.Contains(tray, "var activeMode = displayedMode ?? previewMode ?? observedMode ?? confirmedMode;");
        StringAssert.Contains(tray, "if (activeMode == mode)");

        string auto = File.ReadAllText(Path.Combine(root, "src/Jiaolong.ControlCenter/Prototype/Controls/AutomationWorkspaceV2.xaml"));
        StringAssert.Contains(auto, "x:Name=\"CpuFollowAuthorizationCard\"");
        StringAssert.Contains(auto, "Visibility=\"Collapsed\"");

        StringAssert.DoesNotMatch(
            File.ReadAllText(Path.Combine(root, "src/Jiaolong.ControlCenter/Prototype/Controls/AdvancedCpuTuningWorkspaceV2.xaml.cs")),
            new System.Text.RegularExpressions.Regex(@"ocRow\.UseHardwareFallback\s*=\s*false"));

        string fan = File.ReadAllText(Path.Combine(root, "src/Jiaolong.ControlCenter/Prototype/Controls/FanWorkspaceV2.xaml"));
        StringAssert.Contains(fan, "x:Name=\"FanBiosNoticeBorder\"");

        string session = File.ReadAllText(Path.Combine(root, "src/Jiaolong.ControlCenter/Services/HomeControlSession.cs"));
        StringAssert.Contains(session, "bldingFanMappingNotConfirmed");
        StringAssert.Contains(session, "suppressModalFanMapping");

        StringAssert.Contains(rail, "ActiveFill.Width = 0d;");
        string perfCode = File.ReadAllText(Path.Combine(root, "src/Jiaolong.ControlCenter/Prototype/Controls/PerformanceWorkspaceV2.xaml.cs"));
        StringAssert.Contains(perfCode, "AdvancedWorkspace.SetLiveSmuMp1Temperature(value);");
        StringAssert.Contains(perfCode, "AdvancedWorkspace.SetLiveSmuPptWatts(value);");
        string settingsXaml = File.ReadAllText(Path.Combine(root, "src/Jiaolong.ControlCenter/Prototype/Controls/PrototypePageWorkspace.xaml"));
        StringAssert.Contains(settingsXaml, "x:Name=\"SettingsRefreshRateSelector\"");
        StringAssert.Contains(settingsXaml, "x:Name=\"SettingsAutoRefreshRateToggle\"");
        string recovery = File.ReadAllText(Path.Combine(root, "src/Jiaolong.ControlCenter/Prototype/PrototypeWindow.Recovery.cs"));
        StringAssert.Contains(recovery, "StatusIslandHub.Show");
        StringAssert.Contains(recovery, "一键修复");
    }

    [TestMethod]
    public void V128_release_surfaces_v35_guidance_dgpu_monitor_osd_and_tray_refresh()
    {
        string root = FindRoot();
        string advXaml = File.ReadAllText(Path.Combine(root, "src/Jiaolong.ControlCenter/Prototype/Controls/AdvancedCpuTuningWorkspaceV2.xaml"));
        StringAssert.Contains(advXaml, "x:Name=\"OneWaySmuContentHost\"");
        StringAssert.Contains(advXaml, "x:Name=\"OcContentHost\"");
        StringAssert.Contains(advXaml, "x:Name=\"OcFieldsUnavailableNotice\"");
        Assert.IsLessThan(
            advXaml.IndexOf("x:Name=\"AdvancedPboPanel\"", StringComparison.Ordinal),
            advXaml.IndexOf("x:Name=\"TemperatureBoundaryHelp\"", StringComparison.Ordinal),
            "TemperatureBoundaryHelp must remain inside AdvancedSmuPanel before AdvancedPboPanel.");

        string gpuXaml = File.ReadAllText(Path.Combine(root, "src/Jiaolong.ControlCenter/Prototype/Controls/GpuWorkspaceV2.xaml"));
        Assert.IsFalse(gpuXaml.Contains("DgpuProcessCard", StringComparison.Ordinal));

        string settingsXaml = File.ReadAllText(Path.Combine(root, "src/Jiaolong.ControlCenter/Prototype/Controls/PrototypePageWorkspace.xaml"));
        StringAssert.Contains(settingsXaml, "x:Name=\"SettingsOsdToggle\"");

        string trayXaml = File.ReadAllText(Path.Combine(root, "src/Jiaolong.ControlCenter/Prototype/TrayQuickConsoleWindow.xaml"));
        StringAssert.Contains(trayXaml, "x:Name=\"TrayRefreshRateButton\"");

        string osdCs = File.ReadAllText(Path.Combine(root, "src/Jiaolong.ControlCenter/Prototype/OsdOverlayWindow.xaml.cs"));
        StringAssert.Contains(osdCs, "WsExNoActivate");
        StringAssert.Contains(osdCs, "WsExTransparent");
    }

    [TestMethod]
    public void V130_settings_toggles_avoid_xaml_load_crash_and_app_exits_on_launch_failure()
    {
        string root = FindRoot();
        string settingsXaml = File.ReadAllText(Path.Combine(root, "src/Jiaolong.ControlCenter/Prototype/Controls/PrototypePageWorkspace.xaml"));
        var osdLine = settingsXaml.Split('\n').FirstOrDefault(line => line.Contains("x:Name=\"SettingsOsdToggle\"", StringComparison.Ordinal));
        Assert.IsNotNull(osdLine, "SettingsOsdToggle must exist in PrototypePageWorkspace.xaml.");
        StringAssert.Contains(osdLine, "IsOn=\"False\"");
        Assert.IsFalse(osdLine.Contains("IsOn=\"True\"", StringComparison.Ordinal), "SettingsOsdToggle must not specify IsOn=\"True\" before SettingsStatusText is constructed.");

        foreach (string toggleName in new[]
        {
            "SettingsStartupToggle",
            "SettingsRememberWindowSizeToggle",
            "SettingsKeepChangesOnExitToggle",
            "SettingsOsdToggle",
            "SettingsAutoRefreshRateToggle"
        })
        {
            var line = settingsXaml.Split('\n').FirstOrDefault(l => l.Contains($"x:Name=\"{toggleName}\"", StringComparison.Ordinal));
            Assert.IsNotNull(line, $"{toggleName} must exist in PrototypePageWorkspace.xaml.");
            Assert.IsFalse(line.Contains("IsOn=\"True\"", StringComparison.Ordinal), $"{toggleName} must not specify IsOn=\"True\" in XAML.");
        }

        string settingsCs = File.ReadAllText(Path.Combine(root, "src/Jiaolong.ControlCenter/Prototype/Controls/PrototypePageWorkspace.xaml.cs"));
        int osdHandlerStart = settingsCs.IndexOf("private void OnSettingsOsdToggled(", StringComparison.Ordinal);
        Assert.IsTrue(osdHandlerStart >= 0, "OnSettingsOsdToggled must exist.");
        int osdHandlerEnd = settingsCs.IndexOf("\n    }", osdHandlerStart, StringComparison.Ordinal);
        string osdHandler = settingsCs[osdHandlerStart..osdHandlerEnd];
        StringAssert.Contains(osdHandler, "SettingsStatusText is null");

        string appCs = File.ReadAllText(Path.Combine(root, "src/Jiaolong.ControlCenter/App.xaml.cs"));
        int launchCatchStart = appCs.IndexOf("catch (Exception ex)", StringComparison.Ordinal);
        Assert.IsTrue(launchCatchStart >= 0, "OnLaunched catch block must exist in App.xaml.cs.");
        string launchCatch = appCs[launchCatchStart..];
        StringAssert.Contains(launchCatch, "if (_window is null) Exit();");
    }

    [TestMethod]
    public void V131_advanced_sections_visible_by_default_and_preset_buttons_non_overlapping()
    {
        string root = FindRoot();
        string perfXaml = File.ReadAllText(Path.Combine(root, "src/Jiaolong.ControlCenter/Prototype/Controls/PerformanceWorkspaceV2.xaml"));
        Assert.IsFalse(perfXaml.Contains("Margin=\"220,0,0,0\"", StringComparison.Ordinal),
            "Preset submission buttons must flow inside a horizontal StackPanel instead of overlapping via a fixed offset.");
        StringAssert.Contains(perfXaml, "x:Name=\"CpuSubmissionEditorButton\"");
        StringAssert.Contains(perfXaml, "x:Name=\"CpuSavedSubmissionButton\"");
        StringAssert.Contains(perfXaml, "Style=\"{StaticResource ControlGlassButtonStyle}\"");

        string advXaml = File.ReadAllText(Path.Combine(root, "src/Jiaolong.ControlCenter/Prototype/Controls/AdvancedCpuTuningWorkspaceV2.xaml"));
        StringAssert.Contains(advXaml, "<Grid x:Name=\"OneWaySmuContentHost\" Visibility=\"Visible\">");
        StringAssert.Contains(advXaml, "<Grid x:Name=\"OcContentHost\" Visibility=\"Visible\">");
        Assert.IsFalse(advXaml.Contains("OneWaySmuExpandButton", StringComparison.Ordinal));
        Assert.IsFalse(advXaml.Contains("OcExpandButton", StringComparison.Ordinal));
    }

    [TestMethod]
    public void V145_osd_uses_unified_dynamic_island_capsule_and_borderless_region()
    {
        string root = FindRoot();
        string osdCs = File.ReadAllText(Path.Combine(root, "src/Jiaolong.ControlCenter/Prototype/OsdOverlayWindow.xaml.cs"));
        StringAssert.Contains(osdCs, "WsExNoActivate");
        StringAssert.Contains(osdCs, "WsExTransparent");
        StringAssert.Contains(osdCs, "0x00C40000L");
        StringAssert.Contains(osdCs, "0xFFFFFFFE");
        StringAssert.Contains(osdCs, "CreateRoundRectRgn");
        StringAssert.Contains(osdCs, "SetWindowRgn");

        string osdXaml = File.ReadAllText(Path.Combine(root, "src/Jiaolong.ControlCenter/Prototype/OsdOverlayWindow.xaml"));
        StringAssert.Contains(osdXaml, "#EE10141D");
        StringAssert.Contains(osdXaml, "OsdAccentDot");
        Assert.IsFalse(osdXaml.Contains("OsdAccentBar", StringComparison.Ordinal));

        string windowCs = File.ReadAllText(Path.Combine(root, "src/Jiaolong.ControlCenter/Prototype/PrototypeWindow.xaml.cs"));
        int showOsdStart = windowCs.IndexOf("private void ShowOsd(", StringComparison.Ordinal);
        Assert.IsTrue(showOsdStart >= 0, "ShowOsd must exist in PrototypeWindow.xaml.cs.");
        int showOsdEnd = windowCs.IndexOf("private static string OsdModeLabel", showOsdStart, StringComparison.Ordinal);
        string showOsdBody = windowCs[showOsdStart..showOsdEnd];
        StringAssert.Contains(showOsdBody, "StatusIslandHub.Show(");
    }

    [TestMethod]
    public void V147_hidden_windows_show_before_move_or_resize_to_prevent_80070578_crash()
    {
        string root = FindRoot();
        string brandingCs = File.ReadAllText(Path.Combine(root, "src/Jiaolong.ControlCenter/Prototype/PrototypeWindow.Branding.cs"));
        int showPageStart = brandingCs.IndexOf("private void ShowMainPage(", StringComparison.Ordinal);
        int showPageEnd = brandingCs.IndexOf("private void ManagePerformancePresets(", showPageStart, StringComparison.Ordinal);
        string showPageBody = brandingCs[showPageStart..showPageEnd];
        Assert.IsLessThan(
            showPageBody.IndexOf("CenterCurrentWindowOnPrimary();", StringComparison.Ordinal),
            showPageBody.IndexOf("AppWindow.Show();", StringComparison.Ordinal),
            "ShowMainPage must call AppWindow.Show() before CenterCurrentWindowOnPrimary() to avoid WinUI 3 0x80070578.");

        string osdCs = File.ReadAllText(Path.Combine(root, "src/Jiaolong.ControlCenter/Prototype/OsdOverlayWindow.xaml.cs"));
        Assert.IsLessThan(
            osdCs.IndexOf("PositionAndResize(", StringComparison.Ordinal),
            osdCs.IndexOf("if (hasBeenShown) AppWindow.Show(false);", StringComparison.Ordinal),
            "OsdOverlayWindow must reattach hidden window with AppWindow.Show(false) before PositionAndResize.");

        string trayCs = File.ReadAllText(Path.Combine(root, "src/Jiaolong.ControlCenter/Prototype/TrayQuickConsoleWindow.xaml.cs"));
        Assert.IsLessThan(
            trayCs.IndexOf("AppWindow.Move(new PointInt32(workArea.X, workArea.Y));", StringComparison.Ordinal),
            trayCs.IndexOf("if (hasBeenShown) AppWindow.Show(false);", StringComparison.Ordinal),
            "TrayQuickConsoleWindow must reattach hidden window with AppWindow.Show(false) before moving or resizing.");
    }

    private static string FindRoot()
    {
        var dir = new DirectoryInfo(TestSourceRoot.Path);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Jiaolong.ControlCenter.slnx")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new DirectoryNotFoundException("Repository root not found.");
    }
}
