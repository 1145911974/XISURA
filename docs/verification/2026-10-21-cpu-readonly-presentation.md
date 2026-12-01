# CPU readonly readback：两阶段回归

## RED

RED阶段在 `PerformanceWorkspaceV2.xaml.cs` 同文件提取 internal `CpuReadbackPresentation`，实际 `ApplyState` 使用其 HardwareState/CanWrite；当时保留原 `canWrite ? snapshot.Controls.CpuTuning : null` 行为以重现 readonly 缺值。已有 dirty 改动保留；acceptance preview 未改。

新增2个真实策略行为测试，位于 `PerformanceWorkspaceV2ContractTests.cs`：

- `Read_only_cpu_readback_keeps_observed_values_without_granting_write_access`：readonly CPU 99/60/120/4700、八核CO−50必须可展示且不授予写权限。
- `Read_only_partial_cpu_readback_preserves_unknowns_and_writability_stays_separate`：Available读写路径保留；readonly部分读回4700保留、未知字段仍null；无state/无capability仍null且不可写。

root已完成真实RED：2项编译成功后均在 HardwareState 非空断言实际失败，0 skip，执行期间 sourceChanges=0；证据 `C:\Users\Administrator\AppData\Local\Temp\XisuraReadonlyCpuFix-20261021\tests\ui-red`。未用source字符串断言。root独占build/tests/真实普通无参窗口检查；本agent未运行这些动作。`--accept-page=Performance` 会注入预览，不能替代普通入口证据。

## GREEN / 普通无参窗口

RED后最小修复：presentation保留原CPU读值，ApplyHardwareState不再以写权限清空它；SetInteractionAvailability入口将所有调用方available与cpuTuningCapabilityAvailable相交，PowerPlanSelector两处赋值均限制普通实时编辑写权限，同时保留预设编辑电源计划草稿能力；ShowAdvanced额外路径也核对写权限。有读回但不可写时连接状态显示“只读”，真实来源保留“硬件回读”及现有部分缺值说明。

预设编辑/输入pending/提交中保护、未知null、CO硬件验证、预览入口均原样保留。未补默认值、未加主页提示。

root执行GREEN：4/4 Passed，0 failed、0 notExecuted，ExitCode=0，SourceChangesDuringRun=[]。包含2项新增测试，以及 `Numeric_editors_follow_verified_field_writability_and_oem_safety`、`Only_explicitly_edited_fields_project_and_unreadable_edits_are_refused`；证据 `tests\ui-green\run.json`。

2026-10-21 16:41～16:43，root实际普通无参数GUI PID38612（出生134370457119824537）连接当前strict readonlyhost PID20624（出生134370457118611352），未启用pending-session模拟。普通窗口CPU呈现温限99、持续功耗45、短时功耗65、频率4.7GHz、CO−50；电源计划、曲线模式及数值输入保持disabled，连接“只读”、来源“硬件回读”，上下文“当前电脑 · 手动设置”。Fan策略入口仍禁用；不因此确认FanEC实际能力或调节结果。

**两轮证据边界**：前一轮带 `--accept-page=Performance` 的窗口会注入Turbo预览，保留为预览入口观察，不能代表普通当前电脑模式或本次实机读值。以上普通无参轮才是本修复的实际页面证据。测试fixture的99/60/120/4700/CO−50是受控输入，普通窗口实际99/45/65/4.7/CO−50分别记录，未混作同轮读值。

root通过原托盘“退出”正式结束GUI，host经本轮stop-file正常结束。审计463请求全为allowed `getDeviceState`，未调用控制/session操作；原17文件哈希零变化，LiveCandidates=[]。原三authority仍使用原目录，未换空journal，未创建新Active/Completed会话。此轮只证明readonly显示、禁写入口与正常退出连续性，不代替独立硬件前后实测、性能调参、整个阶段4或最终验收。

证据根目录：`C:\Users\Administrator\AppData\Local\Temp\XisuraReadonlyCpuFix-20261021`；`ui\cpu-ordinary.json`、`ui\cpu-ordinary-advanced.json`、`ui\fan-ordinary.json`、`ui\formal-exit.json`、`gui-process.json`、`host-process.json`、`lifecycle-result.json`及上述RED/GREEN记录由root管理。保留供本轮审阅与追溯。本agent仅编辑源码/测试/本报告及静态检查，实际build/tests/GUI/host动作均由root执行。
