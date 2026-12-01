# GPU 跟随显存单点：正式退出边界

2026-10-21；仅当前源码／旧脚本只读审计，未执行脚本、产品、硬件、GUI、构建或测试。新增本文件；不改旧缓存。新单元缓存为 `C:/Users/Administrator/AppData/Local/Temp/XisuraGpuFollowSinglePoint-20261021`。本审计不提供该单元的新鲜硬件前值或实机通过证明。

## 结论与停止条件

**正式 End 不只检查 GPU。** `BuildExitPlan` 会加入可读 CO 基线与灯光整计划，并为可读 GPU core／VF／memory 建立官方零目标。只有当前真实 session 的基线／配置／归属满足下表，当前模式显存 −1 MHz 单点才有精确恢复准入；启动前“GPU 三项为零／CO −50／默认文件不存在”三个条件本身不足。

发现任何不符即停止写测试：旧未决／非本会话归属、实际 session `ExitDefaults` 非空、CO 基线非准确逐核 −50、GPU 非零官方退出目标、Lighting 不一致或 preview、Mode／Fan／Windows 归属、预设除 memory 外含 Set／Official、voltage 不可核对或改变。不能通过改写 authority、换空 journal、把未知值填零或调用旁路 setter 解围。

`powerLimit` 与当前 clock limit 没有本报告可用的独立当前状态／精确退出合同；必须保持 Keep、无归属、无对应 setter，继续列为未知。若验收要求证明它们的硬件状态已精确恢复，或本次触及这两项，**本单点不得开始**；“无对应代码写入”不能升级成“全 GPU 精确恢复”。

## 当前正式退出的实际范围

源码均在 `src/Jiaolong.Service/Home/`，下述行号为读取时位置。

| 范围 | `HomeServiceRuntime.ClientSession.Exit.cs` | 本次必须满足 |
| --- | --- | --- |
| Mode | `:180-181` 仅当前 session 的 `lastSubmittedModeClientSessionId` 才生成模式恢复步。 | 本轮只走 ModeFollow，无本 session native mode owner；预期计划无 `mode`。前／目标／后读回均同一原生模式，不切模式来触发 producer。 |
| CPU | `:182-198` 按性能归属／模式归属生成恢复；`:200-202` 即使没有性能归属，也加入可读 CO 原逐核基线。 | Active session baseline 的完整8核及键集合均准确 −50；无其它 performance owner、无 Windows scope。不能仅看 UI “全核 −50”。 |
| CO 默认覆盖 | `:203-208` 若 `session.ExitDefaults.CurveOptimizerAll` 有值，覆盖原逐核退出目标。 | 设备文件不存在还不够，实际 Active session `exitDefaults` 必须为 null；计划 CO `TargetDetails` 等于本次逐核基线。无 override 时目标为原 −50，不是0。 |
| GPU | `:210-214` 对可读 coreOffset／VF127／memoryOffset 加官方零目标，不要求该字段本次有 owner。 | 新鲜 core=0、memory=0、127个VF delta全0，错误为空、同一适配器；目标仅 memory=−1000 kHz，其余仍原值。计划 core/VF只核验，memory实际恢复0。 |
| Lighting | `:216-222` baseline KeyboardLighting 可读就加整计划恢复。`:439-443` 目标匹配还要求 preview 未激活。 | baseline 的 effect／brightness／hex／speed／logo及规范化整计划与当前一致，preview=false；无本轮 lighting owner，不导航触发预览。当前已匹配则跳过 setter。 |
| Fan | `:224-230` 仅本 session fan owner／字段归属才生成 Auto 释放步，并恢复 baseline strongCooling。 | 无 fanOwnerClientSessionId、无 fan 字段／恢复记录；本轮不应生成 fan 步，更不能以 Auto 作为未知风扇原值。 |

执行阶段先读当前基线。`:272-281` 已等于目标即 Verified、无命令派发；`:283-284` 不匹配 expected／target 则 Conflict，不强写。因此 CO／Lighting 通常只核验，但漂移会阻断完成；不能声称退出永不涉及 CPU／Lighting。客户端正式托盘退出还会先释放活动 turboBranch，故本轮还须 **turbo branch 不活动**。

显存事务 `WindowsHomeHardwareProvider.GpuVf.cs:397-440` 检查单 GPU、127节点、expected／范围，并持久化恢复镜像；P0 写可令驱动重建 VF，产品必要时重写原 VF，再比较完整 Pstate 与 VF。`expectedState` 仅改 memory，包含原 `CoreVoltageDeltaUv` 的其它 Pstate 字段必须一致。因此不能把“仅显存意图”解释为“绝不发生 VF 写入”。

## 必须绑定与保全的配置路径

路径使用当前普通客户端身份展开；不能复用旧脚本的文件清单／设备键。原字节、哈希及“不存在”状态在本轮缓存独立保存；`.bak`、既有损坏归档及未知原件不删除／重建。

| 路径 | 必查内容 |
| --- | --- |
| `C:/Users/Administrator/AppData/Local/Jiaolong Control Center/preferences.json` | 全量原字节；Performance／Fan／Lighting Follow=false，GpuFollow初始false；AdaptiveModeEnabled=false；LightingRestoreAtStartup／AfterWake=false；CustomBaseModes及所有槽位保留。显存单点只临时选择当前模式GPU槽、打开GPU follow一次，确认目标后立即关闭，再正式退出。结束恢复原偏好字节。 |
| 同目录 `control-presets-{gpu,performance,fan,lighting}.json` 及现有 `.bak` | 原字节／哈希；GPU使用本次当前逻辑模式槽和新修订，不把性能页槽当GPU槽。仅隔离的本次GPU entry可变，其余保留；结束恢复原字节。schema2／UserModified=true、完整合法Payload、非空Settings：memoryOffsetKhz=Set(−1000)，coreFrequencyLimitMhz／coreOffsetKhz／vfOffsetsKhz／voltageBoost／powerLimit／muxMode全部Keep，不能靠Payload推断Settings。 |
| 同目录 `last-applied-controls.json` | 保存原字节；当前恢复任务已 settled，禁用启动模式／灯光动作。不能让旧恢复 command 在本轮后台写入。 |
| 同目录 `exit-defaults/<实际DeviceKey大写>.json` | `ExitDeviceDefaultsStore.cs:46-60` 按真实设备键加载，缺文件返回null；不得创建 override。进程实际传给 Configure 的 defaults及Active session中持久化值也必须null。 |
| 同目录 `device-baselines/<实际fingerprint>.json` | 保全已有原件／哈希和原不存在状态；不要把旧设备／旧均衡基线当当前硬件读回。 |
| `C:/ProgramData/JiaolongControlCenter/adaptive-automation.json` 及现有 `.1/.2/.3.bak` | configuration.enabled=false、recovery=null，无活动自动操作；配置／预设／lighting follow不得产生额外写入。只换候选journal目录不隔离此文件。 |
| `C:/ProgramData/JiaolongControlCenter/control-execution.json` 及现有备份 | 全局旧authority保持原哈希；候选只能使用明确绑定的原候选authority，不能混读／覆盖全局文件。 |
| 实际 `JournalRoot` 内 `control-execution.json`、`client-control-session.json`、`client-session-recovery.json` | 由当前产品生命周期独占维护。另查现有 `client-windows-<sessionId:N>.json`、GPU／Fan恢复记录及 `completed-client-sessions/<sessionId:N>.json`；不删除旧pending、不手改状态。 |

`Program.cs:43` 只把候选 root交给 ControlExecutionJournal；AdaptiveAutomationStateStore 使用全局 MachinePaths（`AdaptiveAutomationBridge.cs:292-296`）。`Program.cs:69-72` 真正注册自动化、原生灯光跟随、客户端恢复 worker，不是只读host。必须核全局配置和已有恢复状态，而非因使用新cache就假定无后台写入。

## authority／字段硬检查

**启动前及开始写前各检查一次：**

1. 当前源码／全部产品／probe精确路径与SHA匹配本轮manifest；无既有冲突pipe／客户端／host。HostPath／hash／birth／PID、ClientPath／hash／birth／PID、owner SID／OS session、DeviceKey／完整HardwareIdentity、ServiceSessionId／hardware epoch／boot与power continuity均绑定实际值，不用旧session前缀。
2. 原authority可解析且无unresolved、current.fields、nativeModeOwnerClientSessionId、fanOwnerClientSessionId、windowsScopeSessionId；GPU/Fan/NativeMode pending／recovery为空或已有可验证Completed状态。不得将JSON读取失败当空。
3. 新真实client session为Active且绑定该client进程；service session／epoch／设备身份一致；session Baseline与本次新鲜CPU/GPU/Lighting/强冷/电源方案等读回一致、exitDefaults=null。不得复制旧 `before.json` 作为本次baseline。
4. GPU独立Pstate+VF127读回与OEM coreRaw／memoryRaw一致；CoreVoltageDeltaUv新鲜准确，另保全VoltageBoostPercent及错误状态（voltage boost与core voltage delta不是同一字段）。memory范围允许−1000 kHz。锁频滑杆范围／SubmittedMhz、功率默认值／SubmittedWatts不是独立当前clock／power状态，不填0。三者Settings全部Keep且authority无对应owner。

**写后、关闭follow、立即退出：**

- 确认本次请求确为绑定真实client session的ModeFollow、当前native模式、仅Gpu一页、正确GPU key／revision；唯一本次新归属为 `gpu.memoryOffsetKhz`，origin=ModeFollow、expected=0、lastWritten=−1000、Confirmed。没有 mode／performance／fan／lighting／voltage／power／clock owner、其它未决或自动操作。
- 独立Pstate／OEM确证memory−1000，core／CoreVoltageDeltaUv／VF127及其它已可读相邻状态不变。超时或读回不符不宣布应用成功；不因证据截图延长改动时间。
- 关闭GPU follow只发布配置／取消观察，不恢复已写显存；不得把开关关闭当恢复证据。随后走本产品正式托盘End，先封入口／排空，保留本session原operation／父子恢复证据。
- 原session Completed；recovery sessionId、DeviceKey／identity／epoch一致，gpuRecoveryReady=true，恢复step覆盖本轮应有键且全部Verified。预期GPU core/VF/memory、可读CO／Lighting核验；不接受空steps的 `All(Verified)` 代替覆盖。无mode/fan额外步、无残余owner／unresolved／Windows scope。
- 立即独立双读 memory=0、core=0、VF127全0、CoreVoltageDeltaUv及已可读voltage boost保持本轮原值；CPU八核CO−50／原模式／电源方案／强冷／Lighting整计划均保持。保全clock／power未知边界，不把journal声明当硬件getter。然后核对真实host身份，使用本轮独占stop marker正常停host，原配置字节／未涉及authority哈希不变。

## 旧脚本可复用与必须补齐

`XisuraGpuMemoryUiExit-20261020/Start-Host.ps1:5-30` 有原件哈希、pipe互斥、自动化idle、启动动作禁用、鲜读GPU零／CO−50、exit-defaults不存在和候选身份门控。必须替换固定旧session、旧manifest／probe／scheme／stop路径，并补Active session基线与实际defaults、mode/fan/windows owner、Lighting/preview、turbo branch检查。

`Test-GpuMemoryExit.ps1:4-42` 有真实UI memory−1、authority确认、双路GPU/OEM、先正式退出再落证据、恢复与session检查。但这是直接实时编辑路径，本轮须改为完整隔离预设+跟随开关producer；旧循环超时不能当成功。旧 `Read-Gpu` 仅输出core／memory／CoreVoltageDeltaUv／允许范围／VF，不覆盖power limit或当前clock锁状态。不能扩大旧脚本的独立证明范围。

当前审计未证明上述本次硬门已全部满足；root完成并留存后才能解除暂停。任一新鲜前值／精确退出合同不满足，停止单点而保留原状态和证据。
