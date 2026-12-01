# 风扇租约与退出竞态（08:03）

源码修复，未部署/实机验收。

- 租约原来只绑定IPC ConnectionId，管道finally会在客户端仍运行或冻结→恢复的间隙释放风扇。新增fanOwnerClientSessionId，与已有连接owner一起取得/回退/清除；会话租约的管道断开不写硬件，完整End或确认进程结束后的同一End负责释放。无会话的旧连接路径保留原清理行为。
- End原来无条件创建fan步骤；真实provider未管理风扇时通常无EC快照，释放又不会创建快照，导致退出失败，也可能清除外部EC目标。现在只为本会话的fan字段/租约创建恢复步骤；未管理风扇不声称已核验EC自动，也不清外部控制。
- 所有租约变化仍在hardwareGate/fanGate原顺序内，旧连接清理不能穿过会话恢复。成功完整恢复清租约，失败保持证据。未改EC协议或温度保护。

新增3方法先红，最终10/10（新3+既有7，含进程保护增加风扇覆盖）；服务编译/diffcheck通过。覆盖同进程双管道重连、冻结→End与管道finally竞态、一次释放/重复退出、无EC读回及外部EC保持、确认进程Exited才释放、旧连接归属/失败重试/新鲜EC释放读回。均模拟provider，不读写实机EC。

证据C:\Users\Administrator\AppData\Local\Temp\CpuProtocolAudit\session-fan-{red,final}.log、session-fan-boundaries.json。文件/进程核对10原配置未改、候选/host0、109停禁用、原GPU journal时间及fields/unresolved不变。测试临时GUID目录和空根清除；C:必要构建/证据保留供后续集成。

仍待：**已管理**风扇的寄存器被外部改写后的精确归属/CAS、provider定时器与释放的部分写恢复；原GPU/模式中断、服务重启旧会话/客户端重连、完整候选正常/异常退出实机验收及全功能总账。不安装、不发布。
