# 强冷固件标志的中断记录（13:12）

生产源码接入，未部署或写入本机MI/EC；不代表跨服务接手已完成。

- 原ControlExecutionJournal新增FanFirmwareRecovery，含可信服务/硬件epoch/客户端/SID/身份、OriginalBefore、最近Before/Target/Observed与Restoring。当前已知协议中，仅实际读到1而需要关闭时才执行1→0并建立记录；原值0不写、不创建此记录，恢复对象仍是原来读到的1，不是为所有机器指定默认值。
- WriteStrongCoolingLocked在现有MI写前原子记录Observed=null，写及现有读回成功后再记录目标确认。记录/归属验证失败不开始MI写；首次原值及scope不替换，普通父记录和NoMutation进度保留该证据。未知值/无效观察拒绝，鲜盘/缓存、capture及fan归属校验沿用生产门禁。
- Restore保留原内存值直到持久成功；写未生效且当前已经等于原值时，只补恢复前/后的确认记录，不重复MI写。读回失败仍留下未确认步骤，外来capture不能重试。未把新服务的空内存自动填成恢复权限。
- End的Completed门槛新增本会话固件证据已恢复并确认且scope完整一致；归档包含固件证据。EC/固件共用原完整会话归档的身份/设备key/步骤/GPU门禁，分别核对精确记录；新scope替换固件证据需原终态+归档完全匹配。

新3有效红测后修复，补日志损坏/写前拒绝1项并扩展End归档；最终10/10（假MI4、原强冷2、End归档1、普通/自动风扇2、factory门禁1），服务/依赖编译和diffcheck通过。首轮fixture Path名字遮蔽导致编译错误已修正，fan-firmware-red.log保存后续有效行为红测。假总线在每次native写入口检查磁盘Before/Observed/scope；覆盖原值0/1、读回丢失、归属变更、写未生效零重复写、坏日志/观察值原文保留，以及未确认固件阻止Completed/坏归档不替换/新scope保留旧归档。

全部native MI均由FakeBus替代，未初始化实际EC驱动或进行系统睡眠。13:12十本机配置/原GPU journal SHA256不变，无真实会话文件、候选/host0、109Stopped/Disabled。证据C:\Users\Administrator\AppData\Local\Temp\CpuProtocolAudit\fan-firmware-{red,green,final}.log及fan-firmware-boundaries.json。GUID测试目录自清，必要C:构建/日志保留，不重试历史拒删。

仍待旧服务epoch接手：必须独立核验原capture/本机恢复键/进程出生、启动和电源连续性/新鲜读回，再按原记录有限恢复；不能改epoch或仅凭日志推断已写入。跨进程原生访问非原子，外部同值更改无法归因，不宣称完全消除竞态。未决CPU/模式/复合预设、原生只读缺读/通用弹窗、完整候选正常/异常退出实机及全部用户验收继续。不安装发布。
