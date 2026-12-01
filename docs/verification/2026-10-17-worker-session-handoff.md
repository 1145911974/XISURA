# worker接原会话恢复与新租约

2026-10-17，阶段3。4新＋6旧共10方法隔离通过，最终进程退出码0。没有实机写入、候选启动、安装或发布。

原缺口：`ClientSessionRecoveryWorker`调用`RecoverExitedClientSessionAsync`时，新服务只执行原会话检查，因此即使所有恢复证据有效，也不会实际进入已有恢复器。改为调用内部`RestorePriorClientSessionAsync`；该入口自己取得硬件gate，再检查原capture、PID/出生、启动/电源、设备、原日志及新鲜字段后进入有限恢复。没有嵌套取gate，没有扩大普通旧租约权限，没有改动各领域恢复helper。

新增4方法覆盖：

- 经worker公共入口恢复CPU/Windows、GPU、模式及灯光，恢复写仍归原服务/epoch/session；随后新客户端Begin不写值，旧租约Rejected/UnauthorizedClient且零写，新租约配置、控制及退出正常。
- 原进程仍运行、未知、外部曲线变化、电源计数变化，零写且原记录逐字节保留。
- 部分恢复失败保留原退出父操作，第二次worker入口续跑，已确认灯光步骤不重放。
- 实际实例化并启动BackgroundService循环，恢复旧capture到Completed，停止worker，再次公共入口不重复写。只使用fake provider，不启动Windows服务。

旧回归6方法：同服务进程守卫2项、原范围恢复/新Begin、原冲突拒绝、复合灯光完整前缀、复合风扇同/新服务退出。最终10/10；没有新增更多测试矩阵。

`worker-handoff-red.log`先复现3项失败（只检查未恢复、未恢复灯光、后台循环等待完成超时）；目标修复后3项通过，剩余是测试误把旧租约UnauthorizedClient预期为RecoveryRequired。按既有入场合同更正为Rejected及精确错误码，没有改生产拒绝规则；`worker-handoff-final.log`最终10通过。

附件目录`C:/Users/Administrator/AppData/Local/Temp/CpuProtocolAudit/`：上述红/targeted/final日志、各轮`*-inputs.csv`与`*-run.json`、`worker-handoff-build.json`、`worker-handoff-source-state.csv`、`worker-handoff-boundaries.json`。构建持`Local\Xisura-release108-build`，每轮代码输入前后未变化；最终绑定843源码及4 DLL。当前Service/Tests产物供后续IPC集成保留，ControlCenter未构建/运行；fixture临时目录已自清，无本机试前值需恢复。原十配置/原GPU日志哈希、无候选/会话文件及109停禁用边界另附。

调用复核：生产worker仍由Program注册，生产probe仍为WindowsClientProcessProbe；此次改动仅公共恢复入口的旧服务分支。原服务、暂停/Completed、进程Running/Unknown及普通入场规则保留。Luna独占文件未改。

尚未证明：真实命名管道/客户端跨服务交接、Luna A/B收尾与入场代码、自动化归属/历史多父、未知OEM/原生CPU批模式混合，以及最新完整候选的窗口和授权实机生命周期。下一项只接IPC/客户端，不重复已闭合GPU/风扇/灯光调试；阶段3继续。
