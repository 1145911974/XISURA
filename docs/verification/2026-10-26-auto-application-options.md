# AUTO-11：应用规则选项与草稿

阶段4仍 **1/6**（03完成；01/02/04/05/06部分完成）。复用 `XisuraKeepExit-20261026` 配套候选；未改产品源码、未重建。

证据根：`C:/Users/Administrator/AppData/Local/Temp/XisuraApplicationOptions-20261026`。

| 轮次 | 结果 | 收尾 |
|---|---|---|
| run1 | UIA重复枚举同一运行时身份；监护误用不存在的 `SelectionPattern.GetCurrentSelection()`，失败保留，不判产品缺陷。 | 取消草稿、正常托盘退出；偏好原字节未变，服务Stopped、无管道。 |
| run2 | 按完整 `GetRuntimeId()` 去重，以 `.Current.GetSelection()` 读取选择；范围“仅前台→运行中（含后台）→仅前台”、目标“办公→狂飙→游戏→办公”、活动开关往返通过。加入草稿后重开，准确保持 `notepad.exe / ForegroundOnly=true / Target=Office / RequireActivity=false`。 | 取消、正常托盘退出；`completed.json` 与 `options-result.json` 通过，偏好未变、服务Stopped、无管道。首次托盘回调未就绪，仅重试同一存活进程，未重启。 |

本轮未点“保存方案”、未启动目标应用、未启硬件后台、未发硬件命令。只证明真实选项与草稿保持，不能外推非默认选项持久化、服务发布或自然应用触发。硬件恢复权威仍为 `XisuraDisabledApplicationRule-20261026/candidate-admission/auto-toggle/run2/completed-boundary.json`，离线结果不替代它。

下一步：AUTO始终关闭，保存上述非默认规则→重开核验→删除并保存→立即恢复五配置原字节；监护须核新候选SHA、13组原值、17文件边界与真实退出。之后再准备自然应用触发单点；不重做已过五映射、idle、默认规则基础链。SET-06连后台保留退出、Fan/OEM、Turbo子档、AUTO负载/温控/DC/Follow及用户总验收继续待验。不安装发布。
