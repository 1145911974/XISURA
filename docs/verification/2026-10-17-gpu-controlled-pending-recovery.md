# GPU部分写受控恢复（08:47）

源码接入，未部署/实机验收。

- RecoverPendingGpuAsync只使用原GPU父scope及新鲜磁盘GpuAttempt。核对SID/session/epoch、设备/adapter、完整P0/header/电压及127点表，只接受Before/Target值；P0类型还接受已验证的驱动重建0表。不能把无法解释的值当成本程序所有；外部同值不可辨，非配合驱动无原子保证。
- 恢复目标固定最近Before，保留父首份及最近尝试记录。写前两次读磁盘/比较原attempt，重复核对实际状态、AC、有限温度<75及当前核心范围；仅在需要时写P0，再恢复邻接表。完整新鲜读回/adapter/上下文释放/生命周期核对后清本地flag；原journal继续未决，交End整体核对后解决。恢复自身部分写仍在原候选状态集合内，可重试。
- End执行前/结束前的provider检查可调用受控恢复，继续复用同父admission；可信NoMutation不冒充新硬件写。Adaptive转发，Readonly封锁。End先比较磁盘/内存原日志，缺失/变化不从缓存重造；只读Reconcile也核对新鲜磁盘step及Before。

验证：新4中3先红，最终10/10（新4+旧6，扩充只读/桥），服务编译/diffcheck通过。真实provider+fake NVAPI覆盖core/memory/vf部分写、恢复本身再次中断、显存已恢复0后不还父1000、幂等和原journal保留；scope/adapter/P0/表/header外改、日志缺失、AC/临写前断电、75/NaN温度、驱动范围变化零写。End模拟证明原父scope、零写不误标、原日志缺失拒绝不重建。其余只读核对/退出检查点回归通过。GPU/供电/温度全部模拟，无实机数值读写。

证据C:\Users\Administrator\AppData\Local\Temp\CpuProtocolAudit\gpu-pending-recovery-{red,green,final}.log及gpu-pending-recovery-boundaries.json。08:47文件/进程核对10配置不变、候选/host0、109停禁用，旧GPU journal时间及fields/unresolved不变。测试目录/空会话根清除，必要C:构建/证据保留供后续集成。

仍待：**普通手动GPU失败早于End**时，须先以其原operation恢复/核对归属，再编译End；目前exitUnresolvedPriorOperation仍拒绝，不能换父操作冒充。服务重启/旧epoch策略、模式中断/并发、普通GPU温度非有限值校验复核、客户端重连、完整候选正常/异常退出实机验收及全功能总账。不安装、不发布。
