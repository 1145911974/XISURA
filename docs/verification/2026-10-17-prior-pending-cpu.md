# 独立CPU未决跨服务恢复：精确写入证据与部分恢复

2026-10-17 19:42。阶段3局部分支完成，最终10个测试方法通过；没有启动真实候选、打开原生驱动、写入实机参数、安装或发布。阶段3整体仍进行中。

19:54证据更正：[后续退出CPU单元](2026-10-17-prior-exit-cpu.md)发现本报告fake未应用普通CO／Boost指令，原10通过日志不能单独证明它们形成真实混合值。修正fake并给Seed增加实际逐核／ACDC部分值断言后，本报告5个CPU方法已在`prior-exit-cpu-final.log`重验通过。历史日志和源码快照保留原身份，不改写其通过范围；后续End内部分恢复也已在该报告闭合。

## 问题与修改

旧记录保留首次基线及失败后的观察值，无法独立证明本次逐核CO／AC/DC写入的准确前值和目标。现在在原命令首次派发前，将已有读取保存为`WriteBefore`、`WriteBeforeDetails`、`WriteTargetDetails`；不新增主页模式或正常命令的硬件读取。逐核目标按命令计划计算，Boost保留AC/DC枚举，连续批计划按顺序计算最终目标；原首次基线不变。

跨服务内部恢复只接受一个归属完整的`SetCpuTuningCommand`或`SetCpuTuningBatchCommand`父操作。逐核／Windows索引必须分别处于可证明的本次前值、本次目标或最终退出值；出现其他值、缺逐核／双模式证据、设备／会话／原记录不匹配时保留原待办，不猜测或覆盖。

Windows仍用原分方案首次基线和按索引比较恢复，不激活其他电源方案。先持久化已核对的部分写入状态，再调用既有恢复；CO按精确当前逐核值比较恢复。确认完成后才结清原OperationId／CommandKind，随后建立独立的退出计划。失败或中断保留原记录，同runtime或新runtime可继续。

复核另复现确认缺口：Windows恢复确认后、原CPU结案前再次变化为旧前值，旧实现允许中间态通过并将原父操作替换为End。新增结案前独立Windows基线核对；变化时保留原CPU父操作，不写End计划、不覆盖外改。

## 调用边界

- `HomeServiceRuntime.Control.cs`→`CpuWriteEvidence.cs`：仅原直接CPU跟踪路径用已有before生成证据，原字段首次基线及写后观察独立保留。
- `ClientSession.Restart.cs`／`LiveState.cs`：沿用原进程、启动、电源、设备、capture、原日志核对；两轮只对已证明的CPU字段放行已知部分态，其他页面严格比较。
- `ClientSession.PriorRestore.cs`→`PendingCpu.cs`：仅内部旧会话恢复准入，沿用原父操作和可撤销原session作用域；每次派发仍走`TrackHardwareDispatchAsync`写前复查，普通旧客户端epoch没有放宽。
- Windows恢复使用`RestoreWindowsScopesAsync`，CO使用provider精确`RestoreCpuFieldAsync`。原父操作结案前再次核对CO最终值、Windows原方案基线及原日志。
- 生产worker尚未调用完整恢复入口；本报告不代表后台自动恢复或实机生命周期已通过。

## 验证与附件

附件目录：`C:/Users/Administrator/AppData/Local/Temp/CpuProtocolAudit/`。实际命令、配置、3个DLL校验值及独立826文件源码快照见`prior-pending-cpu-build.json`。源码指纹在构建后采集，不冒充构建前冻结证明；无源码修改后重复构建。

| 附件 | 结果／用途 |
|---|---|
| `prior-pending-cpu-red.log`、`prior-pending-cpu-green.log` | 初始编译诊断；不是测试通过证据 |
| `prior-pending-cpu-red-tests.log` | 原恢复缺口3失败、1通过 |
| `prior-pending-cpu-green-tests.log` | 首轮4方法通过，早于最终确认修复 |
| `prior-pending-cpu-confirmation-red.log` | 确认后Windows变化时原父操作被替换，1失败 |
| `prior-pending-cpu-final.log` | 最终10/10通过、退出码0 |
| `prior-pending-cpu-boundaries.json` | 19:42只读边界：十原配置及原GPU日志SHA256不变、无真实会话文件、候选／host为0、109服务Stopped／Disabled |
| `prior-pending-cpu-source-state.csv`、`prior-pending-cpu-build.json` | 本单元独立源码与构建身份；不覆盖旧单元快照 |

最终方法：`Prior_pending_cpu_`四项、`Cpu_pending_marker_contains_exact_before_and_target_before_first_native_dispatch`一项、`Prior_mode_`四项、`Windows_scopes_restore_first_baselines_after_repeated_scheme_visits_and_batch_writes`一项。新CPU测试覆盖CO、Boost、AC/DC频率已知部分态；CO恢复半途失败后的同／新runtime续跑；缺证据／外部逐核值／错误命令种类零写；首次派发前证据落盘；Windows确认后变化不结清原操作。全部使用注入fake；fixture删除各自GUID目录，没有实机测试原值需要恢复。保留这些小型日志及3个当前DLL用于验收追溯，不重试已拒绝的递归清理。

## 未完成与限制

- 本单元不证明PBO、OEM温度／功耗或其他高级标量写入恢复；这些未知协议不新增可写能力。
- 分方案切换、多父操作／复合自动化、与NativeModeAttempt并存、批计划中既非整体前值也非最终目标的中间值仍需后续处理，不能概括为全部CPU恢复完成。
- End计划内逐核部分恢复、旧完成计划与新Active区分、最终日志完成／capture未完成空隙仍待；随后接worker及客户端交接。
- 核心停泊索引沿用同一恢复实现，但本轮未新增停泊专门故障注入，不扩大证据范围。
- CO −30仅在fake设备退出配置中验证，本机实际绑定配置尚未落地；没有新鲜实机CO读回，不据历史−50判断当前值。
