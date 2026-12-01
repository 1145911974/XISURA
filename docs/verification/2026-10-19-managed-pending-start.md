# 客户端等待恢复与实际窗口

2026-10-19收口，代码/测试于10月17完成。2新＋5旧7方法通过；最新客户端已实际启动检查。阶段3继续，无硬件调节、安装或发布。

先红复现：有效管道上的首次Begin失败被显示成Disconnected，未配置生命周期时刷新仍可能显示可控制状态。现以生命周期IsReady共同约束只读，同一服务每2秒尝试建立/配置；服务身份改变后保持旧绑定只读取，不新Begin或重放旧命令。失败仅写诊断日志，不增加主页自动通知；主动失败仍按原规则反馈。

受管理控制台启动只捕获当前电脑，不重放AppliedConfigurationRestore历史命令；legacy路径保留。新增两项真实临时管道测试覆盖等待→同服务恢复→自动租约、保存Balanced但不自动下发、手动控制/退出，以及等待中服务再次变化仍只读。旧回归5项覆盖生命周期、配置拒绝、服务变化、缺服务身份和legacy重连。红测试中第二项通知计数包含主动点击失败，已将主动失败放到静默断言之后，不错误禁止主动反馈。

附件：`C:/Users/Administrator/AppData/Local/Temp/CpuProtocolAudit/managed-pending-{red,final}.log`及inputs/run。最终7/7退出码0，886客户端源码/资产输入测试前后及10月19复核未变。Luna期间修改Service Exit/Restart，整树不稳定，不称联合验收。managed-pending-build.json绑定客户端/Tests/host产物；host按现有Service依赖单独构建（BuildProjectReferences=false），仅供拒写视觉探针。

实际窗口：`C:/Users/Administrator/AppData/Local/Temp/XisuraManagedPendingCandidate-20261019-1836/`，路径/出生及哈希见processes.json。客户端35280、host9168。host以物理只读provider与审计dispatcher双重拦写，模拟Ready前置和Begin RecoveryRequired，不建真实会话、不调用恢复器。UIA四模式禁用，无操作未完成弹窗或禁止的读回提示。home.png为PrintWindow自身窗口渲染，已人工查看；前台截图不可用，不冒称屏幕无遮挡截图。首次隐藏窗口后显示同一进程，未重复启动、未切显示器。

visual-verification.json：872请求，779读取、93模拟Begin拒绝、其他控制0。客户端核路径/出生后停止，host经stop-file退出。after-boundary.json：十原配置/原GPU日志哈希不变，无真实会话文件、候选/host为0，109停禁用。无硬件试前值需恢复；必要产物、小型日志/窗口证据保留用于集成，未执行被拒绝的清理。

Luna A/B已交付SourceReady及10方法结果。其RootReviewComplete是交付方自述，主对话尚未独立复核，不据此判阶段3通过。下一项复核归档/最终收尾及未决入场调用边界，结合客户端改动做必要联合集成；自动化/历史多父、未知混合及实机生命周期仍按主计划处理，不返回重复调试已闭合领域。
