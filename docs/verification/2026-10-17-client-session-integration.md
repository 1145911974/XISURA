# 客户端会话与正常退出接入（07:13）

- `ControlCenterClient`提供Begin/Configure/End IPC。`ClientControlSessionLifecycle`保存服务签发会话；配置成功前拒绝命令，配置失败重试原handle，不重采；主/快速模式连接共用ID。End先拒绝新命令、等待已提交命令，再请求服务恢复；失败允许重试，成功重复调用不重发。
- `HomeControlSession`统一包装普通命令、快速模式、ControlRequest、预设发布、自适应上下文及启动恢复。Connect/Refresh后Begin+Configure先于ScheduleRestore。End取消/等待本会话后台任务后调用服务。
- **真实PrototypeWindow显式启用manageClientSession:true**；库构造默认false仍用于原连接行为及原测试，不能算最终服务强制门禁。Program仍未启用requireClientSessions；后续必须开启，不能用兼容路径作为生产完成证据。
- `ExitFromTray`保存预设→停前端自动化→释放Turbo→End；恢复失败保留窗口/证据并允许重试。成功才allowClose/销毁。退出后不再次释放Turbo或写灯光预览覆盖恢复；窗口X保持只隐藏。

最终验证：客户端3项纯组件+2项真实HomeControlSession/模拟命名管道+原灯光revision/旧服务重连2项，共**7/7**；主WinUI程序集编译通过，diff --check通过。包括配置前零发送、多个sender共用handle、配置失败沿原handle重试、End等待在途/拦截后续/恢复失败重试、实际管道Begin→Configure→已绑定命令→End仅一次、拒绝配置后无executeCommand。原2项使用库默认legacy路径，仅为兼容回归。证据C: Temp `XisuraCpuProtocolAudit-20261016/client-session-integrated-final.log`。

范围限制：管道mock没有真实硬件，未执行真实托盘UI点击/退出、快速模式第二管道或硬件恢复；不能据此声称实际退出已通过。End失败时前端后台循环已停止，窗口保留供重试退出；服务重启/epoch变化仍须可靠恢复流程，不能默默捕获已调值为新默认。

**下一步**：服务PID+创建时间绑定的进程异常结束保护、停止服务灯光/自适应worker并防止旧worker重开、跨Windows方案/特殊字段QS、原GPU provider中断恢复、并发Exit/风扇租约、强制服务门禁；补齐后才能候选完整验收。本机−30设备配置尚未创建。全功能总目标及禁止项继承，不安装发布。

现场07:12仍无ManualHost/客户端进程；109 Stopped/Disabled，10/10原配置哈希一致、真实exit-defaults不存在。未启动候选或发实机硬件命令。00:22 MUX历史记录及当前实机基线仍待只读核验。

用户休息安排：00:44目标暂停，等待期间只调用时钟等待；实际续接唤起时07:06，无法证明02:02准时恢复，已如实说明。随后目标已active，按原约束继续自行处理开发问题。

新增两项管道测试使用自身GUID目录并自动清理；C:构建与最终测试证据留作后续联调。历史清理策略拒绝不重试，未知目录不删。
