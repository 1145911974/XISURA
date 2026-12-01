# AUTO-11：非默认应用规则保存与恢复

阶段4仍 **1/6**（LIFE4-03完成；01/02/04/05/06部分完成）。复用SET-06配套GUI/Service及1326输入、1008产物清单；产品源码未改、未重建。

证据根：`C:/Users/Administrator/AppData/Local/Temp/XisuraApplicationOptionsSave-20261026/candidate-admission`。

| 单元 | 结果 |
|---|---|
| 准入 | 原边界E-11937 SHA一致，17当前原件SHA一致。六份04～09历史副本缺失，改从已登记且实算同SHA的 `XisuraPboGuiLifecycle-20261023/originals/0～5` 复制到本轮独立目录，不补写旧文件；新边界及逐文件来源另存。独立getter旧目录缺失依赖按既有登记哈希找回，70个同SHA文件冻结为本轮只读运行目录。 |
| 脚本修正 | 正确闭合UIA数组后按运行时身份去重；偏好严格按模型顺序插入 `KeepChangesOnExit=false`；托盘尚未就绪时仅有限重试同一进程。PowerShell解析通过。未修改产品。 |
| run1 | 保存操作前，监护误判旧归档补默认字段。独立结构比较证明原session完全一致，原恢复计划仅新增 `keepChanges=false` 及三个 `retained*=null` 字段。原失败保留；真托盘退出5/5、HostExit0、13组一致、17文件及副本匹配，未继续操作。 |
| run2 | 用run1完整新格式边界继续。真实GUI添加 `notepad.exe / ForegroundOnly=true / Office / RequireActivity=false`；加入草稿不落盘→保存→完整偏好/服务配置精确匹配→编辑器重开保持→删除→保存恢复，通过。AUTO及四Follow全程关闭，KeepChangesOnExit=false；generation0，无硬件写入归属。 |
| 独立后验 | 真实TrayExit Completed5/5、GPUready、GUI退出、HostExit0；13组可编程控制一致、五配置独占CAS恢复原字节，17当前文件/新副本SHA一致。正式服务Stopped、无管道/候选。`FullGpuSnapshotEqual=false`，不称完整GPU快照相等。 |

最新硬件恢复权威：`auto-toggle/run2/completed-boundary.json`，session `7a194933-e853-47b3-95db-2d3a9c9da345`；独立复核见 `root-independent-review.json`。此前默认规则和UI选项检查不重做。

本轮没有启动Notepad、没有启用调度或发送模式/性能/灯光命令。只证明非默认规则编辑、持久化、发布和删除恢复；自然应用触发仍待。下一准备现有Explorer进程的真实上下文单点，保持原阈值、无合成上下文、无目标应用启动/终止；须额外取得决策原因及application条件计时，独立确认Office实机模式后立即停止并准确恢复。

SET-06连后台保留退出/重开，Fan/OEM、Turbo子档、AUTO负载/温控/DC/Follow、实物及用户总验收继续待验。不安装发布。保留本轮只读运行目录、独立快照与失败/成功证据供下一点准入和恢复；不重试此前被拒绝的清理。
