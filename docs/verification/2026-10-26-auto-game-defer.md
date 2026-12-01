# 自然应用验收：游戏期间仅离线

- 单次GPU引擎计数器观察：PID42416 `ZenlessZoneZero`，3D引擎51%；未启动/关闭/操作该进程。当前游戏活动足以解释低负载门不满足，不降低门槛、不反复启动候选。
- CPU占用缺失尚无确定源码缺陷：启动时首个Telemetry可先返回空快照，采样异步；采样异常仅LogDebug。`opened=False`只证明关闭时状态，不能定位失败阶段。
- 后续游戏结束后，才用提供器类别Debug日志的零控制写入候选取证；复用既有日志，不启动性能轨迹。保持生命周期暂停/驱动访问保护，不猜修复。
- 现有候选脚本`tools/Test-XisuraLifecycleCandidate.ps1`仅BuildManifest/OriginalBoundary/OutputPath参数；使用前主对话需复核其语义，不能按名字当纯只读脚本直接执行。
- 最新准确恢复边界仍为自然应用run3，PPT65W/CO−50、13组原值及17文件；候选/getter进程0、管道无、正式服务Stopped。AUTO实际应用触发和SET-06连后台保留退出/重开仍未通过。
- 阶段4完成1/6，仅LIFE4-03；01/02/04/05/06部分完成。完整目标active，游戏期间保留离线任务，不安装发布。

证据根：`C:/Users/Administrator/AppData/Local/Temp/XisuraAutoApplicationContext-20261026`；`gpu-activity-observation.json`、`turn-terminal-state.json`、`candidate-admission/auto-toggle/run3/completed-boundary.json`。
本轮临时文件为失败取证、冻结清单及准确恢复依据而保留；无新构建产物，无额外清理或重试已被拒绝的删除。
