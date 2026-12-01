# Luna Max 扩展执行书：阶段3代码工作

2026-10-17。用户最新要求：增加Luna实际工作量，加快主线。本书替代旧执行书“仅文档、不得修改源码/测试”的限制；原硬件、安装发布和恢复约束继续有效。主对话转向worker/客户端交接，Luna接以下两个代码工作包，避免继续把全部改动留在主对话。

工作树：`C:/Users/Administrator/Documents/ChatGPT/蛟龙/.worktrees/release108`；分支`codex/read-only-field-clarity-110`。只在此工作树；保留所有改动，不提交、不推送、不另开工作树。使用Karpathy、token-diet；定位后读必要片段。先读CURRENT-TASK、CURRENT-GOAL、EXECUTION-RULES、主计划阶段3；旧交接文档不能改变顺序。

## 先接管实际代码，再完成查账

你已交付的70项功能和69条附件核对保留，不重做。原摘要已发现9份缺附件；不为补齐文件名重建历史版本。新优先级：A→B→定向验证→增量整理证据。全部是阶段3工作，不开启阶段4/5实机验收。

### A：完成计划与会话收尾（需要提交可审阅代码）

处理两个明确缺口：

1. 原退出计划已完成且有精确归档，新Active会话发生中断时，不得把工作目录里残留的旧计划当作新会话的恢复计划。必须验证旧归档Session/DeviceKey/Identity、原计划逐字段一致及完成状态后，沿用既有归档规则区分历史计划与当前计划；未证明旧计划完成或归档不符时继续保留并拒绝。原capture及真实新会话基线不能被旧计划替代。
2. 退出日志/步骤已确认完成，但在capture写Completed之前中断：在原进程已退出、设备/启动/电源连续性及原归属均有效时，独立核对所有恢复目标及Windows各方案，接续完成原会话收尾；不能重复执行已经确认的硬件写入，不能仅把Phase改Completed。出现外改、缺证据、部分失败时保留原记录。

验收关键路径：同设备A完成→可靠归档→B开始→B中断后恢复B；最终日志先完成/capture仍Closing后再启动；坏/缺归档及第三方值零写；失败重试不换原父操作、不伪造完成。

允许写入的生产文件（完整路径均以工作树为根）：

- `src/Jiaolong.Service/Home/HomeServiceRuntime.ClientSession.Exit.cs`
- `src/Jiaolong.Service/Home/HomeServiceRuntime.ClientSession.PriorResume.cs`
- `src/Jiaolong.Service/Home/HomeServiceRuntime.ClientSession.Restart.cs`
- 如需拆出函数，仅新增 `src/Jiaolong.Service/Home/HomeServiceRuntime.ClientSession.LunaFinalization.cs`

测试只新增：`tests/Jiaolong.Service.Tests/ClientSessionExitRecoveryTests.LunaFinalization.cs`。沿用现有partial测试Fixture/Provider、原日志与fake接口；不要重写测试框架或扩大已有fake能力来掩盖失败。

### B：阻止未决操作继续叠加新硬件写入

已有未解决硬件操作时，阻止普通手动命令、整套预设及自动化意图继续启动新的硬件写入，避免新操作覆盖/叠加原恢复证据。沿用现有错误代码、Mutation.NoMutation和原OperationId记录；重发同一OperationId的既有幂等拒绝语义保留。

只阻止新的控制写入。读取、诊断、纯草稿/目录编辑、既有合法内部恢复及退出恢复仍需工作。不要给外部请求添加“绕过恢复”参数；不改变SID、进程出生时间、原设备/epoch、锁及生命周期检查，不让普通旧客户端获得恢复权限。检查同一硬件gate内是否有读未决→派发的竞态；不能只在锁外预检查。

允许写入：`src/Jiaolong.Service/Home/HomeServiceRuntime.cs`，仅管理命令入场/原未决检查相关范围；必要新helper仅新增 `HomeServiceRuntime.LunaPendingAdmission.cs`。测试只新增 `tests/Jiaolong.Service.Tests/ClientSessionExitRecoveryTests.LunaAdmission.cs`。

验收关键路径：CPU或灯光未决后下一普通控制请求零派发且原日志不变；预设/自动意图同样受限；退出/内部恢复仍可结清，完成后新请求可正常入场；只读和目录保存不受阻。不能通过禁止全部控制来伪造恢复正确。

## 文件归属与并行约定

上面列出的生产文件与两份新测试由Luna独占编辑。主对话负责`ClientSessionRecoveryWorker.cs`、`HomeServiceRuntime.ClientSession.Process.cs`、`HomeServiceRuntime.ClientSession.cs`、worker/客户端新测试及必要客户端/IPC交接；CPU/GPU/Fan/Lighting恢复helper也由主对话保留。**不要修改白名单之外的源文件、项目文件或既有测试Fixture文件。**确需跨界时，在独立目录交付准确patch和原因，主对话合并，不自行覆盖。

保持现有public/internal入口签名：`RestorePriorClientSessionAsync`、`RecoverExitedClientSessionAsync`及Begin/End入口不改接口。新helper在自己的文件内调用；若需要主对话接一个调用，交付确切调用点和签名。

开工前查看`docs/progress/parallel/ROOT-READY.json`：只有`Ready=true`才编辑白名单源码。该文件表示主对话已结束灯光单元并释放这些文件；缺文件时先只读定位和准备测试/patch，不据时间推断已释放。不要重新修改CPU/GPU/风扇/灯光单元。

所有报告/命令/日志索引仍写`docs/progress/parallel/luna-max/`；新增`CODE-RESULT.md`、`code-inputs.csv`、`READY-FOR-ROOT.json`。前者说明实际改动、关键行为、失败/最终验证、未完成项；后者记录你修改的文件及SHA256、所用源输入、验证命令、退出码、测试名及是否真正通过。源码完成后标记`SourceReady=true`，暂停继续改这批文件，供主对话做关键调用边界复核和联合集成。

不要改CURRENT-GOAL/CURRENT-TASK、主计划、原页面账本或canonical evidence/source-state；主对话负责合并权威状态，避免两个对话互相覆盖。

## 构建和测试：合并跑，避免争用

- A/B合为一批验证，最多10个关键测试方法，优先覆盖上述恢复/拒绝/重试；复用未改动的已有效证据。不要反复跑整套测试，不扩大矩阵。
- 只允许fake provider/隔离IPC测试。禁止启动真实Service、`dotnet run`服务、109服务、真实候选或硬件工具；禁止实际参数、灯效、显示/MUX、游戏/跑分/轨迹、睡眠/重启；不安装发布。
- 测试TEMP/TMP固定`C:/Users/Administrator/AppData/Local/Temp`。日志使用唯一文件名，放`C:/Users/Administrator/AppData/Local/Temp/CpuProtocolAudit/luna-stage3/`，不覆盖主对话日志或删除其输出。
- 主对话和Luna所有后续dotnet构建/测试使用同一个Windows命名mutex：`Local\Xisura-release108-build`。`WaitOne(0)`未获得时不启动第二个构建，先做独立分析/报告，不能把忙碌记为测试失败。持锁进程结束会释放；finally必须ReleaseMutex/Dispose。
- 构建前后记录代码输入SHA256。主对话可能在编辑其独占文件；输入在构建期间变化时，结果不能称为固定源码验收，标记需联合验证，不无限重复构建。最终由主对话在两边源码完成后统一跑集成。
- 不将Applied/模拟读回/绿色日志描述为实机通过。没有可靠证据的恢复分支保持拒绝并保留待办，不删除校验来追求全绿。

## C：把既有查账结果变成可直接用的资料

A/B有可审阅结果后，再增量完成：核实9份缺件各自影响哪个稳定ID、是否有替代证据及最小补证动作；旧规则冲突按用户最新决定标注。只写独立目录，别重复盘点70项，也别重新要求用户验已通过的Logo、Win键和颜色入口。

交付时给出A/B实际完成/未完成、源码和测试完整路径、最终命令及退出码、需要主对话复核的调用点。不要把本执行书本身当成已执行结果。
