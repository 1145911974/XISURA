# 退出步骤诊断：软件验证

PPT漂移仍未归因；本补丁补关联取证所缺的调用时序。软件验证后已临时运行候选后台并准确收尾；GUI因副屏缺失未启动，退出诊断尚未实机触发。无安装或发布，功能台账仍31/79。

## 改动与边界

- 现有诊断sink注册`control.exitStep`；记录service/client session、plan operation、step/status、UTC及单调时钟、PPT、返回状态与mutation。PPT来源为`providerControlSnapshot`，可能经过既有缓存；缺失写`unreadable`，不是同次raw PM表。
- 区分`readStarted/observed/targetSatisfied`、`dispatchAttempt/providerEntered/dispatchReturned/dispatchThrew`、`readback/stepFinished`。`providerEntered`位于原准入、prior-restore验证及scope绑定之后；进入provider不证明底层固件实际写入。provider异常继续沿原合同返回RecoveryRequired/Unknown，不伪报恢复成功。
- 覆盖计划步骤、pending GPU恢复及Windows scopes恢复。末次既有快照标`preGpuReconcileObserved`，其后可能还有GPU恢复；`planFinished`只是计划收尾，不宣称终局raw状态。
- 单后台worker、256事件有界队列；日志不占控制线程。返回未完成Task与调用本身同步卡住均不能阻塞退出。异步写入250ms超时或普通日志异常后停用该runtime的退出诊断并清队列；同步卡住最多占一个worker，队列满丢事件。序号/丢弃计数用于识别缺口；缺事件、缺收尾或日志未落盘不能证明未派发。
- 不增加硬件读取，不改目标、恢复准入、IPC授权或journal schema。仅日志worker抑制ExecutionContext流动，provider继续在原AsyncLocal准入链执行；支持调用方原先已抑制flow。

## 验证

Release模式定向测试，最终[TRX](retained/2026-11-03-exit-step-diagnostics/exit-diagnostics-reviewed-complete.trx)：**10/10通过，失败0，未执行0**。8个诊断case加2个既有回归：外部修改不覆盖；恢复失败留证并可重试。没有扩大为全软件通过结论。

诊断覆盖目标已满足零写、GPU实际恢复及拒绝、provider异常、日志IOException/OCE、同步/异步卡住、真实LocalJsonLogSink事件注册。异步收集用线程安全队列；按捕获的单调时钟核对进入provider与写hook先后，不将sink写盘时间冒充调用时间。

| 保留的TRX | 通过/总数 | 含义 |
|---|---:|---|
| exit-diagnostics-red | 0/6 | 首轮缺事件；noop夹具另有默认VF偏移，随后纠正 |
| exit-diagnostics-red-fixture-corrected | 0/6 | 夹具修正后，缺事件/事件未注册仍真实失败 |
| exit-diagnostics-green | 7/8 | 测试误期待provider异常外抛；按原RecoveryRequired合同纠正并保留关键断言 |
| exit-diagnostics-final | 10/10 | 审查前通过，未覆盖同步卡sink |
| exit-diagnostics-sync-red | 0/1 | 新增同步卡住场景真实超时，finally解除测试阻塞 |
| exit-diagnostics-reviewed | 9/10 | 拒绝路径在写hook前返回，测试时钟假设不成立；改为拒绝零写hook断言 |
| exit-diagnostics-reviewed-final | 10/10 | 审查问题修复后通过 |
| exit-diagnostics-reviewed-complete | 10/10 | 异常测试等待指定step收尾，消除异步观察竞态后通过 |

最终Service Release DLL SHA256：`4F9A54EEEF32914F45CFE585020CE7A31ECDA0CFD7BB483A9FF9AA8C96A24FC9`。版本字段仍113，仅本地输出；GUI未重建。Sol独立窄审未发现剩余阻断；Luna独立解析TRX计数与产物SHA。二者未构建或操作硬件。

## 下一步

副屏可用后关联GUI首次退出至下一次初始化的实际调用与同次raw/decoded。先核新鲜基线与控制归属；不盲写历史65/120W，不重复无新关联信息的稳定采样。参见[事故调查](2026-10-28-ppt-drift.md)。本地构建输出暂留供候选集成，TRX及事故原证据保留。

## 实际候选尝试：09:36–09:37

- 正式服务的新鲜IPC观察：PPT65W、Balanced、CO逐核10，GPU核心/显存/VF均0，自动调度关闭。journal为Completed、fields/unresolved空，无fan checkpoint；不沿用旧基线数值。普通token直连被ACL拒绝，提升后的只读助手成功；没有放宽IPC权限。
- 统一协调临时停止正式服务PID5168，使用原权威journal启动候选PID14808，Service SHA与上文一致，GUI输出SHA仍`AED4F171CA6CB47F9C7EFF70B64FD8176658308A6209AD3460E8AD1899B52CC1`。候选启动后的CPU/Windows、mode、quick settings、灯光、GPU/VF与新鲜试前值完全一致。
- 首轮GUI helper在启动应用前失败：`Secondary display unavailable`。普通token也只读到主屏DISPLAY1、2560×1600；未在主屏代跑，未改变显示布局或输入法。第二轮未执行，**不能记GUI验收通过或退出诊断实机通过**。
- raw采集09:36:14.158–09:36:43.513共30条、错误0；540105同次槽2与decoded PPT全65。此窗口没有GUI退出事件，日志中本轮`control.exitStep`为0；这只覆盖候选后台空闲时段，**不能排除原GUI退出/初始化触发的漂移，也未覆盖完整服务切换期间**。
- 协调器通过stop marker正常停止候选（exit0），恢复正式服务Automatic/Running、PID10416；再次读取全部上述控制值与试前一致。最终无GUI/ReadOnlyHost/候选残留。未发送数值调参请求；底层生命周期是否存在隐式写入不由上述一致性证明。
- 本轮候选尝试总体为**未通过，缺副屏**。证据：`retained/2026-11-03-exit-step-diagnostics/candidate-result.json`、`candidate-audit.json`、`candidate-raw.ndjson`及试前/切换后/收尾后的IPC快照。运行与离线审计脚本均保留；协调器经主对话检查及Sol独立窄审后执行，含独立清理异常保护、只读助手总超时、存活GUI/helper门禁。保留这些小体积材料用于恢复及后续取证，不重复此空闲采样。
