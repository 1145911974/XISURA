# 服务进程结束保护与后台跟随门禁（07:19）

- `WindowsClientProcessProbe`以QueryLimitedInformation+Synchronize打开同一内核进程对象，核对创建FILETIME，再零等待查询存活。不同创建时间判旧进程已退出；无此PID(error87)判退出；权限/读取/等待失败为Unknown，不能据此写硬件。不终止/启动进程。
- `RecoverExitedClientSessionAsync`仅服务内部使用冻结的管道核验SID/会话/PID/出生时间；确认Exited才调用同一End入口。Running零操作，Unknown保留RecoveryRequired且零写入；旧epoch/挂起不写；Completed不重放。身份不来自IPC payload。
- `ClientSessionRecoveryWorker`每秒检查，恢复有60秒期限；失败保留原日志并30秒退避。当前服务已捕获的会话才有恢复权限；服务重启遗留会话/epoch不能自动写，仍待完整持久恢复设计，不能说跨服务重启恢复已完成。
- `CanRunClientAutomation`要求Active、同SID、未closing、当前服务/硬件epoch。Native lighting和Adaptive worker在硬件读取/派发前检查；Preparing/Closing/Completed或强制模式无会话时不跟随，不在End硬件锁内等待worker退出。已排队硬件请求仍受原执行门禁拒绝。
- Program源码显式构造`requireClientSessions:true`并注册进程保护worker；**未启动/安装该服务**。真实Prototype上轮已启用管理会话；下一隔离ManualHost也须显式启用强制门禁及同等worker，不能沿用旧host默认false。
- 修复灯光预览边缘：即使可见灯光恰等于启动计划，仍有preview lease时不可当作已恢复；需非preview SetLighting清租约，避免计时器稍后复写。Fixed恢复停止效果timer；若启动计划本身Gradient，保留实现该基线效果所需帧，不把它当模式跟随。

验证：先2项NotImplementedException红；最终**10/10**：进程Running/Unknown零写、确认退出恢复/重复零重放、失败重试/旧epoch、Windows本进程真实PID+FILETIME读取及错误出生时间/无效参数、preview租约清除、强制无会话/Freeze后灯光不读取、不派发、Freeze后Adaptive不探测硬件，及正常整体/部分失败/VF外改/旧原生读取回归。服务编译及diff --check通过。除Windows本进程只读探测外均假硬件；没有杀实际客户端或实机调节。证据C: Temp `XisuraCpuProtocolAudit-20261016/process-guard-{red,final}.log`。

现场07:19：候选/host 0，109 Stopped/Disabled；原10配置全哈希匹配；硬件日志仍7（含此前00:22 MUX），GPU原journal Fields0/Unresolved0，真实exit-defaults不存在。`process-guard-file-boundaries.json`。无新鲜当前参数，不能沿用旧基线。

未完：跨Windows方案、特殊字段/QuickSettings、原GPU provider及模式中断持久重试、并发Exit/风扇租约、服务重启遗留会话、客户端服务重启处理、隔离候选只读重连与实际正常/异常退出验收、本机设备−30配置。所有其他功能总账/禁止项继承；全功能目标active，不安装发布。

测试自建GUID目录清理完成；C:构建、红/最终及现场证据为继续联调保留，历史清理拒绝未重试。
