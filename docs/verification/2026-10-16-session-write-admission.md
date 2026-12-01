# 会话写入校验与退出收敛（第3阶段前半）

- HardwareCommand新增可空ClientSessionId；ProtocolJsonContext已有WhenWritingNull，旧指令不新增null字段。Dispatcher仅从管道传递可信ClientIdentity，Coordinator显式携带到硬件门内，不使用容易外溢的请求AsyncLocal保存身份。
- 已捕获会话时，执行前及硬件门内都核对会话GUID、SID/登录会话/PID/创建时间、服务/设备身份及epoch；校验先于旧结果重放，防止同SID其他进程取用旧OperationId。服务内部已登记自动操作及当前会话的内部预设发布沿用受限路径；IPC客户端不能伪造内部调用。
- FreezeClientSessionWritesAsync先关闭新指令入口，再等待已有硬件门。正在执行的事务可收敛；排队及之后的工作在门内拒绝。取消等待、落盘失败仍保持禁止写入；可信重试可继续。Closing持久化、禁止Begin重开；此方法尚未暴露为用户退出操作。
- 快照WriteAsync现在返回脱离提供者可变对象的副本供缓存。更新必须保留完整捕获内容，只允许Active→Closing；损坏/未知版本/身份替换/丢失文件都保留并拒绝，不从缓存重建或覆盖。Closing重试也检查磁盘。Begin重连同样拒绝已捕获快照丢失/变化，避免重采调节后值。
- `requireClientSessions`为运行时显式开关：测试覆盖启用时无会话拒绝；默认暂false以便现有客户端联调。即使false，Begin成功后仍强制绑定。**Program尚未启用强制开关、客户端未发送会话GUID，当前运行旧候选无新规则。最终集成必须启用；这是进行中迁移，不是最终兼容降级。**

验证：新增7个关键方法，补跑原会话3个方法，共10个不同方法最终都有通过记录。先5红→5绿；复查新增快照保护与内部发布两项；快照保护捕获真实错误，内部发布初稿使用无效空目录，后更换为有效灯光预设（该次失败不作为行为红证据）。最终组合9通过/内部发布因上述fixture失败，修正fixture后该项单独通过。覆盖身份/重放、排队并发、取消重试、IO失败/旧epoch、强制会话、快照保旧、服务内部发布范围；假硬件无实机写。Contracts/Service编译成功，diff --check通过。未运行全套；最终全功能阶段仍需全套验证。

证据：`C:/Users/Administrator/AppData/Local/Temp/XisuraCpuProtocolAudit-20261016/session-admission-{red,green,review-red,final,catalog-final}.log`、`session-admission-stage-final{,-summary}.json`、`session-admission-stage-boundaries.json`及只读核对脚本。10原配置哈希一致，CO−50/PBO1/AC/DC4700；累计硬件仍6、禁用自动元数据2，原journal未决0/归属0，真实exit-defaults不存在。host3704/客户端8180路径匹配、109停止禁用。

未完成：会话字段归属/最近写入CAS、退出策略绑定及启动自动写入屏障、旧journal有效归属且会话文件丢失的恢复门禁、真正End执行/逐项读回/失败留存、进程结束保护、PrototypeWindow调用及实机验收。CO本机覆盖与GPU官方复位是明确退出目标：即使本轮未改该项，也不能简单以“无归属”跳过；可用启动值作为未调节字段的比较基准，外部变更仍需拒绝覆盖。其余字段恢复本次启动读回，未知不猜，风扇EC。不能把只完成校验/收敛称为已恢复。

测试GUID目录由fixture释放，父目录为空；构建留C:用于接续联调，无新安装发布。历史被拒清理不重试。
