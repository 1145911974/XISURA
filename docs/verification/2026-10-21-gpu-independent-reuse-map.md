# GPU 单页实机验收：旧观察器复用映射

2026-10-21；仅静态定点审阅已登记五个旧脚本。没有执行、修改旧缓存，没有运行硬件、服务、GUI、构建或测试。本文只记录依赖与换绑要求，不是可执行验收脚本，也不证明本次实机通过。

## 路径与身份

以下变量只是文档缩写，不是新接口：

| 缩写 | 精确路径 / 来源 |
| --- | --- |
| `repo` | `C:/Users/Administrator/Documents/ChatGPT/蛟龙/.worktrees/release108` |
| `old` | `C:/Users/Administrator/AppData/Local/Temp/XisuraGpuMemoryUiExit-20261020` |
| 原 authority | `C:/Users/Administrator/AppData/Local/Temp/XisuraGpuJournalHost-20261016/bin/ManualHost/release_win-x64/gpu-recovery-session/20261016-memory-roundtrip` |
| 当前产物清单 | `C:/Users/Administrator/AppData/Local/Temp/XisuraModeFollowGuard-20261021/current-products.csv` |
| 当前构建输入清单 | `C:/Users/Administrator/AppData/Local/Temp/XisuraModeFollowGuard-20261021/final-build-inputs.csv` |
| 当前原件清单 | `C:/Users/Administrator/AppData/Local/Temp/XisuraModeFollowGuard-20261021/originals-before.csv` |
| 本次独立缓存 | `C:/Users/Administrator/AppData/Local/Temp/XisuraGpuFollowLive-20261021` |

当前三份清单、authority 路径、9 个产物 / 705 个输入 / 17 个原件计数来自 root 鲜读通报，本分支未独立打开；上一最新 session 前缀 `378fb1ca` 已 Completed。该前缀不能当完整身份绑定。本轮必须从当前原 authority 鲜读完整 session、设备、路径、哈希与进程身份，不能复用旧 session ID。

## 五个旧文件的依赖与可复用部分

| 旧文件 / 行 | 复用内容 | 精确依赖、边界 |
| --- | --- | --- |
| `old/Gpu-Functions.ps1:1` | 无顶层执行可复用保证 | 顶层 dot-source `old/Co-Functions.ps1`；本分支未审其副作用，不能整份执行来取得 getter。 |
| `old/Gpu-Functions.ps1:3-12` | `Read-Gpu` 的独立读回顺序 | 从已加载 `Jiaolong.Service.Home.WindowsHomeHardwareProvider` 程序集反射 `Jiaolong.Service.Home.NvapiVfInterop`，实例参数为 `Func<bool>{false}`、`Func<bool>{true}`；`OpenSingleGpu()` → `ReadPstate0MemoryOffset(handle)` → `ReadGraphicsDeltaRange(handle)` → `ReadDeltas(handle, mask, 127)`，finally `Dispose()`。本分支不推断两个构造参数的语义。 |
| `old/Gpu-Functions.ps1:14-16` | `Read-Oem` 交叉读回 | 调用 `repo/tools/Read-OemGpuPstate.ps1`，检查退出码并解析 JSON。旧调用使用绝对 worktree 路径；工具内容与产物身份仍需 root 鲜读绑定。 |
| `old/Gpu-Functions.ps1:18-28` | UI 选择器思路 | 依赖 `$window`、`Find-Ui`、`Nav.Gpu` 与标签右侧唯一启用 Edit；几何容差 24 像素。`Set-GpuEdit` 会写 UI，并把焦点移到导航提交，绝非只读观察。 |
| `old/Gpu-Functions.ps1:30-42` | 已有产品公共退出入口 | `Invoke-GuiExit` 找消息窗口 `Static / 蛟龙控制中心托盘回调`，核对 owner PID，再发托盘右键消息并通过 UIA Invoke `退出`；依赖 `$clientProcess`、`$pidCondition`，正常等待客户端退出 15 秒。 |
| `old/Gpu-Functions.ps1:45-50` | authority JSON 的有限重试 | `Read-AuthorityJson` 最多 700 ms，仅重试 `IOException`；JSON 格式错误不在重试范围。不能把读取失败解释为空 authority。 |
| `old/Test-GpuMemoryExit.ps1:4-13` | 单步试前门禁 | 另 dot-source `old/Ui-Functions.ps1`；读取 `old/host-process.json` 的 `JournalRoot`，核验 Active session 与客户端 PID、authority idle、GPU/OEM 原值和目标范围。其余 Co/UI 初始化依赖本分支未审。 |
| `old/Test-GpuMemoryExit.ps1:17-39` | UI 写入后的双 getter 与恢复闭环 | 原步骤是 UI 显存 `-1 MHz`，authority `gpu.memoryOffsetKhz = -1000` 且 confirmed，再独立 GPU/OEM 读回；产品正常退出后再次双读，并核验会话 / recovery / journal。仅可复用顺序，不能把旧数值当本次授权目标。 |
| `old/Start-Host.ps1:5-30` | 启动前身份与零副作用门禁 | 原配置及 journal 哈希、无既有 `\\.\pipe\Jiaolong.ControlCenter.v1`、automation idle、禁用启动 / 唤醒 / follow 写入、probe 输入与产物哈希、exit override 不存在；从 manifest 选 `Jiaolong.Service.exe`，绑定原 `JournalRoot` 和独占 `host.stop`。此文件会 capture 并启动服务，绝非只读。 |
| `old/Capture-After.ps1:8-35` | 退出后边界核验 | 先确认 pipe 消失、原 host 已退出，再核验原 authority idle、Completed 会话及对应 recovery `gpuRecoveryReady` / Verified；校验配置、probe 输入和捕获前后 authority 哈希，比较非 GPU 控制与电源方案。读回过程不能修改 authority。 |
| `old/Prepare.ps1:4-21` | 原件留存与输入清单思路 | 复制配置 / journal 并生成清单，但会创建目录、复制文件、生成 manifest 并运行 preflight；不能当只读 probe 运行。 |

`Read-Gpu` 采集 `CoreKhz`、`MemoryKhz`、`VoltageDeltaUv`、核心 / 显存允许范围与全部 127 个 VF delta。它独立于 UI 和 journal 的声明，但复用了服务程序集中的 NVAPI 实现；不能声称为完全独立实现。`Read-Oem` 的 `coreRaw` / `memoryRaw` 是第二读回证据。VF 数量 127 与单 GPU 条件必须按当前设备确认，不能用旧常量掩盖设备变化。

## 必须换绑，不能照抄

1. **原 authority 和进程身份。** 旧 `Prepare.ps1:4` 依赖 `C:/Users/Administrator/AppData/Local/Temp/XisuraGpuUiExit-20261020/confirmation-final/final-boundary.json`；旧 `Prepare.ps1:10` 与 `Start-Host.ps1:10` 固定 session `6ca05821-06cb-44a8-8125-08c6d1064908`。本轮绑定上表当前 authority、完整鲜读 session、设备 key、已存在的 owner 字段及真实 journal 内容，不新建空 authority、不覆盖 pending。旧 idle 门禁深度不同，应同时检查 unresolved、current.fields、nativeModeOwnerClientSessionId、windowsScopeSessionId 与 session/recovery 一致性。
2. **当前源码对应产物。** 旧 `Prepare.ps1:15-17` 从 `C:/Users/Administrator/AppData/Local/Temp/XisuraLifecycle-20261020/build.json` 重算产品 SHA256；重算旧二进制哈希不能证明产物包含当前源码。旧 `sources.csv` 只涵盖 `PerformanceLiveEdit.cs`、`PerformanceCommandFactory.cs`、`PerformanceWorkspaceV2.xaml.cs`、`AdvancedCpuTuningWorkspaceV2.xaml.cs`、`PerformanceLiveEditTests.cs`，不能证明当前 GPU 单页与跟随逻辑。改绑上表当前构建输入 / 产物清单，确认当前 GPU producer、NVAPI getter、恢复入口均来自本次候选；不在旧缓存修改或伪造清单。
3. **程序集与只读 probe。** `Read-Gpu` 依赖进程已经加载的程序集，不会因路径同名自动切换到新版本；需要新观察进程和当前产品精确身份。旧 `Start-Host.ps1:16` / `Capture-After.ps1:19` 写死 `repo/tools/Xisura.ReadOnlyHost/bin/Debug/net10.0-windows10.0.26100.0/win-x64/Xisura.ReadOnlyHost.exe`。当前清单是否包含此精确产物由 root 核实；不能按旧 Debug 路径猜测。旧 probe 输入来自 `C:/Users/Administrator/AppData/Local/Temp/XisuraCoLifecycle-20261020/probe-inputs.csv`，须用本轮当前输入绑定。
4. **方案、配置、退出目标。** 旧 scheme 来源是 `C:/Users/Administrator/AppData/Local/Temp/XisuraStage4-20261019-1902/capture-process.json` 的 `Schemes`；旧 automation 路径 `C:/ProgramData/JiaolongControlCenter/adaptive-automation.json`；旧 exit override 路径 `C:/Users/Administrator/AppData/Local/Jiaolong Control Center/exit-defaults/<deviceKey>.json`。必须鲜读本次方案与有效配置。旧要求八核 CO 全为 `-50`、GPU 全零，仅是旧安全边界，绝非设置这些值的授权。
5. **日志与原件归属。** 新观察证据只写本轮缓存；原 authority 的 `control-execution.json`、`client-control-session.json`、`client-session-recovery.json` 仅由原产品生命周期维护。`host-process.json` 应绑定 HostPid、HostBirth、HostPath、HostHash、JournalRoot、StopFile，并补充当前客户端完整身份；旧退出前只核验 host Path + birth，不能把仅 PID 匹配当可靠归属。保留原件清单与鲜读哈希，不能复制旧 `before.json` 冒充本轮基线。

## 正常恢复与退出顺序

本次已审到的公共恢复入口只有产品托盘 `退出`。五个脚本没有展示额外公共 restore RPC；不能以临时 NVAPI / OEM 写入或新 fake 接口替代产品恢复。具体恢复实现与实际目标由 root 的当前源码审查裁定。

1. 同一真实设备、当前候选身份、原 authority idle / session、真实 GPU Pstate / VF / voltage 与 OEM 读回、有效退出目标全部确认后，才可进入一个已授权的 UI 单步。试前值不明、范围不明、目标无法精确恢复即停。
2. UI producer 提交后，观察 authority confirmed 和双 getter 实值。旧脚本等待上限 8 秒；到期不能只因循环结束便视为确认。目标读回后立即产品正常退出；旧 `Test-GpuMemoryExit.ps1:25-26` 特别把退出放在落证据 / 截图之前，避免延长硬件改动时间。
3. 客户端正常退出后立即双 getter 验证恢复；同时核验 voltage、每个 VF delta、Pstate 与 OEM 实值，匹配本轮鲜读且预先确认的恢复目标。再检查同一完整 session 已 Completed、recovery sessionId 对齐、gpuRecoveryReady、所有应有恢复步骤 Verified、authority 无 unresolved / fields / mode owner。空 steps 全部满足的布尔结果不能替代步骤覆盖。
4. 保存本轮目标 / 恢复双读、时间、客户端身份和原 authority 三份只读证据副本；确认恢复完整后核验 host 真实路径、birth、产品哈希与 StopFile 归属，再使用该候选已有 stop marker 正常停 host。旧 `Test-GpuMemoryExit.ps1:40-43` 展示此顺序，不能提前终止 host 或强杀客户端。
5. 等 host 与 pipe 均消失，使用当前绑定的只读 probe 捕获后状态；校验配置 / 原件未变、捕获未改 journal、非 GPU 边界和本轮方案一致。旧 capture 把 `fanEcControl == null` 记为 `FanEcUnknown`，这不是 EC 恢复证据，也不授权未知 EC 或模式切换。

若失败，只保留原 pending 与现存恢复通路并停后续动作；不清 journal、不伪造 Completed、不靠杀进程“通过”。旧 finally 仅再次正常退出；`Test-GpuMemoryExit.ps1:50` 的恢复判定漏了 voltage，`Capture-After.ps1:33` 又硬编码 127 个零 VF；两处都不能成为本轮精确恢复标准。

## 本轮应留的最小证据

复用文件含义而非旧内容：试前 / 目标 / 恢复的 GPU + OEM JSON；完整 session 与产品 / 输入 / 原件清单；原 authority 三文件的退出前后副本；host/client 真实身份、停止记录；capture 前后与其 journal 哈希；每单元结果及必要失败原因。旧命名 `memory-exit-*`、`host.stdout.log`、`host.stderr.log`、`capture-before.log`、`capture-after-<Round>.log` 可作定位参考，不能覆盖旧文件或把旧结果计入本轮。
