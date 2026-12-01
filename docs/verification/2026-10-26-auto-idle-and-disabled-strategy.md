# 真实闲置准入与关闭状态策略入口（2026-10-26）

阶段4仍 **1/6**：LIFE4-03完成，01/02/04/05/06部分完成。本轮无产品源码修改、无构建、未安装/发布；复用AUTO基准修复后的Service与原GUI、原JournalRoot。

## 实际结果

| 单点 | 实际动作/结果 | 恢复与限制 |
|---|---|---|
| idle/run1 | 已完成同候选真实重开与零启动写入；真实GetLastInputInfo未满原配置300秒，在编辑/保存/启用前拒绝。未改闲置时长，不注入输入/时间/上下文。 | Accepted=false保留；真实TrayExit Completed5/5/GPUready、HostExit0，13/13原值，root17对SHA通过。后续三次只读样本距最后输入1516/16/78ms，LastInputTick继续变化；来源未知，不把它推断为用户操作或产品故障。闲置触发未验。 |
| quiet1 | 监护在自动化页可见前查卡片，报Unique visible UI required。只增加控件等待，不改产品；原失败保留。 | 未使用策略；准确恢复、HostExit0。 |
| quiet2 | 正式GUI选择安静优先卡片：编辑对象变、原配置/偏好不变；点“使用此方案”后ActiveAdaptiveStrategy及服务配置均为QuietFirst，AUTO仍关闭。再经GUI恢复Balanced。 | 每次选择后独立13/13控制保持；journal generation0、pending/owner/batch/proof为空。随后真实TrayExit Completed5/5/GPUready、HostExit0，配置主/三备份/preferences独占CAS恢复准确原字节，17份新边界保留。 |
| response1 | 同一路径实际使用ResponseFirst，再经GUI恢复Balanced；AUTO始终关闭。 | 两个中间点及最终13/13保持，generation0；Accepted=true/Restored=true且全部错误null。TrayExit Completed5/5/GPUready、HostExit0，root最终17对SHA通过。 |

安静/响应只证明卡片编辑、使用策略配置与恢复入口，不证明开启后的负载/空闲/应用/温控/电池行为。未生成性能负载或轨迹。13组可编程控制相等；FullGpuSnapshotEqual=false，不宣称完整GPU快照相等。

## 候选、附件与最新恢复权威

- 冻结产物：`XisuraAutoBaselineValidation-20261026/artifacts/bin/Jiaolong.Service/debug_win-x64`；GUI仍为`XisuraNativeRollbackIntegration-20261025`原产物。1323输入/967输出清单继承，未重建。
- 闲置证据根：`C:/Users/Administrator/AppData/Local/Temp/XisuraAutoIdleAdmission-20261026`。原run1脚本SHA`6B877F05FA9C92FB6C60E0155758C88294F54A5D1E21C3EA09DA3F6C2408D279`；后续补记真实idle及启用前鲜读的脚本只通过语法检查，未执行。
- 策略证据根：`C:/Users/Administrator/AppData/Local/Temp/XisuraDisabledStrategy-20261026`。成功脚本SHA`9907204E68C57445FA065EDBB01884084BFC55D15BD42FF2BE1C7F79FA0E9B90`。
- 最新权威：`candidate-admission/auto-toggle/response1/completed-boundary.json`；新鲜原值`fresh-after.json`；session `2548b75e-3c92-4c2e-839d-6e8e0d18bad1`。当前无候选，正式服务仍停止。

## 下一动作

真实闲置满足既有300秒且输入时间停止刷新后，按[单点执行顺序](../progress/designs/2026-10-26-auto-trigger-next-step.md)测试。首次配置发布重编译不算idle；准确原值/五份配置原字节恢复后才进入下一点。未满足时不反复启动候选、不开自动化等条件；可继续独立的关闭状态配置入口验收，不把它代替真实触发。Fan/OEM、Turbo两子档及实体/总验收继续保留。

附件登记：E-10736–E-11068，共333份冻结附件；两证据根各有attachment-index.csv。包含失败、准入拒绝、恢复、脚本原版本及未执行修订，不按文件数量计完成。

下一可独立推进的关闭状态入口：AUTO-05 AC办公映射，正式GUI Office:2→Office:1→Office:2并逐点保存/核对；只验证编辑/保存与AUTO关闭时零硬件写入。先规定精确偏好/服务配置允许差异和备份CAS，再做一个点；准确恢复后才处理其他映射。真实idle达到300秒时回到既定触发验收，不把映射入口算触发。
