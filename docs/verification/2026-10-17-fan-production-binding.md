# 生产EC检查点绑定与会话归档（12:46）

已接入生产源码；未部署、未操作实机EC，跨服务恢复仍未开放。

- CreateFanTransport从原journal核验鲜盘/缓存、ClientControlSessionStore冻结capture、身份及fan字段RecoveryScope，读取可信服务/epoch/会话/SID后创建检查点回调；缺失、外来或Completed捕获在native Open前拒绝。MI强冷值写前也核验同一归属。无journal的既有fake/legacy路径保持原行为。
- 回调每次复核capture/原字段和鲜盘，不依赖请求线程的临时上下文，覆盖定时更新与释放。Closing仅允许观察/归还原初始化位/清零目标及请求位，拒绝继续提交非零目标。生产transport同时冻结provider内部暂停代次和生命周期对象/版本；变更后旧回调及值访问失效。测试仅切内部布尔门禁，没有系统睡眠或恢复操作。
- 同会话创建新transport须上一租约Released/Unchanged；第一次新鲜寄存器基线必须匹配上一预期受管位，日志仍保留该会话首次基线。上一Released后的零写入检查点继续表达已交EC自动，避免误将会话首次非零目标重新标成Unchanged。
- End要求本会话EC证据完整归属且达到Released/Unchanged，才可清所有权并Completed；归档包含精确FanEcRecovery。不同scope替换须上一终态及原completed-client-sessions归档一致、会话/设备恢复键/身份/epoch匹配、恢复步骤全Verified且GPU就绪。缺失/篡改归档不覆盖原scope；下一会话保留旧归档。旧服务epoch仍不授权普通指令或恢复。

生产factory新3先红，补End/归档1；最终10/10（新4+原日志3/transport1/End2），服务/依赖编译及diffcheck通过。真实Windows provider的factory/MI前置门禁通过反射调用，但**没有调用实际transport.Open**；回调输入及EC来自模拟数据。End模拟provider覆盖未终态保留→确认后Completed→新捕获→坏归档拒绝→原归档精确保留/新scope替换。归档缺证据、坏会话类型、设备键错配和Released篡改均被拒绝；回调Closing拒绝目标、Completed拒绝、内部暂停代次失效及原基线保持通过。

证据C:\Users\Administrator\AppData\Local\Temp\CpuProtocolAudit\fan-production-{red,green,final}.log和fan-production-boundaries.json。12:46十原配置/原实机GPU journal SHA256不变，无真实会话文件、候选/host0、109Stopped/Disabled。GUID测试目录自行清理；必要C:构建/日志保留，不重试历史拒删。

后续：MI原始强冷标志的中断持久证据/重试尚不等于已补齐；现有原基线来自冻结capture，不能泛化为任意MI中断可恢复。旧服务/硬件epoch接手仍须原capture、启动/电源连续性及字段CAS，未决模式/CPU/复合预设继续；自动编译风扇路径需进一步集成覆盖。普通权限原生读回、通用只读弹窗、完整候选正常/异常退出及全部用户验收仍待，不安装发布。
