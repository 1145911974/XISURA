# 灯光检查点与退出接续

- 用户最新决定：灯光仅运行期间关闭，完全退出仍按原规则恢复；休息期间按推荐方案自主推进。覆盖10/25 23:20暂缓退出记录，不改变禁测及安装发布门槛。
- 原会话 `90c51ea1-96d4-4587-84f0-e072fc095b55` 已真实 TrayExit；plan `842bc60d-073e-472a-a2a7-27af5eef0d11` 为 Completed、5/5 Verified、GPU ready。Service/GUI均退出。
- 原监护在历史灯光 PendingStep 残留处拒绝；后续监护以 `Get-Process.ExitCode=null`误报停止非零。后台日志明确正常 shutdown、sensor cleanup；退出码未知，不能记为0。
- 00:19普通令牌采集缺少硬件权限，13组比较不通过，不作为硬件漂移依据。随后经正常 RunAs 启动同一只读 getter，退出0；独立13/13组控制状态与原 capture 一致。未调参或人工恢复。
- 原 journal fields/pages/unresolved/recoveryScope fields均空；仅保留原成功 `setLidLogo(false)` pending，operation `a3daece7-4abd-43cc-aa1d-440ea3eb888c`。未手工清除、未改epoch、未重放。
- 源码修复仅成功Applied、无Error、明确Mutation、同operation且无Unknown归属的灯光命令完成后清PendingStep；不提升 SubmittedUnverified。已有10方法全部通过（root.trx），本轮复用，不重测。
- 正常Begin可归档已完成原会话并新建空执行状态；worker不重放历史Completed命令。候选准入须绑定本次17文件边界及精确历史checkpoint，不能任意放行pending。

证据：`C:/Users/Administrator/AppData/Local/Temp/XisuraModeAckFreshness-20261025/office1-admission/post-exit-readonly-20261026/`，含 `fresh-after-elevated.json`、`elevated-control-comparison.json`、`completed-boundary.json`及17份快照。原失败result保留。测试证据：`C:/Users/Administrator/AppData/Local/Temp/XisuraLightingCheckpoint-20261025/root-results/root.trx`。

当前阶段4仍 **1/6**，仅LIFE4-03完成；01/02/04/05/06部分完成。本次不新增预设槽验收。下一：修正版真实启动、验证旧会话自然归档/新Pending为空/原值保持，再Office:1单点及立即准确恢复。无法独立确认的实体效果留最终用户验收。

## 修正版实际重开及首点收尾

- 正式Service/冻结GUI实际启动，session `be2fca79-bb00-48ed-8f19-cad8b2a28423`、epoch `639285422309926350`；正常Begin归档原90c51ea1并以生产SHA绑定，新pending/fields/batch/proof为空。在线hello/getDeviceState绑定service/session/epoch通过，13/13保持；真实主页及性能预设选择器截图已检查。
- 首个启动监护恰逢归档替换文件的短暂缺失而退出；原失败result保留。核实原PID/出生时间后接续监护，未另启Service/GUI，未手改journal。后续读取仅对已证明归档过渡的缺文件/共享冲突有界重试。
- Office:1真实UIA单次应用后，旧测试对AUTO文件SHA变化误报。后台手动模式操作合法地把revision47推进到48；configuration仍disabled、presets空、recovery null，owner及MaxValue手动接管栅栏保持。finally于单次Invoke后约3.5秒完成正常退出，不把临时状态留给下一对话。
- 原计划 `5cdbd5e6-4168-44e2-a439-8f958771416f` Completed、12/12 Verified、GPUready；Host正常退出0、sensor cleanup完成。最终独立13/13原值一致、preferences原SHA一致，候选/管道均无运行实例。`final-boundary.json`及17快照冻结这一权威终态，历史cpuWriteBatch/windows证明保留，不当未决归属或重放依据。
- 本次槽验收未计通过：独立中间读回尚未进行就触发恢复。旧脚本另有过期期待：当前factory-v7明确CO/AC/DC Keep，不应要求−30/3200/2400；Partial及native SubmittedUnverified不更新确认预设偏好是既定行为，不据此判应用失败，也不伪升Confirmed。
- 接续先按当前预设意图修正单槽监护，不重建产品；每点新鲜前值、单次GUI应用、独立观察、立即真实退出恢复、独立13组后验，再开始下一点。Partial仅记流程观察，不记完整硬件或整阶段通过。

本段证据：`C:/Users/Administrator/AppData/Local/Temp/XisuraLightingCheckpoint-20261026/candidate-admission/`。关键附件：`final-boundary.json`、`latest-gui-admission/adopted-monitor-result.json`、`adopted-final-control-comparison.json`、`online-state-result.json`、`office1-test/evidence/root-fallback-verified.json`。失败result及监护源码保留供追溯，不改写为成功。
