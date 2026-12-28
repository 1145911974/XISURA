using Jiaolong_ControlCenter.ViewModels;
using Jiaolong_ControlCenter.Controls;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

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
    private bool pboDraftDirty;
    private bool pboDraftSpecified;
    private bool pboAvailable;
    private int? hardwareAcParking;
    private int? hardwareDcParking;
    private bool parkingDraftSpecified;
    private bool useHardwareFallback = true;
    private bool parkingAvailable;
    private bool hasSmuHardwareReadback;

    public AdvancedCpuTuningWorkspaceV2()
    {
        InitializeComponent();
        Unloaded += (_, _) => { manualSmuTargets.Clear(); ++SmuEditVersion; };
        CoreHelpButton.Help = Help(
            "显示电脑启用的物理核心和逻辑线程，可通过启动上限限制开机可用线程数。",
            "日常保持全部可用核心，由 Windows 调度。",
            "修改启动逻辑处理器上限需重启生效；可随时一键恢复全部核心。",
            "范围 1 到本机最大逻辑处理器数；修改仅影响 Windows 启动引导配置。",
            "核心停泊不等于关闭物理核心；减少启动核心会降低多线程峰值性能。");
        CoreParkingHelp.Help = Help(
            "设置当前 Windows 计划至少保持多少逻辑处理器活跃；比例高响应更及时，比例低更利于省电。",
            "接通电源优先保持 100%，电池可使用 17–25%。",
            "需要节电时逐步下调电池比例，如出现卡顿请适当提高。",
            "输入范围 0–100%；100% 禁用核心停泊，0% 允许系统尽量停泊。",
            "过高增加待机功耗，过低可能增加响应延迟。");
        PowerBoundaryHelp.Help = Help(
            "限制处理器长时、中长和短时允许消耗的功率；提高可改善持续性能，也会增加热量与噪声。",
            "PPT 支持滑轨实时调校；STAPM / Fast PPT / Slow PPT 调整后点击右侧「提交」生效。",
            "保留已验证的当前值；需降温时逐步下调，避免同时提高多个功耗项。",
            "PPT 120 W 来自原厂狂飙档实测读值；其余单向项软件输入范围 45–75 W。",
            "原值不可读的单向项无法自动恢复；过高可能触发温度或供电保护。");
        CurrentBoundaryHelp.Help = Help(
            "限制处理器持续和瞬时可用电流；提高可减少电流限制降频，也会增加主板供电负载。",
            "TDC / EDC 支持滑轨实时调校；VRM 电流需点击右侧「提交」生效。",
            "保持当前读回值；需降低供电发热时小幅下调。",
            "200 A（200000 mA）仅为软件输入上限，不代表安全建议值。",
            "VRM 过流保护依赖主板设计与散热条件。");
        TemperatureBoundaryHelp.Help = Help(
            "设置处理器开始温度降频的阈值；调低更容易降温降噪，调高会延后降频。",
            "MP1 支持滑轨实时调校；RSMU 为独立温限，需点击右侧「提交」生效。",
            "保持厂商值，或在噪声/温度敏感时逐步降低；软件范围 40–100°C。",
            "100°C 仅为软件输入上限，不是推荐温度或安全保证。",
            "提高会增加热负担；降低会更早降频。");
        AutoBoostHelp.Help = Help(
            "调整 PBO 自动加速维持尺度（1–10X）；数值越大睿频激进时长越久，不是频率倍率。",
            "日常保持 1X；追求持续高负载可适当微调。",
            "保留当前值或从 1X 起步，避免盲目拉满。",
            "软件输入 1–10X。",
            "增大可能增加温度与功耗。");
        CurveHelp.Help = Help(
            "通过负偏移降低同频率下的请求电压（Curve Optimizer），兼顾低温与高频；全核与逐核模式互斥显示。",
            "优先沿用 BIOS；需要降压时选「全核统一」或「逐核设置」并从接近 0 步开始微调。",
            "沿用 BIOS 不额外写入；0 步是新目标，不等于恢复 BIOS 旧值。",
            "输入 -50–0 步；步数过大可能导致轻载或重负载蓝屏崩溃。",
            "7745HX 平台不支持独立逐核定频，逐核模式仅作用于电压频率曲线负偏移。");
        SetupRows();
        UpdateCurveMode();
    }

    private void SetupRows()
    {
        foreach (var row in SmuLimitRows())
        {
            row.EnableDraftEditing();
            row.ActionClicked += OnRowInlineActionClicked;
            if (ReferenceEquals(row, Mp1Row) || ReferenceEquals(row, RsmuRow))
                row.Maximum = row.LimitValue = 100;
            else if (ReferenceEquals(row, VrmRow) || ReferenceEquals(row, TdcRow) || ReferenceEquals(row, EdcRow))
                row.Minimum = 1000;
            else
            {
                row.Minimum = 45;
                row.Maximum = row.LimitValue = 120;
                row.RecommendedValue = 55;
            }
        }
        foreach (var ocRow in new[] { OcClockInput, OcClockOffsetInput, OcVoltageInput })
        {
            ocRow.EnableDraftEditing();
            ocRow.ActionClicked += OnRowInlineActionClicked;
            ocRow.ValueChanged += (_, _) => RefreshOcDraft();
        }
        BootProcessorRow.EnableDraftEditing();
        BootProcessorRow.ActionClicked += OnRowInlineActionClicked;
        AllCoreCurveRow.EnableDraftEditing();
        AllCoreCurveRow.ValueChanged += OnRowValueChanged;

        foreach (AdvancedCpuFieldRowV2 row in Rows())
            row.ValueChanged += OnRowValueChanged;
        CoreParkingAcRow.ValueChanged += OnRowValueChanged;
        CoreParkingDcRow.ValueChanged += OnRowValueChanged;
        CoreParkingAcRow.ValueChanged += (_, _) => RefreshCoreParkingStatus();
        CoreParkingDcRow.ValueChanged += (_, _) => RefreshCoreParkingStatus();
        PboScalarRow.EnableDraftEditing();
        CoreParkingAcRow.EnableDraftEditing();
        CoreParkingDcRow.EnableDraftEditing();
        PerCoreCurveRow.EnableDraftEditing();
        SetCoreCount(8);
    }

    private static ParameterHelpContent Help(string effect, string recommended, string safe, string extreme, string risk) =>
        new(effect, "由硬件回读；未连接时等待状态同步。", recommended, safe, extreme, risk);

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
    public event EventHandler<int>? AllCoreCurveChanged;

    public AdvancedCpuFieldRowV2? SmuSubmissionRow(string key) => key switch
    {
        "stapmWatts" => StapmRow, "fastPptWatts" => FastPptRow, "slowPptWatts" => SlowPptRow,
        "vrmCurrentMilliamps" => VrmRow, "rsmuTemperatureC" => RsmuRow, _ => null
    };

    public void SetOcClockUnavailableReason(string? reason)
    {
        OcClockUnavailableReasonText.Text = reason ?? string.Empty;
        OcClockUnavailableReasonText.Visibility = OcClockInput.Visibility == Visibility.Visible && !string.IsNullOrEmpty(reason)
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    public void SetSmuSubmissionAvailability(bool manual, Func<string, bool> canSubmit, bool allowOcAdoption = false)
    {
        if (manualSmuMode != manual)
        {
            manualSmuMode = manual;
            manualSmuTargets.Clear(); ++SmuEditVersion;
            synchronizing = true;
            OcEnabledToggle.IsOn = false;
            OcClockInput.SetValue(null);
            OcClockOffsetInput.SetValue(null);
            OcVoltageInput.SetValue(null);
            synchronizing = false;
        }
        canSubmitSmu = canSubmit;
        canAdoptOc = allowOcAdoption;
        foreach (var row in new[] { StapmRow, FastPptRow, SlowPptRow, VrmRow, RsmuRow })
        {
            row.IsEnabled = true;
            row.ShowInlineAction(manual);
        }
        OcSubmissionPanel.Visibility = manual ? Visibility.Visible : Visibility.Collapsed;
        OcAdoptionButton.IsEnabled = true;
        OcEnabledToggle.IsEnabled = true;
        OcEnabledSubmitButton.IsEnabled = true;
        OcClockInput.IsEnabled = true;
        OcClockOffsetInput.IsEnabled = true;
        OcVoltageInput.IsEnabled = true;
        bool showAllOcForPreset = !manual;
        bool ocEnabledWritable = showAllOcForPreset || canSubmit("ocEnabled");
        bool clockWritable = showAllOcForPreset || canSubmit("ocClockMhz");
        bool offsetWritable = showAllOcForPreset || canSubmit("ocClockOffsetMhz");
        bool voltageWritable = showAllOcForPreset || canSubmit("ocVoltageMillivolts");
        bool anyOcFieldWritable = clockWritable || offsetWritable || voltageWritable;
        OcToggleRow.Visibility = showAllOcForPreset || canAdoptOc || (ocEnabledWritable && anyOcFieldWritable)
            ? Visibility.Visible : Visibility.Collapsed;
        OcEnabledToggle.Visibility = OcEnabledSubmitButton.Visibility = ocEnabledWritable ? Visibility.Visible : Visibility.Collapsed;
        OcAdoptionButton.Visibility = canAdoptOc ? Visibility.Visible : Visibility.Collapsed;
        OcClockInput.Visibility = clockWritable ? Visibility.Visible : Visibility.Collapsed;
        if (!clockWritable) OcClockUnavailableReasonText.Visibility = Visibility.Collapsed;
        OcClockOffsetInput.Visibility = offsetWritable ? Visibility.Visible : Visibility.Collapsed;
        OcVoltageInput.Visibility = voltageWritable ? Visibility.Visible : Visibility.Collapsed;
        OcFieldsUnavailableNotice.Visibility = !clockWritable && !offsetWritable && !voltageWritable
            ? Visibility.Visible
            : Visibility.Collapsed;
        OcClockInput.ShowInlineAction(manual);
        OcClockOffsetInput.ShowInlineAction(manual);
        OcVoltageInput.ShowInlineAction(manual);
        OcClockOffsetInput.SetStatusDescription(canSubmit("ocClockOffsetMhz")
            ? "相对基准偏移 · 需点提交"
            : "当前平台暂未开放此项写入");
        OcVoltageInput.SetStatusDescription(canSubmit("ocVoltageMillivolts")
            ? "步长 25 mV · 需点提交"
            : "当前平台暂未开放此项写入");
    }

    public double? SmuSubmissionValue(string key) => key switch
    {
        "ocEnabled" => OcEnabledToggle.IsOn ? 1d : 0d,
        "ocClockMhz" => OcClockInput.Value ?? OcClockInput.DisplayedValue,
        "ocClockOffsetMhz" => OcClockOffsetInput.Value ?? OcClockOffsetInput.DisplayedValue,
        "ocVoltageMillivolts" => OcVoltageInput.Value ?? OcVoltageInput.DisplayedValue,
        _ => SmuSubmissionRow(key) is { } row ? row.Value ?? row.DisplayedValue : null
    };

    private void OnRowInlineActionClicked(object? sender, string actionTag)
    {
        if (actionTag == "bootProcessorApply")
        {
            int? target = BootProcessorRow.Value is double value && double.IsFinite(value)
                ? (int)Math.Round(value)
                : null;
            BootProcessorLimitRequested?.Invoke(this, target ?? -1);
            return;
        }
        SmuSubmissionRequested?.Invoke(this, actionTag);
    }

    private void OnOcToggleChanged(object sender, RoutedEventArgs e) => RefreshOcDraft();
    private void RefreshOcDraft()
    {
        if (!IsLoaded || synchronizing) return;
        ++SmuEditVersion;
        SetSmuSubmissionAvailability(manualSmuMode, canSubmitSmu, canAdoptOc);
    }

    private void OnOcSubmitClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string key })
            SmuSubmissionRequested?.Invoke(this, key);
    }

    private void OnOcAdoptionClick(object sender, RoutedEventArgs e) => OcAdoptionRequested?.Invoke(this, EventArgs.Empty);

    private void OnBootProcessorRestoreClick(object sender, RoutedEventArgs e) =>
        BootProcessorLimitRequested?.Invoke(this, null);

    public void SetBootProcessorHardware(int? configuredLimit, int? installedLogicalProcessors)
    {
        int maxLogical = installedLogicalProcessors is > 0 and <= 64 ? installedLogicalProcessors.Value : 16;
        BootProcessorRow.Maximum = maxLogical;
        BootProcessorRow.LimitValue = maxLogical;
        BootProcessorRow.RecommendedValue = maxLogical;
        BootProcessorRow.SetValue(configuredLimit ?? maxLogical);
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
        bool pptAvailable = false, bool mp1Available = false, bool tdcAvailable = false, bool edcAvailable = false,
        bool hasHardwareState = false, bool editingPreset = false)
    {
        IsEnabled = true;
        foreach (AdvancedCpuFieldRowV2 row in Rows())
            row.IsEnabled = true;
        PptRow.IsEnabled = true;
        Mp1Row.IsEnabled = true;
        TdcRow.IsEnabled = true;
        EdcRow.IsEnabled = true;
        AllCoreCurveRow.IsEnabled = true;
        BootProcessorRow.IsEnabled = true;
        BootProcessorRestoreButton.IsEnabled = true;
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

        bool hardwareConnected = available || hasHardwareState || hasSmuHardwareReadback ||
            hardwarePboScalar is not null || hardwareAcParking is not null;
        AvailabilityText.Text = editingPreset
            ? hardwareConnected ? "正在编辑预设 · 硬件已连接" : "正在编辑预设 · 等待硬件状态"
            : hardwareConnected
                ? advancedAvailable || pboAvailable || pptAvailable || mp1Available || tdcAvailable || edcAvailable
                    ? "硬件已连接 · 实时参数可滑轨调节，标记「提交」项需手动确认"
                    : "硬件已读回 · 高级参数按独立能力提交"
                : "等待硬件状态同步 · 预设草稿可先编辑";
        AvailabilityDot.Fill = (Brush)Application.Current.Resources[hardwareConnected ? "ModeAccentBrush" : "PrototypeSecondaryTextBrush"];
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
        hasSmuHardwareReadback = limits is not null &&
            (limits.PptWatts is not null || limits.TdcCurrentMilliamps is not null ||
             limits.EdcCurrentMilliamps is not null || limits.Mp1TemperatureC is not null);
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
        CurveHelp.Help = CurveHelp.Help with
        {
            CurrentValue = values?.TryGetValue(selectedCore, out int current) == true
                ? $"已读回 {values.Count} 核；核心 {selectedCore + 1}：{current} 步。"
                : "硬件偏移未读回。"
        };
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
        AllCoreCurveRow.SetValue(allCoreCurveValue);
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

        if (ReferenceEquals(sender, AllCoreCurveRow) && value is double allCore)
        {
            if (curveMode != CpuCurveOptimizerMode.AllCore)
            {
                curveMode = CpuCurveOptimizerMode.AllCore;
                curveModeEdited = true;
                UpdateCurveMode();
                CurveModeAutoSwitched?.Invoke(this, curveMode);
            }
            allCoreCurveValue = (int)Math.Round(Math.Clamp(allCore, -50, 0));
            liveCurveEdited = true;
            advancedEdited = true;
            touched = true;
            UnsavedText.Visibility = Visibility.Visible;
            AllCoreCurveChanged?.Invoke(this, allCoreCurveValue);
            Changed?.Invoke(this, EventArgs.Empty);
            return;
        }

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

    private void OnCurveModeButtonClick(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string raw } || !int.TryParse(raw, out int index) || index is < 0 or > 2)
            return;
        var next = (CpuCurveOptimizerMode)index;
        if (curveMode == next) return;
        SelectCurveMode(next);
        CurveModeAutoSwitched?.Invoke(this, next);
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

    public void SetLiveSmuMp1Temperature(double temperatureC)
    {
        if (synchronizing) return;
        double clamped = Math.Clamp(Math.Round(temperatureC), Mp1Row.Minimum, Mp1Row.Maximum);
        synchronizing = true;
        Mp1Row.SetValue(clamped);
        synchronizing = false;
        liveEditedRows.Add(Mp1Row);
        advancedEdited = true;
        touched = true;
        UnsavedText.Visibility = Visibility.Visible;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void SetLiveSmuPptWatts(double watts)
    {
        if (synchronizing) return;
        double clamped = Math.Clamp(Math.Round(watts), PptRow.Minimum, PptRow.Maximum);
        synchronizing = true;
        PptRow.SetValue(clamped);
        synchronizing = false;
        liveEditedRows.Add(PptRow);
        advancedEdited = true;
        touched = true;
        UnsavedText.Visibility = Visibility.Visible;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void SetAllCoreCurveOffset(double value, bool userEdited = true)
    {
        if (!double.IsFinite(value)) return;
        if (curveMode != CpuCurveOptimizerMode.AllCore)
        {
            if (!userEdited) return;
            curveMode = CpuCurveOptimizerMode.AllCore;
            curveModeEdited = true;
            UpdateCurveMode();
            CurveModeAutoSwitched?.Invoke(this, curveMode);
        }
        allCoreCurveValue = (int)Math.Round(Math.Clamp(value, -50, 30));
        bool wasSynchronizing = synchronizing;
        synchronizing = true;
        AllCoreCurveRow.SetValue(allCoreCurveValue);
        synchronizing = wasSynchronizing;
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
            CurveCoreSelector.Items.Add(string.Empty);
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
        AllCoreCurveRow.IsEnabled = true;
        bool isBios = curveMode == CpuCurveOptimizerMode.Bios;
        bool isAllCore = curveMode == CpuCurveOptimizerMode.AllCore;
        bool isPerCore = curveMode == CpuCurveOptimizerMode.PerCore;

        AllCoreCurveRow.Visibility = isAllCore ? Visibility.Visible : Visibility.Collapsed;
        PerCoreCurvePanel.Visibility = isPerCore ? Visibility.Visible : Visibility.Collapsed;
        PerCoreModeHint.Visibility = Visibility.Visible;
        PerCoreModeHint.Text = isBios
            ? "当前沿用 BIOS 默认曲线，不额外写入软件偏移；切换右侧「全核统一」或「逐核设置」可单独展开调节。"
            : isAllCore
                ? "全核统一负偏移（与上方主面板滑轨联动；已隐藏逐核面板避免混淆）。"
                : "逐核电压频率曲线负偏移（7745HX 平台不支持独立逐核定频；已隐藏全核滑轨）。";

        StyleCurveButton(CurveModeBiosButton, isBios);
        StyleCurveButton(CurveModeAllCoreButton, isAllCore);
        StyleCurveButton(CurveModePerCoreButton, isPerCore);
    }

    private static void StyleCurveButton(Button button, bool selected)
    {
        if (Application.Current?.Resources is null) return;
        button.Background = (Brush)Application.Current.Resources[selected ? "ModeSelectionBrush" : "ControlButtonNeutralBrush"];
        button.BorderBrush = (Brush)Application.Current.Resources[selected ? "ModeAccentBrush" : "PrototypeStrokeBrush"];
        button.Foreground = (Brush)Application.Current.Resources[selected ? "PrototypeTextBrush" : "PrototypeSecondaryTextBrush"];
    }

    private void OnCollapseClick(object sender, RoutedEventArgs e) => CollapseRequested?.Invoke(this, EventArgs.Empty);

    private static int? ToInt(double? value) => value is double actual && double.IsFinite(actual) ? (int)Math.Round(actual) : null;
}
