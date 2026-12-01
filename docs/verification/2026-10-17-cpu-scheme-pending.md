# 跨电源方案CPU未决：原索引证明及失败续接

2026-10-17 20:38，阶段3局部分支10方法隔离通过。没有本机方案切换、原生驱动打开、硬件写入、真实候选启动、安装或发布。

## 原因与实现

旧字段只标记命令开始时的一个方案和整批最终目标。批中A→B→A→B中断时，无法区分B上本次准确写前值、较早会话基线及最终目标；原逻辑拒绝恢复。

Windows原文件新增可选PendingWrite：原OperationId、命令前选中方案、每个访问方案各索引准确Before及按顺序提交的Targets。首次方案读回即冻结本次Before，继续保留原首次会话Baseline；跟踪单条CPU命令也保留一计划的原命令证据。原`ApplyWindowsPlan`规则抽为共用函数，预记录和恢复核验均按它重建目标序列；未指定AC/DC遵守上一单元的保留规则。

跨方案Boost不能由初始方案枚举推算其他方案，因此相应全局WriteTargetDetails保持未知，改用各方案的精确索引证明；不伪造一个统一目标。CO仍按独立逐核标记处理。

复核先红复现PendingWrite.Before单独从3800改成3801仍被接受的缺口。现将不可变PendingWrite的SHA256在原控制日志派发前落盘为WindowsWriteProofHash。恢复要求原日志／会话／设备／原父操作一致，校验值匹配，目标序列可由原命令重建；损坏、缺失或外来记录不降级为新的恢复依据。同方案旧记录仅按既有可证明端点兼容。

内部恢复两轮核对全部原Windows方案，当前选中方案须属于原初始值或原命令目标。逐索引仅允许本次Before／提交目标／原首次Baseline。先落盘已证明的当前值，再复用原Windows比较恢复；未启用方案索引直接恢复，不为其激活方案。原CPU父操作确认后才建立End，最后按原归属恢复初始选中方案。失败保留原父操作、原PendingWrite及首基线，新runtime可续跑；不放宽普通旧客户端epoch。

## 最终10方法

4新`Cpu_scheme_pending_`方法：

- 原A4700/4700、B3900/3300先经用户模拟操作变为A4600/4500、B3800/3700；新批计划B3700→A4500→B3600，分别停在1、2、3计划后。实际中间值均有断言；恢复后两方案频率、Boost、停泊完整等于各自首次快照，选中方案回A，原未决清除。
- 模拟B的DC Boost恢复失败，其他索引已经恢复，原父操作不变、无End计划；解除故障并换新runtime完成。
- 缺PendingWrite、外来OperationId、目标序列改坏、Before缺失／被改值、单命令空计划、未启用A外改为4123均零写，原记录字节保持。
- native fake首次派发前验证原初始方案、B本次Before3800（区别首次基线3900）、Targets3700/3600及原日志64位校验值已落盘。

6旧方法：同方案批中间态4项、独立CPU逐核/Boost/频率部分恢复1项、重复访问方案后的首次基线恢复1项。全部注入service fake provider；不将其替代底层跨方案事务异常回滚或实机验收。

## 附件与边界

附件目录`C:/Users/Administrator/AppData/Local/Temp/CpuProtocolAudit/`：

| 文件 | 结果／用途 |
|---|---|
| `cpu-scheme-pending-red.log` | 新4方法失败，跨方案原证据缺失 |
| `cpu-scheme-pending-green.log` | 初始nullable编译诊断，不计测试结果 |
| `cpu-scheme-pending-final.log` | 首轮10通过，早于校验绑定修复 |
| `cpu-scheme-proof-red.log` | Before改值仍被接受，1失败 |
| `cpu-scheme-pending-verified.log` | 校验绑定后10通过，早于空计划扩展 |
| `cpu-scheme-null-plan-red.log` | 空单计划在校验前解引用，1失败 |
| **`cpu-scheme-pending-complete.log`** | 最终10/10、退出码0，含空计划及校验绑定拒绝 |
| `cpu-scheme-pending-build.json`、`cpu-scheme-pending-source-state.csv` | 完整命令、4 DLL身份及831文件独立快照；构建后采指纹，不冒充构建前冻结 |
| `cpu-scheme-pending-boundaries.json` | 20:38十原配置/原GPU日志哈希不变，无真实会话文件、候选/host为0、109 Stopped/Disabled |

此次Service依赖已因源码改变重建，其Hardware副本与20:25单侧频率修复一致；ControlCenter仍未重新构建或运行，不称最新完整候选。GUID fake目录自清，无实机测试原值需恢复。保留必要构建依赖及少量红/绿日志、快照以复用验证，不重试已拒绝的清理。

## 下一步与限制

优先核对真实PerformanceController＋WindowsCpuTuningTransport在跨方案事务失败时，是否完整恢复每个被改方案，及RolledBack是否会使上层过早清除归属。当前transport按字段保存powerSnapshots，尚未证明跨方案异常回滚完整；本报告只证明已经保留为RecoveryRequired的单CPU父操作可以安全接续。随后处理CPU批与NativeMode/OEM副作用并存、复合/多父操作及自动化、历史完成计划/新Active、日志/capture完成空隙、worker与客户端交接。没有扩大未知OEM/PBO协议或本机数值权限。

收尾同组扩展：单条命令原plans被损坏为null时原校验顺序抛NullReferenceException；先红复现，再将CommandValidation前移，最终10方法通过并保持原记录零写。没有增加测试方法或硬件范围。
