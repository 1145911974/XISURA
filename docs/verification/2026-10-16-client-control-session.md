# 服务端应用会话与退出前基线（第2阶段）

- −30仅允许设备匹配的本机覆盖，无全局/型号默认。第1阶段配置组件保持不变；真实用户配置尚未写入。
- 服务只读64位HKLM MachineGuid与WMI固件UUID，结合完整硬件身份生成已有SHA256设备键；读取失败返回未知，不记录原始ID。Adaptive桥接转发该读取。
- 管道核验器从同一进程句柄取得PID和创建FILETIME，连同SID/登录会话绑定服务签发的应用会话。`beginClientSession`仅协议1.1、空对象输入；拒绝客户端提交进程/基线字段。正常及模式IPC连接重连可共用会话，其他进程、复用PID、其他SID/登录会话均拒绝。
- 在已有硬件串行门内捕获新鲜`ReadControlBaselineAsync(includeCpuAdvanced:true)`，不使用客户端持久首次基线。独立`client-control-session.json`与原ControlExecutionJournal同根，使用已有AtomicJsonStore持久化深拷贝。快照保存服务会话/epoch/设备键/进程身份及CPU、GPU曲线、灯光、模式、风扇控制读回；未知字段保持null。
- 同一可信进程重试返回原句柄，不重采已经调节的值。旧服务/旧epoch/硬件身份变化、损坏或未知schema、未决控制日志、生命周期变化及读写失败均不返回可用句柄，保留旧证据；未清空或替换原GPU恢复日志。

验证：4项先红；首次编译因测试参数int/ushort不匹配失败，修正后才计行为红。初次实现3通过、1发现InvalidDataException未转换为RecoveryRequired；补齐后该项通过，并通过现有持久管道不阻塞重连回归。共10次测试执行，5个不同方法最终均有通过记录。服务/Contracts编译成功；diff --check通过。

覆盖：新鲜/高级字段读取、可变字典/曲线快照、零硬件写入；同进程跨连接复用及外来进程冲突；旧服务/epoch/损坏/未来版本原文件保护；缺身份/设备键、取消、读失败、生命周期变化、目标不可写；真实Dispatcher协议/载荷路由。假硬件与隔离Temp目录，不是本机退出恢复验收。测试创建的GUID目录由fixture释放，父目录为空；保留C:构建供后续联调，历史被拒清理不重试。

现场只读：host3704/客户端8180路径匹配，109停止禁用；CO−50、PBO1、AC/DC4700，10原配置哈希一致，exit-defaults目录不存在。原累计硬件命令6、禁用自动配置元数据2，原journal未决0/归属字段0。本轮0新增硬件指令。首次非提权观察读不到进程路径而守卫拒绝；提权只读核对通过，无进程替换。

证据：`C:/Users/Administrator/AppData/Local/Temp/XisuraCpuProtocolAudit-20261016/client-session-{red,green,final}.log`、`client-session-stage-final{,-summary}.json`、`client-session-stage-boundaries.json`及两个只读核对脚本。

限制/下一步：尚未让客户端调用Begin，尚未要求写入持有会话，未接入End/恢复目标、归属CAS、跟随停止、进程结束保护及PrototypeWindow真实退出。后台跟随与快照的一致性需在写入会话收敛时闭合。当前运行旧候选不具备新退出规则；不得测试退出来冒充验收。GPU/CPU其他缺口及全功能目标继续；不安装发布。
