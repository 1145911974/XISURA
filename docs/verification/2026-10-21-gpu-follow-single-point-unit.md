# GPU 跟随实际单点：目标失败、原值恢复已确认

2026-10-21，唯一阶段4 active。root执行候选／硬件；Sol审退出与预设合同，Luna准备附件登记。无安装、发布、驱动操作、显示切换、负载试验或新生产修改／构建。

缓存：`C:\Users\Administrator\AppData\Local\Temp\XisuraGpuFollowSinglePoint-20261021`。此前E-2057..2116及其缓存冻结。

## 结果

预期：真实GPU页开启随模式应用，仅memory 0→−1000kHz；follow仍开启时正式退出，立即独立确认恢复。**预期目标未通过**，不可填成memory单点成功。

实际：一次ModeFollow选择Gaming槽2、revision1，写入原保存基准所含57点＋75000kHz VF，显存仍0。正式Exit后GPU core/memory/voltage/127VF全恢复试前0；OEM core/memory交叉读回一致。5个非空恢复步骤全部Verified、gpuRecoveryReady=true，同一会话Completed、未决与字段归属清空。没有整机模式owner、Windows owner或额外CPU／风扇调节归属。

关键附件：`point-result.json`如实为TargetObserved=false／OnlyMemoryModeFollow=false／Restored=true／ExitCompleted=true；`point-cleanup.json`保留Exit1与失败；`target-journal.json`、`gpu-before/target/restored.json`及退出三原日志副本保存实际字段与恢复证据。

## 准入错误与原因

1. 首轮准备Gaming槽1，看到旧磁盘journal的Office/Balanced/Confirmed后，误判实时目标为Office，未开启follow即正式退出。三临时配置原字节恢复，独立GPU仍0。该轮日志在`attempt1/`。
2. 第二轮改准备Office槽1：公共Save/Load确认memory Set −1000、其余六项Keep。实际开启时新服务没有进程内Confirmed execution，`CurrentLogicalMode()`按新鲜硬件Balanced返回Gaming，因此使用其记忆槽2，未使用Office槽1。
3. 旧Office可由空操作End构造的默认枚举值产生；新服务不导入此逻辑身份。旧磁盘journal不能代替实时session.State。generation=1、catalogRevision=2符合一次申请与两次发布，没有证据证明Office先执行后被Gaming覆盖，也没有证据证明新observer重复触发。
4. Gaming槽2的factory可包含同设备已保存SchedulingBaseline的非零VF；factory标签不代表Official零。后续验收必须读取实时resolver目标并绑定key／slot／revision／完整Settings，不能仅验证另一个未被选中的预设。

这是root验收准备错误，不能伪报成生产触发链缺陷。边界／准备报告：[退出合同](2026-10-21-gpu-follow-live-exit-boundary.md)、[预设准入](2026-10-21-gpu-follow-live-preset-admission.md)。

## 立即恢复与完整边界核对

- 实际点：Service PID11768，GUI PID40804，session `0a702c84-c8f0-47ba-865c-460fdb7cc7bb`，21:30:47建基线。21:31:32.984目标采集后立即正式退出，21:31:36.436独立恢复读回完成。
- 试前／试后独立GPU所有值一致：core／memory／CoreVoltageDeltaUv、允许范围、StateCount／ClockCount、适配器身份和127 offsets；OEM交叉匹配。完整Active基线GPU节点全部字段也与后验一致。
- CPU完整tuning／8核CO、模式、完整灯光、强冷、风扇计划及quick settings均与本次Active新鲜基线一致。CO仍−50，未激活设备−30退出默认；灯光仍#FF3F00／亮度3／Logo开。
- 14配置已原字节／SHA恢复，包括GPU及其bak、preferences，以及发布目录造成的4个全局automation配置／备份变化；没有回写任何旧authority。两轮会话合法推进的3个原恢复文件及完成归档保留新状态。
- 普通终端无法读取提升进程Path导致首轮Stop观察失败；标准隐藏RunAs后按原PID／出生／路径／SHA核验并正常stop成功，未放松身份检查或强杀。

`Compare-After.ps1`与`post-boundary.json`保留失败：18:23早期全机快照比21:30实际测试早约3小时，CPU SPL/SPPT及GPU基础频率已不同。不能为了绿结果回写旧CPU值或重写原失败。

`active-session-before.json`证明写前已是SPL60／SPPT120，而早期为45／65；GPU基础频率也在实际点前已变化。`recovery-scoped-comparison.json`按本次Active新鲜基线核对，CPU／关联状态零差异、GPU节点全字段一致、独立GPU全值一致、14配置零差异。原比较失败不代表本点改变CPU，原值恢复成功也不代表预期memory目标通过。

所有候选和后台已正常结束。必要失败／读回／原件快照／回退脚本留存；不再重复数值测试，先修正实时目标准入。未知GPU clock锁表／power／fanEc状态仍保留未知，未当0或全GPU能力通过。

## 下一动作

1. 先补离线准入回归：旧journal逻辑身份与新session实际目标分歧，使用有辨识度的Gaming2 VF哨兵；硬件测试只能使用实时目标绑定，任何key／slot漂移立即拒绝。
2. 另有独立静态缺口：`FollowPreferenceChangedAsync`跨await先取logical、后取native，Current只查开关bool，未绑定目标／连接／启用代次。离线先红后修；不能把该缺口当成本次实物失败的已证原因。
3. 此后才重新准入单页memory点，不能因GPU已恢复或软件测试通过就略过原失败。完整阶段4／70ID／用户总验收未过，目标active。
