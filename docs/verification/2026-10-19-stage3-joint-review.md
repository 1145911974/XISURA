# Luna交付独立复核与联合集成

2026-10-19。主对话核对交付10份文件SHA256均匹配，独立复核生产调用边界，并完成同一源码10方法联合测试，退出码0。本轮无新增生产代码，无实机调节、安装或发布。

复核结论：

- 历史退出计划须匹配Completed归档、SessionId、设备键、Identity、GpuRecoveryReady、全部Verified步骤及完整计划JSON；Active新会话使用自己的capture。忽略历史计划的内部参数仅在精确归档核对之后开启，恢复前重新检查计划与归档。移除的是已归档历史计划工作副本，归档不删除；坏/缺归档不放行。
- Closing日志完成/capture未完成路径重新读取原Windows scopes，即使Current.WindowsScopeSessionId已清除也不漏验证。两轮模式/字段核对包含Verified风扇，外部漂移拒绝；原父操作/会话保留，不重复已确认硬件写。
- ExecuteAsync保留普通会话验证与既有幂等返回；ExecuteDirectAsync在硬件gate内再次读取未决记录。CPU/灯光/预设/自动意图和MUX受拦截；目录发布走原非硬件路径。内部恢复/退出不经普通写入拦截，仍执行原身份、epoch、capture、设备及电源检查。无外部绕过参数。
- Coordinator.ExecuteCoreAsync先取硬件gate再调用ExecuteDirectAsync，因此外层检查后排队的命令也不会越过新未决状态。Luna原MUX测试只直接验证入场helper，不宣称MUX全provider或实机链路通过。

联合10方法：归档A与新B基线、缺/坏归档拒绝、外部值拒绝、Closing最终收尾、Verified风扇漂移、CPU/灯光未决拦写并仍可恢复、持锁并发拦截、真实同端点服务重启→新会话退出、恢复失败新客户端重试、实际BackgroundService循环。复用现有方法，不新增测试矩阵。生产客户端传输/生命周期源码随Service.Tests联合构建；GUI项目输入未变，复用7项客户端及实际窗口证据，非重新实机验收。

附件`C:/Users/Administrator/AppData/Local/Temp/CpuProtocolAudit/stage3-joint-{inputs.csv,run.json,final.log,build.json,boundaries.json}`绑定同一源码、产物及命令。命名mutex持锁，构建前后指纹一致。Luna原红/绿、10方法及缺件审计在`docs/progress/parallel/luna-max/`，保留原时点。主对话此次复核独立于交付方RootReviewComplete字段。

原十配置/原GPU日志不变，无真实会话、候选/host，109停禁用；fake测试GUID目录自清，无本机数值需恢复。仅保留联合构建及必要证据供阶段门槛审计，不重试已被拒绝的清理。

下一动作：一次性对照主计划阶段3门槛，区分已证明正常恢复、坏/外部/身份不明的拒绝，以及仍缺必要验收的分支；不能凭本报告直接宣布全功能或实机通过。阶段3仍进行中。历史多父/自动化未决、未知OEM/原生批模式混合继续保留原记录，未证明不得猜值；不因这些拒绝分支无限新增无故障组件防护。满足阶段门槛后才准备阶段4最新同一候选及授权内实机生命周期；CO本机−30绑定配置仍待落地。
