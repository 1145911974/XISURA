# 阶段4：剩余跨模式槽与恢复合同

2026-10-25用户新决定：本文将完整隐藏写集合、STSM/CMEN/FNQS精确逆作为模式验收前置的要求，已由[固件接管标准](../progress/designs/2026-10-25-firmware-takeover-recovery.md)替代。下文保留历史依据，不再将其当作全部任务停止条件。原模式/已知CPU与Windows值恢复、风扇实际释放及通信失败处理仍需实证；余8槽不自动通过。

2026-10-25。阶段4仍 **1/6**，仅 LIFE4-03 完成。本轮完成准入核查，没有新增实机验收通过。H08c维持 **10/18流程观察**；另有两条Turbo子档分支，不计入18槽分母。

## 剩余槽位

下列值来自已冻结槽矩阵，不是本轮硬件鲜读；写入前必须重新捕获实际原值。

| 槽 | native目标 | 显式差异及最少恢复要求 |
|---|---|---|
| Office:1、Custom1:1 | Quiet | Boost=false；恢复需原AC/DC整数枚举，不用bool代替历史2/2 |
| Custom1:3 | Quiet | Boost=true；仍会跨native模式 |
| Office:3 | Quiet | 用户修改的AC4700/DC3200/CO−30/Boost=true仍为有效意图；历史原DC4700、八核CO−50，不用CO单点结果代替槽级恢复 |
| Turbo:1、Turbo:3、Custom3:1、Custom3:3 | Turbo | Boost=true；必须补native及关联CPU/OEM/Fan的完整即时恢复证据 |

共同要求：展开12个Official字段及Keep/Set，核对当前所有者；无所有者不代表字段被可靠读取，有所有者可能发生恢复写。记录实际Confirmed/Unchanged/Skipped，不能把Partial当完整应用通过。

Turbo Quiet/Extreme子档另涉及GPU与Fan计划。源码候选分别为温度85/95、SPL45/75、SPPT55/75、DC3300/3800；Quiet还可能AC4500、Fan Auto/取消强冷，Extreme可能开启强冷。这些值受实时capability、可读原值、范围及模式保持条件约束，不是本轮下发目标。见 `HomeServiceRuntime.TurboBranches.cs:21–66`。

## 恢复合同核对

- `PerformanceController.cs:222–242`：先捕获事务及显式字段，再调用native准备回调；其成功/回滚结果不单独证明隐藏固件字段完整恢复。
- `WindowsCpuTuningTransport.cs:76–106`：native路径捕获Windows状态；仅计划含温限/SPL/SPPT时额外捕获SMU/OEM与CMEN。不能据此推导native-only路径已经覆盖隐藏Fan/OEM状态。
- 同文件当前`:126–202`（10/25归属修复后）：回放native回调及已捕获OEM字段；Windows仅恢复明确写入且归属仍有效的字段，native快照只核对，不授权整组回放。重新开启CMEN可能选Turbo，代码已注明恢复顺序。仍缺本机完整隐藏写集合与STSM精确逆合同，不能新增跨模式恢复结论。见[归属修复](2026-10-25-native-windows-rollback-ownership.md)。
- `MiCpuPowerCodec.cs:19–27`：method23读回只提供CMEN，不能把后续字节当限值。
- [既有V35 AML准入](2026-10-24-local-firmware-oem-admission.md)：ITSM=E4、STSM=F4；native0→CMEN条件序列只能构造特定组合，附带供电门限/FNQS/通知，不能作为任意状态逆操作。method8可切模式已有用户验证，缺口不是整条WMI不可用。
- [已审固定来源](2026-10-22-new-protocol-sources.md)与[V35映射审查](2026-10-24-v35-mapping-review.md)继续沿用；没有新增本机准确逆事实，不重复1060/未知6B写入或同源反汇编。

需补的事实限定为：本机native/custom完整写集合、Fan保存态与生效态关系、STSM准确恢复入口、CMEN/FNQS条件路径对原配置的恢复保证。该缺口限制上述写入准入，不代表所有独立任务停止。

## 本轮独立核验

证据根：`C:/Users/Administrator/AppData/Local/Temp/XisuraRemainingNativeContract-20261025`。

- 复用post-CO清单：1319输入、967产物逐文件SHA256/长度均零差异；无需重建。
- 最新post-CO边界17文件SHA256全部相同；候选GUI/后台/getter进程0。
- Windows只读方案列表仍仅Balanced；CPU-07没有第二个自然存在的不同方案，不创建方案制造测试。
- 本轮没有启动候选、读取硬件控制参数或写入数值；历史Balanced/PPT65/CO−50/橙色灯光不能冒充本轮鲜读。未安装、未发布。
- HOME-06/07已有单次GUI应用、独立立即恢复和完整退出后验；剩余反向GUI入口/实物效果按原计划留最终集中观察，不以重复旧单点增加进度。

本轮只生成准入报告与必要审计/冻结证据，无构建、截图或临时可执行产物需要清理。

## 接续

跨模式8槽及Turbo子档继续保留明确未验项；仅在上述逆合同有新事实时恢复该分支。独立任务按CURRENT-ACCEPTANCE的实际缺口推进；无新缺口不重复已过CO、四个Balanced槽、只读重开、Fn/触控板单点。最终候选集中补反向GUI与实物项，仍须用户总验收；不安装、不发布。
