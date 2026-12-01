using Jiaolong_ControlCenter.ViewModels;
using Jiaolong_ControlCenter.Controls;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Jiaolong_ControlCenter.Prototype.Controls;

public sealed partial class AdvancedCpuTuningWorkspaceV2 : UserControl
{
    private readonly Dictionary<int, int> perCoreCurveOptimizer = new();
    private readonly HashSet<AdvancedCpuFieldRowV2> liveEditedRows = new();
    private readonly HashSet<int> liveEditedCores = new();
    private bool liveCurveEdited;
    private bool curveModeEdited;
    private IReadOnlyDictionary<int, int>? hardwareCurveOptimizer;
    private bool synchronizing;
    private bool touched;
    private bool advancedEdited;
    private AdvancedCpuTuningDraft? loadedDraft;
    private int? loadedLegacyAllCore;
    private int selectedCore;
    private CpuCurveOptimizerMode curveMode;
    private int allCoreCurveValue;
    private int? hardwarePboScalar;
    private bool parkingDraftSpecified;
    private bool pboDraftDirty;
    private bool pboDraftSpecified;
    private bool pboAvailable;
    private int? hardwareAcParking;
    private int? hardwareDcParking;
    private bool useHardwareFallback = true;
    private bool parkingAvailable;

    public AdvancedCpuTuningWorkspaceV2()
    {
        InitializeComponent();
        Unloaded += (_, _) => { manualSmuTargets.Clear(); ++SmuEditVersion; };
        CoreHelpButton.Help = Help(
            "显示电脑启用的物理核心和逻辑线程，帮助确认可并行执行多少任务；这里只查看状态。",
            "保持全部可用核心，由 Windows 调度。",
            "保持当前核心配置；这里不关闭或屏蔽核心。",
            "以处理器和 Windows 实际读回数量为准；本功能没有可填写的数值极限。",
            "核心停泊不等于关闭物理核心；减少核心可能降低并行性能。");
        CoreParkingHelp.Help = Help(
            "设置当前 Windows 计划至少保持多少逻辑处理器活跃；比例高响应更及时，比例低更利于省电，不指定某个核心。",
            "接通电源优先保留当前系统值；内置预设使用 100%，电池使用 17%，仅作软件参考。",
            "保留当前 Windows 值；需节能时逐步降低电池比例，并检查唤醒延迟。",
            "输入范围 0–100%；100% 禁用核心停泊，0% 允许系统尽量停泊，不代表关闭全部核心。",
            "使用预设前必须能读回原值；过高增加待机功耗，过低可能增加响应延迟。");
        PowerBoundaryHelp.Help = Help(
            "限制处理器长时和短时允许消耗的功率；提高可改善持续性能，也会增加热量与噪声。各字段按独立读回和验证结果开放。",
            "优先采用本机厂商当前值；PPT 软件输入 45–120 W，其余功耗项 45–75 W；优先保留当前值。",
            "保留已验证的当前值；需降温时逐步下调，避免同时提高多个功耗项。",
            "PPT 的 120 W 来自本机 V35 原生档读值，是软件输入上限，不是稳定保证；准确恢复不受输入上限截断。",
            "保存是草稿，使用后才写入；过高可能触发温度或供电保护，过低降低持续性能。");
        CurrentBoundaryHelp.Help = Help(
            "限制处理器持续和瞬时可用电流；提高可能减少电流限制降频，也会增加供电压力。本机 VRM 与 TDC 为同一限值，须一致。",
            "保留本机读回的厂商电流值；缺少厂商规格与稳定性验证时不提高。",
            "保持当前值；需降低供电压力时小幅下调并检查性能。软件输入范围 1–200 A。",
            "200 A（200000 mA）仅是软件输入上限；没有通用硬件安全电流，不以界面最大值作为建议。",
            "供电和处理器承受能力因设备而异；过高可能过热或触发保护。");
        TemperatureBoundaryHelp.Help = Help(
            "设置处理器开始温度限制的阈值；调低更容易降温、降噪，调高会延后温度限制。编辑 MP1 不会自动提交 RSMU 或 OEM 温限。",
            "优先保留本机厂商温限；内置办公、游戏、狂飙标准档分别使用 75、85、90°C，仅作软件参考。",
            "保持厂商值，或在性能可接受时逐步降低；软件输入范围 40–100°C。",
            "100°C 是软件输入上限，不是推荐温度或硬件安全保证；实际可写范围以本机能力为准。",
            "提高可能增加温度、噪声和长期热负担；降低可能提前降频。");
        AutoBoostHelp.Help = Help(
            "调整固件允许自动加速的判断尺度，可能延长较高频率的维持时间；不是把实际频率乘以这个数字。",
            "1X 为界面参考起点；已有稳定配置可保持本机当前 Scalar。",
            "保留当前值或从 1X 开始，避免放大加速条件。",
            "软件输入 1–10X；10X 是输入边界，不代表十倍频率或稳定保证。",
            "保存后使用预设并确认才写入；须先读回原值，失败会恢复。增大可能增加温度与功耗。");
        CurveHelp.Help = Help(
            "调整处理器频率对应的电压请求；负偏移可能降低功耗、温度，但过大会崩溃。全核统一调整，逐核只提交已编辑的核心。",
            "优先沿用 BIOS；需要调整时从接近 0 步开始，验证轻载、待机和重负载稳定性。",
            "沿用 BIOS 不额外写入；0 步是一个新目标，不等于恢复此前 BIOS 值。",
            "输入 -50–0 步；-50 只是软件负向边界，步数不等于固定毫伏，不能作为通用稳定值。",
            "使用保存的性能预设后才提交；沿用 BIOS 不撤销已有软件偏移，异常时应恢复已知稳定设置。");
        UpdateCurveMode();
        foreach (var row in SmuLimitRows())
        {
            row.EnableDraftEditing();
            if (ReferenceEquals(row, Mp1Row) || ReferenceEquals(row, RsmuRow))
                row.Maximum = row.LimitValue = 100;
            else if (ReferenceEquals(row, VrmRow) || ReferenceEquals(row, TdcRow) || ReferenceEquals(row, EdcRow))
                row.Minimum = 1000;
            else
            {
                row.Minimum = 45;
                row.Maximum = row.LimitValue = ReferenceEquals(row, PptRow) ? 120 : 75;
                row.RecommendedValue = 55;
            }
        }
        foreach (AdvancedCpuFieldRowV2 row in Rows())
            row.ValueChanged += OnRowValueChanged;
        CoreParkingAcRow.ValueChanged += OnRowValueChanged;
        CoreParkingDcRow.ValueChanged += OnRowValueChanged;
        CoreParkingAcRow.ValueChanged += (_, _) => RefreshCoreParkingStatus();
        CoreParkingDcRow.ValueChanged += (_, _) => RefreshCoreParkingStatus();
        CurveParkingSetup();
    }

    private void CurveParkingSetup()
    {
        PboScalarRow.EnableDraftEditing();
        CoreParkingAcRow.EnableDraftEditing();
        CoreParkingDcRow.EnableDraftEditing();
        PerCoreCurveRow.EnableDraftEditing();
        SetCoreCount(8);
    }

    private static ParameterHelpContent Help(string effect, string recommended, string safe, string extreme, string risk) =>
        new(effect, "由硬件回读；未连接时显示不可用。", recommended, safe, extreme, risk);

    public event EventHandler? CollapseRequested;
    public event EventHandler? Changed;
    private IEnumerable<AdvancedCpuFieldRowV2> SmuLimitRows() =>
        [StapmRow, FastPptRow, SlowPptRow, PptRow, VrmRow, TdcRow, EdcRow, Mp1Row, RsmuRow];

    private bool manualSmuMode;
    private bool canAdoptOc;
    private Func<string, bool> canSubmitSmu = _ => false;
    private readonly Dictionary<AdvancedCpuFieldRowV2, double?> manualSmuTargets = new();
    public long SmuEditVersion { get; private set; }
    public event EventHandler<string>? SmuSubmissionRequested;
    public event EventHandler? OcAdoptionRequested;
    public event EventHandler<int?>? BootProcessorLimitRequested;
    public event EventHandler<CpuCurveOptimizerMode>? CurveModeAutoSwitched;
    public AdvancedCpuFieldRowV2? SmuSubmissionRow(string key) => key switch
    {
        "stapmWatts" => StapmRow, "fastPptWatts" => FastPptRow, "slowPptWatts" => SlowPptRow,
        "vrmCurrentMilliamps" => VrmRow, "rsmuTemperatureC" => RsmuRow, _ => null
    };
    public void SetOcClockUnavailableReason(string? reason)
    {
        OcClockUnavailableReasonText.Text = reason ?? string.Empty;
        OcClockUnavailableReasonText.Visibility = string.IsNullOrEmpty(reason) ? Visibility.Collapsed : Visibility.Visible;
    }

    public void SetSmuSubmissionAvailability(bool manual, Func<string, bool> canSubmit, bool allowOcAdoption = false)
    {
        if (manualSmuMode != manual)
        {
            manualSmuMode = manual;
            manualSmuTargets.Clear(); ++SmuEditVersion;
            OcEnabledSelector.SelectedIndex = -1;
            OcClockInput.Value = double.NaN;
            OcClockOffsetInput.Value = double.NaN;
            OcVoltageInput.Value = double.NaN;
        }
        canSubmitSmu = canSubmit;
        canAdoptOc = allowOcAdoption;
        foreach (var (button, key) in new[] {
            (StapmSubmitButton, "stapmWatts"), (FastPptSubmitButton, "fastPptWatts"),
            (SlowPptSubmitButton, "slowPptWatts"), (VrmSubmitButton, "vrmCurrentMilliamps"),
            (RsmuSubmitButton, "rsmuTemperatureC") })
        {
            button.Visibility = manual ? Visibility.Visible : Visibility.Collapsed;
            button.IsEnabled = true;
            if (manual) SmuSubmissionRow(key)!.IsEnabled = true;
        }
        OcSubmissionPanel.Visibility = manual ? Visibility.Visible : Visibility.Collapsed;
        OcAdoptionButton.IsEnabled = true;
        OcEnabledSelector.IsEnabled = true;
        OcClockInput.IsEnabled = true;
        OcClockOffsetInput.IsEnabled = true;
        OcVoltageInput.IsEnabled = true;
        foreach (var (button, _) in new[] { (OcEnabledSubmitButton, "ocEnabled"),
            (OcClockSubmitButton, "ocClockMhz"), (OcClockOffsetSubmitButton, "ocClockOffsetMhz"), (OcVoltageSubmitButton, "ocVoltageMillivolts") })
            button.IsEnabled = true;
    }

    public double? SmuSubmissionValue(string key) => key switch
    {
        "ocEnabled" => OcEnabledSelector.SelectedIndex is 0 or 1 ? OcEnabledSelector.SelectedIndex : null,
        "ocClockMhz" => double.IsFinite(OcClockInput.Value) ? OcClockInput.Value : null,
        "ocClockOffsetMhz" => double.IsFinite(OcClockOffsetInput.Value) ? OcClockOffsetInput.Value : null,
        "ocVoltageMillivolts" => double.IsFinite(OcVoltageInput.Value) ? OcVoltageInput.Value : null,
        _ => SmuSubmissionRow(key)?.Value
    };

    private void OnOcDraftChanged(object sender, SelectionChangedEventArgs e) => RefreshOcDraft();
    private void OnOcNumberChanged(NumberBox sender, NumberBoxValueChangedEventArgs args) => RefreshOcDraft();
    private void RefreshOcDraft()
    {
        if (!IsLoaded) return;
        ++SmuEditVersion;
        SetSmuSubmissionAvailability(manualSmuMode, canSubmitSmu, canAdoptOc);
    }

    private void OnOcSubmitClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string key })
            SmuSubmissionRequested?.Invoke(this, key);
    }

    private void OnOcAdoptionClick(object sender, RoutedEventArgs e)
    {
        OcAdoptionRequested?.Invoke(this, EventArgs.Empty);
    }
    private void OnSmuSubmitClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string key })
            SmuSubmissionRequested?.Invoke(this, key);
    }

    private void OnBootProcessorApplyClick(object sender, RoutedEventArgs e)
    {
        int? target = double.IsFinite(BootProcessorInput.Value) ? (int)Math.Round(BootProcessorInput.Value) : null;
        BootProcessorLimitRequested?.Invoke(this, target ?? -1);
    }

    private void OnBootProcessorRestoreClick(object sender, RoutedEventArgs e) =>
        BootProcessorLimitRequested?.Invoke(this, null);

    public void SetBootProcessorHardware(int? configuredLimit, int? installedLogicalProcessors)
    {
        int maxLogical = installedLogicalProcessors is > 0 and <= 64 ? installedLogicalProcessors.Value : 16;
        BootProcessorInput.Maximum = maxLogical;
        if (!BootProcessorInput.FocusState.HasFlag(FocusState.Keyboard) && !BootProcessorInput.FocusState.HasFlag(FocusState.Pointer))
            BootProcessorInput.Value = configuredLimit ?? maxLogical;
        BootProcessorStatusText.Text = configuredLimit is int limit
            ? $"已配置下次启动上限：{limit} / {maxLogical} 个逻辑处理器 · 重启电脑后生效"
            : $"当前启动配置：未限制（启用全部 {maxLogical} 个逻辑处理器）";
    }

    public int? DraftPboScalar => PboScalarRow.Value is double value ? (int)Math.Round(value) : null;
    public (int Ac, int Dc)? DraftCoreParking =>
        CoreParkingAcRow.Value is double ac && CoreParkingDcRow.Value is double dc
            ? ((int)Math.Round(ac), (int)Math.Round(dc)) : null;
    public (int Ac, int Dc)? ReadCoreParking(bool preserveLoaded = false) =>
        preserveLoaded && !parkingDraftSpecified ? null : DraftCoreParking;
    public int? LegacyCurveOptimizer => advancedEdited ? null : loadedLegacyAllCore;

    private bool independentTdcAvailable;

    public void SetAvailability(bool available, bool advancedAvailable, bool pboScalarAvailable = false,
        bool pptAvailable = false, bool mp1Available = false, bool tdcAvailable = false, bool edcAvailable = false)
    {
        IsEnabled = true;
        foreach (AdvancedCpuFieldRowV2 row in Rows())
            row.IsEnabled = true;
        PptRow.IsEnabled = true;
        Mp1Row.IsEnabled = true;
        TdcRow.IsEnabled = true;
        EdcRow.IsEnabled = true;
        independentTdcAvailable = tdcAvailable;
        pboAvailable = available && pboScalarAvailable && hardwarePboScalar is not null;
        PboScalarRow.IsEnabled = true;
        RefreshPboStatus();
        parkingAvailable = available && hardwareAcParking is not null && hardwareDcParking is not null;
        CoreParkingAcRow.IsEnabled = true;
        CoreParkingDcRow.IsEnabled = true;
        RefreshCoreParkingStatus();
        PerCoreCurveRow.IsEnabled = true;
        CurveCoreSelector.IsEnabled = true;
        UpdateCurveMode();
        AvailabilityText.Text = available
            ? advancedAvailable || pboAvailable || pptAvailable || mp1Available || tdcAvailable || edcAvailable ? "已连接" : "高级能力按独立项提交"
            : "草稿可编辑 · 硬件待连接";
    }

    public void SetPboHardware(int? scalar)
    {
        hardwarePboScalar = scalar;
        if (useHardwareFallback && !pboDraftDirty && !pboDraftSpecified)
        {
            bool wasSynchronizing = synchronizing;
            synchronizing = true;
            PboScalarRow.SetValue(scalar);
            synchronizing = wasSynchronizing;
        }
        RefreshPboStatus();
    }

    public void SetSmuHardware(Jiaolong.Contracts.Commands.AdvancedCpuTuningPlan? limits)
    {
        StapmRow.SetHardwareValue(limits?.StapmWatts);
        FastPptRow.SetHardwareValue(limits?.FastPptWatts);
        SlowPptRow.SetHardwareValue(limits?.SlowPptWatts);
        PptRow.SetHardwareValue(limits?.PptWatts);
        VrmRow.SetHardwareValue(limits?.VrmCurrentMilliamps);
        TdcRow.SetHardwareValue(limits?.TdcCurrentMilliamps);
        EdcRow.SetHardwareValue(limits?.EdcCurrentMilliamps);
        Mp1Row.SetHardwareValue(limits?.Mp1TemperatureC);
        RsmuRow.SetHardwareValue(limits?.RsmuTemperatureC);
    }

    public void SetCurveHardware(IReadOnlyDictionary<int, int>? values)
    {
        hardwareCurveOptimizer = values;
        CurveHelp.Help = CurveHelp.Help with { CurrentValue =
            values?.TryGetValue(selectedCore, out int current) == true
                ? $"已读回 {values.Count} 核；核心 {selectedCore + 1}：{current} 步。"
                : "硬件偏移未读回。" };
        if (!useHardwareFallback || touched) return;
        bool wasSynchronizing = synchronizing;
        synchronizing = true;
        if (values?.TryGetValue(selectedCore, out int actual) == true)
            PerCoreCurveRow.SetValue(actual);
        synchronizing = wasSynchronizing;
    }

    private void RefreshPboStatus()
    {
        AutoBoostHelp.Help = AutoBoostHelp.Help with
        {
            CurrentValue = hardwarePboScalar is int hardware ? $"硬件 {hardware}×" : "驱动未提供当前值。"
        };
    }

    public void SetCoreParkingHardware(int? ac, int? dc)
    {
        bool hasDraft = hardwareAcParking is not null && hardwareDcParking is not null &&
            DraftCoreParking is { } draft &&
            (draft.Ac != hardwareAcParking || draft.Dc != hardwareDcParking);
        hardwareAcParking = ac;
        hardwareDcParking = dc;
        if (useHardwareFallback && !parkingDraftSpecified && (!hasDraft || ac is null || dc is null))
        {
            CoreParkingAcRow.SetValue(ac);
            CoreParkingDcRow.SetValue(dc);
        }
        RefreshCoreParkingStatus();
    }

    private void RefreshCoreParkingStatus()
    {
        CoreParkingHelp.Help = CoreParkingHelp.Help with
        {
            CurrentValue = hardwareAcParking is int ac && hardwareDcParking is int dc
                ? $"接通电源 {ac}% / 电池 {dc}%" : "Windows 未提供当前停泊比例。"
        };
    }

    public void ApplyDraft(
        AdvancedCpuTuningDraft? draft,
        int? legacyAllCore = null,
        int? coreParkingAc = null,
        int? coreParkingDc = null,
        bool useHardwareFallback = true)
    {
        this.useHardwareFallback = useHardwareFallback;
        foreach (var row in Rows().Concat([CoreParkingAcRow, CoreParkingDcRow])) row.UseHardwareFallback = useHardwareFallback;
        synchronizing = true;
        touched = draft is not null || legacyAllCore.HasValue;
        advancedEdited = false;
        loadedDraft = draft;
        loadedLegacyAllCore = legacyAllCore;
        liveEditedRows.Clear();
        liveEditedCores.Clear();
        liveCurveEdited = false;
        curveModeEdited = false;
        perCoreCurveOptimizer.Clear();

        if (draft?.PerCoreCurveOptimizer is not null)
            foreach (var pair in draft.PerCoreCurveOptimizer) perCoreCurveOptimizer[pair.Key] = pair.Value;

        StapmRow.SetValue(useHardwareFallback && manualSmuMode && manualSmuTargets.TryGetValue(StapmRow, out var stapmTarget) ? stapmTarget : draft?.StapmWatts);
        FastPptRow.SetValue(useHardwareFallback && manualSmuMode && manualSmuTargets.TryGetValue(FastPptRow, out var fastpptTarget) ? fastpptTarget : draft?.FastPptWatts);
        SlowPptRow.SetValue(useHardwareFallback && manualSmuMode && manualSmuTargets.TryGetValue(SlowPptRow, out var slowpptTarget) ? slowpptTarget : draft?.SlowPptWatts);
        PptRow.SetValue(draft?.PptWatts);
        VrmRow.SetValue(useHardwareFallback && manualSmuMode && manualSmuTargets.TryGetValue(VrmRow, out var vrmTarget) ? vrmTarget : draft?.VrmCurrentMilliamps);
        TdcRow.SetValue(draft?.TdcCurrentMilliamps);
        EdcRow.SetValue(draft?.EdcCurrentMilliamps);
        Mp1Row.SetValue(draft?.Mp1TemperatureC);
        RsmuRow.SetValue(useHardwareFallback && manualSmuMode && manualSmuTargets.TryGetValue(RsmuRow, out var rsmuTarget) ? rsmuTarget : draft?.RsmuTemperatureC);
        PboScalarRow.SetValue(draft?.PboScalar ?? (useHardwareFallback ? hardwarePboScalar : null));
        pboDraftDirty = false;
        pboDraftSpecified = draft?.PboScalar is not null;
        parkingDraftSpecified = coreParkingAc is not null && coreParkingDc is not null;
        CoreParkingAcRow.SetValue(coreParkingAc ?? (useHardwareFallback ? hardwareAcParking : null));
        CoreParkingDcRow.SetValue(coreParkingDc ?? (useHardwareFallback ? hardwareDcParking : null));
        curveMode = draft?.ResolveCurveOptimizerMode(legacyAllCore)
            ?? (legacyAllCore.HasValue ? CpuCurveOptimizerMode.AllCore : CpuCurveOptimizerMode.Bios);
        allCoreCurveValue = draft?.CurveOptimizerAll ?? legacyAllCore ?? 0;
        UpdateCurveMode();
        RefreshCoreLabels();
        ApplySelectedCoreValues();
        UnsavedText.Visibility = Visibility.Collapsed;
        synchronizing = false;
    }

    public AdvancedCpuTuningDraft? ReadDraft(bool preserveLoaded = false)
    {
        if (preserveLoaded && !advancedEdited) return loadedDraft;
        if (!touched) return null;
        return new AdvancedCpuTuningDraft
        {
            CurveOptimizerMode = curveMode,
            StapmWatts = StapmRow.Value,
            FastPptWatts = FastPptRow.Value,
            SlowPptWatts = SlowPptRow.Value,
            PptWatts = PptRow.Value,
            VrmCurrentMilliamps = ToInt(VrmRow.Value),
            TdcCurrentMilliamps = ToInt(TdcRow.Value),
            EdcCurrentMilliamps = ToInt(EdcRow.Value),
            Mp1TemperatureC = ToInt(Mp1Row.Value),
            RsmuTemperatureC = ToInt(RsmuRow.Value),
            PboScalar = pboDraftSpecified || pboDraftDirty ? DraftPboScalar : null,
            CurveOptimizerAll = allCoreCurveValue,
            PerCoreCurveOptimizer = perCoreCurveOptimizer.Count == 0 ? null : new Dictionary<int, int>(perCoreCurveOptimizer)
        };
    }

    public bool HasLiveCoreParkingEdit => liveEditedRows.Contains(CoreParkingAcRow) || liveEditedRows.Contains(CoreParkingDcRow);

    public AdvancedCpuTuningDraft? ReadPresetEditDraft() =>
        Jiaolong_ControlCenter.Services.PerformancePresetProjection.AdvancedEditTarget(
            ReadLiveDraft(), curveModeEdited ? curveMode : null);

    public AdvancedCpuTuningDraft? ReadLiveDraft()
    {
        if (!liveCurveEdited && !liveEditedRows.Any(row => !ReferenceEquals(row, CoreParkingAcRow) && !ReferenceEquals(row, CoreParkingDcRow)))
            return null;
        double? Value(AdvancedCpuFieldRowV2 row) => liveEditedRows.Contains(row) ? row.Value : null;
        return new()
        {
            StapmWatts = Value(StapmRow), FastPptWatts = Value(FastPptRow),
            SlowPptWatts = Value(SlowPptRow), PptWatts = Value(PptRow),
            VrmCurrentMilliamps = ToInt(Value(VrmRow)), TdcCurrentMilliamps = ToInt(Value(TdcRow)),
            EdcCurrentMilliamps = ToInt(Value(EdcRow)), Mp1TemperatureC = ToInt(Value(Mp1Row)),
            RsmuTemperatureC = ToInt(Value(RsmuRow)), PboScalar = ToInt(Value(PboScalarRow)),
            CurveOptimizerMode = liveCurveEdited ? curveMode : null,
            CurveOptimizerAll = liveCurveEdited && curveMode == CpuCurveOptimizerMode.AllCore ? allCoreCurveValue : null,
            PerCoreCurveOptimizer = liveCurveEdited && curveMode == CpuCurveOptimizerMode.PerCore && liveEditedCores.Count > 0
                ? liveEditedCores.ToDictionary(core => core, core => perCoreCurveOptimizer[core]) : null
        };
    }

    private IEnumerable<AdvancedCpuFieldRowV2> Rows()
    {
        yield return StapmRow;
        yield return FastPptRow;
        yield return SlowPptRow;
        yield return PptRow;
        yield return VrmRow;
        yield return TdcRow;
        yield return EdcRow;
        yield return Mp1Row;
        yield return RsmuRow;
        yield return PboScalarRow;
        yield return PerCoreCurveRow;
    }

    private void OnRowValueChanged(object? sender, double? value)
    {
        if (synchronizing)
            return;

        ++SmuEditVersion;
        if (manualSmuMode && sender is AdvancedCpuFieldRowV2 smuRow &&
            new[] { StapmRow, FastPptRow, SlowPptRow, VrmRow, RsmuRow }.Contains(smuRow))
        {
            manualSmuTargets[smuRow] = value;
            SetSmuSubmissionAvailability(true, canSubmitSmu, canAdoptOc);
            return;
        }
        if (sender is AdvancedCpuFieldRowV2 editedRow) liveEditedRows.Add(editedRow);
        if (!independentTdcAvailable && (ReferenceEquals(sender, VrmRow) || ReferenceEquals(sender, TdcRow))) liveEditedRows.UnionWith([VrmRow, TdcRow]);
        synchronizing = true;
        if (!independentTdcAvailable && ReferenceEquals(sender, VrmRow)) TdcRow.SetValue(value);
        if (!independentTdcAvailable && ReferenceEquals(sender, TdcRow)) VrmRow.SetValue(value);
        synchronizing = false;
        if (!ReferenceEquals(sender, CoreParkingAcRow) && !ReferenceEquals(sender, CoreParkingDcRow))
            advancedEdited = true;
        if (ReferenceEquals(sender, PboScalarRow))
        {
            pboDraftDirty = true;
            pboDraftSpecified = true;
            touched = true;
            RefreshPboStatus();
        }
        else if (!ReferenceEquals(sender, CoreParkingAcRow) && !ReferenceEquals(sender, CoreParkingDcRow)) touched = true;
        if (ReferenceEquals(sender, CoreParkingAcRow) || ReferenceEquals(sender, CoreParkingDcRow))
            parkingDraftSpecified = true;
        if (ReferenceEquals(sender, PerCoreCurveRow) && value is double curve)
        {
            if (curveMode != CpuCurveOptimizerMode.PerCore)
            {
                curveMode = CpuCurveOptimizerMode.PerCore;
                curveModeEdited = true;
                UpdateCurveMode();
                CurveModeAutoSwitched?.Invoke(this, curveMode);
            }
            perCoreCurveOptimizer[selectedCore] = (int)Math.Round(curve);
            liveCurveEdited = true;
            liveEditedCores.Add(selectedCore);
            bool wasSynchronizing = synchronizing;
            synchronizing = true;
            RefreshCoreLabels();
            synchronizing = wasSynchronizing;
        }
        UnsavedText.Visibility = Visibility.Visible;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void OnCoreSelectionChanged(object sender, SelectionChangedEventArgs args)
    {
        if (synchronizing || sender is not ComboBox selector || selector.SelectedIndex < 0)
            return;
        selectedCore = selector.SelectedIndex;
        synchronizing = true;
        CurveCoreSelector.SelectedIndex = selectedCore;
        ApplySelectedCoreValues();
        synchronizing = false;
    }

    private void ApplySelectedCoreValues()
    {
        int? hardware = hardwareCurveOptimizer?.TryGetValue(selectedCore, out int actual) == true ? actual : null;
        PerCoreCurveRow.SetValue(perCoreCurveOptimizer.TryGetValue(selectedCore, out int curve)
            ? curve : useHardwareFallback ? hardware ?? 0 : null);
    }

    public CpuCurveOptimizerMode CurveMode => curveMode;
    public int AllCoreCurveValue => allCoreCurveValue;
    public IReadOnlyDictionary<int, int> PerCoreCurveValues => new Dictionary<int, int>(perCoreCurveOptimizer);

    public void SetAllCoreCurveOffset(double value, bool userEdited = true)
    {
        if (curveMode != CpuCurveOptimizerMode.AllCore || !double.IsFinite(value)) return;
        allCoreCurveValue = (int)Math.Round(Math.Clamp(value, -50, 30));
        if (!userEdited) return;
        liveCurveEdited = true;
        advancedEdited = true;
        touched = true;
        UnsavedText.Visibility = Visibility.Visible;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void SelectCurveMode(CpuCurveOptimizerMode mode)
    {
        if (!Enum.IsDefined(mode)) return;
        if (curveMode == mode) return;
        curveMode = mode;
        curveModeEdited = true;
        // Choosing an editor never converts old values into a numeric request.
        liveCurveEdited = false;
        liveEditedCores.Clear();
        liveEditedRows.Remove(PerCoreCurveRow);
        UpdateCurveMode();
        advancedEdited = true;
        touched = true;
        UnsavedText.Visibility = Visibility.Visible;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void SetCoreCount(int? count)
    {
        EnabledCoreValueText.Text = count is > 0 ? $"{count} 核" : "--";
        LogicalProcessorValueText.Text = count is > 0 ? $"{count * 2} 线程" : "--";
        int coreCount = count is > 0 and <= 16 ? count.Value : Math.Max(8, CurveCoreSelector.Items.Count);
        if (CurveCoreSelector.Items.Count == coreCount) return;
        bool wasSynchronizing = synchronizing;
        synchronizing = true;
        CurveCoreSelector.Items.Clear();
        for (int core = 0; core < coreCount; core++)
        {
            CurveCoreSelector.Items.Add(string.Empty);
        }
        selectedCore = Math.Clamp(selectedCore, 0, Math.Max(0, coreCount - 1));
        CurveCoreSelector.SelectedIndex = coreCount > 0 ? selectedCore : -1;
        RefreshCoreLabels();
        ApplySelectedCoreValues();
        CurveCoreSelector.IsEnabled = true;
        UpdateCurveMode();
        synchronizing = wasSynchronizing;
    }

    private void RefreshCoreLabels()
    {
        for (int core = 0; core < CurveCoreSelector.Items.Count; core++)
            CurveCoreSelector.Items[core] = perCoreCurveOptimizer.TryGetValue(core, out int value)
                ? $"核心 {core + 1}    {value:+0;-0;0} 步" : $"核心 {core + 1}    未设置";
        CurveCoreSelector.SelectedIndex = CurveCoreSelector.Items.Count > 0 ? selectedCore : -1;
    }

    private void UpdateCurveMode()
    {
        CurveCoreSelector.IsEnabled = true;
        PerCoreCurveRow.IsEnabled = true;
        PerCoreModeHint.Text = curveMode == CpuCurveOptimizerMode.PerCore
            ? "逐核电压频率曲线负偏移（7745HX 平台不支持独立逐核定频）"
            : "调整下方任意核心将自动切为逐核偏移模式";
    }

    private void OnCollapseClick(object sender, RoutedEventArgs e) => CollapseRequested?.Invoke(this, EventArgs.Empty);

    private static int? ToInt(double? value) => value is double actual && double.IsFinite(actual) ? (int)Math.Round(actual) : null;
}
