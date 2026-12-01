# 渐变退出：失败原案恢复与修复验证

原失败轮已准确恢复，但不计正常退出通过。阶段4仍进行中。

- `C:/Users/Administrator/AppData/Local/Temp/XisuraStaticSpeedExit-20261020/`：Static 有效非1速度仅在硬件规范值中归一为1；原命令、预设及持久化期望值不改。非法3/NaN仍拒绝，Gradient速度保留。红测2失败/1通过，最终10方法通过（含旧计划续跑）。
- 实际 Gradient1.5 轮确有写入；观察器错误要求 confirmed，而生产灯光字段明确 submittedUnverified。正式退出随后冲突，紧急停止本轮已核身份host后，用签名协议仅恢复原RGB，独立两次读确认；保留全部原案与失败附件，不算及时正常退出通过。
- 根因：渐变缓存保留命令中 Logo=null（不改Logo），退出比较却需要当前实机Logo。原会话 `653c1463-8022-4751-bce6-a490e14265c2`、原计划 `ee35851e-1afa-4541-8892-cc285b91e55f`、原恢复目录均未清空或迁移。
- 先完成独立完整实机恢复证明，再关闭已核PID/出生时间/路径的失败GUI；明确不计正常退出。恢复host在原目录续跑原计划，11:25:49正常停止；原会话Completed、5步Verified、字段/未决均0。11:26:03全量后验零差异，十配置原哈希一致。`original-recovery-result.json`明确 FailedNormalExitNotPassed=true。
- 当前恢复值：Turbo、强冷原true、CO八核−50、AC/DC4700、Boost2/2、停泊100/17、灯光Fixed #FFA500/等级3/速度1/Logo开、GPU核心显存0/VF127零；其他字段以baseline-after-1.json为准。FanEC仍未知。无常驻候选/host。
- 修复只让缓存分支新鲜读取Logo；0/1有效，未知/失败仍null，不补猜。`XisuraGradientLogoFix-20261020/gradient-logo-red.trx`真实provider红测复现；最终10方法全部通过，包括submittedUnverified正常退出及外部Logo变化拒绝覆盖。没有把生产Readable=false改成true。
- 当前新单元绑定14源码、8产物，预检通过；下一实际GUI验证Gradient退出及Gradient→Static继承1.5退出。每点独立读原值、检测后立即恢复、全量后验。不重跑已完成CPU/GPU点。
- 仍有真实缺口：Gradient缓存隐藏外部模式/亮度/RGB；帧写后校验存在，写前所有权检查不足。见parallel/luna-max-stage5/gradient-observed-fields-review.md；该报告是代码审查，不是实机通过。不得据本单元宣称所有外部改动保护或整个软件通过。

保留失败/恢复、十配置备份、原日志及必要候选用于续验；无游戏、跑分、性能轨迹、显示切换、睡眠、安装或发布。
