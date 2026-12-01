# AUTO 启停准入记录（2026-10-26）

范围：记录 AUTO run1–6 失败边界、恢复结果与配置校验缺陷。六次均未通过 AUTO 准入；新基准修复后的真实 GUI run1 仍在执行，最终结果待主线程确认。

| 分类 | 结论 | 依据 / 判定 |
|---|---|---|
| 静态已具备 | 服务编译只采用 `Follow=true` 页面；四页都关闭会编译为空计划。自动服务预设读取返回快照并保留页面选择，不会因读取本身应用页面。 | `ControlPlanCompiler.cs:32–42`；`ControlPresetCatalog.cs:64–70`；`PresetCatalogController.cs:527–557` |
| 静态已具备 | 推荐映射含五个目标键；配置变化时当前阶段可能被重编译并重放，所以 Balanced 不等同于 idle。 | `AdaptiveTargetMap.cs:8–20`；`AdaptiveFilteredSession.cs:179–184` |
| 实测失败（run1–4） | run1 IPC 读取流提前结束（`EndOfStreamException`）；run2 启用观察过期，禁用快照写入又遇到既存文件；run3/4 启用观察 deadline elapsed。四轮 `Accepted=false`。 | E-10533–E-10549。 |
| 实测失败（run5–6） | 两轮均因启用观察 deadline elapsed 而 `Accepted=false`；run6 UI 明确显示 `ValidationFailed`。两轮均记录恢复、正式退出、HostExit 0；13 个控制字段匹配，但完整 GPU 快照不等。 | E-10550–E-10558。 |
| 已定位的软件校验缺陷 | 设备基准的 slot2 原生模式为 Balanced；旧校验器却固定要求 Office 为 Quiet、Turbo 为 Turbo。Office2/Turbo2 快照因此被错误拒绝为 `ValidationFailed`，尽管此次配置意图不应用原生模式。修复只调整 `AdaptiveAutomationBridge` 校验，并新增 3 个测试方法。 | run6 `failure-ui-texts.json`；`AdaptiveAutomationBridge.cs`；`AdaptiveAutomationConfigurationIntentTests.cs`。 |
| 软件验证（非实机） | RED 重现 1/1 失败（期望 Applied、实际 Rejected）；修复后 GREEN 10/10 通过。此结果只证明软件校验/测试，不证明 AUTO 启停或硬件效果通过。 | E-10559–E-10562；`XisuraAutoBaselineValidation-20261026`。 |
| 待实测 | 新基准修复后的真实 GUI run1 正在 `XisuraAutoBaselineValidation-20261026/candidate-admission/auto-toggle/run1`；状态与恢复边界待主线程确认，当前不登记为通过。 | 后续结果补充到本报告及 `CURRENT-TASK.md`。 |
| 待实测 | 后续准入先用新鲜、只读 IPC 预检温度与负载，并确认没有 `activeFanControlPlan`、没有 `strongCooling`。CPU usage 首次可为 null；只允许连续读取新样本 warmup，不可填假值。无法取得可靠样本则拒绝启用。未知 Fan/OEM 状态不写、不改策略目标、不施加负载。 | GUI 入口：`PrototypeWindow.xaml.cs:1557–1598`；提交配置：`AutomationWorkspaceV2.Selection.cs:20–62`。 |
| 禁止外推 | 3 秒仅为短时观察上限；超时即失败，不构成“3 秒内必完成”的保证。UIA、IPC、保存与禁用重试都可能耗时。 | 仅报告实测耗时。 |
| 禁止外推 | GUI 启停观察不证明 idle、温控、风扇响应或物理效果；H08c 流程观察及 native-slot helper 也不能替代 AUTO 或硬件实测。 | Balanced 重编译可能重放当前目标。 |

旧 AUTO 证据登记 E-10533–E-10558；软件 RED/GREEN 登记 E-10559–E-10562。run4 的通用弹窗错误码未知；run6 已观测到 `ValidationFailed` 并由 RED/GREEN 指向 slot2 基准校验冲突。完整 GPU 快照在 run1–6 均不相等，故仅报告 13 个选定控制字段匹配。

**当前结果：** AUTO 尚未通过；软件修复 GREEN 10/10，但不等于实机通过。修复后的真实 AUTO run1 仍待确认。
