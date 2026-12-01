# 固件请求位与MI强冷恢复（08:14）

源码修复，未部署/实机验收。

纠正08:10的过严假设：已有StrongCooling适配明确固件会消费0x0B20请求位，不能要求写后0x0A持续置位。EC比较现在允许已提出请求的1→0确认，仍以两目标与初始化位读回验证写入；已确认清位后出现新的0→1请求拒绝覆盖，目标外改仍拒绝。无法把外部恰好清同一位与固件确认区分，不能声称硬件原子CAS。

MI RestoreStrongCoolingLocked：先读回；当前等于恢复目标则幂等完成；需写回时必须仍为本程序管理期间留下的0，外部1/非法/未知保留原恢复记录。写后核对失败不清fanPreviousStrongCooling；读回恢复后重试可识别已达目标，不重复写。

验证：固件消费位用例先红，MI外改用例先红；最终10/10（Blding端口9方法+MI恢复1分组方法）。MI覆盖外改、非法值、已达目标、正常恢复、写后读回丢失、硬件忽略写入及各自重试/幂等；其余EC归属/部分写/暂停/限速重接管回归通过。只注入内存端口/MI transport，不做真实WMI/EC访问或驱动初始化。服务编译/diffcheck通过。

证据C:\Users\Administrator\AppData\Local\Temp\CpuProtocolAudit\fan-ack-{red,final}.log、fan-mi-restore-red.log、fan-ack-mi-final.log及fan-ack-mi-boundaries.json。10原配置未改、候选/host0、109停禁用、旧GPU journal时间/fields/unresolved不变；无本轮实机参数读写。无新临时目录；C:构建/日志保留供后续集成证据。

仍待整条风扇退出：启动前固件强冷为1时，End固定要求StrongCooling=false与provider恢复原标志1冲突；显式关闭强冷目前会清fanPreviousStrongCooling，可能丢失退出恢复1的依据。应释放本程序EC目标、恢复原固件标志，不能用EC满速冒充恢复MI原值，未知仍保留。然后GPU/模式中断、旧服务会话/客户端重连、完整候选实机退出及全功能总账。不安装、不发布。
