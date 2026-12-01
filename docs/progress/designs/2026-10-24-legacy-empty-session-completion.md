# 旧空scope会话零写收尾：软件已验，真实会话待收尾

仅处理旧版本新capture未持久化空恢复范围的兼容。正规跨服务End已修，不能放宽PriorScopeMatches补这个历史缺口。

## 准入

- 来源仍为可信原进程明确End，或worker核真实Exited。当前42220仍Running且旧DLL无法发跨服务End，两者尚不满足；不伪造服务实例或进程状态。
- 原capture.PreviousCompletedArchiveSha256准确绑定原字节归档；归档Completed、全部Verified、原session有效。journal的identity/service/epoch准确对应该归档，不只检查Fields0。
- journal字段/未决/页面/模式、Windows、Fan归属及待办均空；Fan历史完整且对应已验证归档。原运行态无归属/待办。任何未知、缺失或冲突拒绝，不做硬件恢复。
- boot/power/device/capture/journal连续；新鲜多次验证CO精确向量与退出目标、GPU核心/显存/VF127零、灯光及其余可读基线。退出目标不满足时保留原Active/Closing；未知字段不补值。

## 持久与中断

1. 独立NoMutation计划绑定原capture、旧journal原字节、Completed归档摘要及固定父OperationId，保留原计划。禁止进入RunExitPlanAsync、PersistExecutionAsync及任何硬件dispatch。
2. 原子发布专用计划后正常Active→Closing→Completed。Active/Closing重试只认同一专用计划和原父；每次重新只读核验，最终提交前再核原记录及所有目标。
3. 不改旧journal/scope。不能仅把普通ExitPlan打Verified：必须显式标识无写计划，并确保普通恢复执行器拒绝消费它。
4. 完成归档、新Begin、再次End及跨服务worker都须识别该完成证明；验证下一新会话不误把旧普通计划与新归档摘要配对。不能仅修本次Completed写入而破坏后续生命周期。

## 验收

- 正例：准确归档绑定、空归属、退出目标已满足；正常状态转换和中断后同父续跑，原journal字节不变，模拟provider所有写入口计数0。
- 反例：缺/改归档、错误旧scope、任何待办/归属、外改/未知目标、boot/power/process变化，均不进入硬件dispatch、不丢原记录。
- 后继：兼容完成→归档→新Begin/Configure→新调节/退出，以及恢复worker再次启动；无误认旧计划或重写身份。
- 本实现单元最终10个关键方法全部通过，零跳过；7新方法及3项原合同回归。独立Sol窄审未发现具体缺陷，不再扩同单元测试矩阵。

2026-10-25：旧归档/journal/Fan完整关联已由主任务只读核实，20项检查全通过、17保护文件哈希保持；详见[验证报告](../../verification/2026-10-25-legacy-empty-completion.md)。RM精确PID/出生身份协作退出预检通过，未发送关闭请求；新鲜现场PPT/灯光异于原捕获，至少灯光退出目标不满足，来源待确认，不覆盖当前使用状态。原Active/GUI42220保留；最新GUI构建0警告/0错误但未运行，软件通过不计真实会话收尾。
