# XISURA可用正式版优先：新对话交接与执行计划

日期：2026-10-26。用户已明确采纳DeepSeek优先交付可用版本的方向；本轮只编写目标/交接，未开始软件修改、构建或硬件测试。

> 新对话执行者：采用已有 `subagent-driven-development` 或 `executing-plans` 技能逐项执行，使用Karpathy指南。先读本文件、`docs/progress/USABLE-RELEASE-GOAL.md`、`docs/progress/STATE.md`；历史资料按具体问题检索，不全量读入。

**Goal：** 先按推荐收敛支持范围，产出真实可使用的正式构建；交付后再补高级功能和深入优化。原71项不再全部作为首版前置门。

**Architecture：** 复用现有WinUI前端、服务会话/恢复和硬件provider。只修复已证阻断和首版所需接线，不新增并行恢复框架；支持分级在UI和矩阵保持一致。

**Tech Stack：** C#/.NET10、WinUI3/WindowsAppSDK、WiX、MSTest；Windows本机V35。

## 1. 可直接发到新对话的启动文案

```text
请读取：
C:/Users/Administrator/Documents/ChatGPT/蛟龙/.worktrees/release108/docs/progress/USABLE-RELEASE-GOAL.md
C:/Users/Administrator/Documents/ChatGPT/蛟龙/.worktrees/release108/docs/progress/STATE.md
C:/Users/Administrator/Documents/ChatGPT/蛟龙/.worktrees/release108/docs/handoffs/2026-10-26-usable-release-handoff.md

将USABLE-RELEASE-GOAL.md的目标设为新对话目标，按其中R0→R4执行。
我已决定先按DeepSeek推荐产出一版可使用的正式版本，再补齐高级功能并深入优化；不再等原71项全部闭合才形成首版。采用明确支持等级和本期功能降级，不重复询问是否同意这条路线。
使用andrej-karpathy-skills:karpathy-guidelines；并行分派独立任务，主对话同时推进核心问题，硬件和构建统一调度。
从复现失败测试、核候选及真实调用路径开始，随后修阻断、收敛范围、构建并实际运行首版。不要只输出计划或反复无进展审计。每个数值测试立即恢复准确试前值；禁测项目保持。正式构建允许，实际安装和对外发布仍等我验收。
```

## 2. 已批准的改变与未改变部分

- 用户最新要求优先于旧全功能交付计划和本工作树AGENTS中的旧阶段顺序。首版范围可按DeepSeek D1～D5收敛；延期项记“不支持/只读/后续”，不算原功能已实现。
- 首版允许可靠配置写入/读回/恢复达到B级，不强求所有字段独立效果遥测；不允许无可靠语义或读回的字段借标签开放。
- 风扇优先EC自动/固件交还；未证高级控制暂不交付。锁频/任意电压未证则隐藏写入，功率只读。保留已过常用CPU/GPU/灯光等功能。
- 状态改为单一STATE，根因归并、风险分层、时间盒、代理按文件分工；不再逐点写长报告或无变化反复核SHA。
- 立即准确恢复、未知归属不覆盖、禁测、未验收不安装发布不变。恢复不确定时停止涉及硬件的后续测试，优先收尾；无关离线修复可继续。

## 3. 位置与最近事实

| 项 | 内容 |
|---|---|
| 工作树/分支 | `C:/Users/Administrator/Documents/ChatGPT/蛟龙/.worktrees/release108`；`codex/read-only-field-clarity-110` |
| 机器 | MRID6-23／Ryzen7745HX／RTX4070 Laptop／V35、EC0.35 |
| 当前执行状态 | 本轮仅交接；旧工具目标此前paused且无法通过状态接口改写其旧objective。新对话须按新目标创建自己的目标，不复制旧V39/阶段3描述 |
| 首版当前阶段 | R0，0/3；三个小项为测试基线、真实边界核查、候选构建基线。均未在本轮执行完成 |
| 旧阶段记录 | 阶段4历史1/6；保留历史，不拿它阻挡新首版范围或估完成百分比 |
| 源码 | 大量已有改动和未跟踪文件，禁止reset/clean，不能把工作树当干净基线 |
| 候选 | 只读已确认`artifacts/`及旧指定GUI路径当前不存在；需核构建配置并重建，不能引用旧SHA称当前可用 |
| 测试 | DeepSeek报告1350例、1317通过、33失败（Service20/ControlCenter13）；主对话未独立复跑，优先取原始TRX或复现，不能当当前已验证统计 |
| 历史工期 | “75%、3～5天”和DeepSeek“7天”均缺当前回归/协议依据；不作为承诺 |

DeepSeek原文：`C:/Users/Administrator/Documents/deepseek-harness/default-workspace/XISURA-交接文档-20261026.md`，SHA256 `6380D9D8DF140639D0CBF24189074B2D56F4DAE244CEF47FA93410BDDF45BDCB`。这是技术建议来源，实际执行以本次用户采纳方向和新目标为准，不照抄其中全部“默认动作”。

## 4. 核实过的审查发现与纠错

| 发现 | 已有结论／下一步 |
|---|---|
| 风扇WinRing0依赖 | 当前`WindowsHomeHardwareProvider.Fan.cs:22`正式工厂已用`PawnIoLpcEcPorts`；`WinRingFanEcTransport`只有定义未见当前调用。不要再整体重写成PawnIO，查真实EC事务/映射/交还 |
| IPC权限 | `PipeAclFactory`允许INTERACTIVE；`ClientIdentityVerifier.IsAuthorized`只要求本地交互令牌。问题有代码依据，需沿写命令派发确认最小安全修复；不要只验证UI进程名便称安全 |
| UI/自启 | `app.manifest`为requireAdministrator；自启HighestAvailable且路径取Environment.ProcessPath。需结合候选/安装版本明确受信任入口和普通UI边界；不靠永久管理员绕过问题 |
| Keep退出时序 | `ClientSession.Exit.cs`先Freeze，后落Keep plan，确有待审中断窗口；不能直接交换两句导致并发写。持久化意图、排空、稳定快照、解除归属要连贯 |
| Freeze失败 | `ClientSession.cs`先置clientSessionClosing=1，再写Closing，异常返回未见本分支复位。需证明哪些失败可回到Active、哪些应保留Closing；不能无条件清标志 |
| Verified后漂移 | 当前逻辑可能变Conflict；不得采用无条件重写覆盖用户值。先判我方可归属副作用，修可重试路径，未知外改仍保留 |
| GPU recovery默认 | provider默认`ReconcileGpuRecoveryAsync`返回true有代码依据；是否修为false须核所有实现/调用，防止掩盖未支持provider或误伤无GPU情形 |
| 风扇恢复Auto | 用户已批准交还固件自动，不能仅凭写Auto便判定违反合同；普通测试准确恢复与产品退出目标分别处理 |
| UI重命名 | 非当前必需，确认真实路由/`--accept-page`等脚本依赖后才删旧路径；不为“Prototype”命名先大迁移 |

安全测试优先入口：`tests/Jiaolong.Service.Tests/BldingPawnIoIntegrationTests.cs` 的 `Production_ports_require_chip_mapping_and_durable_checkpoint_before_any_value_write`。报告称其不再抛IOException；需核当前Open/映射契约及写前checkpoint，检查实际零写断言，不能仅删异常断言过关。

## 5. 执行任务与并行分工

### R0 / 当前：0/3

- [ ] R0-1 测试基线：先找已有TRX/原始命令，正常复现失败；固定命令和根因分类。例数/通过率来自执行输出；未知失败不能Ignore。优先EC写入护栏，其次恢复/Follow契约。
- [ ] R0-2 真实边界：核IPC写入授权、Keep/Freeze中断时序；主对话处理最严重且可复现问题。独立代理只读窄审或白名单补丁。
- [ ] R0-3 候选基线：核`Directory.Build.props`、各csproj和打包路径；一次必要构建，记录实际输出，运行真正产品窗口/后台并确认身份；失败先定位，不在不存在的路径反复查SHA。

建议分工：主对话同步执行R0-1并修关键问题；Sol代理A独占IPC/客户端身份窄审；Sol代理B独占Keep/Freeze复现和建议补丁；Luna代理C归并失败/支持清单和证据索引，只写自己的报告。代理不同时构建、不启动硬件后台、不修改相同文件。没有独立任务不凑并发。

### R1：修首版阻断

- [ ] 按根因修红测试；必须保留会污染状态/错误恢复等关键覆盖。旧契约调整附具体原因。
- [ ] 闭合已证IPC/退出关键缺陷；对意外异常与超时提供可诊断、可续办结果，不靠强杀/删日志伪装正常退出。
- [ ] 运行定向验证和受影响真实路径；输入冻结时复用产物，变化才重建。

### R2：收敛首版范围

- [ ] 一份71项支持矩阵，分A/B/C/D并指向当前实现；“延期”不记通过。首版范围沿新目标，不再以全部final标签闭合为前提。
- [ ] 三条协议主线各一次有界调查；默认90分钟工作单元，未得新事实不原样续跑。可调整预算但必须有具体交付理由，不能无限延长。
- [ ] 实际产品页面隐藏本期未支持写入口，过滤预设/Follow/AUTO间接路径，可靠功能保持。支持信息有助用户选择即可，不在主页加调试验证文案。

### R3：可使用正式构建

- [ ] Release构建并记录GUI/Service/安装包（需要时）版本及SHA；实际运行，非离线fixture冒充。
- [ ] 支持范围内完整启动→操作→托盘→退出/保留→重开；默认关的SET-06不可遗漏。
- [ ] 必要最终回归，原始测试输出、支持矩阵、简短说明、限制和用户集中验收清单。达到首版门槛即交付，不继续加后续优化拖延。

### R4：后续

- [ ] 用户反馈驱动补齐高级功能、深度兼容与严谨优化；沿既有长期71项记录，避免新建重复项目。

## 6. 已过内容：复用，勿从头再验

- 主模式点击/键盘响应、动画、灯光开关抖动/默认Logo跳闪/提示文字问题已有用户反馈；主模式退出“操作未完成”修复后17/17准确恢复和重开有证。
- CPU/Windows已过AC/DC4700→4600→4700、Boost、停泊、CO全核/首核；PPT/TDC/EDC/MP1/PBO若干实际小步及非原值退出恢复。均非全量程稳定性声明。
- GPU核心/显存偏移、127点VF编辑/重置/退出复位、Follow显存−1MHz单点已有证。不重复颜色/CO/显存小步来代替未做问题。
- 灯光HEX/RGB/色环、亮度、Logo、预设保存/使用/跟随实灯曾由用户确认。退出后仍跟随旧要求已取消。
- H08c最新18/18 **Partial流程观察**，覆盖旧10/18；不重做八槽，也不能当18槽硬件实效全部通过。
- AUTO真实启停、关闭状态五映射编辑、真实AC idle300低负载Office:1、应用规则非默认草稿/保存/重开/删除已过。自然应用触发仍未通过。
- SET-06代码8服务方法+1偏好方法及真实设置页开关保存/托盘退出已过；连后台实际保留/重开未验。

主要证据入口：`docs/progress/CURRENT-ACCEPTANCE.csv`（71ID）、`docs/verification/2026-10-26-keep-changes-on-exit.md`、`2026-10-26-native-slots-observation.md`、`2026-10-26-native-slots-final-reopen.md`、`2026-10-26-auto-application-options-save.md`、`2026-10-26-auto-application-context.md`。报告 `docs/progress/reports/2026-10-26-deepseek-project-review.md`含完整历史细目，需要时定向读，勿当新首版顺序。

## 7. 最后硬件边界：防止误用旧值

证据根：`C:/Users/Administrator/AppData/Local/Temp/XisuraAutoApplicationContext-20261026/candidate-admission/auto-toggle/`。

- 最新完整收尾为自然run3：session `b397069d-521b-4676-b115-34403d45e7d0`，TrayExit5/5、GPUready、HostExit0；13组准确原值、五配置原字节、17原件/副本SHA通过。权威`run3/completed-boundary.json`和`fresh-after.json`。
- 后来CPU只读诊断run1在Host/GUI启动前因旧PPT65→当前捕获120W拒绝；无测试写入，Restored=false并非恢复失败。证据`readonly-sensors-run1/result.json`、`fresh-before.json`、`prelaunch-comparison.json`。
- 只有cpuTuning组PPT变化，其余12组相同；CO八核−50、TDC108000、EDC160001、温限99。GPU基础频率不同而偏移/电压相同；不是完整GPU快照相等。这是最后捕获，不是新对话实时状态。
- 不回写旧65W。无未决旧会话且当前归属清晰时捕获新鲜使用状态；不能因历史无关差异挡住全部只读入口。
- CPU占用样本缺失尚无确定产品根因；异步首帧可能空，失败只Debug。若首版AUTO确需，做一次有界类别Debug取证；不要先改门槛或重建通用采样框架。
- `Test-ReadOnlySensors.v1.ps1`旧基线会拒绝当前值；`Confirm-CurrentBaseline.ps1`旧方向120→65，不可原样续跑。旧controller PID已退出，不等旧任务；一次性Record脚本不可重跑覆盖附件。

当前进程、第三方控制台、服务、驱动及供电在新对话先核，不把旧“无候选/Stopped/游戏结束”当实时保证。普通shell不等于管理员，正常RunAs按需要使用；不修改系统安全策略。

## 8. 记录与完成纪律

STATE只保留当前阶段/三项以内进行任务、障碍、最近结果和下一步，不将历史大文档全搬进去。长证据保持原文件和SHA，可先复制有效边界到工作树证据目录再登记映射；不把全部Temp目录移动/删除。

单点立即恢复核受影响闭包；跨模式/自动化闭包包括实际副作用。会话最后一次完整对账，不以不可控GPU基频动态差异判可编程恢复失败。恢复不确定优先原记录收尾，不能另建空会话解除冲突。

交付正式构建后才进入深度优化；不擅自提交/推送、不安装/发布。用户已授权推荐首版范围，无需重新请求采纳；若出现新的不可逆操作、未知协议写入或实际发布，则仍不在本次执行范围内。
