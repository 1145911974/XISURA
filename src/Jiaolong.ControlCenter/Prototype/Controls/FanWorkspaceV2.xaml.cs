using System.Diagnostics;
using System.Text.Json;
using Jiaolong_ControlCenter.Services;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.UI.ViewManagement;

namespace Jiaolong_ControlCenter.Prototype.Controls;

public sealed partial class FanWorkspaceV2 : UserControl
{
    public PresetCatalogController? Catalog { get; set; }
    private readonly UISettings uiSettings = new();
    private double? targetCpuRpm;
    private double? targetGpuRpm;
    private double smoothedCpuRpm;
    private double smoothedGpuRpm;
    private long lastFrameTimestamp;
    private bool rendering;
    private bool pageActive;
    private bool reducedMotion;
    public bool ReducedMotion
    {
        get => reducedMotion;
        set
        {
            reducedMotion = value;
            if (FanCurveWorkspace is not null) FanCurveWorkspace.ReducedMotion = value;
            if (value)
            {
                StopStrategyPanelTransition();
                SettleStrategyPanels();
            }
        }
    }
    private readonly TelemetryTransition[] fanTemperatures = [new(), new()];
    private readonly Stopwatch fanTextClock = Stopwatch.StartNew();
    private bool syncingStrongCooling;
    private bool awaitingFixedTarget;
    private bool awaitingCurveTarget;
    public event Action<bool>? StrongCoolingRequested;
    public void SetPageActive(bool active) { pageActive = active; UpdateMotionState(); }
    private readonly ControlPresetStore presetStore;
    private readonly Dictionary<PresetKey, FanCurveState> curveDrafts = [];
    private PresetKey editingKey = PresetKey.Create(ControlModeId.Gaming, 1);
    private int presetLoadVersion;
    private bool syncingPreset;
    private bool importingPreset;
    private bool savingPreset;
    private bool applyingPreset;
    private bool fanEditorLoading;
    private HomeControlSession? session;
    private bool maximumRpmAvailable;
    private bool automaticCeilingActive;
    private bool fanEcMappingUnavailable;
    private Storyboard? strategyPanelTransition;
    public void AttachSession(HomeControlSession value)
    {
        session = value;
        if (value.State is { } state) ApplyControlState(state);
    }
    private const string V35FanBiosNoticeText =
        "当前 BIOS 由主板自动调速，未开放自定义曲线、固定 RPM 及上限调节；实时双扇转速监测、性能模式风扇与下方「强冷」开关均可正常使用（如需全自定义风扇曲线请刷入 MRID6_23_P_V39）。";

    private void UpdateFanBiosNotice(bool visible)
    {
        if (FanBiosNoticeBorder is null || FanBiosNoticeText is null) return;
        if (visible) FanBiosNoticeText.Text = V35FanBiosNoticeText;
        FanBiosNoticeBorder.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
    }

    private string? lastFanReadback;
    public void ApplyControlState(HomeStateSnapshot state)
    {
        UpdateFanActiveBadge(state);
        string signature = JsonSerializer.Serialize(state.Controls.ActiveFanControlPlan);
        if (!PresetToolbar.IsEditingPreset && !applyingPreset && !liveFanQueued && !awaitingFixedTarget && !awaitingCurveTarget &&
            !fanSliderPointerHeld && !FanCurveWorkspace.IsInteracting && !FixedTarget.IsInputPending && !MaximumRpmTarget.IsInputPending &&
            lastFanReadback != signature)
        { RestoreLiveFanState(state); lastFanReadback = signature; }
        maximumRpmAvailable = state.Controls.FanAutomaticCeilingAvailable;
        automaticCeilingActive = state.Controls.FanAutomaticCeilingActive;
        if (state.Controls.ActiveFanControlPlan is not null)
        {
            fanEcMappingUnavailable = false;
            UpdateFanBiosNotice(false);
        }
        else if (session?.Status == HomeSessionStatus.Connected && !FanHardwareAvailable)
        {
            fanEcMappingUnavailable = true;
            UpdateFanBiosNotice(true);
        }
        else if (FanHardwareAvailable)
        {
            fanEcMappingUnavailable = false;
            UpdateFanBiosNotice(false);
        }
        if (StrategyHelp is not null)
            StrategyHelp.Help = StrategyHelp.Help with
            {
                CurrentValue = !maximumRpmAvailable
                    ? "服务未报告 EC 自动目标上限能力。"
                    : automaticCeilingActive ? "当前 EC 自动目标上限已启用。" : "当前 EC 自动目标上限未启用。"
            };
        UpdateFanPresetAvailability();
    }
    private static bool CanEditFanDraft(HomeSessionStatus? status, CapabilitySnapshot? capabilities, bool editingPreset) =>
        editingPreset || status == HomeSessionStatus.Connected && capabilities?.IsAvailable("fanControl") == true;
    private static bool FanFieldWritable(CapabilitySnapshot? capabilities, string key) =>
        capabilities?.Fields.Any(field => field.Key == key && field.Availability == CapabilityState.Available && field.Writable) == true;
    private bool FanHardwareAvailable => CanEditFanDraft(session?.Status, session?.State?.Capabilities, false);
    private bool FanDraftEditable => !savingPreset && !applyingPreset && !fanEditorLoading &&
        CanEditFanDraft(session?.Status, session?.State?.Capabilities, PresetToolbar.IsEditingPreset);

    private void UpdateFanPresetAvailability()
    {
        bool idle = !savingPreset && !applyingPreset && !fanEditorLoading;
        var capabilities = session?.State?.Capabilities;
        bool editingPreset = PresetToolbar.IsEditingPreset;
        bool fixedAvailable = editingPreset || FanFieldWritable(capabilities, "fixedRpm");
        bool curveAvailable = editingPreset || new[] { "cpu", "gpu", "shared" }.Any(key => FanFieldWritable(capabilities, key));
        FanAdvancedPanel.Visibility = Visibility.Visible;
        PresetToolbar.Visibility = Visibility.Visible;
        FixedStrategyPanel.Visibility = Visibility.Visible;
        CurveStrategy.Visibility = Visibility.Visible;
        FanCurveWorkspace.Visibility = Visibility.Visible;
        AutomaticCeilingPanel.Visibility = Visibility.Visible;
        PresetToolbar.SetActionAvailability(idle, idle && PresetToolbar.IsEditingPreset && FanHardwareAvailable);
        AutoStrategy.IsEnabled = true;
        FixedStrategy.IsEnabled = true;
        CurveStrategy.IsEnabled = true;
        FixedTarget.Visibility = FixedTargetSlider.Visibility = Visibility.Visible;
        FixedTarget.IsEnabled = FixedTargetSlider.IsEnabled = true;
        bool curveSelected = CurveStrategy.IsChecked == true;
        ApplyCurveButton.Visibility = curveSelected && !editingPreset ? Visibility.Visible : Visibility.Collapsed;
        ApplyCurveButton.IsEnabled = true;
        FanCurveWorkspace.Opacity = 1;
        FanCurveWorkspace.IsEnabled = true;
        FanCurveWorkspace.SetEditingEnabled(true);
        FanCurveWorkspace.SetRecommendationVisible(curveSelected);
        UpdateMaximumRpmAvailability();
        if (session?.Status == HomeSessionStatus.Connected)
            UpdateFanBiosNotice(!FanHardwareAvailable);
        string? unavailable = FanHardwareAvailable ? null : FanUnavailableReason(session?.Status, capabilities);
        ToolTipService.SetToolTip(PresetToolbar, unavailable);
        if (idle && unavailable != lastFanUnavailableReason)
        {
            lastFanUnavailableReason = unavailable;
            if (unavailable is not null) _ = PresetToolbar.ShowTransientStatusAsync(unavailable);
        }
    }
    private string? lastFanUnavailableReason;
    private static string FanUnavailableReason(HomeSessionStatus? status, CapabilitySnapshot? capabilities)
    {
        string reason = status switch
        {
            null or HomeSessionStatus.Disconnected => "服务未连接",
            HomeSessionStatus.Connecting => "服务正在连接",
            HomeSessionStatus.ReadOnly => "服务处于只读状态",
            HomeSessionStatus.RepairRequired => "服务需要修复",
            _ => capabilities?.Items.FirstOrDefault(item => item.Key == "fanControl")?.Reason
                ?? capabilities?.Reason ?? "服务未提供可写的风扇能力"
        };
        return $"可编辑和保存风扇预设；当前不能应用：{reason}。";
    }
    private readonly HashSet<PresetKey> dirtyPresets = [];
    private readonly HashSet<PresetKey> savedPresets = [];
    private int draftRevision;
    private FanCurveState CaptureDraft() => CaptureFanDraft(FanCurveWorkspace.Export(),
        AutoStrategy.IsChecked == true ? "Auto" : FixedStrategy.IsChecked == true ? "Fixed" : "Curve",
        (int)FixedTarget.Value, MaximumRpmToggle.IsOn ? (int)MaximumRpmTarget.Value : null);

    private static FanCurveState CaptureFanDraft(FanCurveState curves, string strategy, int fixedRpm, int? automaticCeiling) => curves with
    {
        Strategy = strategy,
        FixedRpm = fixedRpm,
        MaximumRpm = strategy == "Auto" ? automaticCeiling : null
    };
    private void RestoreDraft(FanCurveState state) => RestoreDraft(state, null, null);

    private void RestoreDraft(FanCurveState state, bool? preserveAutoCeilingToggle, int? fallbackCeilingRpm)
    {
        importingPreset = true;
        FanCurveWorkspace.Import(state);
        (state.Strategy == "Auto" ? AutoStrategy : state.Strategy == "Fixed" ? FixedStrategy : CurveStrategy).IsChecked = true;
        syncingFixedTarget = true;
        FixedTarget.Value = state.FixedRpm;
        FixedTargetSlider.Value = state.FixedRpm;
        syncingFixedTarget = false;
        MaximumRpmToggle.IsOn = preserveAutoCeilingToggle ?? state.MaximumRpm.HasValue;
        int ceilingRpm = state.MaximumRpm ?? fallbackCeilingRpm ?? rememberedAutoCeilingRpm;
        syncingMaximumRpm = true;
        MaximumRpmTarget.Value = ceilingRpm;
        if (MaximumRpmSlider is not null) MaximumRpmSlider.Value = ceilingRpm;
        syncingMaximumRpm = false;
        UpdateStrategyPanels();
        UpdateMaximumRpmAvailability();
        importingPreset = false;
    }
    private void MarkDraftChanged()
    {
        if (importingPreset || fanEditorLoading || !IsLoaded) return;
        if (!PresetToolbar.IsEditingPreset)
        {
            rememberedLiveDraft = CaptureDraft();
            UpdateLiveFanPresentation();
            PresetToolbar.SetCurrentSettingsModified();
            QueueLiveFanChange();
            return;
        }
        draftRevision++;
        dirtyPresets.Add(editingKey);
        var key = editingKey;
        var snapshot = CaptureDraft();
        int capturedRevision = draftRevision;
        Catalog?.ScheduleSave(ControlPageId.Fan, key, PresetToolbar.DisplayNameFor(key),
            JsonSerializer.SerializeToElement(snapshot), () =>
            {
                if (editingKey == key && draftRevision == capturedRevision)
                { savedPresets.Add(key); dirtyPresets.Remove(key); PresetToolbar.SetEditingState(key, false, true); _ = PresetToolbar.ShowSavedStatusAsync(); }
            });
        PresetToolbar.SetEditingState(editingKey, true, false);
        UpdateFanPresetAvailability();
        _ = PresetToolbar.SetDirtyStatusAsync(true);
    }

    public FanWorkspaceV2()
    {
        presetStore = new(capabilities: () => session?.State?.Capabilities, baseline: () => session?.SchedulingBaseline);
        try { InitializeComponent(); }
        catch (Exception error) { Jiaolong_ControlCenter.Services.AppRuntimeLog.Write($"FanWorkspaceV2 XAML initialization failed (0x{error.HResult:X8}): {error}"); throw; }
        PresetToolbar.PresetRenamed += async (_, key) =>
        {
            try { if (Catalog is not null) await Catalog.RenameAsync(key); }
            catch (Exception error) { AppRuntimeLog.Write($"Preset rename: {error}"); await PresetToolbar.ShowStatusAsync("名称保存未完成，请重试"); }
        };
        IsFollowingPreset = followPreferences.Load().FanFollowPreset;
        PresetToolbar.ConfigureFollowPreset(IsFollowingPreset);
        PresetToolbar.FollowPresetChanged += OnFollowPresetChanged;
        FanCurveWorkspace.ReducedMotion = reducedMotion;
        ApplyStrongCoolingState(null, false);
        OverviewHelp.Help = new Jiaolong_ControlCenter.Controls.ParameterHelpContent(
            "分别显示两只风扇的实际转速与温度，帮助观察散热、噪声与双扇差异；叶轮随各自回读转速平滑变化。",
            "以实时遥测为准",
            "结合温度和持续负载看趋势，不用动画快慢代替实际 RPM。",
            "这是只读总览，保持当前控制策略；0 RPM 表示回读停转，未知时不模拟旋转。",
            "竖条 0–7000 RPM 只是显示量程，不是风扇硬件最高值；实际读数始终保留。",
            "动画速度不代表叶轮物理速度，不能据此判断安全转速。");
        StrategyHelp.Help = new Jiaolong_ControlCenter.Controls.ParameterHelpContent(
            "EC 自动交由主板调速；固定目标保持指定 RPM；温度曲线随温度改变目标。提高目标通常增强散热并增加噪声，降低可能让温度上升。",
            "日常页面调整当前电脑；管理预设时仅编辑，保存并应用才下发。EC 自动目标上限状态以服务报告为准。",
            "日常优先 EC 自动，或使用当前模式的推荐曲线；固定目标及 EC 上限软件范围 1800–5800 RPM。",
            "保留 EC 自动；降低噪声时逐步调整并观察温度，不把低转速直接当作安全值。",
            "5800 RPM 仅为目标输入上限；CPU 达 95°C 或 GPU 达 87°C 会立即交还 EC，保护优先。强冷使用原生固件开关，实际转速随当前性能模式决定。",
            "EC 上限不是实际转速硬上限：超过目标 100 RPM 才临时接管，降温 3°C 后交还 EC。能力和启用状态以服务报告为准，强冷不改变性能模式。");
        Loaded += OnLoaded;
        PresetToolbar.SelectedKey = editingKey;
        PresetToolbar.SetSlotSummary("风扇曲线 · 固定目标 · 控制策略");
        PresetToolbar.SetActionAvailability(true, false);
        PresetToolbar.SaveRequested += OnSavePreset;
        PresetToolbar.EnablePresetReset(OnResetFanPreset);
        PresetToolbar.UseRequested += OnUsePreset;
        PresetToolbar.EditingModeChanged += OnFanEditingModeChanged;
        PresetToolbar.PresetUseRequested += OnFanPresetUseRequested;
        PresetToolbar.SaveAsRequested += OnFanSaveAsRequested;
        FixedTargetSlider.AddHandler(PointerPressedEvent, new Microsoft.UI.Xaml.Input.PointerEventHandler((_, _) => fanSliderPointerHeld = true), true);
        FixedTargetSlider.AddHandler(PointerReleasedEvent, new Microsoft.UI.Xaml.Input.PointerEventHandler((_, _) => fanSliderPointerHeld = false), true);
        FixedTargetSlider.AddHandler(PointerCaptureLostEvent, new Microsoft.UI.Xaml.Input.PointerEventHandler((_, _) => fanSliderPointerHeld = false), true);
        MaximumRpmSlider.AddHandler(PointerPressedEvent, new Microsoft.UI.Xaml.Input.PointerEventHandler((_, _) => fanSliderPointerHeld = true), true);
        MaximumRpmSlider.AddHandler(PointerReleasedEvent, new Microsoft.UI.Xaml.Input.PointerEventHandler((_, _) => fanSliderPointerHeld = false), true);
        MaximumRpmSlider.AddHandler(PointerCaptureLostEvent, new Microsoft.UI.Xaml.Input.PointerEventHandler((_, _) => fanSliderPointerHeld = false), true);
        FanCurveWorkspace.DraftChanged += (_, _) =>
        {
            if (!importingPreset && !fanEditorLoading)
            {
                awaitingCurveTarget = false;
                if (CurveStrategy.IsChecked != true) CurveStrategy.IsChecked = true;
            }
            MarkDraftChanged();
        };
        PresetToolbar.SelectedKeyChanged += async (_, key) => { if (!syncingPreset && PresetToolbar.IsEditingPreset) await SelectPresetAsync(key); };
        Loaded += (_, _) => { if (!PresetToolbar.IsEditingPreset && session?.State is { } current) RestoreLiveFanState(current); };
        Unloaded += (_, _) => StopMotion();
        RegisterPropertyChangedCallback(VisibilityProperty, (_, _) => UpdateMotionState());
    }

    private async Task SelectPresetAsync(PresetKey key, bool preserve = true)
    {
        if (!PresetToolbar.IsEditingPreset) return;
        if (preserve && !fanEditorLoading) curveDrafts[editingKey] = CaptureDraft();
        await (Catalog?.FlushAsync() ?? Task.CompletedTask);
        draftRevision++;
        int version = ++presetLoadVersion;
        fanEditorLoading = true;
        IsEnabled = true;
        PresetToolbar.SetActionAvailability(false, false);
        editingKey = key;
        syncingPreset = true;
        PresetToolbar.SelectedKey = key;
        syncingPreset = false;
        FanCurveWorkspace.SetPresetCaption(PresetToolbar.SelectedDisplayName);
        PresetToolbar.SetEditingState(key, dirtyPresets.Contains(key), savedPresets.Contains(key));
        _ = PresetToolbar.SetDirtyStatusAsync(dirtyPresets.Contains(key));
        int profile = key.Mode == ControlModeId.Office ? 0 : key.Mode == ControlModeId.Turbo ? 2 : 1;
        FanCurveWorkspace.SelectProfile(profile);
        if (curveDrafts.TryGetValue(key, out var draft))
        {
            RestoreDraft(draft);
            fanEditorLoading = false;
            IsEnabled = true;
            FanCurveWorkspace.IsEnabled = true;
            UpdateFanPresetAvailability();
            return;
        }
        var defaults = new FanCurveDraft(profile);
        RestoreDraft(new(profile, false, defaults.Cpu.ToArray(), defaults.Gpu.ToArray(), defaults.Shared.ToArray()));
        FanCurveWorkspace.IsEnabled = true;
        PresetToolbar.SetActionAvailability(false, false);
        try
        {
            var saved = await presetStore.LoadAsync(ControlPageId.Fan, key, CancellationToken.None);
            if (version != presetLoadVersion || !PresetToolbar.IsEditingPreset || PresetToolbar.SelectedKey != key) return;
            if (saved is not null)
            {
                var state = saved.Payload.Deserialize<FanCurveState>();
                if (saved.SchemaVersion is >= 1 and <= PagePresetEnvelope.CurrentSchemaVersion && state?.IsValid() == true && state.Profile == profile)
                {
                    RestoreDraft(state);
                    savedPresets.Add(key);
                    PresetToolbar.SetEditingState(key, dirtyPresets.Contains(key), true);
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            if (version == presetLoadVersion) await PresetToolbar.ShowStatusAsync("读取预设失败，显示推荐曲线");
        }
        finally
        {
            if (version == presetLoadVersion)
            {
                fanEditorLoading = false;
                IsEnabled = true;
                FanCurveWorkspace.IsEnabled = true;
                UpdateFanPresetAvailability();
                curveDrafts[key] = CaptureDraft();
            }
        }
    }

    private async void OnSavePreset(object? sender, EventArgs e)
    {
        await Jiaolong_ControlCenter.Services.AsyncUiGuard.RunAsync(async () =>
        {
            await SaveFanPresetAsync();
        }, "FanWorkspaceV2.OnSavePreset", "保存风扇预设失败，请重试。");
    }

    private async void OnResetFanPreset(object? sender, PresetKey key)
    {
        if (savingPreset || applyingPreset || fanEditorLoading) return;
        savingPreset = true;
        PresetToolbar.SetActionAvailability(false, false);
        try
        {
            await (Catalog?.FlushAsync() ?? Task.CompletedTask);
            var envelope = await presetStore.ResetAsync(ControlPageId.Fan, key, CancellationToken.None);
            curveDrafts.Remove(key);
            dirtyPresets.Remove(key);
            savedPresets.Add(key);
            if (appliedFanKey == key) { appliedFanKey = null; appliedFanPreset = null; PresetToolbar.SetConfirmedActivePreset(null); }
            if (PresetToolbar.IsEditingPreset && editingKey == key)
            {
                draftRevision++;
                RestoreDraft(envelope.Payload.Deserialize<FanCurveState>()!);
                PresetToolbar.SetEditingState(key, false, true);
            }
            if (Catalog is not null && session?.IsServiceConnected == true)
            {
                try { await Catalog.PublishAsync(Catalog.CurrentLogicalMode(), CancellationToken.None); }
                catch (Exception error)
                {
                    Jiaolong_ControlCenter.Services.AppRuntimeLog.Write($"Fan preset reset publication deferred: {error}");
                    await PresetToolbar.ShowStatusAsync("本地默认值已恢复，服务同步未完成；使用预设时将重新同步");
                    return;
                }
            }
            await PresetToolbar.ShowTransientStatusAsync("此预设已恢复默认推荐值");
        }
        catch { await PresetToolbar.ShowStatusAsync("恢复默认未完成，请重试"); }
        finally { savingPreset = false; UpdateFanPresetAvailability(); }
    }

    private async Task<bool> SaveFanPresetAsync(PresetKey? target = null)
    {
        if (savingPreset || applyingPreset || fanEditorLoading) return false;
        if (!PresetToolbar.IsEditingPreset && (liveFanQueued || session?.State is null))
        { await PresetToolbar.ShowStatusAsync("请等待当前风扇设置读回后再保存"); return false; }
        var saveKey = target ?? (PresetToolbar.IsEditingPreset ? editingKey : PresetToolbar.CurrentSourceKey);
        if (saveKey is null) { await PresetToolbar.ShowStatusAsync("请选择另存为的位置"); return false; }
        savingPreset = true;
        var key = saveKey.Value;
        int profile = key.Mode == ControlModeId.Office ? 0 : key.Mode == ControlModeId.Turbo ? 2 : 1;
        var state = CaptureDraft() with { Profile = profile };
        if (!PresetToolbar.IsEditingPreset)
        {
            state = CreateReadbackDraft(session!.State!.Controls.ActiveFanControlPlan, profile);
        }
        int revision = draftRevision;
        if (!state.IsValid()) { savingPreset = false; await PresetToolbar.ShowStatusAsync("预设数值无效"); return false; }
        PresetToolbar.SetActionAvailability(false, false);
        try
        {
            if (Catalog is null) return false;
            await Catalog.FlushAsync();
            await Catalog.SavePayloadAsync(ControlPageId.Fan, key, PresetToolbar.DisplayNameFor(key),
                JsonSerializer.SerializeToElement(state), CancellationToken.None, copyCurrent: !PresetToolbar.IsEditingPreset);
            if (appliedFanKey == key && (appliedFanPreset is not { } applied ||
                applied.Profile != state.Profile || applied.IsShared != state.IsShared || applied.Strategy != state.Strategy ||
                applied.FixedRpm != state.FixedRpm || applied.MaximumRpm != state.MaximumRpm ||
                !applied.Cpu.SequenceEqual(state.Cpu) || !applied.Gpu.SequenceEqual(state.Gpu) || !applied.Shared.SequenceEqual(state.Shared)))
            {
                appliedFanKey = null; appliedFanPreset = null;
                PresetToolbar.SetConfirmedActivePreset(null);
            }
            curveDrafts[key] = state;
            savedPresets.Add(key);
            if (!PresetToolbar.IsEditingPreset && session?.State is { } current)
            { appliedFanPreset = state; appliedFanKey = key; UpdateFanActiveBadge(current); }
            if (editingKey == key && revision == draftRevision)
            {
                dirtyPresets.Remove(key);
                PresetToolbar.SetEditingState(key, false, true);
                await PresetToolbar.ShowSavedStatusAsync();
            }
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            await PresetToolbar.ShowStatusAsync("保存失败，请重试");
            return false;
        }
        finally
        {
            savingPreset = false;
            UpdateFanPresetAvailability();
        }
    }

    private async void OnUsePreset(object? sender, EventArgs e)
    {
        await Jiaolong_ControlCenter.Services.AsyncUiGuard.RunAsync(async () =>
        {
            if (PresetToolbar.IsEditingPreset)
            {
                if (!await SaveFanPresetAsync()) return;
                if (await ApplyFanStateAsync()) PresetToolbar.ExitPresetManagement();
            }
            else await ApplyFanStateAsync(CaptureDraft());
        }, "FanWorkspaceV2.OnUsePreset", "应用风扇预设失败，请重试。");
    }

    private async void OnFanPresetUseRequested(object? sender, PresetKey key)
    {
        await Jiaolong_ControlCenter.Services.AsyncUiGuard.RunAsync(async () =>
        {
            if (savingPreset || applyingPreset || fanEditorLoading) return;
            if (PresetToolbar.IsEditingPreset) { await SelectPresetAsync(key); return; }
            ++liveFanRevision; liveFanQueued = false;
            editingKey = key;
            await ApplyFanStateAsync();
            if (session?.State is { } current) RestoreLiveFanState(current);
        }, "FanWorkspaceV2.OnFanPresetUseRequested", "应用风扇预设失败，请重试。");
    }

    private async void OnFanEditingModeChanged(object? sender, bool editing)
    {
        await Jiaolong_ControlCenter.Services.AsyncUiGuard.RunAsync(async () =>
        {
            ++liveFanRevision; liveFanQueued = false; ++presetLoadVersion;
            await (Catalog?.FlushAsync() ?? Task.CompletedTask);
            if (editing) await SelectPresetAsync(PresetToolbar.SelectedKey, preserve: false);
            else
            {
                if (!fanEditorLoading && dirtyPresets.Contains(editingKey)) curveDrafts[editingKey] = CaptureDraft();
                fanEditorLoading = false;
                IsEnabled = true;
                if (session?.State is { } current) RestoreLiveFanState(current);
                UpdateFanPresetAvailability();
                PresetToolbar.SetActionAvailability(true, false);
                if (pendingFanFollowTarget is { } pending)
                { pendingFanFollowTarget = null; followFanTarget = null; SetFollowPresetTarget(pending); }
            }
        }, "FanWorkspaceV2.OnFanEditingModeChanged", "切换风扇预设编辑状态失败，请重试。");
    }

    private async void OnFanSaveAsRequested(object? sender, PresetKey key)
    {
        await Jiaolong_ControlCenter.Services.AsyncUiGuard.RunAsync(async () =>
        {
            await SaveFanPresetAsync(key);
        }, "FanWorkspaceV2.OnFanSaveAsRequested", "保存风扇预设失败，请重试。");
    }

    private static bool IsFanPresetApplicationConfirmed(CommandResult result) =>
        result is { State: CommandState.Applied, Error: null } &&
        result.ExecutionState?.Pages.FirstOrDefault(page => page.Page == ControlPageId.Fan) is
            { State: Jiaolong.Contracts.Models.ApplyState.Confirmed, ErrorCode: null };

    private async Task<bool> ApplyFanStateAsync(FanCurveState? liveState = null, bool preserveStrongCooling = false)
    {
        if (!FanHardwareAvailable)
        {
            await PresetToolbar.ShowStatusAsync(FanUnavailableReason(session?.Status, session?.State?.Capabilities));
            return false;
        }
        if (liveState is null && Catalog is not null)
        {
            var result = await Catalog.ApplyAsync(editingKey.Mode, Catalog.NativeModeFor(editingKey), ControlOrigin.PresetUse,
                ControlPageId.Fan, editingKey);
            if (result is not { State: CommandState.Applied, Error: null }) return false;
            var page = result.ExecutionState?.Pages.FirstOrDefault(p => p.Page == ControlPageId.Fan);
            if (IsFanPresetApplicationConfirmed(result))
            {
                PresetToolbar.SetCurrentPreset(editingKey);
                return true;
            }
            else if (page?.State == Jiaolong.Contracts.Models.ApplyState.SubmittedUnverified)
            {
                PresetToolbar.SetSubmittedPreset(editingKey);
                await PresetToolbar.ShowTransientStatusAsync("已提交，实际生效未确认");
            }
            else
            {
                PresetToolbar.SetConfirmedActivePreset(null);
                await PresetToolbar.ShowStatusAsync("风扇预设未完整应用，请核查服务状态和实际转速后重试");
            }
            return false;
        }
        if (applyingPreset || savingPreset || fanEditorLoading || session is null) return false;
        var key = editingKey;
        applyingPreset = true;
        IsEnabled = true;
        PresetToolbar.SetActionAvailability(false, false);
        try
        {
            var saved = liveState is null ? await presetStore.LoadAsync(ControlPageId.Fan, key, CancellationToken.None) : null;
            var state = liveState ?? (saved?.SchemaVersion is >= 1 and <= PagePresetEnvelope.CurrentSchemaVersion ? saved.Payload.Deserialize<FanCurveState>() : null);
            int profile = key.Mode == ControlModeId.Office ? 0 : key.Mode == ControlModeId.Turbo ? 2 : 1;
            if (state?.IsValid() != true || liveState is null && state.Profile != profile)
            {
                savedPresets.Remove(key);
                await PresetToolbar.ShowStatusAsync("已保存预设无效，请重新保存");
                return false;
            }
            bool automaticCeilingRequested = state.Strategy == "Auto" && state.MaximumRpm is not null;
            if (fanEcMappingUnavailable && liveState is not null && (state.Strategy != "Auto" || automaticCeilingRequested))
            {
                UpdateFanBiosNotice(true);
                if (!PresetToolbar.IsEditingPreset)
                {
                    importingPreset = true;
                    try { AutoStrategy.IsChecked = true; UpdateStrategyPanels(); UpdateMaximumRpmAvailability(); }
                    finally { importingPreset = false; }
                }
                await PresetToolbar.ShowTransientStatusAsync("当前 BIOS 暂未开放自定义转速曲线，请使用「强冷」开关或切换性能模式");
                return false;
            }
            if (automaticCeilingRequested && session.State?.Controls.FanAutomaticCeilingAvailable != true)
            {
                await PresetToolbar.ShowStatusAsync("当前服务不支持 EC 自动目标上限，请先更新服务；未提交风扇控制");
                return false;
            }

            HardwareCommand command = state.Strategy == "Auto" && !automaticCeilingRequested
                ? new ReleaseFanControlCommand(Guid.NewGuid(), ReleaseReason.UserRequested) { PreserveStrongCooling = preserveStrongCooling }
                : new SetFanControlCommand(Guid.NewGuid(), new FanControlPlan(
                    (state.IsShared ? state.Shared : state.Cpu).Select(p => new FanPoint(p.Temperature, p.TargetPercent)).ToArray())
                {
                    GpuPoints = state.IsShared ? null : state.Gpu.Select(p => new FanPoint(p.Temperature, p.TargetPercent)).ToArray(),
                    Strategy = state.Strategy,
                    FixedRpm = state.Strategy == "Fixed" ? state.FixedRpm : null,
                    MaximumRpm = automaticCeilingRequested ? state.MaximumRpm : null
                }, RiskConfirmed: true) { PreserveStrongCooling = preserveStrongCooling };
            var result = await session.ExecuteAsync(command, CancellationToken.None);
            if (preserveStrongCooling && result.Error?.Code == Jiaolong.Contracts.Errors.ErrorCode.CommandInProgress)
            {
                pendingFanFollowTarget = key;
                return false;
            }
            bool ecMappingRefused = result.Error?.Details.GetValueOrDefault("reason") == "bldingFanMappingNotConfirmed";
            bool succeeded = result.State == CommandState.Applied && result.Error is null;
            bool followPreferenceSaved = true;
            if (succeeded)
            {
                fanEcMappingUnavailable = false;
                UpdateFanBiosNotice(false);
                try
                {
                    if (Catalog is null)
                        followPreferences.Update(value => value with { FanFollowPreset = false, AdaptiveModeEnabled = false });
                    else Catalog.RecordManualLive(ControlPageId.Fan);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
                { followPreferenceSaved = false; AppRuntimeLog.Write($"Fan follow preference save: {ex}"); }
                if (followPreferenceSaved)
                {
                    if (!preserveStrongCooling) pendingFanFollowTarget = null;
                    IsFollowingPreset = false;
                    PresetToolbar.SetFollowPreset(false);
                    if (Catalog is not null) await Catalog.PublishManualLiveAsync();
                }
            }
            if (succeeded) await PresetToolbar.ShowStatusAsync(
                !followPreferenceSaved ? "风扇指令已下发，但跟随状态未保存；请检查自动调度"
                : state.Strategy == "Auto"
                    ? automaticCeilingRequested ? $"已设置 EC 自动最大目标转速 {state.MaximumRpm} RPM；实际 RPM 请查看风扇总览" : "已交还 EC 自动控制"
                    : "指令已下发 · 请查看实际 RPM");
            else if (ecMappingRefused)
            {
                fanEcMappingUnavailable = true;
                UpdateFanBiosNotice(true);
                if (!PresetToolbar.IsEditingPreset)
                {
                    importingPreset = true;
                    try { AutoStrategy.IsChecked = true; UpdateStrategyPanels(); UpdateMaximumRpmAvailability(); }
                    finally { importingPreset = false; }
                }
                await PresetToolbar.ShowTransientStatusAsync("当前 BIOS 由主板 EC 自动调速，可使用「强冷」开关或切换性能模式");
            }
            else if (result.Error is null) session.ReportOperationFailure("风扇设置未确认生效，请重试或导出日志反馈。");
            if (succeeded)
            {
                appliedFanPreset = liveState is null ? state : null;
                appliedFanKey = appliedFanPreset is null ? null : key;
            }
            if (succeeded && liveState is null)
            {
                try { followPreferences.Update(value => value with { FanPresetSlots = new(value.FanPresetSlots) { [key.Mode.ToString()] = key.Slot } }); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException) { await PresetToolbar.ShowStatusAsync("风扇指令已下发，但记忆档位保存失败"); }
            }
            if (session.State is { } confirmed) UpdateFanActiveBadge(confirmed);
            else PresetToolbar.SetConfirmedActivePreset(null);
            return succeeded;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            await PresetToolbar.ShowStatusAsync("读取或应用预设失败，请检查服务连接");
            return false;
        }
        catch (Exception)
        {
            await PresetToolbar.ShowStatusAsync("服务通信失败，未确认风扇生效");
            return false;
        }
        finally
        {
            applyingPreset = false;
            IsEnabled = true;
            UpdateFanPresetAvailability();
        }
    }

    public void ApplyTelemetry(HardwareSnapshot snapshot)
    {
        double seconds = pageActive && IsLoaded && !ReducedMotion && uiSettings.AnimationsEnabled && XamlRoot?.IsHostVisible == true
            ? TelemetryTransition.LiveSampleDurationSeconds : 0;
        fanTemperatures[0].SetTarget(snapshot.CpuTemperatureC, fanTextClock.Elapsed.TotalSeconds, seconds);
        fanTemperatures[1].SetTarget(snapshot.GpuTemperatureC, fanTextClock.Elapsed.TotalSeconds, seconds);
        if (targetCpuRpm is null) smoothedCpuRpm = ValidRpm(snapshot.CpuFanRpm) ?? 0;
        if (targetGpuRpm is null) smoothedGpuRpm = ValidRpm(snapshot.GpuFanRpm) ?? 0;
        targetCpuRpm = ValidRpm(snapshot.CpuFanRpm);
        targetGpuRpm = ValidRpm(snapshot.GpuFanRpm);
        if (seconds == 0)
        {
            smoothedCpuRpm = targetCpuRpm ?? 0;
            smoothedGpuRpm = targetGpuRpm ?? 0;
        }
        UpdateGauges(smoothedCpuRpm, smoothedGpuRpm);
        UpdateMotionState();
    }

    private static bool ShouldDeferLiveFanStrategy(bool editing, bool importing, bool fixedMode, bool curveMode) =>
        false;

    private void OnStrategyChanged(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        UpdateStrategyPanels();
        UpdateFanPresetAvailability();
        if (!PresetToolbar.IsEditingPreset && !importingPreset) UpdateLiveFanPresentation();
        if (ShouldDeferLiveFanStrategy(PresetToolbar.IsEditingPreset, importingPreset,
            FixedStrategy.IsChecked == true, CurveStrategy.IsChecked == true))
        {
            awaitingFixedTarget = FixedStrategy.IsChecked == true;
            awaitingCurveTarget = CurveStrategy.IsChecked == true;
            ++liveFanRevision;
            liveFanQueued = false;
            return;
        }
        if (!importingPreset) { awaitingFixedTarget = false; awaitingCurveTarget = false; }
        if (FanCurveWorkspace is not null) MarkDraftChanged();
    }

    private void OnApplyCurveClick(object sender, RoutedEventArgs e)
    {
        if (PresetToolbar.IsEditingPreset || CurveStrategy.IsChecked != true || !ApplyCurveButton.IsEnabled) return;
        awaitingCurveTarget = false;
        MarkDraftChanged();
    }
    private void UpdateStrategyPanels()
    {
        if (AutomaticCeilingPanel is null || FixedTargetPanel is null) return;
        StopStrategyPanelTransition();
        SettleStrategyPanels();
    }

    private void StopStrategyPanelTransition()
    {
        strategyPanelTransition?.Stop();
        strategyPanelTransition = null;
    }

    private void SettleStrategyPanels()
    {
        AutomaticCeilingPanel.Opacity = 1;
        FixedTargetPanel.Opacity = 1;
    }
    private bool syncingFixedTarget;
    private bool syncingMaximumRpm;
    private void UpdateMaximumRpmAvailability()
    {
        if (MaximumRpmToggle is null || MaximumRpmTarget is null) return;
        MaximumRpmTarget.Visibility = AutoStrategy.IsChecked == true && MaximumRpmToggle.IsOn ? Visibility.Visible : Visibility.Collapsed;
        if (MaximumRpmEditorPanel is not null) MaximumRpmEditorPanel.Visibility = MaximumRpmTarget.Visibility;
        if (MaximumRpmSlider is not null)
        {
            MaximumRpmSlider.Visibility = MaximumRpmTarget.Visibility;
            MaximumRpmSlider.IsEnabled = true;
        }
        MaximumRpmToggle.IsEnabled = true;
        MaximumRpmTarget.IsEnabled = true;
    }
    private void OnMaximumRpmChanged(object sender, RoutedEventArgs e)
    {
        if (!importingPreset && !fanEditorLoading)
        {
            rememberedAutoCeilingEnabled = MaximumRpmToggle.IsOn;
            if (MaximumRpmToggle.IsOn && AutoStrategy.IsChecked != true)
                AutoStrategy.IsChecked = true;
        }
        UpdateMaximumRpmAvailability();
        MarkDraftChanged();
    }
    private void OnMaximumRpmSliderChanged(object sender, Microsoft.UI.Xaml.Controls.Primitives.RangeBaseValueChangedEventArgs e)
    {
        if (syncingMaximumRpm || MaximumRpmTarget is null) return;
        syncingMaximumRpm = true; MaximumRpmTarget.Value = e.NewValue; syncingMaximumRpm = false;
        if (!importingPreset && !fanEditorLoading)
        {
            rememberedAutoCeilingRpm = (int)Math.Round(e.NewValue);
            rememberedAutoCeilingEnabled = true;
            if (!MaximumRpmToggle.IsOn) MaximumRpmToggle.IsOn = true;
            if (AutoStrategy.IsChecked != true) AutoStrategy.IsChecked = true;
        }
        MarkDraftChanged();
    }
    private void OnMaximumRpmValueChanged(object? sender, double value)
    {
        if (syncingMaximumRpm || MaximumRpmSlider is null) return;
        syncingMaximumRpm = true; MaximumRpmSlider.Value = value; syncingMaximumRpm = false;
        if (!importingPreset && !fanEditorLoading)
        {
            rememberedAutoCeilingRpm = (int)Math.Round(value);
            rememberedAutoCeilingEnabled = true;
            if (!MaximumRpmToggle.IsOn) MaximumRpmToggle.IsOn = true;
            if (AutoStrategy.IsChecked != true) AutoStrategy.IsChecked = true;
        }
        MarkDraftChanged();
    }
    private void OnFixedSliderChanged(object sender, Microsoft.UI.Xaml.Controls.Primitives.RangeBaseValueChangedEventArgs e)
    {
        if (syncingFixedTarget || FixedTarget is null) return;
        syncingFixedTarget = true; FixedTarget.Value = e.NewValue; syncingFixedTarget = false;
        if (!importingPreset)
        {
            awaitingFixedTarget = false;
            if (!fanEditorLoading && FixedStrategy.IsChecked != true) FixedStrategy.IsChecked = true;
        }
        MarkDraftChanged();
    }
    private void OnFixedValueChanged(object? sender, double value)
    {
        if (syncingFixedTarget || FixedTargetSlider is null) return;
        syncingFixedTarget = true; FixedTargetSlider.Value = value; syncingFixedTarget = false;
        if (!importingPreset)
        {
            awaitingFixedTarget = false;
            if (!fanEditorLoading && FixedStrategy.IsChecked != true) FixedStrategy.IsChecked = true;
        }
        MarkDraftChanged();
    }
    private void OnStrongCoolingChanged(object sender, RoutedEventArgs e)
    {
        if (syncingStrongCooling) return;
        bool cooling = StrongCoolingButton.IsChecked == true;
        StrongCoolingRequested?.Invoke(cooling);
    }

    public void ApplyStrongCoolingState(bool? enabled, bool available)
    {
        _ = available;
        syncingStrongCooling = true;
        try
        {
            StrongCoolingButton.IsEnabled = true;
            StrongCoolingPanel.Visibility = Visibility.Visible;
            StrongCoolingButton.IsChecked = enabled == true;
        }
        finally { syncingStrongCooling = false; }
        if (enabled == false && IsFollowingPreset && !PresetToolbar.IsEditingPreset &&
            !applyingPreset && !savingPreset && !fanEditorLoading && pendingFanFollowTarget is { } pending)
            SetFollowPresetTarget(pending);
    }

    private void OnLoaded(object sender, RoutedEventArgs e) => UpdateMotionState();

    private void UpdateMotionState()
    {
        if (!IsLoaded || !pageActive || ReducedMotion || Visibility != Visibility.Visible || !uiSettings.AnimationsEnabled || XamlRoot?.IsHostVisible != true)
        {
            StopMotion();
            return;
        }
        StartRendering();
    }

    private void StartRendering()
    {
        if (rendering || DispatcherQueue is not { } queue) return;
        lastFrameTimestamp = Stopwatch.GetTimestamp();
        UiFrameTicker.GetForQueue(queue).SetSubscription(this, OnFanTick, UiFrameRate.High);
        rendering = true;
    }

    private void OnFanTick()
    {
        if (!IsLoaded || !pageActive || ReducedMotion || Visibility != Visibility.Visible || !uiSettings.AnimationsEnabled || XamlRoot?.IsHostVisible != true)
        {
            StopMotion();
            return;
        }

        long now = Stopwatch.GetTimestamp();
        double deltaSeconds = Math.Clamp((now - lastFrameTimestamp) / (double)Stopwatch.Frequency, 0d, 1d / 15d);
        lastFrameTimestamp = now;
        smoothedCpuRpm = targetCpuRpm is null ? 0 : FanMotionMath.SmoothToward(smoothedCpuRpm, targetCpuRpm ?? 0, deltaSeconds, .55);
        smoothedGpuRpm = targetGpuRpm is null ? 0 : FanMotionMath.SmoothToward(smoothedGpuRpm, targetGpuRpm ?? 0, deltaSeconds, .55);

        CpuFan.SetRotationSpeed(FanMotionMath.MapRpmToRevolutionsPerSecond(targetCpuRpm));
        GpuFan.SetRotationSpeed(FanMotionMath.MapRpmToRevolutionsPerSecond(targetGpuRpm));

        UpdateGauges(smoothedCpuRpm, smoothedGpuRpm);

        bool rpmSettled = Math.Abs(smoothedCpuRpm - (targetCpuRpm ?? 0)) < 0.5 &&
                          Math.Abs(smoothedGpuRpm - (targetGpuRpm ?? 0)) < 0.5;
        bool tempSettled = !fanTemperatures[0].IsActive && !fanTemperatures[1].IsActive;
        if (rpmSettled && tempSettled)
        {
            smoothedCpuRpm = targetCpuRpm ?? 0;
            smoothedGpuRpm = targetGpuRpm ?? 0;
            UpdateGauges(smoothedCpuRpm, smoothedGpuRpm);
            StopGaugeTicker();
        }
    }

    private void UpdateGauges(double cpuRpm, double gpuRpm)
    {
        foreach (var value in fanTemperatures) value.Advance(fanTextClock.Elapsed.TotalSeconds);
        string cpuTemp = Format(fanTemperatures[0].Value, "°C");
        string gpuTemp = Format(fanTemperatures[1].Value, "°C");
        string cpuRpmText = FormatRpm(targetCpuRpm.HasValue ? cpuRpm : null);
        string gpuRpmText = FormatRpm(targetGpuRpm.HasValue ? gpuRpm : null);
        if (CpuTemperatureText.Text != cpuTemp) CpuTemperatureText.Text = cpuTemp;
        if (GpuTemperatureText.Text != gpuTemp) GpuTemperatureText.Text = gpuTemp;
        if (CpuRpmText.Text != cpuRpmText) CpuRpmText.Text = cpuRpmText;
        if (GpuRpmText.Text != gpuRpmText) GpuRpmText.Text = gpuRpmText;
        double cpuStrength = FanMotionMath.NormalizeFanStrength(cpuRpm);
        double gpuStrength = FanMotionMath.NormalizeFanStrength(gpuRpm);
        CpuFan.SetStrength(cpuStrength);
        GpuFan.SetStrength(gpuStrength);
        double cpuHeight = cpuStrength * 119;
        double gpuHeight = gpuStrength * 119;
        if (double.IsNaN(CpuSpeedFill.Height) || Math.Abs(CpuSpeedFill.Height - cpuHeight) > 0.2) CpuSpeedFill.Height = cpuHeight;
        if (double.IsNaN(GpuSpeedFill.Height) || Math.Abs(GpuSpeedFill.Height - gpuHeight) > 0.2) GpuSpeedFill.Height = gpuHeight;

    }

    private void StopGaugeTicker()
    {
        if (!rendering) return;
        if (DispatcherQueue is { } queue)
            UiFrameTicker.GetForQueue(queue).Unsubscribe(this);
        rendering = false;
    }

    private void StopMotion()
    {
        StopGaugeTicker();
        lastFrameTimestamp = 0;
        CpuFan.StopRotation();
        GpuFan.StopRotation();
        CpuFan.SetStrength(0);
        GpuFan.SetStrength(0);
    }

    private static double? ValidRpm(double? value) => value is double rpm && double.IsFinite(rpm) && rpm >= 0 ? rpm : null;
    private static string FormatRpm(double? value) => value is double rpm && double.IsFinite(rpm) ? $"{rpm:0} RPM" : "-- RPM";
    private static string Format(double? value, string unit) => value is double actual && double.IsFinite(actual) ? $"{actual:0} {unit}" : $"-- {unit}";
}
