using System.Text.Json;
using System.Diagnostics;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;
using Jiaolong_ControlCenter.Controls;
using Jiaolong_ControlCenter.Services;
using Jiaolong_ControlCenter.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.UI.ViewManagement;

namespace Jiaolong_ControlCenter.Prototype.Controls;

public sealed partial class PerformanceWorkspaceV2 : UserControl
{
    public PresetCatalogController? Catalog { get; set; }
    public event Action<PresetKey>? PresetApplied;
    public event Action<PresetKey>? PresetSaved;
    public Func<Task<bool>>? PrepareManualControlAsync { get; set; }
    public event EventHandler<bool>? FollowPresetChanged;
    public bool IsFollowingPreset { get; private set; } = true;
    private Func<PresetKey, Task<bool>>? presetActivator;
    public void SetPresetActivator(Func<PresetKey, Task<bool>> activate) => presetActivator = activate;
    public void SetConfirmedActivePreset(PresetKey? key) => PresetToolbar.SetConfirmedActivePreset(key);
    public void SetSubmittedPreset(PresetKey key) { PresetToolbar.SetCurrentPreset(null); PresetToolbar.SetSubmittedPreset(key); }
    private PresetKey? lastSubmittedPresetKey;
    private PerformanceDraft? lastSubmittedPresetDraft;
    public bool SubmittedPresetMatchesReadback(PresetKey key) => lastSubmittedPresetKey == key &&
        lastSubmittedPresetDraft is { } draft && PresetMatchesReadback(draft);
    public Task ShowPresetStatusAsync(string message) => PresetToolbar.ShowStatusAsync(message);
    public string LastPresetFeedback => PresetToolbar.StatusDetail;
    public bool PresetMatchesReadback(PerformanceDraft draft)
    {
        var plan = PerformanceCommandFactory.CreatePresetCommands(draft, currentState,
            cpuTuningCapabilityAvailable, advancedCapabilityAvailable, pboCapabilityAvailable, curveOptimizerCapabilityAvailable,
            capabilities: currentCapabilities, hardwareEpoch: currentHardwareEpoch);
        return plan.Error is null && plan.Skipped.Count == 0 && plan.Steps.All(step =>
            step.ReadbackPlan is not null && PerformanceCommandFactory.MatchesReadBack(currentState, step.ReadbackPlan));
    }
    public void SelectModeForManagement(ControlModeId mode)
    {
        if (applyInProgress || liveEditApplying || liveEditPending || presetEditorLoading) return;
        PresetToolbar.EnterPresetManagement();
        PresetToolbar.SelectedKey = PresetKey.Create(mode, selectedPreset.Slot);
    }
    public bool ReducedMotion
    {
        set
        {
            CpuBoundary.ReducedMotion = value;
            CpuTemperatureTrendCurve.ReducedMotion = value;
            CpuPowerTrendCurve.ReducedMotion = value;
        }
    }
    private static readonly JsonSerializerOptions PresetJson = new(JsonSerializerDefaults.General)
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    private readonly ControlPresetStore presetStore;
    private readonly UserPreferencesStore followPreferences = new();
    private PresetKey selectedPreset = PresetKey.Create(ControlModeId.Office, 1);
    private HomeControlSession? session;
    private CpuTuningState? currentState;
    private CapabilitySnapshot? currentCapabilities;
    private long? currentHardwareEpoch;
    private bool pptFieldWritable;
    private bool mp1FieldWritable;
    private bool tdcFieldWritable;
    private bool edcFieldWritable;
    private PerformanceDraft? selectedSavedDraft;
    private bool useOfficialCpuPolicy;
    private int? acFrequencyMhz;
    private int? dcFrequencyMhz;
    private Guid? windowsPowerSchemeDraftId;
    private bool editingAc = true;
    private bool synchronizing;
    private bool dirty;
    private bool applyInProgress;
    private readonly Dictionary<PresetKey, PerformanceDraft> editorDrafts = [];
    private readonly HashSet<string> editorEditedFields = new(StringComparer.OrdinalIgnoreCase);
    private readonly DispatcherTimer liveEditTimer = new() { Interval = TimeSpan.FromMilliseconds(250) };
    private bool liveEditPending;
    private readonly HashSet<string> liveEditedFields = new(StringComparer.OrdinalIgnoreCase);
    private bool liveEditApplying;
    private CpuCurveOptimizerMode? liveCurveMode;
    private bool liveCurveReadbackKnown;
    private long presetLoadRevision;
    private bool presetEditorLoading;
    private bool advancedOpen;
    private bool advancedCapabilityAvailable;
    private bool pboCapabilityAvailable;
    private bool curveOptimizerCapabilityAvailable;
    private bool cpuTuningCapabilityAvailable;
    private bool temperatureLimitFieldWritable;
    private bool splFieldWritable;
    private bool spptFieldWritable;
    private bool? acPowerConnected;
    private bool UseSmuTemperatureInBasic => !PresetToolbar.IsEditingPreset && mp1FieldWritable;
    private bool UseSmuPowerInBasic => !PresetToolbar.IsEditingPreset && pptFieldWritable;
    private IReadOnlyList<(Guid Id, string Name)> powerSchemes = [];
    private Guid? activePowerSchemeId;
    private DateTimeOffset lastPowerSchemeRead;
    private bool readingPowerScheme;

    public PerformanceWorkspaceV2()
    {
        presetStore = new(capabilities: () => session?.State?.Capabilities, baseline: () => session?.SchedulingBaseline);
        try { InitializeComponent(); }
        catch (Exception error) { Jiaolong_ControlCenter.Services.AppRuntimeLog.Write($"PerformanceWorkspaceV2 XAML initialization failed (0x{error.HResult:X8}): {error}"); throw; }
        CpuTrendHost.SizeChanged += (_, args) => CpuTrendClip.Rect = new Windows.Foundation.Rect(0, 0, Math.Max(0, args.NewSize.Width), Math.Max(0, args.NewSize.Height));
        AdvancedWorkspace.SmuSubmissionRequested += async (_, key) => await ConfirmSmuLimitAsync(key);
        AdvancedWorkspace.OcAdoptionRequested += async (_, _) => await ConfirmOcAdoptionAsync();
        AdvancedWorkspace.BootProcessorLimitRequested += async (_, target) => await ConfirmBootProcessorLimitAsync(target);
        AdvancedWorkspace.CurveModeAutoSwitched += (_, switchedMode) =>
        {
            bool wasSynchronizing = synchronizing;
            synchronizing = true;
            CurveModeSelector.SelectedIndex = (int)switchedMode;
            CurveOptimizerRow.SetDescription(switchedMode == CpuCurveOptimizerMode.AllCore
                ? "全核负偏移"
                : switchedMode == CpuCurveOptimizerMode.PerCore ? "逐核偏移" : "沿用 BIOS");
            synchronizing = wasSynchronizing;
        };
        AdvancedWorkspace.AllCoreCurveChanged += (_, curve) =>
        {
            bool wasSynchronizing = synchronizing;
            synchronizing = true;
            CurveOptimizerRow.SetValue(curve);
            synchronizing = wasSynchronizing;
        };
        PresetToolbar.PresetRenamed += async (_, key) =>
        {
            try { if (Catalog is not null) await Catalog.RenameAsync(key); }
            catch (Exception error) { AppRuntimeLog.Write($"Preset rename: {error}"); await PresetToolbar.ShowStatusAsync("名称保存未完成，请重试"); }
        };
        IsFollowingPreset = followPreferences.Load().PerformanceFollowPreset;
        BoostHelpButton.Help = new ParameterHelpContent(
            "开关同步控制交流电和电池下的睿频；使用均衡恢复保存的独立设置。开启后处理器可在保护限制内自动提高频率，也可能更热、更吵。",
            "开关状态由硬件回读。",
            "办公、续航优先可关闭；游戏或持续负载可开启，并保留厂商保护限制。",
            "关闭可限制睿频、减少峰值功耗；已有稳定配置可保持当前开关。",
            "仅有开启或关闭；实际最高频率由处理器、固件和当前限制决定，开启不保证达到上限。",
            "实时页面直接生效；预设管理中仅修改草稿。过热或供电受限时仍会降频。");
        PowerPlanHelpButton.Help = new ParameterHelpContent(
            "选择电脑已有的 Windows 电源计划，影响处理器响应、核心停泊和续航；高性能可能增加待机耗电。",
            "实时页面选择后直接应用；预设管理中保存到草稿，保存并应用后生效。",
            "日常选平衡；游戏或重负载可选本机已有的高性能或厂商性能方案。",
            "保持当前 Windows 或厂商标准计划，减少频率、续航与温度变化。",
            "只能选择 Windows 实际列出的方案；没有统一数值上限，也不会改写计划内部策略。",
            "第三方计划的响应与耗电可能不同；当前方案无法回读时保持不可用。");
        PresetToolbar.EnablePresetReset(OnResetPreset);
        PresetToolbar.ConfigureFollowPreset(IsFollowingPreset);
        PresetToolbar.FollowPresetChanged += OnFollowPresetChanged;
        PresetToolbar.EditingModeChanged += OnEditingModeChanged;
        PresetToolbar.PresetUseRequested += OnPresetUseRequested;
        PresetToolbar.SaveAsRequested += async (_, key) => await SavePresetToAsync(key);
        liveEditTimer.Tick += OnLiveEditTimerTick;
        Loaded += OnLoaded;
    }

    public void ConfigureFollowPreset(bool enabled)
    {
        PresetToolbar.ConfigureFollowPreset(enabled);
        ApplyFollowPresetState(enabled);
    }

    public void SetFollowPreset(bool enabled)
    {
        PresetToolbar.SetFollowPreset(enabled);
        OnFollowPresetChanged(this, enabled);
    }

    private async void OnFollowPresetChanged(object? sender, bool enabled)
    {
        if (IsFollowingPreset == enabled) return;
        if (liveEditPending || applyInProgress)
        {
            PresetToolbar.SetFollowPreset(IsFollowingPreset);
            await PresetToolbar.ShowStatusAsync("CPU 编辑正在应用，请稍后切换跟随设置");
            return;
        }
        try
        {
            followPreferences.Update(value => value with { PerformanceFollowPreset = enabled });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            PresetToolbar.SetFollowPreset(IsFollowingPreset);
            await PresetToolbar.ShowStatusAsync("保存跟随设置失败");
            return;
        }

        ApplyFollowPresetState(enabled);
        if (Catalog is not null) await Catalog.FollowPreferenceChangedAsync(ControlPageId.Performance, enabled);
        FollowPresetChanged?.Invoke(this, enabled);
    }

    private void ApplyFollowPresetState(bool enabled) => IsFollowingPreset = enabled;

    private async void OnEditingModeChanged(object? sender, bool editing)
    {
        await Jiaolong_ControlCenter.Services.AsyncUiGuard.RunAsync(async () =>
        {
            ++presetLoadRevision;
            if (editing)
            {
                liveEditTimer.Stop();
                TemperatureRow.SetRange(45d, 100d, 75d);
                SustainedPowerRow.SetRange(45d, 75d, 55d);
                BurstPowerRowBorder.Visibility = Visibility.Visible;
                long revision = presetLoadRevision + 1;
                await LoadSelectedPresetAsync(applyToEditor: true, animate: true);
                if (!PresetToolbar.IsEditingPreset || revision != presetLoadRevision) return;
                if (editorDrafts.TryGetValue(selectedPreset, out var retained)) ApplyDraft(retained, animate: true);
                SetDirty(editorDrafts.ContainsKey(selectedPreset), updateStatus: false);
            }
            else
            {
                if (dirty && TryCreateDraft() is { } retained) editorDrafts[selectedPreset] = retained;
                await (Catalog?.FlushAsync() ?? Task.CompletedTask);
                dirty = false;
                editorEditedFields.Clear();
                presetEditorLoading = false;
                ApplyHardwareState(currentState, useRecommendations: false, preservePresetState: true);
                _ = PresetToolbar.SetDirtyStatusAsync(false);
            }
            SetInteractionAvailability(currentState is not null);
        }, "PerformanceWorkspaceV2.OnEditingModeChanged", "切换性能预设失败，请重试。");
    }

    private async void OnPresetUseRequested(object? sender, PresetKey key)
    {
        await Jiaolong_ControlCenter.Services.AsyncUiGuard.RunAsync(async () =>
        {
            if (applyInProgress || liveEditApplying || liveEditPending || PresetToolbar.IsEditingPreset) return;
            bool applied = await (presetActivator?.Invoke(key) ?? ApplyStoredPresetAsync(key, XamlRoot));
            if (applied)
            {
                PresetApplied?.Invoke(key);
            }
            currentState = session?.State?.Controls.CpuTuning ?? currentState;
            if (!PresetToolbar.IsEditingPreset) ApplyHardwareState(currentState, useRecommendations: false, preservePresetState: true);
        }, "PerformanceWorkspaceV2.OnPresetUseRequested", "应用性能预设失败，请重试。");
    }

    private void OnLiveEditTimerTick(object? sender, object e)
    {
        liveEditTimer.Stop();
        if (!liveEditPending || PresetToolbar.IsEditingPreset) return;
        if ((GetAsyncKeyState(1) & 0x8000) != 0 || TemperatureRow.IsInputPending || SustainedPowerRow.IsInputPending || BurstPowerRow.IsInputPending || FrequencyRow.IsInputPending || CurveOptimizerRow.IsInputPending)
        { liveEditTimer.Start(); return; }
        if (applyInProgress || liveEditApplying)
            return;
        liveEditPending = false;
        var draft = TryCreateDraft(partialLive: true);
        liveEditedFields.Clear();
        if (draft is null)
        {
            _ = ShowOperationFailureAsync("当前 CPU 参数读回不完整，未应用编辑。");
            return;
        }
        _ = ApplyLiveEditAsync(draft);
    }

    private async Task ApplyLiveEditAsync(PerformanceDraft draft)
    {
        liveEditApplying = true;
        SetInteractionAvailability(false);
        bool adaptiveWasEnabled = false;
        bool manualPrepared = false;
        bool wasFollowing = IsFollowingPreset;
        bool manualCommitted = false;
        bool confirmedRestored = false;
        try
        {
            adaptiveWasEnabled = followPreferences.Load().AdaptiveModeEnabled;
            if (PrepareManualControlAsync is { } prepare)
            {
                if (!await prepare()) return;
                manualPrepared = true;
            }
            await ApplySavedDraftAsync(draft, XamlRoot, requireComplete: false, presetKey: null,
                beforeSubmit: () =>
                {
                    Catalog?.RecordManualLive(ControlPageId.Performance);
                    manualCommitted = true;
                    ApplyFollowPresetState(false);
                    PresetToolbar.SetFollowPreset(false);
                },
                afterResult: result => confirmedRestored = IsConfirmedNoLiveMutation(result));
            if (manualCommitted)
            {
                if (confirmedRestored && wasFollowing)
                {
                    followPreferences.Update(saved => saved with { PerformanceFollowPreset = true });
                    ApplyFollowPresetState(true);
                    PresetToolbar.SetFollowPreset(true);
                }
                if (Catalog is not null) await Catalog.PublishManualLiveAsync();
            }
            else if (manualPrepared && adaptiveWasEnabled && !followPreferences.Load().AdaptiveModeEnabled)
            {
                string detail = PresetToolbar.StatusDetail;
                await PresetToolbar.ShowStatusAsync($"{(string.IsNullOrWhiteSpace(detail) ? "CPU 未提交" : detail)}；自适应已暂停，可在主页重新开启");
            }
        }
        catch (Exception ex)
        {
            AppRuntimeLog.Write($"[{DateTimeOffset.Now:O}] CPU live edit: {ex}");
            _ = PresetToolbar.ShowStatusAsync("CPU 编辑结果未知；已重新读取硬件状态");
        }
        finally
        {
            liveEditApplying = false;
            if (!PresetToolbar.IsEditingPreset && !liveEditPending)
            {
                currentState = session?.State?.Controls.CpuTuning ?? currentState;
                ApplyHardwareState(currentState, useRecommendations: false, preservePresetState: true);
            }
            if (!PresetToolbar.IsEditingPreset && liveEditPending) liveEditTimer.Start();
            SetInteractionAvailability(currentState is not null);
        }
    }

    internal static bool IsConfirmedNoLiveMutation(CommandResult result) =>
        result.State != CommandState.RecoveryRequired &&
        (result.Mutation == HardwareMutation.NoMutation || result.State == CommandState.RolledBack);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int key);

    private void OnUserDraftEdited(params string[] fields)
    {
        if (PresetToolbar.IsEditingPreset)
        {
            editorEditedFields.UnionWith(fields);
            SetDirty(true);
            if (TryCreateDraft() is { } retained)
            {
                editorDrafts[selectedPreset] = retained;
                var key = selectedPreset;
                Catalog?.ScheduleSave(ControlPageId.Performance, key, PresetToolbar.DisplayNameFor(key),
                    JsonSerializer.SerializeToElement(retained, PresetJson), () =>
                    {
                        if (selectedPreset == key && editorDrafts.GetValueOrDefault(key) == retained)
                        { selectedSavedDraft = retained; editorDrafts.Remove(key); editorEditedFields.Clear(); SetDirty(false); _ = PresetToolbar.ShowSavedStatusAsync(); }
                    }, performanceDraft: retained);
            }
        }
        else
        {
            liveEditedFields.UnionWith(fields);
            if (AdvancedWorkspace.ReadLiveDraft() is null) liveEditedFields.Remove("advancedCpuTuning");
            if (liveEditedFields.Count == 0)
            {
                liveEditPending = false;
                liveEditTimer.Stop();
                return;
            }
            PresetToolbar.SetCurrentSettingsModified();
            liveEditPending = true;
            liveEditTimer.Stop();
            liveEditTimer.Start();
            SetInteractionAvailability(currentState is not null);
        }
    }

    public void AttachSession(HomeControlSession controlSession)
    {
        session = controlSession;
        if (controlSession.State is { } snapshot)
            ApplyState(snapshot);
    }

    public void ShowAdvancedPreview() => ShowAdvanced(true);

    public void ApplyAcceptancePreview()
    {
        var previewState = new CpuTuningState(85, 95, 45, 4200, true, 8, Guid.Empty, -15, "verified")
        {
            AcMaxFrequencyMhz = 4200,
            DcMaxFrequencyMhz = 3600
        };
        currentState = previewState;
        advancedCapabilityAvailable = true;
        pptFieldWritable = mp1FieldWritable = tdcFieldWritable = edcFieldWritable = true;
        curveOptimizerCapabilityAvailable = true;
        selectedPreset = PresetKey.Create(ControlModeId.Turbo, 2);
        PresetToolbar.SelectedKey = selectedPreset;
        PresetToolbar.SetActivePreset(PresetKey.Create(ControlModeId.Turbo, 1));
        ApplyHardwareState(previewState);
        RefreshBoundaryFromEditor();
        ApplyTelemetry(new HardwareSnapshot(DateTimeOffset.UtcNow, "connected", 68, null, 45, null)
        {
            CpuFrequencyMhz = 4200,
            CpuVoltageVolts = 1.125,
            AcPowerConnected = true
        });
        SetConnectionState(capabilityAvailable: true, hasState: true);
        ControlSourceText.Text = "蛟龙控制中心";
        SetInteractionAvailability(true);
        SetDirty(true);
    }

    public void ShowPresetPreview()
    {
        if (applyInProgress || liveEditApplying || liveEditPending || presetEditorLoading) return;
        ShowAdvanced(false);
        PresetToolbar.EnterPresetManagement();
        PresetToolbar.ShowPicker();
    }

    public void HydrateTelemetryHistory(IReadOnlyList<HardwareSnapshot> history)
    {
        if (history.Count == 0) return;
        CpuTemperatureTrendCurve.HydrateHistory(history.Select(s => (s.CapturedAtUtc, s.CpuTemperatureC)).ToArray());
        CpuPowerTrendCurve.HydrateHistory(history.Select(s => (s.CapturedAtUtc, s.CpuPowerWatts is int w ? (double?)w : null)).ToArray());
    }

    private void OnCpuTrendPointerMoved(object sender, Microsoft.UI.Xaml.Input.PointerRoutedEventArgs e)
    {
        if (CpuTrendHost.ActualWidth <= 0) return;
        double normX = Math.Clamp(e.GetCurrentPoint(CpuTrendHost).Position.X / CpuTrendHost.ActualWidth, 0, 1);
        CpuTemperatureTrendCurve.SetExternalHover(normX);
        CpuPowerTrendCurve.SetExternalHover(normX);
        var t = CpuTemperatureTrendCurve.GetSampleAtNormalizedX(normX);
        var p = CpuPowerTrendCurve.GetSampleAtNormalizedX(normX);
        if (t is null && p is null)
        {
            CpuTrendHoverBadge.Opacity = 0;
            return;
        }
        double age = Math.Max(0, (1 - normX) * 60d);
        string ageText = age < 1 ? "现在" : $"{age:0}秒前";
        CpuTrendHoverText.Text = $"{(t is double tv ? $"{tv:0}°C" : "--")} · {(p is double pv ? $"{pv:0}W" : "--")} ({ageText})";
        CpuTrendHoverBadge.Opacity = 1;
    }

    private void OnCpuTrendPointerExited(object sender, Microsoft.UI.Xaml.Input.PointerRoutedEventArgs e)
    {
        CpuTemperatureTrendCurve.SetExternalHover(null);
        CpuPowerTrendCurve.SetExternalHover(null);
        CpuTrendHoverBadge.Opacity = 0;
    }

    public void ApplyTelemetry(HardwareSnapshot snapshot)
    {
        acPowerConnected = snapshot.AcPowerConnected ?? acPowerConnected;
        CpuBoundary.ApplyTelemetry(snapshot);
        CpuTemperatureTrendCurve.UpdateSample(snapshot.CpuTemperatureC, snapshot.CapturedAtUtc);
        CpuPowerTrendCurve.UpdateSample(snapshot.CpuPowerWatts is int w ? w : null, snapshot.CapturedAtUtc);
        PowerStateText.Text = snapshot.AcPowerConnected switch
        {
            true => "已接通电源（AC）",
            false => "电池供电（DC）",
            null => "不可用"
        };
        SetInteractionAvailability(currentState is not null);
    }

    public void ApplyState(HomeStateSnapshot snapshot)
    {
        acPowerConnected = snapshot.Telemetry?.AcPowerConnected ?? snapshot.Capabilities.IsOnAcPower ?? acPowerConnected;
        currentCapabilities = snapshot.Capabilities;
        currentHardwareEpoch = ResolveHardwareEpoch(snapshot);
        var presentation = CpuReadbackPresentation.From(snapshot);
        bool available = presentation.CanWrite;
        cpuTuningCapabilityAvailable = available;
        temperatureLimitFieldWritable = OemLimitSubmission.CanSubmit(snapshot.Capabilities, "temperatureLimitC");
        splFieldWritable = OemLimitSubmission.CanSubmit(snapshot.Capabilities, "splWatts");
        spptFieldWritable = OemLimitSubmission.CanSubmit(snapshot.Capabilities, "spptWatts");
        advancedCapabilityAvailable =
            IsCapabilityAvailable(snapshot, "cpuTuning:smu") && CanEditField(snapshot.Capabilities, "advancedCpuTuning", oemLimit: false);
        pptFieldWritable = PerformanceCommandFactory.CanWriteField(currentCapabilities, "pptWatts", currentHardwareEpoch) &&
            snapshot.Controls.CpuTuning?.AdvancedLimits?.PptWatts is not null;
        mp1FieldWritable = PerformanceCommandFactory.CanWriteField(currentCapabilities, "mp1TemperatureC", currentHardwareEpoch) &&
            snapshot.Controls.CpuTuning?.AdvancedLimits?.Mp1TemperatureC is not null;
        tdcFieldWritable = PerformanceCommandFactory.CanWriteField(currentCapabilities, "tdcCurrentMilliamps", currentHardwareEpoch) &&
            snapshot.Controls.CpuTuning?.AdvancedLimits?.TdcCurrentMilliamps is not null;
        edcFieldWritable = PerformanceCommandFactory.CanWriteField(currentCapabilities, "edcCurrentMilliamps", currentHardwareEpoch) &&
            snapshot.Controls.CpuTuning?.AdvancedLimits?.EdcCurrentMilliamps is not null;
        pboCapabilityAvailable = IsCapabilityAvailable(snapshot, "cpuTuning:pbo");
        curveOptimizerCapabilityAvailable = IsCapabilityAvailable(snapshot, "cpuTuning:curveOptimizer");
        currentState = presentation.HardwareState;
        AdvancedWorkspace.SetSmuHardware(currentState?.AdvancedLimits);
        AdvancedWorkspace.SetPboHardware(currentState?.PboScalar);
        AdvancedWorkspace.SetCurveHardware(currentState?.PerCoreCurveOptimizer);
        UpdateCoreTopology(currentState?.EnabledCoreCount);
        AdvancedWorkspace.SetBootProcessorHardware(currentState?.BootProcessorLimit, currentState?.InstalledLogicalProcessors);
        if (!dirty && selectedSavedDraft is null)
            windowsPowerSchemeDraftId = currentState?.WindowsPowerSchemeId;
        UpdatePowerSchemeSelection();
        AdvancedWorkspace.SetCoreParkingHardware(
            currentState?.AcMinActiveCoresPercent, currentState?.DcMinActiveCoresPercent);
        SetConnectionState(available, currentState is not null);
        ControlSourceText.Text = PresetToolbar.IsEditingPreset ? "正在编辑预设 · 尚未应用" : currentState is not null ? "硬件回读" : available ? "等待读回" : "未连接";

        if (!PresetToolbar.IsEditingPreset && !applyInProgress && !liveEditApplying && !liveEditPending && pendingOemEdit is null &&
            !TemperatureRow.IsInputPending && !SustainedPowerRow.IsInputPending && !BurstPowerRow.IsInputPending && !FrequencyRow.IsInputPending && !CurveOptimizerRow.IsInputPending)
            ApplyHardwareState(currentState, useRecommendations: false, preservePresetState: true);

        RefreshBoundaryFromEditor();
        SetInteractionAvailability(available && currentState is not null);
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        await Jiaolong_ControlCenter.Services.AsyncUiGuard.RunAsync(async () =>
        {
            Loaded -= OnLoaded;
            await SetFrequencyModeAsync(editAc: true, animate: false);
            if (session?.State is { } snapshot)
                ApplyState(snapshot);

            var envelope = await LoadSelectedPresetAsync(applyToEditor: PresetToolbar.IsEditingPreset);
            if (PresetToolbar.IsEditingPreset && envelope is not null && selectedSavedDraft is not null)
            {
                SetDirty(false);
                PresetToolbar.SetEditingState(selectedPreset, dirty: false, saved: true);
                PresetSaved?.Invoke(selectedPreset);
            }
            SetInteractionAvailability(currentState is not null);
            await RefreshPresetSummariesAsync();
            _ = RefreshPowerSchemesAsync();
        }, "PerformanceWorkspaceV2.OnLoaded", null);
    }

    private void ApplyHardwareState(CpuTuningState? state, bool useRecommendations = true, bool preservePresetState = false)
    {
        synchronizing = true;
        if (!liveEditPending && !liveEditApplying) liveEditedFields.Clear();
        if (!PresetToolbar.IsEditingPreset) windowsPowerSchemeDraftId = state?.WindowsPowerSchemeId;
        if (UseSmuTemperatureInBasic)
        {
            var mp1Cap = currentCapabilities?.Fields.FirstOrDefault(item => item.Key.Equals("mp1TemperatureC", StringComparison.OrdinalIgnoreCase));
            TemperatureRow.SetRange(mp1Cap?.Minimum ?? 40d, mp1Cap?.Maximum ?? 100d, 85d);
        }
        else
        {
            TemperatureRow.SetRange(45d, 100d, 75d);
        }
        if (UseSmuPowerInBasic)
        {
            var pptCap = currentCapabilities?.Fields.FirstOrDefault(item => item.Key.Equals("pptWatts", StringComparison.OrdinalIgnoreCase));
            SustainedPowerRow.SetRange(pptCap?.Minimum ?? 45d, pptCap?.Maximum ?? 120d, 55d);
        }
        else
        {
            SustainedPowerRow.SetRange(45d, 75d, 55d);
        }

        double? observedTemp = UseSmuTemperatureInBasic
            ? state?.AdvancedLimits?.Mp1TemperatureC ?? state?.TemperatureLimitC
            : state?.TemperatureLimitC;
        TemperatureRow.SetValue(observedTemp ?? (useRecommendations ? TemperatureRow.RecommendedValue : null));
        double? observedSpl = UseSmuPowerInBasic
            ? state?.AdvancedLimits?.PptWatts ?? state?.SplWatts ?? state?.ObservedSplWatts
            : state?.SplWatts ?? state?.ObservedSplWatts;
        SustainedPowerRow.SetValue(observedSpl ?? (useRecommendations ? SustainedPowerRow.RecommendedValue : null));
        double? observedSppt = state?.SpptWatts ?? state?.AdvancedLimits?.FastPptWatts;
        BurstPowerRow.SetValue(observedSppt ?? (useRecommendations ? BurstPowerRow.RecommendedValue : null));
        BurstPowerRowBorder.Visibility = PresetToolbar.IsEditingPreset || spptFieldWritable || observedSppt is not null
            ? Visibility.Visible
            : Visibility.Collapsed;
        acFrequencyMhz = state?.AcFrequency() is int ac && (ac == 0 || ac is >= 1500 and <= 5400) ? ac : null;
        dcFrequencyMhz = state?.DcFrequency() is int dc && (dc == 0 || dc is >= 1500 and <= 5400) ? dc : null;
        FrequencyRow.SetValue(editingAc ? acFrequencyMhz : dcFrequencyMhz);
        var curveReadback = AdvancedCpuTuningDraft.FromCurveReadback(state, liveCurveMode);
        liveCurveReadbackKnown = curveReadback.PerCoreCurveOptimizer is not null;
        AdvancedWorkspace.ApplyDraft(curveReadback);
        AdvancedWorkspace.SetPboHardware(state?.PboScalar);
        BoostToggle.IsOn = state?.BoostEnabled == true;
        UpdateCoreTopology(state?.EnabledCoreCount);
        UpdatePowerSchemeSelection();
        ControlSourceText.Text = state is null ? "未连接" : "硬件同步";
        TemperatureRow.SetDescription(UseSmuTemperatureInBasic
            ? "处理器温度上限 (SMU MP1) · 实时生效"
            : temperatureLimitFieldWritable ? "拖动调节后确认生效" : "由主板温控策略管理");
        SustainedPowerRow.SetDescription(UseSmuPowerInBasic
            ? (observedSpl is double actualPpt ? $"封装功耗上限 (SMU PPT) · 当前 {actualPpt:0.###} W" : "封装功耗上限 (SMU PPT) · 实时生效")
            : splFieldWritable
                ? (observedSpl is double actualSpl ? $"当前监测 {actualSpl:0.###} W · 拖动调节" : "长时持续功耗 · 拖动调节")
                : "由主板功耗策略管理");
        BurstPowerRow.SetDescription(!spptFieldWritable ? "由主板功耗策略管理" : observedSppt is double actualSppt
            ? $"当前监测 {actualSppt:0.###} W · 拖动调节" : "短时爆发功耗 · 拖动调节");
        TemperatureRow.SetHelpCurrentValue(observedTemp is double temperature
            ? $"当前温限 {temperature:0} °C" : "默认参考配置；调整后可提交至处理器。");
        SustainedPowerRow.SetHelpCurrentValue(observedSpl is double spl
            ? $"当前功耗上限 {spl:0.###} W" : "默认参考功耗 55 W；调整后可提交至处理器。");
        BurstPowerRow.SetHelpCurrentValue(observedSppt is double sppt
            ? $"当前监测 {sppt:0.###} W" : "默认参考功耗 55 W；调整后可提交至处理器。");
        BoundarySourceText.Text = state is null ? "等待同步" : "实时硬件监测";
        synchronizing = false;
        RefreshBoundaryFromEditor();
        if (!preservePresetState) SetDirty(false);
    }

    private async Task RefreshPowerSchemesAsync()
    {
        if (readingPowerScheme || DateTimeOffset.UtcNow - lastPowerSchemeRead < TimeSpan.FromSeconds(15))
            return;

        readingPowerScheme = true;
        try
        {
            powerSchemes = await Task.Run(WindowsPowerSchemeReader.ReadSchemes);
            activePowerSchemeId = await Task.Run(WindowsPowerSchemeReader.ReadActiveId);
            lastPowerSchemeRead = DateTimeOffset.UtcNow;
            Guid? observedId = currentState?.WindowsPowerSchemeId ?? activePowerSchemeId;
            if (!dirty && selectedSavedDraft is null && observedId is Guid id && id != Guid.Empty)
                windowsPowerSchemeDraftId = id;
            UpdatePowerSchemeSelection();
        }
        catch
        {
            powerSchemes = [];
            activePowerSchemeId = null;
            lastPowerSchemeRead = DateTimeOffset.UtcNow;
            UpdatePowerSchemeSelection();
        }
        finally
        {
            readingPowerScheme = false;
        }
    }

    private void UpdatePowerSchemeSelection()
    {
        bool wasSynchronizing = synchronizing;
        synchronizing = true;
        try
        {
            var existingPlans = PowerPlanSelector.Items.OfType<ComboBoxItem>()
                .Where(item => item.Tag is Guid candidate && powerSchemes.Any(scheme => scheme.Id == candidate))
                .Select(item => ((Guid)item.Tag, (string)item.Content));
            if (!existingPlans.SequenceEqual(powerSchemes) || PowerPlanSelector.Items.Count != powerSchemes.Count)
            {
                PowerPlanSelector.Items.Clear();
                foreach (var scheme in powerSchemes)
                    PowerPlanSelector.Items.Add(new ComboBoxItem { Content = scheme.Name, Tag = scheme.Id });
            }

            Guid? selectedId = windowsPowerSchemeDraftId ?? currentState?.WindowsPowerSchemeId ?? activePowerSchemeId;
            var selected = selectedId is Guid id
                ? PowerPlanSelector.Items.OfType<ComboBoxItem>().FirstOrDefault(item => item.Tag is Guid candidate && candidate == id)
                : null;
            if (selected is null && selectedId is Guid unavailableId && unavailableId != Guid.Empty)
            {
                selected = new ComboBoxItem { Content = "已保存计划（当前不可用）", Tag = unavailableId };
                PowerPlanSelector.Items.Insert(0, selected);
            }
            if (!ReferenceEquals(PowerPlanSelector.SelectedItem, selected))
                PowerPlanSelector.SelectedItem = selected;
            PowerPlanSelector.PlaceholderText = powerSchemes.Count == 0 ? "计划不可用" : "选择计划";
            PowerPlanSelector.IsEnabled = true;
        }
        finally
        {
            synchronizing = wasSynchronizing;
        }
    }

    private void OnPowerPlanSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (synchronizing || PowerPlanSelector.SelectedItem is not ComboBoxItem { Tag: Guid selectedScheme } ||
            !powerSchemes.Any(scheme => scheme.Id == selectedScheme) ||
            windowsPowerSchemeDraftId == selectedScheme)
            return;

        windowsPowerSchemeDraftId = selectedScheme;
        OnUserDraftEdited("windowsPowerSchemeId");
    }

    private static bool CanEditField(CapabilitySnapshot capabilities, string key, bool oemLimit)
    {
        var field = capabilities.Fields.FirstOrDefault(item => item.Key.Equals(key, StringComparison.OrdinalIgnoreCase));
        if (!PerformanceCommandFactory.CanWriteField(capabilities, key) || field is null) return false;
        return !oemLimit || capabilities.IsOnAcPower is true &&
            field.NativeModeSideEffect == "PreservesSelectedMode" && field.Minimum is not null && field.Maximum is not null;
    }

    private void SetInteractionAvailability(bool available)
    {
        available &= cpuTuningCapabilityAvailable;
        CpuSubmissionEditorButton.Visibility = PresetToolbar.IsEditingPreset ? Visibility.Visible : Visibility.Collapsed;
        CpuSubmissionEditorButton.IsEnabled = true;
        CpuSavedSubmissionButton.Visibility = CpuSubmissionEditorButton.Visibility;
        CpuSavedSubmissionButton.IsEnabled = true;
        PresetToolbar.IsEnabled = true;
        CurveModeSelector.IsEnabled = true;
        CurveOptimizerRow.SetEditorEnabled(true);
        bool temperatureWritable = PresetToolbar.IsEditingPreset || (cpuTuningCapabilityAvailable && (temperatureLimitFieldWritable || UseSmuTemperatureInBasic) && acPowerConnected is true &&
            !applyInProgress && !liveEditApplying && !presetEditorLoading && session?.Status == HomeSessionStatus.Connected);
        TemperatureRow.SetEditorEnabled(temperatureWritable);
        bool powerWritable = PresetToolbar.IsEditingPreset || (cpuTuningCapabilityAvailable && acPowerConnected is true &&
            !applyInProgress && !liveEditApplying && !presetEditorLoading && session?.Status == HomeSessionStatus.Connected);
        SustainedPowerRow.SetEditorEnabled(powerWritable && (PresetToolbar.IsEditingPreset || splFieldWritable || UseSmuPowerInBasic));
        BurstPowerRow.SetEditorEnabled(powerWritable && (PresetToolbar.IsEditingPreset || spptFieldWritable));
        FrequencyRow.SetEditorEnabled(true);
        FrequencyAcButton.IsEnabled = true;
        FrequencyDcButton.IsEnabled = true;
        BoostToggle.IsEnabled = true;
        PowerPlanSelector.IsEnabled = true;
        AdvancedWorkspace.SetAvailability(available && currentState is not null && !applyInProgress && !liveEditApplying && !presetEditorLoading,
            advancedCapabilityAvailable, pboCapabilityAvailable, pptFieldWritable, mp1FieldWritable, tdcFieldWritable, edcFieldWritable,
            hasHardwareState: currentState is not null, editingPreset: PresetToolbar.IsEditingPreset);
        AdvancedWorkspace.SetOcClockUnavailableReason(SmuLimitSubmission.OcClockUnavailableReason(currentCapabilities));
        AdvancedWorkspace.SetSmuSubmissionAvailability(!PresetToolbar.IsEditingPreset, key =>
            session?.Status == HomeSessionStatus.Connected && acPowerConnected is true &&
            !applyInProgress && !liveEditApplying && !presetEditorLoading && !liveEditPending &&
            SmuLimitSubmission.CanSubmit(currentCapabilities, key),
            session?.Status == HomeSessionStatus.Connected && !applyInProgress && !liveEditApplying && !liveEditPending && !presetEditorLoading);
        PresetToolbar.SetActionAvailability(
            saveEnabled: !applyInProgress && !liveEditApplying && !presetEditorLoading && !liveEditPending && (!PresetToolbar.IsEditingPreset || TryCreateDraft() is not null),
            useEnabled: PresetToolbar.IsEditingPreset && available && TryCreateDraft() is not null && !applyInProgress && !liveEditApplying && !presetEditorLoading);
    }

    private void SetConnectionState(bool capabilityAvailable, bool hasState)
    {
        ConnectionText.Text = hasState ? capabilityAvailable ? "连接正常" : "只读" : capabilityAvailable ? "等待回读" : "不可用";
        ConnectionDot.Fill = Brush(hasState && capabilityAvailable ? "ModeAccentBrush" : "PrototypeSecondaryTextBrush");
    }

    private void OnDraftValueChanged(object? sender, double value)
    {
        if (!synchronizing)
        {
            if (!PresetToolbar.IsEditingPreset)
            {
                if (ReferenceEquals(sender, TemperatureRow) && UseSmuTemperatureInBasic)
                {
                    AdvancedWorkspace.SetLiveSmuMp1Temperature(value);
                    return;
                }
                if (ReferenceEquals(sender, SustainedPowerRow) && UseSmuPowerInBasic)
                {
                    AdvancedWorkspace.SetLiveSmuPptWatts(value);
                    return;
                }
            }
            string field = ReferenceEquals(sender, TemperatureRow) ? "temperatureLimitC" :
                ReferenceEquals(sender, SustainedPowerRow) ? "splWatts" : "spptWatts";
            if (!PresetToolbar.IsEditingPreset)
            {
                _ = SubmitOemLimitAsync(field, value);
                return;
            }
            useOfficialCpuPolicy = false;
            RefreshBoundaryFromEditor();
            OnUserDraftEdited(field, "useOfficialCpuPolicy");
        }
    }

    private void OnFrequencyValueChanged(object? sender, double value)
    {
        if (synchronizing)
            return;

        if (editingAc) acFrequencyMhz = (int)Math.Round(value);
        else dcFrequencyMhz = (int)Math.Round(value);
        RefreshBoundaryFromEditor();
        OnUserDraftEdited(editingAc ? "acMaxFrequencyMhz" : "dcMaxFrequencyMhz");
    }

    private async void OnFrequencyAcClick(object sender, RoutedEventArgs e)
    {
        await Jiaolong_ControlCenter.Services.AsyncUiGuard.RunAsync(async () =>
        {
            await SetFrequencyModeAsync(editAc: true);
        }, "PerformanceWorkspaceV2.OnFrequencyAcClick", "切换频率模式失败，请重试。");
    }
    private async void OnFrequencyDcClick(object sender, RoutedEventArgs e)
    {
        await Jiaolong_ControlCenter.Services.AsyncUiGuard.RunAsync(async () =>
        {
            await SetFrequencyModeAsync(editAc: false);
        }, "PerformanceWorkspaceV2.OnFrequencyDcClick", "切换频率模式失败，请重试。");
    }

    private async Task SetFrequencyModeAsync(bool editAc, bool animate = true)
    {
        if (editingAc == editAc && animate)
            return;

        editingAc = editAc;
        // The row suppresses its own animation events; user edits must remain active while awaiting it.
        if (animate)
            await FrequencyRow.SetValueAnimatedAsync(editAc ? acFrequencyMhz : dcFrequencyMhz);
        else
            FrequencyRow.SetValue(editAc ? acFrequencyMhz : dcFrequencyMhz);
        FrequencyAcButton.Background = Brush(editAc ? "ModeSelectionBrush" : "ControlButtonNeutralBrush");
        FrequencyDcButton.Background = Brush(editAc ? "ControlButtonNeutralBrush" : "ModeSelectionBrush");
        FrequencyAcButton.BorderBrush = Brush(editAc ? "ModeAccentBrush" : "PrototypeStrokeBrush");
        FrequencyDcButton.BorderBrush = Brush(editAc ? "PrototypeStrokeBrush" : "ModeAccentBrush");
        FrequencyAcButton.Foreground = editAc ? Brush("PrototypeTextBrush") : Brush("PrototypeSecondaryTextBrush");
        FrequencyDcButton.Foreground = editAc ? Brush("PrototypeSecondaryTextBrush") : Brush("PrototypeTextBrush");
        RefreshBoundaryFromEditor();
    }

    private void OnBoostToggled(object sender, RoutedEventArgs e)
    {
        if (!synchronizing)
            OnUserDraftEdited("isBoostEnabled");
    }

    private async void OnResetPreset(object? sender, PresetKey key)
    {
        if (applyInProgress) return;
        applyInProgress = true;
        if (selectedPreset == key) ++presetLoadRevision;
        SetInteractionAvailability(false);
        try
        {
            await (Catalog?.FlushAsync() ?? Task.CompletedTask);
            var envelope = await presetStore.ResetPerformanceAsync(key, CancellationToken.None);
            if (Catalog is not null && session?.IsServiceConnected == true) await Catalog.PublishAsync(Catalog.CurrentLogicalMode(), CancellationToken.None);
            PresetSaved?.Invoke(key);
            editorDrafts.Remove(key);
            if (selectedPreset == key && PresetToolbar.IsEditingPreset)
            {
                selectedSavedDraft = SavedPerformancePreset.ReadDraft(envelope, key);
                if (selectedSavedDraft is { } draft) ApplyDraft(draft, animate: true);
                SetDirty(false, updateStatus: false);
                PresetToolbar.SetEditingState(key, dirty: false, saved: true);
            }
            await RefreshPresetSummariesAsync();
            await PresetToolbar.ShowTransientStatusAsync("此预设已恢复默认推荐值");
        }
        catch { await PresetToolbar.ShowStatusAsync("恢复默认未完成，请重新读取此预设"); }
        finally
        {
            applyInProgress = false;
            SetInteractionAvailability(currentState is not null);
        }
    }

    private async Task RefreshPresetSummariesAsync()
    {
        var mode = selectedPreset.Mode;
        for (int slot = 1; slot <= 3; slot++)
        {
            var key = PresetKey.Create(mode, slot);
            var envelope = await presetStore.LoadAsync(ControlPageId.Performance, key, CancellationToken.None);
            if (selectedPreset.Mode != mode) return;
            var draft = envelope is null ? null : SavedPerformancePreset.ReadDraft(envelope, key);
            string Frequency(string field, string power) => draft is null || !PerformancePresetProjection.IsKnown(draft, field)
                ? $"{power} 未知"
                : envelope?.Settings.GetValueOrDefault(field) is
                    { Intent: SettingIntent.Set, Value: { } value } ? $"{power} {value.GetInt32() / 1000d:0.0}GHz" : $"{power} 沿用";
            string Number(string field, int value, string suffix) =>
                PerformancePresetProjection.NumericValue(draft!, field, value) is double known
                    ? $"{known:0}{suffix}" : "未知";
            PresetToolbar.SetSlotSummary(slot, draft is null ? "未配置" :
                $"{(draft.UseOfficialCpuPolicy ? "厂商功耗" : $"{Number("temperatureLimitC", draft.TemperatureLimitC, "°C")} · {Number("splWatts", draft.SplWatts, "W")}")} · {Frequency("acMaxFrequencyMhz", "AC")} / {Frequency("dcMaxFrequencyMhz", "DC")}");
        }
    }

    private async void OnSavePresetClick(object? sender, EventArgs e)
    {
        await Jiaolong_ControlCenter.Services.AsyncUiGuard.RunAsync(async () =>
        {
            var key = PresetToolbar.IsEditingPreset ? selectedPreset : PresetToolbar.CurrentSourceKey;
            if (key is { } target) await SavePresetToAsync(target);
        }, "PerformanceWorkspaceV2.OnSavePresetClick", "保存性能预设失败，请重试。");
    }

    private static long? ResolveHardwareEpoch(HomeStateSnapshot? snapshot) =>
        snapshot?.Controls.ExecutionState?.HardwareEpoch
        ?? snapshot?.Capabilities.Fields.FirstOrDefault(field => field.HardwareEpoch > 0)?.HardwareEpoch;

    private async void OnSubmitSavedCpuItemsClick(object sender, RoutedEventArgs e)
    {
        if (!PresetToolbar.IsEditingPreset || Catalog is null || !IsLoaded) return;
        if (applyInProgress || liveEditApplying || liveEditPending || presetEditorLoading)
        {
            await PresetToolbar.ShowTransientStatusAsync("正在处理当前操作，请稍候再试");
            return;
        }
        var gate = InteractionGate.Evaluate(session?.Status, session?.IsRecoveryOnly == true, currentCapabilities,
            requiredCapability: "cpuTuning", requireAcPower: true, acPowerConnected: acPowerConnected);
        if (!gate.CanWrite || session is null || !cpuTuningCapabilityAvailable || currentHardwareEpoch is null)
        {
            await PresetToolbar.ShowTransientStatusAsync(gate.CanWrite ? "当前会话尚未完成硬件纪元同步，请稍候重试" : gate.Message);
            return;
        }
        var submittingSession = session;
        var catalog = Catalog;
        var key = selectedPreset;
        var epoch = currentHardwareEpoch;
        bool invalidated = false;
        void OnSaved(ControlPageId page, PresetKey savedKey)
        {
            if (page == ControlPageId.Performance && savedKey == key) invalidated = true;
        }
        bool IsCurrent() => !invalidated && IsLoaded && cpuTuningCapabilityAvailable && session == submittingSession && Catalog == catalog &&
            selectedPreset == key && PresetToolbar.IsEditingPreset && !presetEditorLoading &&
            submittingSession.Status == HomeSessionStatus.Connected && currentHardwareEpoch == epoch &&
            ResolveHardwareEpoch(submittingSession.State) == epoch &&
            acPowerConnected is true && (submittingSession.State?.Telemetry?.AcPowerConnected ?? submittingSession.State?.Capabilities.IsOnAcPower) is true;
        applyInProgress = true;
        SetInteractionAvailability(false);
        bool dispatched = false;
        catalog.Saved += OnSaved;
        try
        {
            await catalog.FlushAsync();
            invalidated = false;
            var envelope = await presetStore.LoadAsync(ControlPageId.Performance, key, CancellationToken.None);
            if (!IsCurrent() || envelope?.CpuUnverifiedSubmissions is not { Count: > 0 })
            {
                await PresetToolbar.ShowStatusAsync("没有可提交的已保存项，或连接状态已变化");
                return;
            }
            string Describe(CpuUnverifiedSubmission item) => item.Field switch
            {
                CpuUnverifiedSubmissionField.OemTemperatureLimitC => $"OEM 温限：{item.Value} °C",
                CpuUnverifiedSubmissionField.OemSplWatts => $"OEM SPL：{item.Value} W",
                CpuUnverifiedSubmissionField.OemSpptWatts => $"OEM SPPT：{item.Value} W",
                CpuUnverifiedSubmissionField.SmuStapmMilliwatts => $"SMU STAPM：{item.Value} mW",
                CpuUnverifiedSubmissionField.SmuFastPptMilliwatts => $"SMU Fast PPT：{item.Value} mW",
                CpuUnverifiedSubmissionField.SmuSlowPptMilliwatts => $"SMU Slow PPT：{item.Value} mW",
                CpuUnverifiedSubmissionField.SmuVrmMilliamps => $"SMU VRM：{item.Value} mA",
                CpuUnverifiedSubmissionField.SmuRsmuTemperatureC => $"SMU RSMU 温限：{item.Value} °C",
                _ => $"未知字段：{item.Field}"
            };
            var dialog = new ContentDialog
            {
                XamlRoot = XamlRoot, Title = $"提交 {PresetToolbar.DisplayNameFor(key)} 的未验证项？",
                Content = new TextBlock
                {
                    Text = string.Join("\n", envelope.CpuUnverifiedSubmissions.Select(Describe)) +
                        "\n\n将逐项提交以上已保存值。原值不可读，无法验证实际生效，不能自动恢复。异常或状态变化后停止；已发送项不会自动撤销。普通预设不会标记为完整应用。",
                    TextWrapping = TextWrapping.Wrap
                },
                PrimaryButtonText = "确认提交以上各项", CloseButtonText = "取消", DefaultButton = ContentDialogButton.Close
            };
            if (await ContentDialogCoordinator.ShowAsync(dialog) != ContentDialogResult.Primary) return;
            async Task<bool> HasSameRevisionAsync(CancellationToken token)
            {
                try
                {
                    var latest = await presetStore.LoadAsync(ControlPageId.Performance, key, token);
                    return latest?.Revision == envelope.Revision &&
                        (latest.CpuUnverifiedSubmissions ?? []).SequenceEqual(envelope.CpuUnverifiedSubmissions) && IsCurrent();
                }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
                { return false; }
            }
            if (!await HasSameRevisionAsync(CancellationToken.None))
            {
                await PresetToolbar.ShowStatusAsync("预设、连接或供电已变化；请重新确认，未提交");
                return;
            }
            var published = await catalog.PublishAsync(key.Mode, CancellationToken.None, IsCurrent);
            var publishedPreset = published.SingleOrDefault(item => item.Page == ControlPageId.Performance && item.Key == key);
            if (publishedPreset?.Revision != envelope.Revision ||
                !(publishedPreset.CpuUnverifiedSubmissions ?? []).SequenceEqual(envelope.CpuUnverifiedSubmissions) ||
                !await HasSameRevisionAsync(CancellationToken.None))
            {
                await PresetToolbar.ShowStatusAsync("预设版本未能确认；未提交");
                return;
            }
            var outcome = await CpuPresetUnverifiedExecutor.ExecuteAsync(envelope, true, IsCurrent,
                async (command, token) =>
                {
                    dispatched = true;
                    return await submittingSession.ExecuteAsync(command, token, CancellationToken.None, HasSameRevisionAsync);
                }, CancellationToken.None);
            if (outcome.Submitted > 0) SetSubmittedPreset(key);
            string detail = outcome.Status switch
            {
                "SubmittedUnverified" => "提交完成，实际生效未验证",
                "Stale" => "状态已变化，后续项已停止",
                "NotSubmitted" => "未提交",
                "Incomplete" => "仅部分提交，后续项已停止",
                _ => "提交结果未知，后续项已停止"
            };
            await PresetToolbar.ShowStatusAsync($"已提交 {outcome.Submitted}/{outcome.Total} 项；{detail}。不能自动恢复；预设未完整应用");
        }
        catch (Exception error)
        {
            AppRuntimeLog.Write($"Saved CPU submissions: {error}");
            await PresetToolbar.ShowStatusAsync(dispatched
                ? "提交结果未知；已停止，未自动重试，不能自动恢复"
                : "确认或读取未完成；未提交");
        }
        finally
        {
            catalog.Saved -= OnSaved;
            applyInProgress = false;
            SetInteractionAvailability(currentState is not null);
        }
    }

    private async void OnEditCpuSubmissionsClick(object sender, RoutedEventArgs e)
    {
        if (!PresetToolbar.IsEditingPreset || Catalog is null || applyInProgress || liveEditApplying || liveEditPending || presetEditorLoading) return;
        var key = selectedPreset;
        applyInProgress = true;
        SetInteractionAvailability(false);
        try
        {
            await Catalog.FlushAsync();
            var envelope = await presetStore.LoadAsync(ControlPageId.Performance, key, CancellationToken.None)
                ?? DefaultControlPresets.Create(ControlPageId.Performance, key);
            var fields = new (CpuUnverifiedSubmissionField Field, string Label, int Minimum, int Maximum)[]
            {
                (CpuUnverifiedSubmissionField.OemTemperatureLimitC, "OEM 温限（°C）", 40, 100),
                (CpuUnverifiedSubmissionField.OemSplWatts, "OEM SPL（W）", 45, 75),
                (CpuUnverifiedSubmissionField.OemSpptWatts, "OEM SPPT（W）", 45, 75),
                (CpuUnverifiedSubmissionField.SmuStapmMilliwatts, "SMU STAPM（mW）", 45000, 75000),
                (CpuUnverifiedSubmissionField.SmuFastPptMilliwatts, "SMU Fast PPT（mW）", 45000, 75000),
                (CpuUnverifiedSubmissionField.SmuSlowPptMilliwatts, "SMU Slow PPT（mW）", 45000, 75000),
                (CpuUnverifiedSubmissionField.SmuVrmMilliamps, "SMU VRM（mA）", 1000, 200000),
                (CpuUnverifiedSubmissionField.SmuRsmuTemperatureC, "SMU RSMU 温限（°C）", 40, 100)
            };
            var panel = new StackPanel { Spacing = 12 };
            panel.Children.Add(new TextBlock
            {
                Text = "独立保存未验证提交；不代表已生效，不会写入硬件。使用时仍须逐项确认。未设置项留空；清空已有值即可删除。普通性能草稿保持不变。",
                TextWrapping = TextWrapping.Wrap
            });
            var editors = fields.Select(field =>
            {
                var saved = envelope.CpuUnverifiedSubmissions?.FirstOrDefault(item => item.Field == field.Field);
                var editor = new TextBox
                {
                    Header = $"{field.Label} · {field.Minimum}–{field.Maximum}",
                    Text = saved?.Value.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "",
                    PlaceholderText = "未设置（留空清除）"
                };
                panel.Children.Add(editor);
                return editor;
            }).ToArray();
            var errorText = new TextBlock { TextWrapping = TextWrapping.Wrap };
            panel.Children.Add(errorText);
            var dialog = new ContentDialog
            {
                XamlRoot = XamlRoot, Title = $"{PresetToolbar.DisplayNameFor(key)} · 未验证 CPU 提交",
                Content = new ScrollViewer { Content = panel, MaxHeight = 540 },
                PrimaryButtonText = "保存这些提交", CloseButtonText = "取消"
            };
            CpuUnverifiedSubmission[]? submissions = null;
            dialog.PrimaryButtonClick += (_, args) =>
            {
                var values = new List<CpuUnverifiedSubmission>();
                for (int i = 0; i < fields.Length; i++)
                {
                    string input = editors[i].Text.Trim();
                    if (input.Length == 0) continue;
                    if (!int.TryParse(input, System.Globalization.NumberStyles.Integer,
                            System.Globalization.CultureInfo.InvariantCulture, out int value) ||
                        value < fields[i].Minimum || value > fields[i].Maximum)
                    {
                        args.Cancel = true;
                        errorText.Text = $"{fields[i].Label} 请输入 {fields[i].Minimum}–{fields[i].Maximum} 的整数，或留空清除。";
                        editors[i].Focus(FocusState.Programmatic);
                        return;
                    }
                    values.Add(new(fields[i].Field, value));
                }
                submissions = values.ToArray();
            };
            if (await ContentDialogCoordinator.ShowAsync(dialog) != ContentDialogResult.Primary || submissions is null) return;
            await Catalog.SavePayloadAsync(ControlPageId.Performance, key, envelope.DisplayName,
                envelope.Payload, CancellationToken.None, cpuUnverifiedSubmissions: submissions, expectedPresetRevision: envelope.Revision);
            PresetSaved?.Invoke(key);
            await RefreshPresetSummariesAsync();
            await PresetToolbar.ShowStatusAsync("未验证 CPU 提交已保存；未写入硬件");
        }
        catch (Exception error)
        {
            AppRuntimeLog.Write($"CPU submission editor: {error}");
            await PresetToolbar.ShowStatusAsync("未验证 CPU 提交保存未完成，请重试");
        }
        finally { applyInProgress = false; SetInteractionAvailability(currentState is not null); }
    }

    private async Task<bool> SavePresetToAsync(PresetKey key)
    {
        if (applyInProgress || liveEditApplying || liveEditPending || presetEditorLoading) return false;
        bool managing = PresetToolbar.IsEditingPreset;
        PerformanceDraft? draft = TryCreateDraft();
        if (draft is null) { await ShowOperationFailureAsync("当前设置尚未读回完整，未保存。请重试或进入预设编辑。"); return false; }
        if (!PresetToolbar.IsEditingPreset) draft = draft.CaptureCurrentPbo(currentState?.PboScalar)
            .WithBoostPolicy(CpuBoostPolicy.FromState(currentState));
        applyInProgress = true;
        SetInteractionAvailability(false);
        try
        {
            if (Catalog is null) return false;
            await Catalog.FlushAsync();
            await Catalog.SavePayloadAsync(ControlPageId.Performance, key, PresetToolbar.DisplayNameFor(key),
                JsonSerializer.SerializeToElement(draft, PresetJson), CancellationToken.None, copyCurrent: !managing,
                performanceDraft: managing ? draft : null);
            editorDrafts.Remove(key);
            if (key == selectedPreset)
            {
                selectedSavedDraft = draft;
                SetDirty(false, updateStatus: false);
                PresetToolbar.SetEditingState(key, dirty: false, saved: true);
            }
            PresetSaved?.Invoke(key);
            await RefreshPresetSummariesAsync();
            _ = PresetToolbar.ShowSavedStatusAsync();
            return true;
        }
        catch { await ShowOperationFailureAsync("保存失败，原预设未更改。请重试。"); return false; }
        finally { applyInProgress = false; SetInteractionAvailability(currentState is not null); }
    }

    private async void OnUsePresetClick(object? sender, EventArgs e)
    {
        await Jiaolong_ControlCenter.Services.AsyncUiGuard.RunAsync(async () =>
        {
            if (applyInProgress || !PresetToolbar.IsEditingPreset) return;
            var key = selectedPreset;
            if (!await SavePresetToAsync(key)) return;
            if (await (presetActivator?.Invoke(key) ?? ApplyStoredPresetAsync(key, XamlRoot)))
            {
                PresetApplied?.Invoke(key);
                if (selectedPreset == key) PresetToolbar.ExitPresetManagement();
            }
        }, "PerformanceWorkspaceV2.OnUsePresetClick", "应用性能预设失败，请重试。");
    }

    public Task<bool> ApplyCustomPresetAsync(PresetKey key, XamlRoot confirmationRoot, Func<Task<bool>>? beforeApply = null) =>
        key.Mode is ControlModeId.Custom1 or ControlModeId.Custom2 or ControlModeId.Custom3
            ? ApplyStoredPresetAsync(key, confirmationRoot, beforeApply) : Task.FromResult(false);

    public async Task<bool> ApplyStoredPresetAsync(
        PresetKey key,
        XamlRoot confirmationRoot,
        Func<Task<bool>>? beforeApply = null,
        Func<bool>? isCurrentRequest = null,
        CancellationToken queueCancellationToken = default)
    {
        if (Catalog is null) return false;
        var result = await Catalog.ApplyAsync(key.Mode, Catalog.NativeModeFor(key), ControlOrigin.PresetUse,
            ControlPageId.Performance, key, queueCancellationToken, isCurrentRequest);
        if (result is null) return false;
        var envelope = await presetStore.LoadAsync(ControlPageId.Performance, key, CancellationToken.None);
        lastSubmittedPresetKey = key;
        lastSubmittedPresetDraft = envelope is null ? null : SavedPerformancePreset.ReadDraft(envelope, key);
        var page = result.ExecutionState?.Pages.FirstOrDefault(p => p.Page == ControlPageId.Performance);
        bool confirmed = page?.State == Jiaolong.Contracts.Models.ApplyState.Confirmed &&
            page.SkippedFields.Length == 0 && page.UnverifiedFields.Length == 0;
        if (confirmed) PresetToolbar.SetCurrentPreset(key); else SetSubmittedPreset(key);
        bool applied = result.State == CommandState.Applied && result.Error is null;
        if (applied && page is not null && !confirmed)
            await PresetToolbar.ShowStatusAsync("\u9884\u8bbe\u672a\u5b8c\u6574\u5e94\u7528\uff1b\u4ecd\u6709\u672a\u786e\u8ba4\u6216\u8df3\u8fc7\u7684\u5b57\u6bb5");
        return applied && (page is null || confirmed);
    }

    private async Task<bool> ApplySavedDraftAsync(
        PerformanceDraft draft,
        XamlRoot confirmationRoot,
        Func<Task<bool>>? beforeApply = null,
        bool requireComplete = false,
        PresetKey? presetKey = null,
        Func<bool>? isCurrentRequest = null,
        CancellationToken queueCancellationToken = default,
        Action? beforeSubmit = null,
        Action<CommandResult>? afterResult = null)
    {
        if (applyInProgress || session is null || currentState is null ||
            !PerformanceCommandFactory.HasPresetTargets(draft))
        {
            await ShowOperationFailureAsync("此功能尚未读回当前设置，本次未应用。请重试或导出日志反馈。");
            return false;
        }

        ValidationSummary validation = PerformanceDraftValidator.Validate(presetKey is null
            ? NormalizeUnchangedLiveValues(draft, currentState!)
            : draft);
        if (!validation.IsValid)
        {
            await ShowOperationFailureAsync(validation.Errors[0]);
            return false;
        }

        bool forcePreset = presetKey is not null;
        PerformanceMode? nativeMode = presetKey is null ? null : presetKey.Value.Mode switch
        {
            ControlModeId.Office => PerformanceMode.Quiet,
            ControlModeId.Gaming => PerformanceMode.Balanced,
            ControlModeId.Turbo => PerformanceMode.Turbo,
            _ => null
        };
        PerformancePresetCommandPlan commandPlan = presetKey is null
            ? CreateLiveEditCommandPlan(draft, currentState)
            : PerformanceCommandFactory.CreatePresetCommands(
                draft, currentState, cpuTuningCapabilityAvailable, advancedCapabilityAvailable,
                pboCapabilityAvailable, curveOptimizerCapabilityAvailable, forceApply: forcePreset,
                capabilities: currentCapabilities, hardwareEpoch: currentHardwareEpoch);
        if (commandPlan.Error is not null)
        {
            await ShowOperationFailureAsync(commandPlan.Error);
            return false;
        }
        if (requireComplete && commandPlan.Skipped.Count > 0)
        {
            await ShowOperationFailureAsync($"硬件未提供完整预设回读，未应用：{string.Join("、", commandPlan.Skipped)}。");
            return false;
        }
        if (commandPlan.Steps.Any(step => step.Label is "温度墙" or "持续功耗 SPL" or "短时功耗 SPPT") &&
            session.State?.Telemetry?.AcPowerConnected is not true)
        {
            await ShowOperationFailureAsync("此预设需要调整功耗或温度限制。请接通电源并等待状态确认。");
            return false;
        }
        if (commandPlan.Steps.Count == 0 && beforeApply is null)
        {
            await PresetToolbar.ShowStatusAsync(commandPlan.Skipped.Count == 0
                ? "预设值已与当前可读值一致；没有提交命令"
                : $"没有可发送项；未提交：{string.Join("、", commandPlan.Skipped)}");
            return ConfirmAppliedCurveMode(draft, commandPlan.Skipped.Count);
        }

        string acknowledgements = string.Join("、", commandPlan.Steps
            .Where(step => step.ReadbackPlan is null).Select(step => step.Label));
        applyInProgress = true;
        SetInteractionAvailability(false);
        int applied = 0;
        string? inFlight = null;
        try
        {
            if (beforeApply is not null && !await beforeApply())
            {
                await PresetToolbar.ShowStatusAsync("自定义模式未能应用；性能预设未提交");
                return false;
            }

            if (beforeApply is not null)
            {
                CpuTuningState? postModeState = session.State?.Controls.CpuTuning;
                if (postModeState is null)
                {
                await ShowOperationFailureAsync("模式切换后未读回 CPU 状态，性能预设未应用。");
                    return false;
                }
                commandPlan = PerformanceCommandFactory.CreatePresetCommands(
                    draft, postModeState, cpuTuningCapabilityAvailable, advancedCapabilityAvailable,
                    pboCapabilityAvailable, curveOptimizerCapabilityAvailable, forceApply: forcePreset,
                    capabilities: currentCapabilities, hardwareEpoch: currentHardwareEpoch);
                if (commandPlan.Error is not null || requireComplete && commandPlan.Skipped.Count > 0)
                {
                await ShowOperationFailureAsync(commandPlan.Error ??
                        $"模式切换后硬件未提供完整预设回读；未提交：{string.Join("、", commandPlan.Skipped)}");
                    return false;
                }
                if (commandPlan.Steps.Any(step => step.Label is "温度墙" or "持续功耗 SPL" or "短时功耗 SPPT") &&
                    session.State?.Telemetry?.AcPowerConnected is not true)
                {
                    await PresetToolbar.ShowStatusAsync("模式切换后需要接通电源；未提交性能预设");
                    return false;
                }
                acknowledgements = string.Join("、", commandPlan.Steps
                    .Where(step => step.ReadbackPlan is null).Select(step => step.Label));
            }

            if (commandPlan.Steps.Count == 0)
            {
                await PresetToolbar.ShowStatusAsync("性能参数已与当前可读值一致");
                return ConfirmAppliedCurveMode(draft, commandPlan.Skipped.Count);
            }

            // Status animation must not delay the hardware transaction or its confirmed mode.
            if (isCurrentRequest?.Invoke() == false) return false;
            _ = PresetToolbar.ShowStatusAsync("正在应用完整预设");
            inFlight = "完整性能预设";
            if (draft.UseOfficialCpuPolicy && session.State?.Telemetry?.AcPowerConnected is not true)
                nativeMode = null;
            var batch = new SetCpuTuningBatchCommand(Guid.NewGuid(), commandPlan.Steps
                .Select(step => ((SetCpuTuningCommand)step.Command).Plan).ToArray(), true)
            { NativeMode = nativeMode };
            beforeSubmit?.Invoke();
            CommandResult result = await session.ExecuteAsync(batch, CancellationToken.None, queueCancellationToken);
            afterResult?.Invoke(result);
            if (result.State != CommandState.Applied || result.Error is not null)
            {
                AppRuntimeLog.Write($"[{DateTimeOffset.Now:O}] Performance preset batch: {JsonSerializer.Serialize(result)}\n");
                string recovery = result.State == CommandState.RolledBack && result.Error?.Code != Jiaolong.Contracts.Errors.ErrorCode.RollbackFailed
                    ? "应用失败，已恢复本次修改" : result.State == CommandState.Rejected
                        ? "预设未写入" : "恢复未确认，请重新读取硬件状态";
                string reason = result.Error?.Details.GetValueOrDefault("reason") == "cpuThermalHeadroomRequired"
                    ? "CPU 温度较高，暂不能提高温度墙或功耗；降低参数仍可应用"
                    : result.Error?.Code.ToString() ?? string.Empty;
                if (result.Error is null) await ShowOperationFailureAsync(recovery + (reason.Length == 0 ? "" : $"；{reason}"));
                return false;
            }
            if (nativeMode is not null && session.State?.Controls.PerformanceMode != nativeMode ||
                commandPlan.Steps.Any(step => step.ReadbackPlan is not null &&
                !PerformanceCommandFactory.MatchesReadBack(session.State?.Controls.CpuTuning, step.ReadbackPlan)))
            {
                await ShowOperationFailureAsync("服务已返回，但读回值不一致。请重新读取，预设未标记为应用。");
                return false;
            }
            applied = commandPlan.Steps.Count;
            inFlight = null;

            string feedback = $"已完成 {applied} 项" +
                (commandPlan.Skipped.Count == 0 ? "" : $"；未读回而跳过：{string.Join("、", commandPlan.Skipped)}") +
                (acknowledgements.Length == 0 ? "。可读回字段已核对。" : $"；{acknowledgements}仅服务确认接受，未读回实际设置。") +
                (commandPlan.Skipped.Count == 0 ? "" : " 预设仍标记为未完整应用。");
            _ = PresetToolbar.ShowStatusAsync(feedback);
            return ConfirmAppliedCurveMode(draft, commandPlan.Skipped.Count);
        }
        catch (OperationCanceledException) when (queueCancellationToken.IsCancellationRequested)
        {
            _ = PresetToolbar.SetDirtyStatusAsync(false);
            return false; // Superseded before submission; an in-flight transaction is never cancelled here.
        }
        catch
        {
            await ShowOperationFailureAsync(
                $"{inFlight ?? "完整性能预设"}请求中断、结果未知；请重新读取硬件状态。");
            return false;
        }
        finally
        {
            applyInProgress = false;
            SetInteractionAvailability(currentState is not null);
            if (!PresetToolbar.IsEditingPreset && liveEditPending) liveEditTimer.Start();
        }
    }

    private bool ConfirmAppliedCurveMode(PerformanceDraft draft, int skipped)
    {
        if (skipped != 0) return false;
        liveCurveMode = PerformanceLiveEdit.ResolveCurveMode(draft, liveCurveMode);
        return true;
    }

    private PerformancePresetCommandPlan CreateLiveEditCommandPlan(PerformanceDraft draft, CpuTuningState state) =>
        PerformanceLiveEdit.CreatePlan(draft, state, cpuTuningCapabilityAvailable, advancedCapabilityAvailable,
            pboCapabilityAvailable, curveOptimizerCapabilityAvailable, currentCapabilities, currentHardwareEpoch);

    private static PerformanceDraft NormalizeUnchangedLiveValues(PerformanceDraft draft, CpuTuningState state) =>
        PerformanceLiveEdit.Normalize(draft, state);

    private Task ShowOperationFailureAsync(string message)
    {
        session?.ReportOperationFailure(message);
        return Task.CompletedTask;
    }

    private async Task<PagePresetEnvelope?> LoadSelectedPresetAsync(bool applyToEditor, bool animate = false)
    {
        var key = selectedPreset;
        var revision = ++presetLoadRevision;
        presetEditorLoading = applyToEditor;
        if (applyToEditor) SetInteractionAvailability(false);
        selectedSavedDraft = null;
        try
        {
            PagePresetEnvelope? envelope = await presetStore.LoadAsync(
                ControlPageId.Performance,
                key,
                CancellationToken.None);
            if (envelope is null || revision != presetLoadRevision || selectedPreset != key || applyToEditor && !PresetToolbar.IsEditingPreset)
                return null;

            if (key.Slot == 2 && !envelope.UserModified && session?.SchedulingBaseline is null)
            {
                if (applyToEditor)
                {
                    ApplyHardwareState(currentState, useRecommendations: false, preservePresetState: true);
                    await PresetToolbar.ShowTransientStatusAsync("本机均衡基准尚未读回，当前值仅供查看");
                }
                return envelope;
            }

            if (SavedPerformancePreset.ReadDraft(envelope, key) is { } draft)
            {
                selectedSavedDraft = draft;
                editorEditedFields.Clear();
                if (applyToEditor) ApplyDraft(draft, animate);
            }
            return envelope;
        }
        catch
        {
            return null;
        }
        finally
        {
            if (revision == presetLoadRevision)
            {
                presetEditorLoading = false;
                SetInteractionAvailability(currentState is not null);
            }
        }
    }

    private async void OnPresetKeyChanged(object? sender, PresetKey key)
    {
        await Jiaolong_ControlCenter.Services.AsyncUiGuard.RunAsync(async () =>
        {
            if (PresetToolbar.IsEditingPreset && dirty && TryCreateDraft() is { } retained) editorDrafts[selectedPreset] = retained;
            await (Catalog?.FlushAsync() ?? Task.CompletedTask);
            selectedPreset = key;
            editorEditedFields.Clear();
            selectedSavedDraft = null;
            long revision = presetLoadRevision + 1;
            PagePresetEnvelope? envelope = await LoadSelectedPresetAsync(applyToEditor: PresetToolbar.IsEditingPreset, animate: true);
            if (selectedPreset != key || revision != presetLoadRevision) return;
            await RefreshPresetSummariesAsync();
            if (selectedPreset != key || revision != presetLoadRevision || !PresetToolbar.IsEditingPreset) return;
            if (editorDrafts.TryGetValue(key, out var retainedDraft)) ApplyDraft(retainedDraft, animate: true);
            bool hasSavedDraft = envelope is not null && selectedSavedDraft is not null;
            SetDirty(editorDrafts.ContainsKey(key) || !hasSavedDraft);
            PresetToolbar.SetEditingState(key, dirty, hasSavedDraft);
            SetInteractionAvailability(currentState is not null);
        }, "PerformanceWorkspaceV2.OnPresetKeyChanged", "切换性能预设失败，请重试。");
    }

    private Task ApplyPresetRecommendationsAsync(PresetKey key, bool animate)
    {
        var profile = SavedPerformancePreset.ReadDraft(
            DefaultPerformancePresets.Create(key, session?.State?.Capabilities, session?.SchedulingBaseline), key);
        double? temperature = PerformancePresetProjection.NumericValue(profile, "temperatureLimitC", profile.TemperatureLimitC);
        double? spl = PerformancePresetProjection.NumericValue(profile, "splWatts", profile.SplWatts);
        double? sppt = PerformancePresetProjection.NumericValue(profile, "spptWatts", profile.SpptWatts);
        double? frequency = PerformancePresetProjection.NumericValue(profile, "acMaxFrequencyMhz", profile.AcMaxFrequencyMhz);
        if (!animate)
        {
            TemperatureRow.RecommendedValue = temperature ?? double.NaN;
            SustainedPowerRow.RecommendedValue = spl ?? double.NaN;
            BurstPowerRow.RecommendedValue = sppt ?? double.NaN;
            FrequencyRow.RecommendedValue = frequency ?? double.NaN;
            TemperatureRow.SetRecommendedValue(temperature ?? double.NaN);
            SustainedPowerRow.SetRecommendedValue(spl ?? double.NaN);
            BurstPowerRow.SetRecommendedValue(sppt ?? double.NaN);
            FrequencyRow.SetRecommendedValue(frequency ?? double.NaN);
            return Task.CompletedTask;
        }
        return Task.WhenAll(
            SetRecommendedAsync(TemperatureRow, temperature),
            SetRecommendedAsync(SustainedPowerRow, spl),
            SetRecommendedAsync(BurstPowerRow, sppt),
            SetRecommendedAsync(FrequencyRow, frequency));

        static Task SetRecommendedAsync(PerformanceParameterRowV2 row, double? value)
        {
            bool canAnimate = double.IsFinite(row.RecommendedValue) && value is not null;
            row.RecommendedValue = value ?? double.NaN;
            if (value is double known)
            {
                if (canAnimate) return row.SetRecommendedValueAnimatedAsync(known);
                row.SetRecommendedValue(known);
                return Task.CompletedTask;
            }
            row.SetRecommendedValue(double.NaN);
            return Task.CompletedTask;
        }
    }

    private void ApplyDraft(PerformanceDraft draft, bool animate = false)
    {
        synchronizing = true;
        useOfficialCpuPolicy = draft.UseOfficialCpuPolicy;
        _ = ApplyPresetRecommendationsAsync(selectedPreset, animate);
        if (animate)
        {
            _ = TemperatureRow.SetValueAnimatedAsync(PerformancePresetProjection.NumericValue(draft, "temperatureLimitC", draft.TemperatureLimitC));
            _ = SustainedPowerRow.SetValueAnimatedAsync(PerformancePresetProjection.NumericValue(draft, "splWatts", draft.SplWatts));
            _ = BurstPowerRow.SetValueAnimatedAsync(PerformancePresetProjection.NumericValue(draft, "spptWatts", draft.SpptWatts));
        }
        else
        {
            TemperatureRow.SetValue(PerformancePresetProjection.NumericValue(draft, "temperatureLimitC", draft.TemperatureLimitC));
            SustainedPowerRow.SetValue(PerformancePresetProjection.NumericValue(draft, "splWatts", draft.SplWatts));
            BurstPowerRow.SetValue(PerformancePresetProjection.NumericValue(draft, "spptWatts", draft.SpptWatts));
        }
        acFrequencyMhz = (int?)PerformancePresetProjection.NumericValue(draft, "acMaxFrequencyMhz", draft.AcMaxFrequencyMhz);
        dcFrequencyMhz = (int?)PerformancePresetProjection.NumericValue(draft, "dcMaxFrequencyMhz", draft.DcMaxFrequencyMhz);
        windowsPowerSchemeDraftId = PerformancePresetProjection.IsKnown(draft, "windowsPowerSchemeId") ? draft.WindowsPowerSchemeId : null;
        UpdatePowerSchemeSelection();
        if (animate) _ = FrequencyRow.SetValueAnimatedAsync(editingAc ? acFrequencyMhz : dcFrequencyMhz);
        else FrequencyRow.SetValue(editingAc ? acFrequencyMhz : dcFrequencyMhz);
        AdvancedWorkspace.ApplyDraft(
            PerformancePresetProjection.IsKnown(draft, "advancedCpuTuning") ? draft.AdvancedCpuTuning : null,
            PerformancePresetProjection.IsKnown(draft, "negativeCurveOptimizer") ? draft.NegativeCurveOptimizer : null,
            (int?)PerformancePresetProjection.NumericValue(draft, "acMinActiveCoresPercent", draft.AcMinActiveCoresPercent),
            (int?)PerformancePresetProjection.NumericValue(draft, "dcMinActiveCoresPercent", draft.DcMinActiveCoresPercent),
            useHardwareFallback: false);
        AdvancedWorkspace.SetAllCoreCurveOffset(Math.Clamp(AdvancedWorkspace.AllCoreCurveValue, -50, 0), userEdited: false);
        BoostToggle.IsOn = draft.IsBoostEnabled;
        synchronizing = false;
        RefreshBoundaryFromEditor();
        editorEditedFields.Clear();
        SetDirty(true);
    }

    private PerformanceDraft? TryCreateDraft(bool partialLive = false)
    {
        if (currentState is null)
            return null;

        bool managing = PresetToolbar.IsEditingPreset;
        PerformanceDraft? source = managing
            ? editorDrafts.GetValueOrDefault(selectedPreset) ?? selectedSavedDraft ?? SavedPerformancePreset.ReadDraft(
                DefaultPerformancePresets.Create(selectedPreset, session?.State?.Capabilities, session?.SchedulingBaseline), selectedPreset)
            : null;

        if (!partialLive && !managing &&
            (currentState.TemperatureLimitC is null || currentState.SplWatts is null || currentState.SpptWatts is null ||
             currentState.AcFrequency() is null || currentState.DcFrequency() is null || currentState.BoostEnabled is null ||
             TemperatureRow.Value is null || SustainedPowerRow.Value is null || BurstPowerRow.Value is null))
            return null;

        int Numeric(double? value, int? saved, double recommendation) =>
            (int)Math.Round(value ?? (managing ? saved ?? 0 : partialLive ? 0 : double.IsFinite(recommendation) ? recommendation : 0));
        int temperature = Numeric(TemperatureRow.Value, source is not null && PerformancePresetProjection.IsKnown(source, "temperatureLimitC") ? source.TemperatureLimitC : null, TemperatureRow.RecommendedValue);
        int sustained = Numeric(SustainedPowerRow.Value, source is not null && PerformancePresetProjection.IsKnown(source, "splWatts") ? source.SplWatts : null, SustainedPowerRow.RecommendedValue);
        int burst = Numeric(BurstPowerRow.Value, source is not null && PerformancePresetProjection.IsKnown(source, "spptWatts") ? source.SpptWatts : null, BurstPowerRow.RecommendedValue);
        int ac = acFrequencyMhz ?? (source is not null && PerformancePresetProjection.IsKnown(source, "acMaxFrequencyMhz") ? (int?)source.AcMaxFrequencyMhz : null) ?? currentState.AcFrequency() ?? Numeric(null, null, FrequencyRow.RecommendedValue);
        int dc = dcFrequencyMhz ?? (source is not null && PerformancePresetProjection.IsKnown(source, "dcMaxFrequencyMhz") ? (int?)source.DcMaxFrequencyMhz : null) ?? currentState.DcFrequency() ?? Numeric(null, null, FrequencyRow.RecommendedValue);
        var parking = AdvancedWorkspace.ReadCoreParking(preserveLoaded: managing);

        var draft = new PerformanceDraft
        {
            Mode = PresetToolbar.IsEditingPreset
                ? Catalog?.NativeModeFor(selectedPreset) ?? selectedSavedDraft?.Mode ?? PerformanceMode.Balanced
                : session?.State?.Controls.PerformanceMode ?? PerformanceMode.Balanced,
            UseOfficialCpuPolicy = PresetToolbar.IsEditingPreset ? useOfficialCpuPolicy : currentState.OemCustomPowerMode is false,
            TemperatureLimitC = temperature,
            SplWatts = sustained,
            SpptWatts = burst,
            AcMaxFrequencyMhz = ac,
            DcMaxFrequencyMhz = dc,
            IsBoostEnabled = BoostToggle.IsOn,
            WindowsPowerSchemeId = windowsPowerSchemeDraftId ?? currentState.WindowsPowerSchemeId ?? Guid.Empty,
            AcMinActiveCoresPercent = parking?.Ac,
            DcMinActiveCoresPercent = parking?.Dc,
            NegativeCurveOptimizer = managing ? AdvancedWorkspace.LegacyCurveOptimizer : null,
            AdvancedCpuTuning = partialLive ? AdvancedWorkspace.ReadLiveDraft() : AdvancedWorkspace.ReadDraft(preserveLoaded: managing)
        }.WithBoostPolicy(managing ? source?.BoostPolicy : null);
        if (managing && source is not null)
        {
            var advancedTarget = AdvancedWorkspace.ReadPresetEditDraft();
            draft = PerformancePresetProjection.ApplyEdits(source, draft,
                editorEditedFields.Where(field => field != "advancedCpuTuning" || advancedTarget is not null), advancedTarget);
        }
        return partialLive ? PerformanceLiveEdit.Prepare(draft, currentState, liveEditedFields) : draft;
    }

    private void SetDirty(bool value, bool updateStatus = true)
    {
        if (value && selectedSavedDraft is not null && TryCreateDraft() is { } currentDraft &&
            PerformancePresetProjection.Equivalent(currentDraft, selectedSavedDraft))
            value = false;
        dirty = value;
        PresetToolbar.SetEditingState(selectedPreset, dirty: value, saved: selectedSavedDraft is not null && !value);
        if (updateStatus)
            _ = PresetToolbar.SetDirtyStatusAsync(value);
        SetInteractionAvailability(currentState is not null && !applyInProgress);
    }


    private async void OnAdvancedClick(object sender, RoutedEventArgs e)
    {
        await Jiaolong_ControlCenter.Services.AsyncUiGuard.RunAsync(async () =>
        {
            await ShowAdvancedAnimatedAsync(!advancedOpen);
        }, "PerformanceWorkspaceV2.OnAdvancedClick", "切换高级 CPU 调校面板失败，请重试。");
    }

    private void OnCurveOffsetChanged(object? sender, double value)
    {
        if (!synchronizing) AdvancedWorkspace.SetAllCoreCurveOffset(Math.Clamp(value, -50, 0));
    }

    private void OnCurveModeSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!synchronizing && CurveModeSelector.SelectedIndex is >= 0 and <= 2)
        {
            if (!PresetToolbar.IsEditingPreset) liveCurveMode = (CpuCurveOptimizerMode)CurveModeSelector.SelectedIndex;
            AdvancedWorkspace.SelectCurveMode((CpuCurveOptimizerMode)CurveModeSelector.SelectedIndex);
            if (CurveModeSelector.SelectedIndex == 2) _ = ShowAdvancedAnimatedAsync(true);
        }
    }

    private void OnAdvancedChanged(object? sender, EventArgs e)
    {
        if (!synchronizing)
        {
            var advanced = PresetToolbar.IsEditingPreset ? AdvancedWorkspace.ReadDraft() : AdvancedWorkspace.ReadLiveDraft();
            RefreshBoundaryFromEditor();
            if (PresetToolbar.IsEditingPreset)
            {
                var fields = new List<string>();
                if (AdvancedWorkspace.ReadPresetEditDraft() is not null)
                    fields.Add("advancedCpuTuning");
                if (AdvancedWorkspace.HasLiveCoreParkingEdit && AdvancedWorkspace.ReadCoreParking(preserveLoaded: true) is not null)
                    fields.AddRange(["acMinActiveCoresPercent", "dcMinActiveCoresPercent"]);
                OnUserDraftEdited(fields.ToArray());
            }
            else
            {
                var fields = new List<string>();
                if (advanced is not null) fields.Add("advancedCpuTuning");
                if (AdvancedWorkspace.HasLiveCoreParkingEdit) fields.AddRange(["acMinActiveCoresPercent", "dcMinActiveCoresPercent"]);
                OnUserDraftEdited(fields.ToArray());
            }
        }
    }

    private void ShowAdvanced(bool show)
    {
        advancedOpen = show;
        AdvancedWorkspace.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        AdvancedStateText.Text = show ? "已展开" : "未展开";
        if (AdvancedChevronIcon.RenderTransform is RotateTransform chevron)
            chevron.Angle = show ? 90d : 0d;
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(
            AdvancedButton,
            show ? "收起高级 CPU 调校" : "展开高级 CPU 调校");
        if (show) SetInteractionAvailability(currentState is not null);
    }

    private async Task ShowAdvancedAnimatedAsync(bool show)
    {
        if (!new UISettings().AnimationsEnabled)
        {
            ShowAdvanced(show);
            return;
        }

        if (show)
        {
            ShowAdvanced(true);
            AdvancedWorkspace.Height = double.NaN;
            AdvancedWorkspace.UpdateLayout();
            double targetHeight = AdvancedWorkspace.ActualHeight;
            AdvancedWorkspace.Height = 0d;
            await Task.WhenAll(
                AnimateAsync(AdvancedWorkspace, 0d, 1d, 12d, 0d, 220, EasingMode.EaseOut),
                AnimateAdvancedHeightAsync(0d, targetHeight, 220),
                AnimateChevronAsync(0d, 90d, 220, EasingMode.EaseOut));
            AdvancedWorkspace.Height = double.NaN;
        }
        else
        {
            double currentHeight = AdvancedWorkspace.ActualHeight;
            await Task.WhenAll(
                AnimateAsync(AdvancedWorkspace, 1d, 0d, 0d, -6d, 280, EasingMode.EaseIn),
                AnimateAdvancedHeightAsync(currentHeight, 0d, 280),
                AnimateChevronAsync(90d, 0d, 280, EasingMode.EaseIn));
            ShowAdvanced(false);
            AdvancedWorkspace.Height = double.NaN;
            AdvancedWorkspace.Opacity = 1d;
            AdvancedWorkspace.RenderTransform = null;
        }
    }

    private Task AnimateAdvancedHeightAsync(double from, double to, int durationMs)
    {
        var completion = new TaskCompletionSource();
        var clock = Stopwatch.StartNew();
        EventHandler<object>? handler = null;
        handler = (_, _) =>
        {
            double progress = Math.Clamp(clock.Elapsed.TotalMilliseconds / durationMs, 0d, 1d);
            double eased = 1d - Math.Pow(1d - progress, 3d);
            AdvancedWorkspace.Height = from + (to - from) * eased;
            if (progress < 1d)
                return;

            CompositionTarget.Rendering -= handler;
            AdvancedWorkspace.Height = to;
            completion.TrySetResult();
        };
        CompositionTarget.Rendering += handler;
        return completion.Task;
    }

    private Task AnimateChevronAsync(double from, double to, int durationMs, EasingMode easingMode)
    {
        var completion = new TaskCompletionSource();
        var transform = (RotateTransform)AdvancedChevronIcon.RenderTransform;
        var animation = new DoubleAnimation
        {
            From = from,
            To = to,
            Duration = TimeSpan.FromMilliseconds(durationMs),
            EasingFunction = new CubicEase { EasingMode = easingMode }
        };
        Storyboard.SetTarget(animation, transform);
        Storyboard.SetTargetProperty(animation, "Angle");
        var storyboard = new Storyboard();
        storyboard.Children.Add(animation);
        storyboard.Completed += (_, _) => { transform.Angle = to; completion.TrySetResult(); };
        storyboard.Begin();
        return completion.Task;
    }

    private static Task AnimateAsync(FrameworkElement element, double fromOpacity, double toOpacity, double fromY, double toY, int milliseconds, EasingMode easingMode)
    {
        var completion = new TaskCompletionSource();
        var transform = new TranslateTransform { Y = fromY };
        element.RenderTransform = transform;
        element.Opacity = fromOpacity;
        var easing = new CubicEase { EasingMode = easingMode };
        var storyboard = new Storyboard();
        var opacity = new DoubleAnimation { From = fromOpacity, To = toOpacity, Duration = TimeSpan.FromMilliseconds(milliseconds), EasingFunction = easing };
        var translate = new DoubleAnimation { From = fromY, To = toY, Duration = TimeSpan.FromMilliseconds(milliseconds), EasingFunction = easing };
        Storyboard.SetTarget(opacity, element);
        Storyboard.SetTargetProperty(opacity, "Opacity");
        Storyboard.SetTarget(translate, transform);
        Storyboard.SetTargetProperty(translate, "Y");
        storyboard.Children.Add(opacity);
        storyboard.Children.Add(translate);
        storyboard.Completed += (_, _) => completion.SetResult();
        storyboard.Begin();
        return completion.Task;
    }

    private void RefreshBoundaryFromEditor()
    {
        bool wasSynchronizing = synchronizing;
        synchronizing = true;
        bool allCore = AdvancedWorkspace.CurveMode == CpuCurveOptimizerMode.AllCore;
        double curve = AdvancedWorkspace.AllCoreCurveValue;
        CurveModeSelector.SelectedIndex = (int)AdvancedWorkspace.CurveMode;
        CurveOptimizerRow.SetValue(PresetToolbar.IsEditingPreset || liveEditPending || liveEditApplying || liveCurveReadbackKnown || allCore ? curve : null);
        CurveOptimizerRow.SetDescription(allCore
            ? "全核负偏移"
            : AdvancedWorkspace.CurveMode == CpuCurveOptimizerMode.PerCore ? "逐核偏移" : "沿用 BIOS");
        CurveOptimizerRow.SetEditorEnabled((allCore || AdvancedWorkspace.CurveMode == CpuCurveOptimizerMode.Bios) && curveOptimizerCapabilityAvailable && !applyInProgress && !liveEditApplying && !presetEditorLoading);
        CurveModeSelector.IsEnabled = curveOptimizerCapabilityAvailable && !applyInProgress && !liveEditApplying && !presetEditorLoading;
        synchronizing = wasSynchronizing;
        CpuBoundary.ApplyLimits(
            currentState?.TemperatureLimitC ?? currentState?.AdvancedLimits?.Mp1TemperatureC,
            currentState?.SplWatts ?? (currentState?.AdvancedLimits?.PptWatts is double ppt ? (int)Math.Round(ppt) : null),
            editingAc ? currentState?.AcFrequency() : currentState?.DcFrequency(),
            voltage: null,
            automaticVoltage: true);
    }

    private void UpdateCoreTopology(int? enabledCores)
    {
        AdvancedWorkspace.SetCoreCount(enabledCores);
    }

    private static bool IsCapabilityAvailable(HomeStateSnapshot snapshot, string key) =>
        snapshot.Capabilities.IsAvailable(key);

    private static Brush Brush(string key) =>
        (Brush)Application.Current.Resources[key];
}

internal readonly record struct CpuReadbackPresentation(CpuTuningState? HardwareState, bool CanWrite)
{
    internal static CpuReadbackPresentation From(HomeStateSnapshot snapshot)
    {
        bool canWrite = snapshot.Capabilities.IsAvailable("cpuTuning");
        return new(snapshot.Controls.CpuTuning, canWrite);
    }
}
