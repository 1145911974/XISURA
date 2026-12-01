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
        StringAssert.Contains(fanBlocked.Message, "V35");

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
    }

    private static string FindRoot()
    {
        var dir = new DirectoryInfo(TestSourceRoot.Path);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Jiaolong.ControlCenter.slnx")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new DirectoryNotFoundException("Repository root not found.");
    }
}
