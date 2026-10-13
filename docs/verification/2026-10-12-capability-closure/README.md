# 本机功能闭合检查 — 2026-10-12

逐项可见控件、字段门禁与实机效果/恢复缺口见 `field-acceptance-ledger.md`。

分支 `codex/read-only-field-clarity-110`，起点 `3b8e0d9`（含 `ed893d1`）。遵循 karpathy-guidelines 最小修复。**未达到正式版全功能标准，未安装/发布下一版；安装版仍为 1.0.109.0。**

## 本轮修复及验证

- 109 IPC 复现：`cpuTuning:smu`、`gpuFrequencyLimit` 总体 Available，字段却不可写；OEM 模式副作用未知却报告 PreservesSelectedMode。
- 服务按字段汇总：高级 SMU 可读时 ReadOnly/advancedProtocolUnsupported；GPU 锁频 Unavailable/gpuClockLimitReadbackUnavailable。OEM 三字段副作用改为 Unknown。独立 Windows/CO/PBO/GPU 偏移能力不受整体降级影响。
- 风扇能力降级但计划不变时，实时策略/固定 RPM/曲线/自动上限统一刷新门禁；离线预设草稿保留编辑能力。GPU 偏移缺读回、错误或范围无交集时禁用实时编辑。
- 本机候选 UI 复现 CPU 全部数值为空且频率/CO 误禁用：PerformanceParameterRowV2 在 Loaded 前缓存值，Loaded 时 SetValue 相等优化跳过首次填充。改为 SetValueCore 刷新缓存。本机重启候选后 UIA 确认频率与 CO 编辑器启用，OEM 三编辑器禁用；截图见 candidate-cpu-fixed.png。
- 6 个新增回归均先失败后通过。最终修复后重新运行完整解决方案：10 组 761 项通过。UiTests 是契约测试，不是实体交互验收。既有 PRI257/PRI263 资源警告保留。
- 候选窗口实际运行并巡检七页；系统仅一个主屏，按约定使用主屏。巡检前后服务 command-journal 字节数不变；未操作模式、硬件滑杆、预设 Use 或自动开关。
- 候选服务分别非提权/提权执行 `--print-home-state`。提权结果：SMU ReadOnly、PBO Available、GPU 锁频 Unavailable、OEM Unknown。未安装目录缺 Blding DLL/驱动文件，因此它报告 fanControl Unavailable；不能据此判安装版风扇失效。未替换运行中的服务。
- 109 空闲基线（19:45，本机单次 20.05 秒，无受控负载）：客户端 CPU 0.297 秒、工作集 254.3 MiB、私有内存 146.5 MiB；服务 CPU 0 秒、工作集 133.6 MiB、私有内存 70.7 MiB。仅作后续同条件对照起点，尚无优化结论。
- 109 服务后续 6 点空闲采样：服务 CPU 计数均 0%、工作集 66.3 MiB、私有字节 75.3 MiB；游戏进程不存在且系统 CPU ≤20%。方法与门槛见 `idle-service-resource-baseline.md`；与上条采样条件/时点不同，不能推断内存优化。
- 109 服务空闲热态遥测 6 点：平衡模式、自适应关闭、AC 供电下 CPU 59–64°C、GPU 50°C、双风扇 2665–2691 RPM；仅服务遥测和转速证据，见 `idle-thermal-telemetry-baseline.md`，不作噪声或优化结论。
- 109 诊断包实机 IPC：7 文件、6 个校验和、暂存 ACL、复制一致性与服务删除通过；客户端关闭时仅 1 条遥测，候选源码补独立每秒留存，未安装复验。见 `diagnostic-export-ipc.md`。
- `tools/Jiaolong.PresetAudit` 只读审计本机四页预设：72 项均可由当前迁移逻辑解析并验证；26 项存储、46 项默认生成，5 项旧 schema 1 升至 2，9 项用户修改值/字段意图/名称/时间均保留；原四文件运行前后 SHA-256 一致。详见 `installed-presets-readonly.json`。这不证明实际保存、应用或硬件恢复。
- 同一工具的 `--simulate-save` 在 C: 临时副本上使用候选 `ControlPresetStore` 逐项保存并重读 72 项，72 项内容/设置意图/名称/时间均保留且修订号递增；原四文件哈希与首次只读审计一致，临时副本已清理。详见 `installed-presets-copy-save.json`。这验证本机数据迁移和写盘路径，不证明服务发布、预设应用或硬件效果。
- 偏好损坏路径核对：`UserPreferencesStore.Update` 对无效 JSON 严格拒绝并保留原文件；GPU/风扇跟随开关及档位记忆现在捕获该异常并提示保存失败，避免异步界面事件异常退出。本机偏好文件只读解析正常（CPU/GPU 跟随开、风扇/灯光跟随关、自适应关），SHA-256 `32508DE8584E3E94428CEEEE5FBEEEBA872FB795A5C5EE03250FE48AA7027A06`。本次全解 763 项通过；未修改安装版偏好或发出硬件命令。
- 跟随偏好已写盘但目录发布失败时，仍将当前请求交给自动策略同步队列；服务重连时保留这类明确待办，启用状态仍以服务读回为准，不使用可能过期的本地开关。隔离用例先复现失败再通过，全解 764 项通过。此项只覆盖客户端逻辑，仍需实际断线/重连验收，且不代表实时预设已应用到硬件。
- 原厂签名 GPU 模块静态核对：原厂核心时钟滑杆使用 `KaronOC.dll` 的 P-state 0 核心/显存**偏移**读写；DLL 仅导出这两个偏移函数。未发现此路径提供绝对锁频、功率或电压及可恢复读回；相应未知控件继续禁用。详见 `gpu-driver-readonly.md`。

## 控件 → 能力 → 原因 → 证据/缺口

|页/控制项|字段/门禁|本机证据与剩余验收|
|---|---|---|
|主页办公/游戏/狂飙|performanceMode；Connected|复用 stable109 软件与实体 Fn 02/00/01、45/55→60/120→82/120W 对照；持续性能仍未验收|
|主页 Wi-Fi/蓝牙/触控板/Fn/背板灯|各 quickSetting 键和当前状态|IPC 可读；触控板/Fn 硬件 false 按锁定位转换为 UI 开启，源码/回归一致；本轮没有操作实体功能|
|CPU AC/DC 频率、Boost、电源计划、停放|各 Windows 字段|早前 AC 最高频率经 109 服务 4700→4600→4700MHz；本轮预检已变 3200MHz，来源未知，未改回。AC 核心停泊 100→99→100%、Boost AC/DC 模式 2/2→0/0→2/2 均经 109 服务和 Windows 独立读回；109 手动归属残留，候选修复仅回归通过。电源计划、DC 停泊现场效果和 Boost 受控负载效果待，见 `windows-cpu-frequency-roundtrip.md`、`cpu-parking-ac-roundtrip.md`、`cpu-boost-roundtrip.md`|
|CPU 温限/SPL/SPPT|temperatureLimitC/splWatts/spptWatts|99°C、45/55W 可读；oemModeSideEffectUnknown，只读；任意写入、副作用和精确恢复缺证据|
|CPU CO/PBO|negativeCurveOptimizer/pboScalar；独立能力|IPC 8核均-30、scalar=1；历史 scalar 1→2→1；CO 编辑器实窗恢复可用；不推定持续稳定性|
|CPU 高级 SMU|advancedCpuTuning|高级值可读但 advancedProtocolUnsupported；RSMU/PPT/温限/VID 等完整独立快照和恢复未具备|
|GPU MUX|muxMode；重启影响确认|IPC Hybrid 可读；本轮未切换/重启|
|GPU 绝对锁频|coreFrequencyLimitMhz|210–3105MHz 是范围，非当前锁定值；驱动 617.14 当前频率 1980MHz、最大 3105MHz，均非锁定范围读回；保持禁用，见 `gpu-driver-readonly.md`|
|GPU 核心/显存偏移、V/F|coreOffsetKhz/memoryOffsetKhz/vfOffsetsKhz|核心偏移已在 109 实机做 0→+10000→0 kHz 短时往返，原厂签名 DLL 独立读数一致，曲线恢复；109 手动所有权残留，候选修复仅通过模拟回归。显存偏移、独立 V/F 曲线、实窗及负载效果待，见 `gpu-core-offset-roundtrip.md`|
|GPU 功率/任意电压|未暴露可写字段|历史提权 NVML 不支持、NVAPI power表空；本机驱动软件请求功率上限 N/A，动态当前上限约 107W 非恢复基线；电压成功码无持久曲线变化；仍未实现，见 `gpu-driver-readonly.md`|
|风扇策略/固定/曲线/自动上限|fanControl；策略条件及上限能力|109 固定 3500 RPM、独立曲线及 Auto 上限 3000/1800 RPM 均有本机 EC/转速与释放证据；未触及上限时 Auto 保持 EC 0/0，触发时双扇降至约 1770 RPM。109 释放即时回包归属未清，候选修复只通过回归；温度插值、联动 UI、上限开关及最终安装版待，见 `fan-fixed-3500-roundtrip.md`、`fan-independent-curves-roundtrip.md`、`fan-auto-ceiling-roundtrip.md`|
|强冷|strongCooling；非空状态|109 服务已从 False→True→False 完成本机 EC 68/68、双扇实际升速、释放与恢复。109 释放归属残留，候选修复仅回归通过；此前状态变化来源及 UI/长期温噪仍待，见 `fan-strong-cooling-roundtrip.md`|
|灯光亮度/颜色/效果/速度/logo|keyboardLighting 与独立状态|IPC Fixed/亮度3/青色；候选亮度/颜色可编辑，固定效果速度禁用符合条件；未做灯光写入/恢复|
|自动策略|连接、恢复完成、独立配置能力|本机自动关闭；只巡检页面，持续负载和游戏退出计时未验收|
|设置/诊断|本地配置；离线导出独立|候选 UI 实窗 Logo 样式与记住窗口尺寸的保存/重启/原配置恢复已验，见 `settings-preferences-ui.md`；109 服务 IPC 包及候选 UI 新建/覆盖导出已验，见 `diagnostic-export-ui.md`。中途失败恢复仅模拟测试；离线完整包、候选服务采样、升级、首次安装、自启仍待|

## 协议检索边界

- GPU 功率 NVML 通用 get/constraints/set/get/restore API 存在，但本机历史探测不支持。
- NVIDIA 提供锁频 set/reset；reset 默认值不能恢复未知既有锁值。运行频率不是锁定范围读回。
- V/F 频率节点可写不能证明绝对电压可写。RyzenAdj Dragon Range 写入候选仅是第三方实现，不是本机任意限值验收。
- [NVML commands](https://docs.nvidia.com/deploy/nvml-api/latest/api/group__nvmlDeviceCommands.html)、[queries](https://docs.nvidia.com/deploy/nvml-api/latest/api/group__nvmlDeviceQueries.html)、[NVIDIA-SMI](https://docs.nvidia.com/deploy/nvidia-smi/index.html)、[RyzenAdj api.c](https://github.com/FlyGoat/RyzenAdj/blob/master/lib/api.c)。历史矩阵位于原开发工作树 tools/capability-probes/b-capability-matrix.json；其中旧 Tctl verified 措辞不能覆盖当前副作用未知结论。
- 本机原厂签名控制中心 0.3.14 静态 IL 核对见 `oem-cpu-protocol-static.md`：方法 23 的 `[4,温限]`、`[2,SPL]`、`[3,SPPT]` 与现有编码一致；原厂只读模式、本地缓存保存限值。XISURA 的 SMU 性能表另能独立读取三项，历史预设模式切换记录可交叉核对；任意单字段写入与完整恢复仍未实测。未执行原厂程序或 WMI 写入，OEM 门禁不变。

## D0–D7 / A、B、C / G1–G10

|项/顺序|源码与测试证据|本机未闭合部分|
|---|---|---|
|D0 / A / G3、G8、G10|109 Fn独立对照；模式协调回归|游戏/持续性能、V38/4060|
|D1 / A / G8、G10|WindowsCpuPowerSnapshotTests：Windows-only不捕获SMU；原厂签名二进制静态核对确认 MI 写入格式及本地缓存；XISURA 的 SMU 表提供预设模式下独立读数|任意单字段写入后的 SMU 读回、模式副作用与恢复，18预设逐项写入/恢复、DC现场、原问题设备|
|D2 / A / G3、G10|HomeServiceRuntimeTests：NoMutation不Diagnose；Unknown仍读回|真实拒绝p95、各驱动失败路径|
|D3 / A/B / G6、G8|GpuPowerQualityTests：590W隔离、合法尖峰保留|4060异常源、持续游戏遥测|
|D4 / B/C / G8、G9|OfficialDependencyProbe/PawnIO/Blding生命周期测试|干净安装授权依赖、现场握手/修复|
|D5 / A/B / G5、G8|ContentDialogCoordinator取消/去重测试|实窗并发失败/关闭压力|
|D6 / B/C / G8、G9|DiagnosticPaths统一；诊断导出/错误字段回归；109 实机 IPC 包/ACL/复制/删除通过；候选独立采样回归|109 仅 1 条遥测；候选安装后 60 秒覆盖/资源开销、设置页实窗导出|
|D7 / B/C / G9|本机已装目标且最近 TSF 激活读回成功；15 秒退避与单次延迟重试定向回归 2/2 通过|目标缺失/激活失败现场、客户端实窗切换；见 `input-method-compatibility.md`|
|G1、G2|默认迁移/保存并发/草稿回归；本机72项只读迁移及C:副本实际保存/重读全通过，9项修改数据保留；托盘退出先flush，失败则取消退出、显示主窗口并报错；隔离目录实测自动保存失败后保留最后草稿、修复路径后flush成功|退出保存失败的实窗验证、输入期间遥测/保存flush、服务发布/应用与硬件效果|
|G3、G4、G5|意图收敛、归属恢复、四页跟随回归；灯光页预览恢复或偏好写盘失败后不再继续发布/应用所请求的跟随状态；四页跟随请求在落盘、发布、应用前核对最新偏好，隔离测试复现旧开启被新关闭取代；GPU/风扇偏好损坏路径会提示失败；发布失败后自动策略同步待办跨重连保留；此前全解764项通过。CPU 实时编辑接管与明确未改值后的跟随恢复见 `cpu-live-ownership.md`；本机客户端编译及针对性测试10/10通过|20次操作、外部接管、四页隐藏/切槽/关闭；连续切换、断线重连发布与灯光失败路径实窗验收；CPU 真实拒绝/回滚后的界面、目录、偏好及自适应暂停语义|
|G6、G7、G8|自适应、风扇、按字段降级回归及本轮修复|实际响应、持续负载、异机兼容|
|G9、G10|安装/诊断/完整fake事务回归；109 服务自动启动与故障恢复配置实机只读核对，当前用户自启关闭，见 `installation-startup-readonly.md`|首次安装、自启开关/登录、重连/故障恢复、升级/回滚、正式实机集成|

**游戏测试暂缓；此前睡眠无法唤醒，未自行重试。** 缺失协议保持禁用。既定全功能标准不变；若最终硬件确实无法支持，必须先向用户说明并共同界定范围，不能自行缩减承诺。

## 接续

1. 优先查明 CPU 任意 OEM 限值的已知协议、副作用与精确恢复；无证据不写。GPU绝对锁频/功率/电压保留同等门槛。
2. 对可用字段补逐项实体效果与恢复，按上述 D/G 清单记录；UI可编辑和单测通过仅为部分证据。
3. 全部达到标准后才正式打包、安装、发布。此次保留精简JSON/UIA/CPU截图和测试摘要；临时脚本、截图、构建产物在验收记录完成后清理。

清理状态：最终测试后 `dotnet clean -c Release` 成功；检查发现 bin/obj 仍有生成文件。自动审批此前拒绝批量删除、本轮又拒绝仅针对已列出的 C: Temp `xisura-*110*` 临时文件及 `tools/Jiaolong.PresetAudit/obj` 删除（均仅返回 blocked by policy）；未绕过审批，残余产物尚存。预设副本模拟首次误用系统默认临时目录 `D:\Workspace\Temp`，在写盘前因非 C: 中止；产生的空目录 `D:\Workspace\Temp\JiaolongPresetAudit-qkp4hbjv.ewt` 经核对为 0 项，删除被自动审批以 blocked by policy 拒绝，未绕过。工具现强制在 C: 创建并清理副本，最新运行 C: 残留 0 项。候选进程已结束；已安装 1.0.109 客户端在 19:36 重新启动，20 秒后仍有响应；服务仍 Running。final-installed-state.json 是重启客户端前快照。独立键盘灯 WMI 读取在当前非提权会话返回拒绝访问，不能据 IPC 状态认定实体读回已验收；用户目前无法观察发光，暂停该项效果测试。

后续只读进程检查：已安装服务仍 Running，客户端进程当时不在运行；当日应用错误事件未检出客户端崩溃，不能推断退出原因。没有自行重启客户端。偏好异常处理修复后的构建产物已执行 `dotnet clean -c Release`；此前审批拒绝的残余目录未再次尝试删除。
