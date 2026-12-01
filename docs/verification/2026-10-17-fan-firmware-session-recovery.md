# 风扇退出恢复原固件标志（08:18）

源码修复，未部署/实机验收。

- 原End固定要求StrongCooling=false，与provider释放EC后恢复启动固件标志1冲突。fan退出步骤现持久化FanStrongCoolingTarget，取冻结启动快照；验证无程序风扇计划、EC两目标/控制位释放、初始化位恢复，并核对原固件强冷状态。恢复原MI1不调用EC68/68强冷。
- 启动强冷未知或旧fan恢复步骤缺目标时保留BaselineUnreadable，不猜0、不释放后冒充完成。没有本会话风扇归属仍不处理外部风扇。
- 显式关闭强冷改用已验证的MI准备路径：只在需要改1→0时捕获恢复依据，并保留到Release；已经0且无旧归属不创建无意义的0恢复租约，避免阻塞后续风扇命令。已有EC控制关闭前仍先释放，锁序不变。

新增3方法先红，最终10/10（新3+旧7），服务编译/diffcheck通过。End模拟覆盖启动原标志1、开启/关闭、释放拒绝/重试、重复退出、未知启动基线；真实provider配注入MI覆盖关闭0/1、EC transport未创建、完整Release原标志、写后读回丢失后不重复写；旧回归覆盖整体退出、快捷、会话租约、进程保护、MI外改、固件请求位消费及部分Clear。全部性能/MI/EC写入为模拟，未访问实机WMI/EC或初始化驱动。

证据C:\Users\Administrator\AppData\Local\Temp\CpuProtocolAudit\fan-firmware-session-{red,final}.log及fan-firmware-session-boundaries.json。10配置不变，候选/host0、109停禁用，原GPU journal时间/fields/unresolved不变。本轮无实机参数读写。测试GUID目录/空根清除；C:必要构建及日志留作后续集成证据。

接续：原GPU journal/原生模式中断、其他并发恢复、服务重启旧会话/客户端重连、完整候选正常/异常退出实机验收及全功能总账。不安装、不发布。
