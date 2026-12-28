using System.Reflection;
using Jiaolong.Contracts.Models;
using Jiaolong_ControlCenter.Prototype.Controls;
using Jiaolong_ControlCenter.Services;

namespace Jiaolong.ControlCenter.Tests;

[TestClass]
public sealed class AuditRemediationTests
{
    [TestMethod]
    public void Parameter_row_flushes_preload_readback_without_the_equal_value_shortcut()
    {
        var code = Read("Controls/PerformanceParameterRowV2.xaml.cs");
        StringAssert.Contains(code, "SetValueCore(hasPendingValue ? pendingValue : null);");
        Assert.IsFalse(code.Contains("SetValue(hasPendingValue ? pendingValue : null);", StringComparison.Ordinal));
    }

    [TestMethod]
    public void Fan_live_editor_tracks_capability_downgrade_but_offline_drafts_remain_editable()
    {
        var type = typeof(FanWorkspaceV2);
        var method = type.GetMethod("CanEditFanDraft", BindingFlags.Static | BindingFlags.NonPublic);
        Assert.IsNotNull(method);
        var capabilities = new CapabilitySnapshot(
            [new("fanControl", CapabilityState.Available, null)])
        {
            Fields = [new("fixedRpm", CapabilityState.Available, true, true,
                1200, 6000, 100, "rpm", "test", "none", null, 0)]
        };
        bool CanEdit(HomeSessionStatus? status, CapabilitySnapshot? caps, bool draft) =>
            (bool)method.Invoke(null, [status, caps, draft])!;
        var connected = HomeSessionStatus.Connected;
        Assert.IsTrue(CanEdit(connected, capabilities, false));
        foreach (var state in new[] { CapabilityState.ReadOnly, CapabilityState.Unavailable })
        {
            var downgraded = capabilities with { Items = [new("fanControl", state, "dependencyUnavailable")] };
            Assert.IsFalse(CanEdit(connected, downgraded, false));
            Assert.IsTrue(CanEdit(connected, downgraded, true));
        }
        Assert.IsFalse(CanEdit(null, capabilities, false));
        Assert.IsFalse(CanEdit(connected, null, false));
        Assert.IsTrue(CanEdit(null, null, true), "Offline preset drafts do not require hardware capabilities.");
        Assert.IsTrue(CanEdit(null, capabilities, true));
        var fieldWritable = type.GetMethod("FanFieldWritable", BindingFlags.Static | BindingFlags.NonPublic)!;
        foreach (var unsupported in new[]
        {
            capabilities with { Fields = [] },
            capabilities with { Fields = [capabilities.Fields[0] with { Availability = CapabilityState.Unavailable, Writable = false }] },
            capabilities with { Fields = [capabilities.Fields[0] with { Writable = false }] }
        })
        {
            Assert.IsTrue(CanEdit(connected, unsupported, false), "Missing fixed RPM must not disable EC auto.");
            Assert.IsTrue(CanEdit(null, unsupported, true));
            Assert.IsFalse((bool)fieldWritable.Invoke(null, [unsupported, "fixedRpm"])!, "Unsupported fixed RPM stays disabled.");
        }
        Assert.IsTrue(CanEdit(connected, capabilities, false));
    }

    [TestMethod]
    public void Gpu_offset_editor_requires_current_values_and_a_usable_driver_range()
    {
        var type = typeof(GpuWorkspaceV2);
        var method = type.GetMethod("HasOffsetReadback", BindingFlags.Static | BindingFlags.NonPublic);
        Assert.IsNotNull(method);
        var nodes = Enumerable.Range(0, 127).Select(index => new GpuVfNode(700 + index, 1700, 0)).ToArray();
        var hardware = new GpuVfState(nodes, -200000, 200000, null)
        { CoreOffsetKhz = 0, CoreMinimumOffsetKhz = -100000, CoreMaximumOffsetKhz = 100000,
          MemoryOffsetKhz = 0, MemoryMinimumOffsetKhz = -100000, MemoryMaximumOffsetKhz = 100000 };
        bool Ready(GpuVfState? value, bool memory) => (bool)method.Invoke(null, [value, memory])!;
        foreach (bool memory in new[] { false, true })
        {
            Assert.IsTrue(Ready(hardware, memory));
            Assert.IsFalse(Ready(hardware with { Nodes = [] }, memory));
            Assert.IsFalse(Ready(null, memory));
            Assert.IsFalse(Ready(hardware with { Error = "readFailed" }, memory));
            Assert.IsFalse(Ready(hardware with { CoreOffsetKhz = null, MemoryOffsetKhz = null }, memory));
            Assert.IsFalse(Ready(hardware with { CoreMaximumOffsetKhz = null, MemoryMaximumOffsetKhz = null }, memory));
            Assert.IsFalse(Ready(hardware with { CoreMinimumOffsetKhz = 300000, MemoryMinimumOffsetKhz = 300000 }, memory));
            Assert.IsTrue(Ready(hardware, memory));
        }
    }

    [TestMethod]
    public void Unknown_gpu_readback_keeps_a_target_editor_without_claiming_a_live_value()
    {
        string code = Read("Prototype/Controls/GpuWorkspaceV2.xaml.cs");
        string markup = Read("Prototype/Controls/GpuWorkspaceV2.xaml");
        int applyState = code.IndexOf("public void ApplyState(HomeStateSnapshot snapshot)", StringComparison.Ordinal);
        int nextMethod = code.IndexOf("private void ApplyGpuVfState", applyState, StringComparison.Ordinal);
        string apply = code[applyState..nextMethod];
        StringAssert.Contains(markup, "目标值 · 当前限制未读回");
        StringAssert.Contains(apply, "ApplyClockLimitState(snapshot.Controls.GpuClockLimit, tuningAvailable)");
        StringAssert.Contains(apply, "当前上限未知");
        StringAssert.Contains(apply, "CoreLiveUnknown.Visibility = tuningAvailable && clockDirty ? Visibility.Collapsed : Visibility.Visible");
        string clockCode = Read("Prototype/Controls/GpuWorkspaceV2.Clock.cs");
        StringAssert.Contains(clockCode, "CoreRail.Visibility = CoreValueBox.Visibility = Visibility.Visible;");
        StringAssert.Contains(clockCode, "CoreTuningGroup.Opacity = 1.0;");
        Assert.IsFalse(markup.Contains("x:Name=\"CoreTuningGroup\" Visibility=", StringComparison.Ordinal));
    }

    [TestMethod]
    public void Saved_performance_presets_leave_active_automatic_configuration_frozen()
    {
        string code = Read("Prototype/PrototypeWindow.Branding.cs");
        string handler = code[code.IndexOf("private void InvalidateSavedPerformancePreset", StringComparison.Ordinal)..];
        handler = handler[..handler.IndexOf("private (string Name", StringComparison.Ordinal)];
        StringAssert.Contains(handler, "savedPerformanceDrafts.Remove(key)");
        StringAssert.Contains(handler, "RefreshTrayPresetCatalogAsync()");
        Assert.IsFalse(handler.Contains("SetAutomaticPresetReader", StringComparison.Ordinal),
            "Autosave must leave the active automatic configuration frozen until explicitly applied.");
    }

    [TestMethod]
    public void Fan_editing_and_help_remain_available_when_hardware_application_is_unavailable()
    {
        string code = Read("Prototype/Controls/FanWorkspaceV2.xaml.cs");
        string live = Read("Prototype/Controls/FanWorkspaceV2.FollowPreset.cs");
        string curve = Read("Prototype/Controls/FanCurveWorkspaceV2.xaml.cs");
        StringAssert.Contains(code, "UpdateFanPresetAvailability()");
        StringAssert.Contains(code, "HomeSessionStatus.Connected");
        Assert.IsFalse(code.Contains("SetActionAvailability(true, true)", StringComparison.Ordinal));
        Assert.IsFalse(live.Contains("FanCurveWorkspace.IsEnabled = curve", StringComparison.Ordinal));
        StringAssert.Contains(code, "FanCurveWorkspace.SetEditingEnabled(true)");
        StringAssert.Contains(curve, "TargetBox.IsEnabled = true");
        Assert.IsFalse(curve.Contains("CurveHelp.IsEnabled", StringComparison.Ordinal));
        string availability = code[code.IndexOf("private void UpdateFanPresetAvailability()", StringComparison.Ordinal)..
            code.IndexOf("private static string FanUnavailableReason", StringComparison.Ordinal)];
        StringAssert.Contains(availability, "FixedTarget.Visibility = FixedTargetSlider.Visibility =");
        StringAssert.Contains(availability, "FixedTarget.IsEnabled = FixedTargetSlider.IsEnabled = true");
        Assert.IsFalse(live.Contains("FixedTarget.Visibility =", StringComparison.Ordinal),
            "Entering a Fixed preset after Auto live view must restore the target editors.");
        StringAssert.Contains(code, "MaximumRpmTarget.Visibility = AutoStrategy.IsChecked == true && MaximumRpmToggle.IsOn");
        Assert.IsFalse(live.Contains("MaximumRpmTarget.Visibility =", StringComparison.Ordinal),
            "Preset ceiling visibility must update when its toggle changes.");
        string fanXaml = Read("Prototype/Controls/FanWorkspaceV2.xaml");
        StringAssert.Contains(fanXaml, "x:Name=\"FixedTargetStatusText\"");
        StringAssert.Contains(fanXaml, "目标转速");
        Assert.IsFalse(fanXaml.Contains("非实测", StringComparison.Ordinal));
        Assert.IsFalse(live.Contains("非实测", StringComparison.Ordinal));
        StringAssert.Contains(live, "当前固定目标");
    }

    [TestMethod]
    public void Mode_follow_summary_and_preset_toolbar_context_reflect_partial_editing_and_follow_states()
    {
        var windowType = typeof(Jiaolong_ControlCenter.Prototype.PrototypeWindow);
        var formatMode = windowType.GetMethod("FormatModePageFollowStatus", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
        Assert.IsNotNull(formatMode);
        string? FormatMode(params PageApplyResult[] pages) =>
            (string?)formatMode.Invoke(null, [new ControlExecutionState(1, 1, 1, ControlModeId.Gaming, PerformanceMode.Balanced, pages, [])]);
        Assert.IsNull(FormatMode(new PageApplyResult(ControlPageId.Performance, null, 1, ApplyState.Confirmed, ["ppt"], [], [], null)));
        StringAssert.Contains(FormatMode(new PageApplyResult(ControlPageId.Fan, null, 1, ApplyState.Failed, [], [], [], "unavailable"))!, "风扇预设未应用");
        StringAssert.Contains(FormatMode(new PageApplyResult(ControlPageId.Gpu, null, 1, ApplyState.SubmittedUnverified, [], ["clock"], [], null))!, "GPU预设已提交但实际生效未确认");
        StringAssert.Contains(FormatMode(new PageApplyResult(ControlPageId.Performance, null, 1, ApplyState.Confirmed, ["ppt"], [], ["oc"], null))!, "跳过 1 项不可写字段");

        var toolbarType = typeof(Jiaolong_ControlCenter.Controls.PagePresetToolbar);
        var formatContext = toolbarType.GetMethod("FormatContextText", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
        Assert.IsNotNull(formatContext);
        string FormatToolbar(bool editing, string selected, string? current, bool modified, string? submitted, bool? follow) =>
            (string)formatContext.Invoke(null, [editing, selected, current, modified, submitted, follow])!;
        StringAssert.Contains(FormatToolbar(true, "游戏 · 预设 1", "游戏 · 预设 1", false, null, true), "正在编辑预设：游戏 · 预设 1 · 保存不改变当前电脑");
        StringAssert.Contains(FormatToolbar(false, "游戏 · 预设 1", "游戏 · 预设 1", true, null, true), "随模式应用");
        StringAssert.Contains(FormatToolbar(false, "游戏 · 预设 1", null, false, "游戏 · 预设 2", false), "不随模式切换");

        string windowXaml = Read("Prototype/PrototypeWindow.xaml");
        StringAssert.Contains(windowXaml, "x:Name=\"StatusIsland\"");
        Assert.IsFalse(windowXaml.Contains("x:Name=\"RestoreInfo\"", StringComparison.Ordinal));
        Assert.IsFalse(windowXaml.Contains("x:Name=\"PreviousRestorationInfo\"", StringComparison.Ordinal));
    }

    private static string Read(string relativePath)
    {
        for (var folder = new DirectoryInfo(global::Jiaolong.ControlCenter.Tests.TestSourceRoot.Path); folder is not null; folder = folder.Parent)
        {
            var file = Path.Combine(folder.FullName, "src", "Jiaolong.ControlCenter", relativePath);
            if (File.Exists(file)) return File.ReadAllText(file);
        }
        throw new FileNotFoundException(relativePath);
    }
}
