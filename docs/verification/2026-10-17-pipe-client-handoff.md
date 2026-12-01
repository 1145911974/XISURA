# 生产客户端与真实IPC跨服务交接

2026-10-17，阶段3。3新＋7旧共10方法通过：Service.Tests 7、ControlCenter.Tests 3，均退出码0。无实机参数写入、真实硬件服务启动、候选窗口、安装或发布。

新增3方法直接使用生产`ControlCenterClient`、`ClientControlSessionLifecycle`、真实同名Windows管道、`NamedPipeServiceHost`、`RequestDispatcher`及`HomeServiceRuntime`。硬件provider、授权身份与进程退出证明为fake；这不是Windows真实PID验收或实机效果证明。

- A服务捕获并调节后停止；原端点由B服务接续。旧客户端自动检测断连、重连读取，服务身份绑定禁止旧命令。新客户端首次Begin在旧会话未恢复时拒绝，原capture/日志不变；原进程Running时worker零写。确认原进程Exited后，worker按原范围恢复CPU/Windows、GPU、模式、灯光。新客户端再次Start取得新租约，启动配置不写值；新调节/退出恢复到自己的启动基线，无未决字段。
- 恢复失败时新客户端仍可读取；Begin不覆盖原Closing/capture/退出计划。worker沿原父操作重试成功后，同一个客户端生命周期对象可以再次Start并正常控制/退出。
- 进程Unknown或外部GPU变化时，读取继续、Begin与控制不入场，原记录及写入计数保持。

原Service回归4方法：同服务整套生命周期/新基线、排空在途命令/退出失败重试、断管等待进程退出、实际BackgroundService循环。原客户端回归3方法：服务变化保留只读及静默、不发旧租约/新Begin；同实例重连与peer绑定；只读启动不Begin。共10个方法，不扩展矩阵。

为直接测试生产传输且不引入WinUI测试依赖，Service.Tests源码链接`ControlCenterClient.cs`与其诊断接口。`DiagnosticExportRequest`和`IDiagnosticExportClient`原声明移至`ViewModels/DiagnosticExportContracts.cs`，命名空间、签名和行为不变；SettingsViewModel继续使用同一类型。没有修改GUI、交互或运输协议，也没有复制客户端实现。完整客户端项目随后重建并运行上述3项回归。

首轮真实管道＋原测试codec 7方法通过，随后换为生产客户端。初稿误调用其private DisconnectAsync导致编译失败；更正为等待真实断连并由客户端自行重连，未扩大生产API。最终生产客户端7项及完整客户端3项均通过；没有把该fixture错误算作产品故障。

附件目录`C:/Users/Administrator/AppData/Local/Temp/CpuProtocolAudit/`：`pipe-handoff-service.*`及其inputs/run（最初codec证据）、`pipe-handoff-client.*`及其inputs/run（编译失败）、**`pipe-handoff-final.log`**及inputs/run（生产客户端7项）、**`pipe-handoff-ui.log`**及inputs/run（完整客户端3项）、`pipe-handoff-build.json`、`pipe-handoff-source-state.csv`、`pipe-handoff-boundaries.json`。双方测试均持`Local\Xisura-release108-build`；构建前后输入未变，最终两批同一845源码，绑定6 DLL。Service/Tests及完整ControlCenter/Tests当前产物保留供联合集成；未启动候选窗口。测试GUID目录自清，无本机试前数值需恢复。

原十配置及原GPU日志哈希不变，无真实会话文件/候选进程，109服务停止且禁用。Luna独占源码未改。

下一项：完整HomeControlSession首次打开恰逢旧会话恢复未完时，自动重连/新Begin、状态及静默展示仍需定向证明；不能用手工重试Start替代完整界面生命周期。Luna A/B源码与联合集成、自动化归属/历史多父、未知OEM/原生批模式混合和授权实机生命周期仍未通过。阶段3继续，不重做已闭合GPU/风扇/灯光。
