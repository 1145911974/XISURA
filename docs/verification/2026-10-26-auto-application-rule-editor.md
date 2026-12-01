# AUTO-11：关闭状态应用规则基础入口（2026-10-26）

阶段4仍 **1/6**，03完成，01/02/04/05/06部分完成。复用原Service/GUI，无产品源码或构建变更。

| 轮次 | 实际结果 | 恢复 |
|---|---|---|
| run1 | 新增规则局部编辑时，监护无法按SelectionItemPattern定位“仅前台”。未加入草稿、未保存、未启用；不判为产品故障。 | 取消当前条件对话框，真实TrayExit5/5、GPUready、HostExit0；13组与17文件/快照SHA保持。原失败保留。 |
| run2 | 使用编辑器原默认选项：notepad.exe、运行中（含后台）、目标游戏、要求持续活动。填进程名→加入草稿；原偏好和服务配置未提前改变。保存后完整偏好/服务规则精确匹配；再次编辑删除此唯一行→加入草稿→保存，规则恢复空数组。 | AUTO始终关闭、Presets=[]、四Follow=false，generation0、无pending/owner/batch/proof。保存、GUI删除恢复及退出后均独立13组保持；正常TrayExit5/5、GPUready、HostExit0，五配置exclusive CAS准确原字节，17文件/快照SHA匹配。 |

未启动记事本或任何目标应用，未运行游戏/造负载，未切供电/显示、睡眠或重启。FullGpuSnapshotEqual=false，仅称13组可编程控制相等。

## 范围与接续

只证明基础新增/草稿不落盘/保存/删除及关闭状态恢复。范围和目标下拉选项、活动复选框及实际应用上下文触发仍待，不将默认选项保存算它们已验。后续先定位组合框真实UIA树/选择模式，再做单点；不重做已过基础链路、不为监护增加产品控件或重建。

已过真实idle300+低负载AC→Office:1/Quiet不重复，见[真实闲置](2026-10-26-auto-real-idle-retry.md)；五目标映射关闭状态入口见[映射报告](2026-10-26-auto-disabled-mappings.md)。AC负载/温度、DC电池、Follow、Fan/OEM、Turbo子档及实物/用户总验收仍待；不安装发布。

最新恢复权威：`C:/Users/Administrator/AppData/Local/Temp/XisuraDisabledApplicationRule-20261026/candidate-admission/auto-toggle/run2/completed-boundary.json`；session `13615309-5fed-4a45-9e7a-a9aec526a3e2`，HostExit0，无候选、正式服务Stopped。

必要证据保留用于原失败审计、恢复及后续准入；不重试旧清理拒绝。脚本原件/默认选项修订分别冻结；任何未验交互继续保留。

附件：E-11855–E-12023，共169项；数量不作完成率。
