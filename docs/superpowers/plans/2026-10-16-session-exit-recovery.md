# 完全退出恢复实施计划

执行定位（2026-10-17 13:17）：本文件为退出恢复子计划；当前顺序、任务状态和进入下一阶段的门槛统一由[全功能交付主计划](2026-10-17-product-completion-master.md)管理。以下时间记录保留作历史证据，不单独调度后续工作。

依据：`docs/verification/2026-10-16-exit-defaults-requirements.md`及最新用户确认：−30仅本机，其他电脑恢复自身基线；完全退出触发，灯光也停止退出后跟随。

1. **设备绑定配置与校验**：Contracts提供不含原始MachineGuid/SMBIOS UUID的设备恢复键；客户端独立LocalAppData恢复配置按键存储。没有匹配配置则不指定CO常数；本机−30通过本机配置显式写入，不进入安装包。验证同型号不同机器/配置复制、无身份、范围/版本无效及原文件保护。
2. **服务会话基线**：服务核验SID和进程，签发跨IPC连接共用的会话标识，调节前捕获新鲜字段；不复用持久首次均衡基线。字段快照不足保持未知。日记记录会话/身份/epoch/原值/最近写入值；拒绝伪造、旧会话/旧epoch及并发冲突。
3. **退出恢复执行**：停止自动/跟随写入后串行恢复。CO使用设备匹配本机配置或本次会话基线；GPU调用已验证官方曲线复位并处理本程序已管理偏移；其他CPU/Windows和灯光恢复启动前读回，风扇交还EC。读回核对每项，失败保留恢复记录；未知协议、MUX/显示路由不开放。正常退出与进程结束保护共用恢复入口，先明确进程核验及服务可用性后接入。
4. **客户端真正退出集成**：真实路径PrototypeWindow.ExitFromTray先收敛调节，再执行恢复；隐藏托盘保持会话。恢复失败不冒充成功退出；错误只在需要用户操作时显示，成功不新增主页读回文字。取消旧灯光进程退出后跟随，运行期间灯光/性能跟随继续。
5. **验收与清理**：每轮≤10项关键测试；服务假硬件覆盖正常/部分失败/读回不符/重复/并发/外部更改；候选后台无自动重放，已授权小幅实际往返后验证退出恢复。当前用户禁止项、109停止禁用及全部验收前不安装发布继承。

进度：第1～2项组件验证完成；第3项已有写入校验/退出收敛、Preparing→目标持久化→Active、设备CO目标、字段会话归属及缺会话拒绝。2026-10-17补核心连带全曲线、HEX目标/回原值释放、原生模式会话归属；10个方法均有通过记录，见`docs/verification/2026-10-17-session-recovery-ownership.md`。强制开关未在Program启用、客户端未调用；直接接续End逐项CAS/恢复/失败留存及完成归档，再做第4～5项。未改本机配置或实机参数。

11:59接续：服务实例绑定/界面只读门禁、原journal归属Scope已实现并各10项验证；跨服务旧会话恢复仍未接手。先补同次Windows启动证明/风扇EC原生基线及原capture/新鲜读回完整校验，保持旧epoch普通指令拒绝，不改写capture以适配新服务。细节见docs/verification/2026-10-17-restart-ownership-journal.md；后续原未决/模式副作用、内部接手和客户端新会话交接及实机总账仍待。

00:37更新：End执行器初版已有9项模拟测试通过，见`docs/verification/2026-10-17-session-exit-executor.md`；第3项仍有跨Windows方案/特殊字段、原GPU journal中断、归档和新Begin缺口，第4～5项未接。现场旧候选/host均不存在，只读重连被守卫终止；发现00:22 MUX记录，必须重新只读确认基线，不沿用旧状态。未启动候选、未写硬件。

00:42：完成归档/新Begin及IPC End，10项针对性模拟通过，见docs/verification/2026-10-17-session-relaunch-ipc.md；客户端/进程保护/跨方案等仍未完，无实机写入。

07:13：真实Prototype启动门禁/统一SessionId/正常退出End源码已接；客户端7项测试及WinUI编译通过。服务进程保护、worker收敛/跨方案/强制门禁/实际候选退出仍待。见docs/verification/2026-10-17-client-session-integration.md。

07:19：服务进程结束保护/双worker门禁/预览清除已源码实现，Program源码强制会话，10项验证通过；未部署，服务重启旧会话及跨方案/故障中断/实际验收仍待。见docs/verification/2026-10-17-client-process-recovery.md。

07:30：优先的只读现场候选重连已通过，同客户端跨两后台重连，0写入/10原配置不变，测试进程已清。新鲜Turbo/Discrete/CO−50/#3FFF00，V/F57点+75MHz，详见docs/verification/2026-10-17-readonly-live-reconnect.md。真实退出恢复仍待。

07:39：补Windows按方案读取/六索引CAS恢复底层及服务内部转发、只读门禁，10项模拟验证通过；End未接入，须多方案首次写前基线/归属/模式副作用及恢复次序完整实现。见docs/verification/2026-10-17-windows-scoped-recovery-transport.md。

07:53：跨方案记录/统一手动及编译批入口/End逐方案CAS/完成证明接入；10项模拟通过，见docs/verification/2026-10-17-windows-session-exit-recovery.md。Windows源模式不重设期望；外改/缺证据保留。特殊字段/QS、GPU/模式中断、并发/风扇、服务重启/客户端重连和实际退出验收继续，无实机写入，不安装发布。

07:58：主页快捷Logo/强冷别名统一进入受跟踪路径，PBO补专项恢复证据，10项模拟通过；见docs/verification/2026-10-17-session-quick-aliases.md。其他日常快捷操作不擅改退出撤销。接续GPU/模式中断、并发/风扇租约、旧服务会话/重连及实机退出；无实机写入，不安装发布。

08:03：风扇租约按会话持有，管道断开不释放；无本会话风扇归属不创建退出EC恢复，保护外部状态和无EC快照场景。10项模拟通过，见docs/verification/2026-10-17-session-fan-lease.md。已管理EC外改/部分写、GPU/模式中断、旧会话/重连及实机验收继续。

08:10：EC四寄存器归属/已知部分写/清零读回/限速重新接管保护已接，8项内存端口测试通过；见docs/verification/2026-10-17-fan-ec-ownership.md。MI强冷标志外改及整条失败重试、GPU/模式中断、旧会话/重连和实机验收仍待。

08:14：纠正固件消费请求位的判断，MI强冷恢复CAS/丢读回重试通过；10项模拟，见docs/verification/2026-10-17-fan-firmware-ack-mi-restore.md。启动前MI强冷1/显式关闭时保留恢复依据及整条End验证仍待，其他缺口继续。

08:18：End验证冻结原固件标志，关闭强冷保留必要恢复依据；未知基线不猜值。原MI1开/关→失败重试→完整退出及真实provider+fake MI释放10项通过，见docs/verification/2026-10-17-fan-firmware-session-recovery.md。GPU/模式中断、旧会话/重连及实机退出仍待。

08:23：GPU核心失败延后曲线、已生效丢确认的中间表恢复已修；真实provider+fake NVAPI原父日志多步序列及关键回归10项通过。见docs/verification/2026-10-17-gpu-exit-checkpoint.md。真实provider RecoveryRequired旗标后的恢复入口/部分P0中断及模式/旧会话/重连/实机退出仍待。

08:30：真实provider原scope+最近完整快照只读核对可解除错误门禁，零GPU写；End/归档必须provider就绪，10项模拟通过，见docs/verification/2026-10-17-gpu-readonly-reconciliation.md。真实部分写回滚/持久最近步骤、手动pending、重启丢快照、模式/重连/实机退出继续。

08:36：原journal持久GpuAttempt最近Before/Target，三类NVAPI写前保存、父进度保留与目标校验10项模拟通过；见docs/verification/2026-10-17-gpu-latest-attempt.md。尚未接部分写恢复执行，下一步用该依据核对/受控恢复最近原值，其他缺口继续。

08:47：原scope/新鲜GpuAttempt驱动的部分写受控恢复接入End，恢复自身中断/外改/供电温度范围/日志缺失等10项模拟通过；见docs/verification/2026-10-17-gpu-controlled-pending-recovery.md。普通手动未决先于End的原op恢复、旧epoch/模式/重连/实机退出仍待。

11:15：End先恢复单个直接GPU原未决op、核对最近Before及原字段，再解决原journal并编译End，10项模拟通过，见docs/verification/2026-10-17-manual-gpu-exit-recovery.md。模式/CPU/复合未决、旧epoch/重连及实机退出仍待。

11:19：MI空写响应保留RecoveryRequired；有独立标志读回的直接模式RolledBack不再假留Unknown，10项模拟通过，见docs/verification/2026-10-17-mode-outcome-classification.md。未确认模式/复合未决及CPU灯光副作用恢复、旧会话/重连/实机退出继续。

11:24：原journal持久NativeModeAttempt首份/最近模式与既有MI观察，可信scope覆盖普通模式/CPU内部模式/预设/End，10项模拟通过，见docs/verification/2026-10-17-native-mode-journal.md。未确认模式恢复执行和CPU/灯光副作用、复合未决/旧会话/重连/实机退出继续。

11:30：直接模式未决可经两次新鲜模式及参数/归属/原日志核对解决原op再End，10项模拟通过，见docs/verification/2026-10-17-native-mode-exit-reconciliation.md。真实模式参数副作用、复合/CPU未决、旧会话/重连及实机退出继续。

11:34：GPU有限温度/AC条件共用检查补普通路径入口/写前/写后，10项模拟通过，见docs/verification/2026-10-17-gpu-thermal-guard.md。模式副作用、复合/CPU未决、旧会话/重连/并发及实机退出继续。

11:42：握手实例标识/主快捷共享绑定/实际写帧前校验接入，客户端9+服务1通过，重启仍可读但不发旧控制帧；见docs/verification/2026-10-17-client-service-instance-binding.md。旧epoch实际恢复/新会话交接/UI禁写，以及模式副作用/复合/并发/实机退出仍待。
