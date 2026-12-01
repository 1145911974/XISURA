namespace Jiaolong.ControlCenter.Tests;

using Jiaolong_ControlCenter.Prototype.Controls;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;
using System.Reflection;

[TestClass]
public sealed class FanWorkspaceV2ContractTests
{
    [TestMethod]
    public void Live_fan_strategy_selection_defers_only_fixed_and_curve()
    {
        var method = typeof(FanWorkspaceV2).GetMethod("ShouldDeferLiveFanStrategy", BindingFlags.Static | BindingFlags.NonPublic);
        Assert.IsNotNull(method);
        bool Defer(bool editing, bool importing, bool fixedMode, bool curveMode) =>
            (bool)method.Invoke(null, [editing, importing, fixedMode, curveMode])!;
        Assert.IsTrue(Defer(false, false, true, false));
        Assert.IsTrue(Defer(false, false, false, true));
        Assert.IsFalse(Defer(false, false, false, false));
        Assert.IsFalse(Defer(true, false, false, true));
        Assert.IsFalse(Defer(false, true, false, true));
    }

    [TestMethod]
    public void Fan_preset_success_requires_a_confirmed_page_and_successful_outer_result()
    {
        var method = typeof(FanWorkspaceV2).GetMethod("IsFanPresetApplicationConfirmed", BindingFlags.Static | BindingFlags.NonPublic);
        Assert.IsNotNull(method, "Fan UI must evaluate the actual page result before leaving preset management.");
        foreach (var pageState in new[] { ApplyState.Confirmed, ApplyState.Partial, ApplyState.Failed, ApplyState.SubmittedUnverified })
        foreach (var outerState in new[] { CommandState.Applied, CommandState.Rejected, CommandState.RecoveryRequired })
        {
            var result = new CommandResult(Guid.NewGuid(), outerState, null, RequiredUserAction.None, null, false)
            { ExecutionState = new(1, 1, 1, ControlModeId.Gaming, PerformanceMode.Balanced,
                [new(ControlPageId.Fan, null, 1, pageState, [], [], [], null)], []) };
            Assert.AreEqual(outerState == CommandState.Applied && pageState == ApplyState.Confirmed,
                (bool)method.Invoke(null, [result])!, $"{outerState}/{pageState}");
        }
        var missing = new CommandResult(Guid.NewGuid(), CommandState.Applied, null, RequiredUserAction.None, null, false);
        Assert.IsFalse((bool)method.Invoke(null, [missing])!);
        var confirmed = missing with { ExecutionState = new(1, 1, 1, ControlModeId.Gaming, PerformanceMode.Balanced,
            [new(ControlPageId.Fan, null, 1, ApplyState.Confirmed, [], [], [], null)], []) };
        Assert.IsFalse((bool)method.Invoke(null, [confirmed with
        { Error = Jiaolong.Contracts.Errors.ServiceError.Create(Jiaolong.Contracts.Errors.ErrorCode.HardwareReadFailed, confirmed.OperationId, false) }])!);
        Assert.IsFalse((bool)method.Invoke(null, [confirmed with
        { ExecutionState = confirmed.ExecutionState! with { Pages = [confirmed.ExecutionState!.Pages[0] with { ErrorCode = "HardwareReadFailed" }] } }])!);
    }

    [TestMethod]
    public void Fan_route_mounts_the_airflow_workspace_and_hides_the_legacy_draft()
    {
        string host = ReadSource("src", "Jiaolong.ControlCenter", "Prototype", "Controls", "PrototypePageWorkspace.xaml");

        StringAssert.Contains(host, "<local:FanWorkspaceV2 x:Name=\"FanWorkspace\"");
        StringAssert.Contains(host, "<Grid x:Name=\"LegacyFanHeader\" Grid.Row=\"0\" ColumnSpacing=\"14\" Visibility=\"Collapsed\"");
        StringAssert.Contains(host, "<ScrollViewer x:Name=\"LegacyFanContent\" Grid.Row=\"1\"");
        StringAssert.Contains(host, "HorizontalScrollBarVisibility=\"Disabled\" Visibility=\"Collapsed\"");
    }

    [TestMethod]
    public void Fan_motion_maps_visual_speed_and_smooths_interruptibly()
    {
        double previous = 0;
        for (int rpm = 250; rpm <= 7000; rpm += 250)
        {
            double speed = FanMotionMath.MapRpmToRevolutionsPerSecond(rpm);
            Assert.IsTrue(speed > previous);
            Assert.IsTrue(speed - previous < .2);
            previous = speed;
        }
        Assert.AreEqual(0d, FanMotionMath.MapRpmToRevolutionsPerSecond(null));
        Assert.AreEqual(0d, FanMotionMath.MapRpmToRevolutionsPerSecond(double.NaN));
        Assert.AreEqual(FanMotionMath.MapRpmToRevolutionsPerSecond(7000), FanMotionMath.MapRpmToRevolutionsPerSecond(9000));

        Assert.AreEqual(1d, FanMotionMath.NormalizeFanStrength(9000), .0001);
        Assert.AreEqual(0d, FanMotionMath.NormalizeFanStrength(null), .0001);
        double first = FanMotionMath.SmoothToward(0, 1, .1, .55);
        double second = FanMotionMath.SmoothToward(first, 1, .1, .55);
        Assert.IsTrue(first is > 0 and < 1);
        Assert.IsTrue(second > first && second < 1);
    }

    [TestMethod]
    public void Fan_page_keeps_unknown_telemetry_and_defers_hardware_writes()
    {
        string xaml = ReadSource("src", "Jiaolong.ControlCenter", "Prototype", "Controls", "FanWorkspaceV2.xaml");
        string code = ReadSource("src", "Jiaolong.ControlCenter", "Prototype", "Controls", "FanWorkspaceV2.xaml.cs");
        StringAssert.Contains(xaml, "-- RPM");
        StringAssert.Contains(xaml, "-- °C");
        Assert.IsFalse(xaml.Contains("安全保护", StringComparison.Ordinal));
        StringAssert.Contains(xaml, "7000");
        Assert.IsFalse(xaml.Contains("FanAirflowCanvas", StringComparison.Ordinal));
        StringAssert.Contains(code, "SmoothToward");
        StringAssert.Contains(code, "AnimationsEnabled");
        Assert.IsFalse(code.Contains("SendCommandAsync", StringComparison.Ordinal));
    }

    [TestMethod]
    public void Fan_curve_preset_cannot_be_applied_without_a_hardware_transport()
    {
        string xaml = ReadSource("src", "Jiaolong.ControlCenter", "Prototype", "Controls", "FanWorkspaceV2.xaml");
        string code = ReadSource("src", "Jiaolong.ControlCenter", "Prototype", "Controls", "FanWorkspaceV2.xaml.cs");
        string curve = ReadSource("src", "Jiaolong.ControlCenter", "Prototype", "Controls", "FanCurveWorkspaceV2.xaml.cs");

        StringAssert.Contains(xaml, "FanCurveWorkspaceV2");
        StringAssert.Contains(curve, "不是硬件安全保证");
        StringAssert.Contains(code, "PresetToolbar.UseRequested += OnUsePreset");
        StringAssert.Contains(code, "new SetFanControlCommand");
        StringAssert.Contains(code, "RiskConfirmed: true");
        StringAssert.Contains(code, "session.ExecuteAsync(command");
        string use = code[code.IndexOf("private async void OnUsePreset", StringComparison.Ordinal)..];
        Assert.IsFalse(use.Contains("ContentDialogCoordinator.ShowAsync", StringComparison.Ordinal), "Fan adjustments should not interrupt with recommendation intervals.");
        StringAssert.Contains(code, "FanCurveWorkspace.Visibility = Visibility.Visible;");
        StringAssert.Contains(code, "FixedTarget.Visibility = FixedTargetSlider.Visibility = Visibility.Visible;");
        StringAssert.Contains(code, "FixedTarget.IsEnabled = FixedTargetSlider.IsEnabled = true;");
        StringAssert.Contains(code, "FanCurveWorkspace.Opacity = 1;");
        StringAssert.Contains(code, "FanCurveWorkspace.SetRecommendationVisible(curveSelected);");
        StringAssert.Contains(curve, "CurvePlot.ShowRecommendation = visible;");
        StringAssert.Contains(code, "awaitingFixedTarget = FixedStrategy.IsChecked == true;");
        StringAssert.Contains(code, "awaitingCurveTarget = CurveStrategy.IsChecked == true;");
        StringAssert.Contains(xaml, "Click=\"OnApplyCurveClick\"");
        string modeChange = code[code.IndexOf("private async void OnFanEditingModeChanged", StringComparison.Ordinal)..
            code.IndexOf("private async void OnFanSaveAsRequested", StringComparison.Ordinal)];
        StringAssert.Contains(modeChange, "UpdateFanPresetAvailability();", "Leaving preset editing must refresh the live curve button even if the selected radio button does not change.");
        StringAssert.Contains(use, "bool succeeded = result.State == CommandState.Applied && result.Error is null;");
        StringAssert.Contains(use, "UpdateFanActiveBadge(confirmed);");
        string catalogApply = use[use.IndexOf("if (liveState is null && Catalog is not null)", StringComparison.Ordinal)..
            use.IndexOf("if (applyingPreset || savingPreset", StringComparison.Ordinal)];
        StringAssert.Contains(catalogApply, "IsFanPresetApplicationConfirmed(result)");
        StringAssert.Contains(catalogApply, "风扇预设未完整应用");
        Assert.IsTrue(catalogApply.TrimEnd().EndsWith("return false;\r\n        }", StringComparison.Ordinal) ||
            catalogApply.TrimEnd().EndsWith("return false;\n        }", StringComparison.Ordinal),
            "A failed, partial, missing, or unverified Fan page must not close preset management as successful.");
        string reset = code[code.IndexOf("private async void OnResetFanPreset", StringComparison.Ordinal)..
            code.IndexOf("private async Task<bool> SaveFanPresetAsync", StringComparison.Ordinal)];
        int publish = reset.IndexOf("await Catalog.PublishAsync", StringComparison.Ordinal);
        Assert.IsTrue(publish > reset.IndexOf("curveDrafts.Remove(key)", StringComparison.Ordinal));
        Assert.IsTrue(publish > reset.IndexOf("dirtyPresets.Remove(key)", StringComparison.Ordinal));
        Assert.IsTrue(publish > reset.IndexOf("RestoreDraft(envelope.Payload.Deserialize<FanCurveState>()!)", StringComparison.Ordinal),
            "A publication failure must not leave a stale editor draft over the locally reset preset.");
        StringAssert.Contains(reset, "本地默认值已恢复，服务同步未完成");
        StringAssert.Contains(reset, "return;");
    }

    private static string ReadSource(params string[] parts) => File.ReadAllText(Path.Combine([FindRepositoryRoot(), .. parts]));

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(global::Jiaolong.ControlCenter.Tests.TestSourceRoot.Path);
        while (directory is not null && !Directory.Exists(Path.Combine(directory.FullName, "src")))
            directory = directory.Parent;
        return directory?.FullName ?? throw new DirectoryNotFoundException("Repository root not found.");
    }
}
