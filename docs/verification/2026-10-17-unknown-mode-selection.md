# 未读回模式不默认选中办公（12:14）

- 实窗发现：PrototypeWindow启动用Office绘制初始背景，HomeModeBar同时绘制办公选中面/下划线，实际ModeEvidence为ReadFailed，误示已选办公。
- HomeModeBar新增选中可见性门禁，启动不显示四卡选中面/办公游戏下划线，自动化ItemStatus全Unselected。RefreshReadbackBranding沿用既有DisplayMode解析，已知/待切换/历史模式才恢复选中标记。不改变背景、调节请求或动画时序，不添加诊断文字。
- 现有2项模式展示模型测试通过（待请求共享、缺读保留/新读跟随）；WinUI/依赖编译及diffcheck通过。
- 实际启动最新Debug候选PID33312/出生134366840220136125，只读host换为第二实例后同客户端恢复读取。两次UIA四个Mode.Office/Gaming/Turbo/Custom均Unselected且禁写；前置截图实际检查，办公高亮/下划线消失。仅关闭“知道了”通知及激活窗口，未点模式/参数；没有使用accept-page模拟入口。
- 首后台读77（候选76），次后台读143（均候选），控制/会话请求0。结束时核对路径/出生时间后终止本轮无控制会话的只读候选，以stop-file关闭host，均确认结束；10原配置SHA256不变，原GPU journal完整SHA256不变，无真实会话文件，109Stopped/Disabled。无实机参数写入、安装或发布。

证据C:\Users\Administrator\AppData\Local\Temp\XisuraUnknownMode-20261017：first/second-host.ndjson、first-state.json、processes.json、reconnect-gap.json、home-uia.json、home.png、before/final-boundaries.json及Inspect-Window.ps1；模型测试CpuProtocolAudit/unknown-mode-selection.log。必要C:构建及本组实窗证据保留供继续复验，不重试历史被拒清理。

限制：后台仍是普通权限，只读能力及原生模式/CPU温度/风扇缺读维持；本轮不证明正常模式切换、已有模式的实窗保持或退出恢复。通用只读启动弹窗尚未修复（人工关闭只为观察主页），未重测已验硬件。跨服务恢复权限/启动证明/EC基线/未决操作及全功能验收仍待。
