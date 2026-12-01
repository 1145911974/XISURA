# GPU ModeFollow 单点临时预设构造

2026-10-21；当前源码只读审计。未运行程序、硬件、GUI、构建或测试，未改生产／原配置。仅新增本报告；冻结708输入不变；旧 `XisuraGpuFollowLive-20261021` 已注册禁改，新附件仅放 `C:/Users/Administrator/AppData/Local/Temp/XisuraGpuFollowSinglePoint-20261021`。

结论：完整schema2 Payload＋非空显式Settings可可靠表达“Gaming槽1，仅显存−1000kHz”。**准备阶段只写配置，GpuFollowPreset保持false；真实应用必须由当前GPU页开关触发ModeFollow。** 保存／发布不代表硬件应用通过，硬件前值与立即恢复门槛沿用 `2026-10-21-gpu-follow-restore-admission.md`。

已按root追加要求编写新cache的 `Prepare-SingleGpuPreset.ps1`，**没有执行**；仅PowerShell AST静态解析0错误。脚本核九产物／17原件SHA，先复制完整原字节与manifest，再经当前程序集公共Save／Load和偏好Update准备；成功留下配置给root实窗，失败finally只恢复GPU主文件／.bak／偏好，authority仅复制。现有WinUI程序集仅按类型懒加载，不创建App／Window；程序集／运行时依赖不满足即拒绝，不构建或补装。该脚本仍需root独占审阅／执行，静态解析不证明运行成功。

## 准确类型与API

命名空间 `Jiaolong_ControlCenter.Services`：

```csharp
public ControlPresetStore(
    IUserPreferencesPathProvider? paths = null,
    Func<CapabilitySnapshot?>? capabilities = null,
    Func<DeviceSchedulingBaseline?>? baseline = null);
public Task SaveAsync(PagePresetEnvelope preset, CancellationToken cancellationToken);
public Task<PagePresetEnvelope?> LoadAsync(
    ControlPageId page, PresetKey key, CancellationToken cancellationToken);

public UserPreferencesStore(IUserPreferencesPathProvider? paths = null);
public UserPreferences Load();
public UserPreferences Update(Func<UserPreferences, UserPreferences> mutation);
```

命名空间 `Jiaolong.Contracts.Models`：`PresetKey.Create(ControlModeId.Gaming, 1)`；`SettingRequest.Keep`为静态属性，`Set<T>(T value)`为静态泛型方法（本点`Set<int>(-1000)`）；`PagePresetEnvelope`构造参数依次是`int SchemaVersion, ControlPageId Page, PresetKey Key, string DisplayName, JsonElement Payload, DateTimeOffset SavedAtUtc`，另有init属性`FactoryRevision/UserModified/Revision/Settings`。当前没有名为`ControlPresetPayload`的类型，Payload就是JsonElement。

源码：`ControlPresetStore.cs:20,25,61`；`PresetModels.cs:29,47`；`ControlExecutionModels.cs:16`；`UserPreferencesStore.cs:69,82,110`。反射时用上述完整命名空间，不能沿用旧索引的两参store构造器。程序集须来自本次已冻结候选，不能混载旧Contracts。

## 可移入小C# helper的纯构造／验证

以下只构造对象和验证，**自身不写文件或硬件**。root可在实际准备器引用当前ControlCenter及Contracts程序集后使用；本报告没有编译／执行它。

```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Jiaolong.Contracts.Models;

public static class GpuFollowSinglePointPreset
{
    private static readonly string[] Fields = {
        "coreFrequencyLimitMhz", "coreOffsetKhz", "memoryOffsetKhz",
        "vfOffsetsKhz", "voltageBoost", "powerLimit", "muxMode"
    };

    public static PagePresetEnvelope Build()
    {
        var settings = Fields.ToDictionary(
            field => field, _ => SettingRequest.Keep,
            StringComparer.OrdinalIgnoreCase);
        settings["memoryOffsetKhz"] = SettingRequest.Set<int>(-1000);
        return new PagePresetEnvelope(
            PagePresetEnvelope.CurrentSchemaVersion, ControlPageId.Gpu,
            PresetKey.Create(ControlModeId.Gaming, 1),
            "GPU follow single-point -1MHz",
            JsonSerializer.SerializeToElement(new {
                CoreFrequencyLimitMhz = (int?)null,
                ResetCoreFrequencyLimit = false,
                MemoryOffsetKhz = -1000,
                CoreOffsetKhz = (int?)null,
                VfOffsetsKhz = (int[]?)null
            }), DateTimeOffset.UtcNow)
        {
            FactoryRevision = "", UserModified = true,
            Revision = 0, Settings = settings
        };
    }

    public static void Verify(PagePresetEnvelope? preset, bool saved)
    {
        if (preset is null || preset.SchemaVersion != 2 ||
            preset.Page != ControlPageId.Gpu ||
            preset.Key != PresetKey.Create(ControlModeId.Gaming, 1) ||
            !preset.UserModified || preset.FactoryRevision != "" ||
            (saved && preset.Revision <= 0) ||
            !PresetValidation.Validate(preset).IsValid ||
            preset.Settings.Count != Fields.Length)
            throw new InvalidOperationException("Unexpected GPU preset identity/schema");
        foreach (string field in Fields)
        {
            if (!preset.Settings.TryGetValue(field, out var request) ||
                request.Intent != (field == "memoryOffsetKhz"
                    ? SettingIntent.Set : SettingIntent.Keep) ||
                (field == "memoryOffsetKhz"
                    ? request.Value is not { ValueKind: JsonValueKind.Number } value ||
                      !value.TryGetInt32(out int khz) || khz != -1000
                    : request.Value is not null))
                throw new InvalidOperationException("Unexpected GPU field intent: " + field);
        }
        var payload = preset.Payload;
        if (payload.EnumerateObject().Count() != 5 ||
            payload.GetProperty("CoreFrequencyLimitMhz").ValueKind != JsonValueKind.Null ||
            payload.GetProperty("ResetCoreFrequencyLimit").ValueKind != JsonValueKind.False ||
            payload.GetProperty("MemoryOffsetKhz").GetInt32() != -1000 ||
            payload.GetProperty("CoreOffsetKhz").ValueKind != JsonValueKind.Null ||
            payload.GetProperty("VfOffsetsKhz").ValueKind != JsonValueKind.Null)
            throw new InvalidOperationException("Unexpected GPU payload");
    }
}
```

Payload使用与GPU factory／编辑器一致的PascalCase五字段，Settings使用服务字段名camelCase；不要混入重复大小写属性。null是完整页的明确占位，并非删字段；校验允许该GPU三数值／VF为null。显存Payload和Set都为整数−1000，不能写−1或字符串。`ResetCoreFrequencyLimit=false`避免补全／旧推导视为频率复位意图。

**可靠性依据**：`SaveAsync`先Validate，再Complete，输入Settings非空则保留显式意图；存储Revision自动取`max(previous,input)+1`。`LoadAsync`验证后以`resolveFactory:true`调用Complete；`UserModified=true`／空FactoryRevision防止被识别成factory而替换。`Complete`仅在Settings为空时InferSettings（`DefaultControlPresets.cs:165`），编译器跳过Keep／缺省字段（`ControlPlanCompiler.cs:52`）。不能由UI `MergeDraft`、copy-current、ResetAsync或空Settings创建此点。

## root准备调用与偏好

仅在候选尚未启动、无其它配置writer时执行；当前GPU必须已由新鲜独立证据确认是Balanced，对应controller的当前逻辑Gaming。若已有Confirmed执行态，其LogicalMode也须Gaming；不能为了适配此预设切模式。

```csharp
// 调用前先完成下节的原字节快照；以下会写本机配置。
var store = new Jiaolong_ControlCenter.Services.ControlPresetStore();
var key = PresetKey.Create(ControlModeId.Gaming, 1);
var candidate = GpuFollowSinglePointPreset.Build();
GpuFollowSinglePointPreset.Verify(candidate, saved: false);
await store.SaveAsync(candidate, cancellationToken);
var saved = await store.LoadAsync(ControlPageId.Gpu, key, cancellationToken);
GpuFollowSinglePointPreset.Verify(saved, saved: true);

var preferences = new Jiaolong_ControlCenter.Services.UserPreferencesStore();
var before = preferences.Load();
if (before.GpuFollowPreset)
    throw new InvalidOperationException("GPU follow must already be disabled");
var prepared = preferences.Update(current => current with {
    GpuFollowPreset = false,
    GpuPresetSlots = new Dictionary<string, int>(current.GpuPresetSlots) {
        [ControlModeId.Gaming.ToString()] = 1
    }
});
if (prepared.GpuFollowPreset || prepared.GpuPresetSlots["Gaming"] != 1)
    throw new InvalidOperationException("Unexpected GPU follow preference");
```

调用顺序前置再核`before.GpuFollowPreset=false`，避免保存预设后才发现已有follow开启。helper默认store没有实时能力delegate，**文件保存成功不证明当前可写**；实机前必须另核本次`memoryOffsetKhz`的Available／Readable／Writable／VerifiedAtUtc／HardwareEpoch／非uiSuggestion来源及驱动范围，服务最终Compile仍会拒绝不符请求。

默认文件位于`%LOCALAPPDATA%/Jiaolong Control Center/control-presets-gpu.json`，顶层存储键是区分大小写的`Gaming:1`（枚举ToString），不是`gaming:1`。偏好文件是同目录`preferences.json`；其序列化没有Web命名策略，实际属性名`GpuPresetSlots`内键`Gaming`，不要直接拼lowerCamel偏好JSON。使用Update只改该字典的Gaming项、保持其它模式槽位及其它页Follow原值；Normalize可能规范化托盘布局，必须做全配置差异核对。

准备后启动普通当前候选并从GPU实际页面开启Follow；`GpuWorkspaceV2.FollowPreset.cs:46`只改GpuFollowPreset，再调用controller`:344`；controller`:367`走ModeFollow和`applyOnlyPage:Gpu`。`SelectionKeys`:459从`GpuPresetSlots["Gaming"]`取槽1，无该键会退槽2。不得点击“使用预设”、主模式、MUX／路由、数值框来触发此点，也不得直接调用ApplyAsync当真实开关证据。

## 开启前／执行后准入核对

1. 独立前值、127 VF和完整相邻Pstate可恢复，当前显存／核心0、VF127全零；退出额外CO／灯光目标与准确前值相同、无模式／CPU／Fan旧归属或Windows恢复负担；自动化真实Enabled=false。否则停。
2. 启动后发布的GPU `Gaming:1`须与已Load对象一致：schema2、UserModified、空FactoryRevision、同Revision、完整五字段及七Settings。catalog发布可能因revision冲突主动升页Revision，须以**最终成功发布版本**重新绑定，不拿准备器旧Revision冒充。其它Settings都Keep、无Official，唯一可执行命令应为SetGpuMemoryOffset。
3. 开关前模式新鲜仍Balanced／逻辑Gaming，GPU开关false；开启后的请求origin=ModeFollow、唯一GPU页、Follow=true、Key=Gaming/1／最终Revision。服务原生模式证据raw非空、年龄0～1秒；拒绝不可改走PresetUse绕过。页confirmed只包含memoryOffsetKhz，唯一新owner是该字段的ModeFollow及本会话ID；任何mode／CPU／Fan／core／VF新owner即停并恢复。
4. 独立读取−1000后立即同会话正式退出恢复，独立核对GPU原零值／相邻状态及其它原配置状态，完成本会话收尾后才恢复配置原字节。关闭开关本身不恢复显存；本点不得留到下一轮恢复。

## 原配置准确还原

在新cache保存存在标志＋原字节＋SHA：至少`preferences.json`、`control-presets-gpu.json`、`control-presets-gpu.json.bak`，以及root既定其它原配置／journal权威。`ControlPresetStore.WriteAsync:190`用`File.Replace(..., path+".bak")`，会覆盖旧.bak；不能只备份主文件或只备槽1对象。所有已有页文件须先能严格解析且条目有效，否则Load会备份／factory回退，Save会归档坏条目，不能继续。

测试后GUI／配置writer已正式结束，再恢复原文件字节并核原SHA／存在性；原本不存在的、本点新生成文件仅在确认路径／来源后删除，不删原未知附件。**不要用`SaveAsync(originalEnvelope)`恢复原哈希**，它会升Revision并改.bak；`preferences.Save(before)`也会Normalize，不能保证原字节。恢复失败立即停止扩测、保留原件和本会话状态。旧单元cache及已登记证据不可覆写，本报告没有产生临时构建／缓存。
