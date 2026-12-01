# 遗留自动化恢复记录：拒绝新自动写入

2026-10-20 15:44。当前独立AdaptiveAutomationStateStore.Recovery会加载，但TryBegin/ReplaceOwned/Complete/Clear方法没有生产调用方；不能把它当成已纳入原客户端日志恢复的字段，也不能忽略现存旧记录继续自动写入。

本次3个生产文件窄修：

- AdaptiveAutomationBridge：SetConfiguration计算有效Enabled后，非空Recovery先拒绝；Disable保留记录。自动入口、配置修订读取和实际分派前重新检查，拒绝NoMutation。
- AdaptiveAutomationWorker：读取到旧记录即暂停，不访问硬件；状态说明只在自动化状态中，不加主页提示。
- NativeModeLightingFollowWorker/Policy：旧记录存在时停止native观察/跟随，Resolve及意图复核也不能通过。正常原客户端End恢复路径不变。

隔离证据：`C:/Users/Administrator/AppData/Local/Temp/XisuraAdaptiveLegacyGuard-20261020/`。三个新方法用公开TryBeginRecovery生成合法C:隔离文件，覆盖Enable拒绝字节不变/Disable保留，自动worker及提交零硬件调用，灯光worker零native读取/零写。首次红跑含proxy拒绝构造期SetBackgroundWorkState的fixture错误，保留；允许该纯生命周期元数据回调后重新红3/3，随后修复绿7/7；有效Enable/DC目标/Update及revision三个既有用例另跑3/3，总计10个不同方法。没有扩大矩阵。

实际候选：仅Service.dll和Service.Tests.dll变化，其余6产物原哈希一致；8产物/40相关源码重绑定在`gui-smoke/build.json`、`sources.csv`，预检通过。实际启动正式host和GUI，只读导航Home/Lighting/Automation/Settings，未产生字段/模式/Windows归属；正常托盘全退出，同原权威新会话a05fd164-7559-410d-978f-45ac2a9d0092 Completed/5Verified/字段未决0；host正常exit0。完整独立后验零差异，14配置逐哈希一致；15:44复核无候选/pipe，109仍Stopped/Disabled。

边界：未向真实ProgramData注入旧记录，未执行旧快照硬件恢复。这是遗留记录阻断修复，**不证明历史crash-pending/override快照已经能自动恢复**；该语义、未知协议、多父及最终用户/禁测边界继续保留。CanRunClientAutomation及requireClientSessions是既有门，非本次新增。

必要测试TRX、红失败、脚本、源码/产物绑定、原配置与实机前后采集为验收/回退证据保留。没有新安装包、发布或提交。下一补SET-03托盘图标及SET-05离线客户端导出的安全证据，FAN-07仅拒绝分支缺行为证据，不重跑风扇实机。
