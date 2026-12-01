# HOME-02：失败字段被外部改变后不能误完成原分支

证据：`C:/Users/Administrator/AppData/Local/Temp/XisuraTurboSkippedRetry-20261024`。阶段4/7 active；70项完整保留。前两单元证据不修改。

真实复现：R1 CPU恢复成功、Fan明确失败；外部将Fan改为Fixed4700。新R2因当前Fan不再匹配B最后写入而跳过strategy，却仍恢复native并Applied／退役B。`red-external`准确失败在external-fan场景的RecoveryRequired预期／Applied实际，记录R2仅SetPerformanceMode命令。

生产仅新增3行归属门槛：当本次是失败字段续跑且仍有原B／TurboBranch归属，即使页面只有Skipped而无Error，也视为尚未恢复，不发native、不completed。仅限制失败字段续跑；首次普通release保留外部编辑的既有合同不变。

测试只扩既有guard方法，不新增方法；`green-external` **7/7，0失败／跳过**。外部4700、Turbo、原B归属保持，R2 RecoveryRequired／NoMutation／零命令。前两单元正常续跑、原手动归属、native失败、reader不足、Unknown、丢回包、外部代际保护均回归通过。root核TRX／815输入／17保护文件／产物hash，独立审查另附。

初始`red`／`complete`／`final`中unreadable场景不是有效产品RED：只改fake ReadFan未更新runtime缓存capability，实际仍允许正常恢复Fan。撤回该场景，不据其声称已验证读回未知／能力变更；原日志保留。有效`red-external`另有独立输入与TRX，最终只有外部改变的真实已确认场景。

最终host构建0警告／错误，未启动；复用前轮已实际离线启动的GUI（源码／依赖未变，895文件hash确认）。无候选进程／IPC、参数写0，未安装发布。

当前只补“外部变更后原失败字段仍归B”的跳过门槛，非所有Skipped／Partial策略、持久恢复或实机验收。下一HOME-03迟到reply交错fixture按已登记E-7961–7965合同推进；未确证缺陷前不改生产。原未知EC／1060／AUTO及立即准确恢复规则不变。

生成目录清理同类操作此前被自动审批拒绝（“blocked by policy”），本单元不重复尝试；仅保留必要候选／证据及因拒绝未清的生成缓存，旧拒绝目标不动。
