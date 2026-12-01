# EC零写入检查点收敛（12:35）

生产接入前发现并修复的边界；CreateFanTransport仍未传入生产回调。

- 检查点可能先落盘再丢失确认，EC值事务尚未开始。新增Unchanged证据，要求原4寄存器受管位与当前读值一致、无待写候选、不能同时标Released。该证据表示外部原有状态完整保留，不代表已交EC自动。
- 有回调的transport在HasWritten=false时，Clear/Dispose先鲜读核对原值并保存Unchanged；存储错误或外部变化保留驱动/快照，不写值、不shutdown。HasWritten始终在native值事务前置真，避免把尝试过的事务误称零写入。
- 已完成Released或Unchanged检查点使用checkpointSettled防止Dispose重复改写证据；每次尝试新检查点先撤销该缓存标记，只有回调确认成功才重新设定。扩充原测试发现“原始目标非零→已释放0→Dispose”曾被误报归属冲突，已修复并验证。

新3先红，原1扩充先红；最终同10方法全部通过（本轮≤10），服务/依赖编译、diffcheck通过。覆盖持久确认丢失/零值写保留外部32/35目标、不可存储/外改拒绝shutdown、Unchanged磁盘校验、原基线非零释放后Dispose，以及原检查点/外来归属/部分写/固件确认。所有EC来自内存PortBus，没有读取或写入本机EC、没有加载实际驱动。

证据C:\Users\Administrator\AppData\Local\Temp\CpuProtocolAudit\fan-unchanged-{red,final}.log、fan-unchanged-dispose-red.log和fan-unchanged-boundaries.json。12:35十原配置哈希/原实机GPU journal SHA256不变，无真实会话文件，候选/host0，109Stopped/Disabled。GUID目录自清，必要C:构建和证据保留，不重试历史拒删。

接续生产回调可信绑定：核验原capture/RecoveryScope及硬件身份，初始化及MI写前绑定，timer/释放持续同scope；同会话重开transport需核对上一终态并保留首次基线；不同会话需完整恢复证据归档后才能替换，Released与Unchanged必须区分。再接旧服务恢复，不能仅凭字段或更改epoch接手。通用只读弹窗/权限现场读回、正常/异常退出实机和全功能验收继续，不安装发布。
