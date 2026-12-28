using Jiaolong.Contracts.Models;
using System.Text.Json;
using Jiaolong_ControlCenter.Services;

namespace Jiaolong_ControlCenter.Prototype.Controls;

public sealed partial class FanWorkspaceV2
{
    private readonly UserPreferencesStore followPreferences = new();
    public bool IsFollowingPreset { get; private set; } = true;
    private int liveFanRevision;
    private bool liveFanQueued;
    private bool fanSliderPointerHeld;
    private PresetKey? followFanTarget;
    private PresetKey? pendingFanFollowTarget;
    private PresetKey? appliedFanKey;
    private FanCurveState? appliedFanPreset;
    private long appliedFanRevision = -1;
    private FanCurveState? rememberedLiveDraft;
    private bool rememberedAutoCeilingEnabled;
    private int rememberedAutoCeilingRpm = 5800;

    public async Task PausePresetFollowingAsync(CancellationToken token)
    {
        while (applyingPreset || savingPreset)
            await Task.Delay(40, token);
    }

    public void ResumePresetFollowing() { }

    private async void OnFollowPresetChanged(object? sender, bool enabled)
    {
        if (applyingPreset || savingPreset) { PresetToolbar.SetFollowPreset(IsFollowingPreset); return; }
        try { followPreferences.Update(value => value with { FanFollowPreset = enabled }); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        { PresetToolbar.SetFollowPreset(IsFollowingPreset); await PresetToolbar.ShowStatusAsync("保存跟随设置失败"); return; }
        IsFollowingPreset = enabled;
        if (Catalog is not null) await Catalog.FollowPreferenceChangedAsync(ControlPageId.Fan, enabled);
        if (!enabled) pendingFanFollowTarget = null;
    }

    public async void SetFollowPresetTarget(PresetKey key)
    {
        await Jiaolong_ControlCenter.Services.AsyncUiGuard.RunAsync(async () =>
        {
            await Task.CompletedTask;
            followFanTarget = key;
            if (session?.State?.Controls.ExecutionState?.Pages.FirstOrDefault(p => p.Page == ControlPageId.Fan) is { } page)
            {
                if (page.State == Jiaolong.Contracts.Models.ApplyState.Confirmed) PresetToolbar.SetCurrentPreset(page.Key);
                else if (page.Key is { } submitted) PresetToolbar.SetSubmittedPreset(submitted);
            }
        }, "FanWorkspaceV2.SetFollowPresetTarget", null);
    }

    private async void UpdateFanActiveBadge(HomeStateSnapshot state)
    {
        if (liveFanQueued) return;
        if (state.Controls.ExecutionState is { } execution && execution.Pages.FirstOrDefault(p => p.Page == ControlPageId.Fan) is { Key: { } key } page)
        {
            if (page.State != Jiaolong.Contracts.Models.ApplyState.Confirmed)
            { PresetToolbar.SetSubmittedPreset(key); PresetToolbar.SetConfirmedActivePreset(null); return; }
            if (appliedFanKey != key || appliedFanRevision != page.Revision)
            {
                appliedFanKey = key; appliedFanRevision = page.Revision; appliedFanPreset = null;
                try
                {
                    var saved = await presetStore.LoadAsync(ControlPageId.Fan, key, CancellationToken.None);
                    if (appliedFanKey != key || appliedFanRevision != page.Revision) return;
                    if (session?.State?.Controls.ExecutionState?.Pages.Any(p => p.Page == ControlPageId.Fan &&
                        p.Key == key && p.Revision == page.Revision && p.State == Jiaolong.Contracts.Models.ApplyState.Confirmed) != true)
                    { appliedFanRevision = -1; return; }
                    if (saved is { SchemaVersion: PagePresetEnvelope.CurrentSchemaVersion } && saved.Revision == page.Revision)
                        appliedFanPreset = saved.Payload.Deserialize<FanCurveState>();
                }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
                { AppRuntimeLog.Write($"Fan applied preset read: {error.Message}"); }
            }
        }
        var expected = appliedFanPreset;
        state = session?.State ?? state;
        var plan = state.Controls.ActiveFanControlPlan;
        bool matches = MatchesActiveFanPreset(expected, plan, state.Controls.StrongCooling);
        PresetToolbar.SetConfirmedActivePreset(matches ? appliedFanKey : null);
    }

    internal static bool MatchesActiveFanPreset(FanCurveState? expected, FanControlPlan? plan, bool? strongCooling) =>
        expected is not null && strongCooling != true &&
            (expected.Strategy == "Auto" && expected.MaximumRpm is null ? plan is null :
                plan is not null && plan.Strategy == expected.Strategy && plan.MaximumRpm == expected.MaximumRpm &&
                (expected.Strategy != "Fixed" || plan.FixedRpm == expected.FixedRpm) &&
                (expected.Strategy != "Curve" ||
                 (plan.GpuPoints is null) == expected.IsShared &&
                 plan.Points.SequenceEqual((expected.IsShared ? expected.Shared : expected.Cpu).Select(p => new FanPoint(p.Temperature, p.TargetPercent))) &&
                 (plan.GpuPoints ?? plan.Points).SequenceEqual((expected.IsShared ? expected.Shared : expected.Gpu).Select(p => new FanPoint(p.Temperature, p.TargetPercent)))));

    private void RestoreLiveFanState(HomeStateSnapshot state)
    {
        awaitingFixedTarget = false;
        awaitingCurveTarget = false;
        int profile = editingKey.Mode == ControlModeId.Office ? 0 : editingKey.Mode == ControlModeId.Turbo ? 2 : 1;
        var livePlan = state.Controls.ActiveFanControlPlan;
        var merged = MergeLiveReadbackDraft(livePlan, profile, rememberedLiveDraft);
        if (livePlan is { Strategy: "Auto" })
        {
            rememberedAutoCeilingEnabled = livePlan.MaximumRpm.HasValue;
            if (livePlan.MaximumRpm is int ceiling) rememberedAutoCeilingRpm = ceiling;
        }
        else if (livePlan is null)
        {
            rememberedAutoCeilingEnabled = false;
        }
        rememberedLiveDraft = merged;
        RestoreDraft(
            merged,
            preserveAutoCeilingToggle: merged.Strategy == "Auto" ? merged.MaximumRpm.HasValue : rememberedAutoCeilingEnabled,
            fallbackCeilingRpm: rememberedAutoCeilingRpm);
        UpdateLiveFanPresentation();
    }

    internal static FanCurveState MergeLiveReadbackDraft(
        FanControlPlan? plan,
        int profile,
        FanCurveState? previousLiveDraft)
    {
        var readback = CreateReadbackDraft(plan, profile);
        if (previousLiveDraft is null) return readback;

        string strategy = plan?.Strategy ?? "Auto";
        int fixedRpm = strategy == "Fixed" && plan?.FixedRpm is int liveFixed
            ? liveFixed
            : previousLiveDraft.FixedRpm;

        bool isShared;
        CurvePoint[] cpu;
        CurvePoint[] gpu;
        CurvePoint[] shared;
        if (strategy == "Curve" && plan is not null)
        {
            isShared = plan.GpuPoints is null;
            if (isShared)
            {
                cpu = previousLiveDraft.Cpu;
                gpu = previousLiveDraft.Gpu;
                shared = readback.Shared;
            }
            else
            {
                cpu = readback.Cpu;
                gpu = readback.Gpu;
                shared = previousLiveDraft.Shared;
            }
        }
        else
        {
            isShared = previousLiveDraft.IsShared;
            cpu = previousLiveDraft.Cpu;
            gpu = previousLiveDraft.Gpu;
            shared = previousLiveDraft.Shared;
        }

        return new FanCurveState(profile, isShared, cpu, gpu, shared, strategy, fixedRpm)
        {
            MaximumRpm = strategy == "Auto" ? plan?.MaximumRpm : null
        };
    }

    private static FanCurveState CreateReadbackDraft(FanControlPlan? plan, int profile)
    {
        var defaults = new FanCurveDraft(profile);
        // Fixed/Auto targets do not run a curve; recommendations are an editor reference only.
        var cpu = plan is { Strategy: "Fixed" or "Auto", Points.Length: 0 }
            ? defaults.Cpu.ToArray()
            : plan?.Points.Select(point => new CurvePoint(point.TemperatureC, point.Percent)).ToArray() ?? defaults.Cpu.ToArray();
        var gpu = plan?.GpuPoints?.Select(point => new CurvePoint(point.TemperatureC, point.Percent)).ToArray() ?? cpu;
        return new FanCurveState(profile, plan?.GpuPoints is null, cpu, gpu, cpu,
            plan?.Strategy ?? "Auto", plan?.FixedRpm ?? 3000) { MaximumRpm = plan?.MaximumRpm };
    }

    private void UpdateLiveFanPresentation()
    {
        bool curve = CurveStrategy.IsChecked == true;
        bool fixedSpeed = FixedStrategy.IsChecked == true;
        if (FixedTargetStatusText is not null)
            FixedTargetStatusText.Text = session?.State?.Controls.ActiveFanControlPlan?.Strategy == "Fixed" ? "当前固定目标" : "目标转速";
        FanCurveWorkspace.SetPresetCaption(!curve
            ? fixedSpeed ? "固定转速控制 · 曲线未运行" : "EC 自动控制 · 参考曲线未运行"
            : session?.State?.Controls.ActiveFanControlPlan?.Strategy == "Curve"
                ? "当前硬件曲线" : "推荐起点，修改后实时应用或点击应用曲线");
    }

    private async void QueueLiveFanChange()
    {
        int revision = ++liveFanRevision;
        liveFanQueued = true;
        PresetToolbar.SetConfirmedActivePreset(null);
        await Task.Delay(220);
        while (fanSliderPointerHeld && revision == liveFanRevision) await Task.Delay(40);
        if (revision != liveFanRevision || PresetToolbar.IsEditingPreset) { if (revision == liveFanRevision) liveFanQueued = false; return; }
        while (applyingPreset || savingPreset) { await Task.Delay(40); if (revision != liveFanRevision || PresetToolbar.IsEditingPreset) return; }
        try { await ApplyFanStateAsync(CaptureDraft()); }
        catch (Exception) { await PresetToolbar.ShowStatusAsync("风扇实时调整未确认，请检查连接"); }
        finally
        {
            if (revision == liveFanRevision)
            {
                liveFanQueued = false;
                if (session?.State is { } latest) RestoreLiveFanState(latest);
            }
        }
    }
}
