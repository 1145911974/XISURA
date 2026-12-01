# 原活客户端跨服务明确退出

阶段4整项0/6；本单元软件链已验证，当前真实旧Active未收尾。

## 改动与证据

- 客户端只允许`endClientSession`跨服务发送。execute/Begin/Configure仍受原ServiceInstance绑定限制，不更新绑定。
- 服务端由真实pipe身份构造内部关闭上下文，精确核原sessionId/SID/登录会话/PID/出生时间。原进程明确End要求Running；worker仍要求Exited。
- 原scope/serviceID/epoch不改；boot/power/device/原文件检查保留。初检、恢复前及每次硬件dispatch前重验进程；恢复scope在finally撤销。仅关闭，绝不授予旧handle编辑权限。
- 同服务失效epoch仍拒绝，包括已Completed会话；跨服务匹配Completed请求只返回原回执。失败沿原Closing/父计划续跑，可在进程真实退出后交给worker。
- RED为真实客户端重连后End被EnsureCurrent拒绝。首轮GREEN通过；扩展回归首轮7通过/1失败是旧handle编辑返回RecoveryRequired而非测试误期Rejected，修正预期并明确断言NoMutation/写数不变。
- 最终`explicit-verified-stale` **8/8，零跳过**：4新增明确退出方法，原身份/同服务epoch1，worker活进程保护1，新捕获持久化2。真实pipe使用模拟硬件provider，无实机写入。首次RED、失败及最终日志/TRX均保留。
- 独立Sol审查正规关闭入口未发现明确缺陷；随后同服务Completed检查顺序补强及最终8项由root验证。没有用本轮结果代替实际窗口或硬件验收。

## 真实会话仍保留

原GUI42220继续存活，原Active `e7ddb8e4-516a-4f48-8178-d5c5c665624f`、原日志保持，未启动新后台/候选，未强杀、未调参。实际旧DLL中WriteMessageAsync仍包含End检查；`legacy-client-il-strings.json`记录PE元数据方法字符串及DLL SHA256。源码改动不会改变已加载DLL。

PrototypeWindow托盘Exit必须End成功，失败恢复窗口；X只隐藏。没有安全重绑入口。当前旧GUI不能正常发送跨服务End；worker也不能接管Running进程。此约束单列，不以新测试通过宣称旧进程已可退出。

原journal仍属于先前Completed服务/epoch，Fields0/Unresolved0；严格PriorScopeMatches继续拒绝。新捕获范围修复及本轮明确End均不迁移该旧范围。

## 下一步

先按[零写收尾设计](../progress/designs/2026-10-24-legacy-empty-session-completion.md)闭合旧空scope兼容的软件合同；实际旧会话须满足可信关闭入口，仍保留待办。不得伪造Exited/服务身份，不改原scope，不清日志、不覆盖旧快照。随后最新候选正式运行、原会话后验及同候选重开，最后H08c逐槽效果/立即精确恢复。

附件根：`C:/Users/Administrator/AppData/Local/Temp/XisuraV35LifecycleAdmission-20261024`。本单元`explicit-*`日志/TRX、`Run-ExplicitRegression.ps1`、`legacy-client-il-strings.json`及`explicit-frozen/`保留作差异核验和接续。服务产物已变；GUI当前运行版本仍旧，不称同候选已集成。
