# AUTO 基准模式校验修复（2026-10-26）

## 缺陷

设备快照中的 slot2 原生模式为 Balanced。旧校验器却把 Office 的原生模式固定要求为 Quiet、Turbo 固定要求为 Turbo，因此 Office2/Turbo2 配置因校验冲突返回 `ValidationFailed`。run6 的 `StrategyStatusText` 采到该状态；旧 run5/6 均未通过 AUTO 启用观察，但退出恢复完成。

## 修复与软件证据

修复收窄在 `AdaptiveAutomationBridge` 配置校验，并在 `AdaptiveAutomationConfigurationIntentTests` 新增 3 个方法：覆盖接受设备基准模式、非基准槽仍须匹配原生模式，以及 Turbo 基准仍拒绝电池目标。

| 阶段 | 结果 | 证据 |
|---|---|---|
| RED | 1/1 失败，`Baseline_slots_accept_captured_native_modes_without_hardware_writes`：期望 `Applied`，实际 `Rejected`，复现旧校验错误。 | `red.log`、`results/red.trx`；E-10559–E-10560 |
| GREEN | 10/10 通过，包含新增边界测试。 | `green.log`、`results/green.trx`；E-10561–E-10562 |

证据根：`C:\Users\Administrator\AppData\Local\Temp\XisuraAutoBaselineValidation-20261026`。

## 实机边界

软件测试只证明服务配置校验行为；以下真实客户端结果单列，不外推硬件效果。旧 run5/6 失败及恢复证据见 [AUTO 启停准入记录](2026-10-26-auto-toggle-admission.md)，附件 E-10550–E-10558。

| 真实候选 | 结果及恢复 |
|---|---|
| 修复后 run1 | 启用配置已被接受，但监护在 GUI/preferences 完成前立即判失败；`Accepted=false`保留。真实 TrayExit Completed5/5、GPUready、HostExit0、13/13原值恢复。因启用备份未及时登记，配置CAS拒绝；root随后校验原policy/map/owner、四目标/四Follow=false、精确revision，独占CAS恢复5份配置原始字节，再次13/13通过。补充证据为`run1/configuration-recovery/`，不修改原失败结果。 |
| 修复后 run2 | 仅修监护：先登记启用态原始字节，并在原3秒期限内等待GUI/preferences完成。真实启用→关闭1275.2798ms；`Accepted=true/Restored=true`，四类错误均null；session `a724b8ee-35f1-4e1d-9390-6865dcd4cce3`真实TrayExit Completed5/5、GPUready、HostExit0。独立13/13原值，配置准确原字节恢复；root逐一复核17份当前文件与17份快照SHA全部匹配。 |

权威边界：`candidate-admission/auto-toggle/run2/completed-boundary.json`；新鲜状态`fresh-after.json`；当前无候选、正式服务仍停止。沿用原JournalRoot，未清日志或伪造会话。源码仅服务校验与回归测试两文件；未改GUI、未安装/发布。

AUTO-01仅启停/退出恢复范围通过。idle、负载/温控/应用触发、全部Follow及实体效果仍待，不将首次配置发布重编译算idle；13组可编程控制相等，`FullGpuSnapshotEqual=false`，不宣称完整GPU快照相等。阶段4仍1/6，仅LIFE4-03整项完成；H08c18/18仍Partial流程观察。

附件：E-10563–E-10735共173份新增冻结文件，清单为证据根attachment-index.csv。包含失败及补恢复，不按附件数量计算功能完成。构建清理经路径分类后被自动审批拒绝（blocked by policy），未执行或改路删除；生成物保留。下一按[真实空闲单点](../progress/designs/2026-10-26-auto-trigger-next-step.md)继续。
