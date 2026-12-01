# Legacy empty completion 验证（2026-10-25）

## 结论

旧活动会话可在严格归档证明下，以无设备写入的方式完成空恢复；恢复计划绑定旧会话、捕获内容与原 journal，并可在 `Active` / `Closing` 中断后续跑。旧 journal 保持原样。此结论仅来自模拟 fixture 与软件测试，不能作为实机验证。

## 实现范围

- `HomeServiceRuntime.ClientSession.LegacyEmpty.cs`：验证归档前态、捕获哈希和原 journal 字节；只接受精确目标；目标未满足时保持恢复所需状态；成功后重验完成凭证。
- `HomeServiceRuntime.ClientSession.Exit.cs`：完成凭证参与 End/归档验证，禁止把 legacy-empty 计划派发为设备恢复写入。
- `HomeServiceRuntime.ClientSession.Restart.cs`、`HomeServiceRuntime.ClientSession.LiveState.cs`：中断后按原 session 继续；目标未满足时报告 `LegacyEmptyExitTargetUnmet`。
- 测试位于 `ClientSessionExitRecoveryTests.LegacyEmpty.cs`。

## 验证记录

证据目录：`C:\Users\Administrator\AppData\Local\Temp\XisuraV35LifecycleAdmission-20261024`。

| 轮次 | 结果 |
|---|---|
| 初轮 red | fixture 未制造跨服务旧scope，仍沿普通恢复路径；该轮不能证明兼容路径的真实缺陷。原记录保留于 `legacy-empty-red.log`。 |
| corrected red | fixture 修正后仍有真实 `OriginalScopeMismatch`：预期 `Applied`、实际 `RecoveryRequired`；另有 `Closing` 未落盘断言。共 2 失败、1 通过，见 `legacy-empty-red-corrected.log`。 |
| 首轮 green | 编译失败 `CS4007`（`ReadOnlySpan<byte>` 跨 await）；见 `legacy-empty-green.log`。 |
| 修编译后 green | 6/6 通过，见 `legacy-empty-green-compilefix.log`。 |
| expanded | **10/10 通过，0 失败**；TRX：`legacy-empty-expanded\Administrator_强风吹拂_2026-10-25_00_09_19_net10.0.trx`。 |

expanded 的 10 项由 7 个 legacy-empty 场景、真实 client pipe 显式 End 1 项、跨身份/session 与同服务 epoch 拒绝 1 项、新捕获持久化 1 项组成。覆盖中断续跑与确认退出、旧 journal 不变及后续完整会话、已发布计划重试、Closing 后重验 live 值和电源、拒绝无绑定历史/目标未满足、严格 Fan 历史归档、完成凭证重验。测试通过不等于运行旧 GUI 或实机退出。

## 实机状态与阶段口径

旧真实 GUI PID **42220** 与 `Active` session **e7ddb8e4-516a-4f48-8178-d5c5c665624f** 仍保留。旧 DLL 拦截跨服务 End；不得强杀进程或伪造完成。此次未启动候选、未操作硬件。

主任务随后完成只读记录核验：`legacy-empty-record-audit.json`的20项关系检查全通过，17份保护文件全部SHA匹配；GUI出生时间准确匹配且仍响应，后台/pipe均0，109旧服务停止并禁用。此为记录关联证据，不代替执行时新鲜硬件目标核验或可信退出来源。

- 原capture准确绑定前次Completed归档SHA `D70BE69D687E95178AF595CE164E3A2F7F032F2D8DF3B0B6759E473B5C60CF3B`；当前旧恢复计划与该归档一致，全部Verified。
- journal的设备、SID、service与epoch准确属于该前次归档；字段、页面、未决及各归属均空，模式Confirmed。
- 历史Fan检查点与`completed-client-sessions/4fcf329bbb8f4fd59c161bbf500cbb99.json`完整一致，scope准确对应归档；空目标、Unchanged、mapping已恢复、无待写。未做Fan实机读取或写入。

独立Sol窄审未发现具体代码缺陷；正式候选集成尚未运行。必要源码、测试、产物、日志/TRX及原记录核验结果保留于同根目录的`legacy-empty-frozen/`和`legacy-empty-evidence.csv`，用于接续与回退核验。

当前阶段4整体仍为 **0/6**；本软件测试不计实机阶段完成。下一步：取得可信的正常退出来源，集成到新候选，再逐槽验证并在每个测点后立即精确恢复、独立读回。

## 本轮实机只读准入增量

00:20标准RunAs单次getter成功、无控制写入。设备键/模式Balanced/QuickSettings与原捕获一致，GPU核心及显存0、VF127点全0、CO及Windows字段无差异；但PPT从原捕获65W变为120W，灯光从`#FF7F00`变为`#7200FF`。`legacy-preclose-fresh.json`及`legacy-preclose-differences.json`保留原始结果，尚不能判定变更来源，未据旧捕获覆盖当前状态。零写收尾的目标条件目前不满足，不能执行收尾或记Completed。

另已独立确认一个有条件的系统协作关闭入口：新建私有Restart Manager session，仅注册原PID42220＋原出生FILETIME，`RmGetList`实际只返回该桌面进程，随后直接EndSession。`legacy-rm-preflight.json`记录`ShutdownRequested=false`；未关闭/重启任何进程、未注册文件或服务。后续若满足恢复条件，可仅调用一次`RmShutdown(flags=0)`，不启用或升级强制位；只以原进程句柄/出生身份独立消失作为真实Exited证据，不算产品End/托盘验收。当前因现场差异保留原GUI，不发送关闭请求。

官方依据：[精确进程结构](https://learn.microsoft.com/en-us/windows/win32/api/restartmanager/ns-restartmanager-rm_unique_process)、[注册资源](https://learn.microsoft.com/en-us/windows/win32/api/restartmanager/nf-restartmanager-rmregisterresources)、[非强制关闭参数](https://learn.microsoft.com/en-us/windows/win32/api/restartmanager/nf-restartmanager-rmshutdown)、[协作关闭/拒绝/超时协议](https://learn.microsoft.com/en-us/windows/win32/rstmgr/guidelines-for-applications)。无强制标志只保证协作请求，不保证项目End/Dispose完成；因此系统退出与产品正常退出分开记录。

## 最新客户端构建

最新`Jiaolong.ControlCenter`已于本轮实际构建成功，0警告/0错误；`legacy-integrated-client-build-result.json`与日志记录输入入口、产物目录及42.49秒结果。当前服务DLL仍为`A12289ED9B027A77E45667A2F56E377FBBB5949F48D94CF8F7B5E17E9B485D4F`，GUI的Contracts副本与该服务一致。新GUI尚未启动：旧客户端仍占单实例，现场差异未处理，不能把构建当实际集成通过。

缓存保留范围：当前`artifacts/bin`候选及必要依赖用于下一正式集成，冻结关键源码/测试/日志/TRX/哈希用于原记录核验；不删除仍运行的旧GUI目录，也不覆盖原恢复文件。无新增实机写入或安装发布。

证据登记E-9018～E-9062，`legacy-empty-evidence.csv`列42份冻结件；`legacy-integrated-outputs.csv`列当前服务/GUI/测试产物哈希，`legacy-integrated-inputs.csv`供下轮核输入、避免重复构建。清理`artifacts/obj`的命令被自动审批以`blocked by policy`拒绝，进程未创建；后续只记录目录用途/体积，目录保留，未另行删除。详情`legacy-generated-cleanup-rejected.json`。
