# EC写前检查点与原日志组件（12:27）

组件已实现，**生产CreateFanTransport尚未传入回调**；无实机EC读写或跨服务恢复授权。

- BldingFanEcTransport可注入同步检查点回调。捕获首次4寄存器原值，核对时记录当前预期；每次值事务前先记录预期目标及中断前/目标候选，回调失败阻止下一次值写。快照完全脱离可变字典。Clear核对成功并持久记录Released后才丢弃原初始化位/HasWritten；存储失败保留内存状态供重试。无回调的现有路径沿用原行为/IO次数。
- ControlExecutionJournal新增可选FanEcRecovery：服务/硬件epoch、客户端会话、SID、硬件身份及Baseline/Expected/Pending/Released。内部Record方法核对原journal当前fan字段及RecoveryScope，鲜盘与缓存一致才原子存储；首次基线/归属不能替换。普通父记录进度和NoMutation更新保留该证据，未新建替代journal。
- 校验完整4寄存器、候选集合及目标关系；Released要求双目标0/控制请求位清除/原初始化位一致。损坏文件加载拒绝、原文保留；缓存不能覆盖外部损坏记录。未新增IPC。

新增transport3先红，journal2先NotImplementedException红；最终10/10（新5+旧5），服务/依赖编译及diffcheck通过。模拟端口验证检查点先于每次值写、失败零后续写/释放持有重试、快照分离；临时原journal验证重开/父进度/NoMutation保留、外来服务/epoch/SID/设备/会话拒绝、基线不替换、坏寄存器/候选/Released拒绝及原文不丢。回归暂停零IO、部分写归属、清除读回/无关位保护、自动上限重获及固件请求确认。没有初始化实际驱动、读取或写入实机EC。

证据C:\Users\Administrator\AppData\Local\Temp\CpuProtocolAudit\fan-checkpoint-{red,final}.log、fan-checkpoint-journal-red.log及fan-checkpoint-boundaries.json。12:27十原配置哈希/原实机GPU journal SHA256不变，无真实会话文件、候选/host0、109停禁用。GUID测试目录自清；必要C:构建/日志保留，不重试旧被拒清理。

接续必须完成：生产回调的可信上下文绑定（含timer/释放/MI原强冷值）、检查点先写于EC初始化、仅捕获但未值写时的NoMutation证据收敛、完成/新会话归档门禁，再接手旧服务会话。现有方法拒绝任何不同scope替换，Released亦不授予新会话接管。该组件不能称生产已持久恢复风扇或全目标完成。其他启动/电源连续性、未决操作/模式副作用、实际退出和总账仍待；不安装发布。
