# CPU批计划中间态恢复与重复字段结果

2026-10-17 20:19，阶段3局部分支完成。服务9方法＋底层fake transport 1方法，共10个关键方法通过。没有打开原生驱动、启动真实候选、写入实机参数、安装或发布。

## 根因与实现

仅有整批WriteBefore及最终WriteTargetDetails，无法证明停在前几个计划后的中间值。原`SetCpuTuningBatchCommand`现在作为可选`ControlExecutionState.CpuWriteBatch`在原首次派发前落盘；不新增实机读取、不复制每字段整份计划。

`ValidPendingCpuBatch`检查原父OperationId／CommandKind、命令有效性、无NativeMode、无电源方案切换、仅已有CO／Windows字段，以及精确CO／Boost最终目标与原字段标记相符。原会话／身份／设备／进程／启动／电源／日志检查继续沿用。仅内部旧会话恢复入口使用原计划前缀推导额外已知值；逐核和AC/DC可分别处于已证明的前值、计划目标或最终退出值。缺原批计划的旧记录仍只接受已证明的前值／最终值，不反推未知中间值。

CPU恢复复用原父操作、原首次基线、Windows分方案按索引恢复及CO精确当前值比较；部分恢复失败保留原父操作与原计划，不新建End掩盖。新恢复运行时会再次核对最终Windows／CO并确认原记录后才清原待办。

底层`PerformanceController.ApplyCpuTuningBatchAsync`已依次写完相同字段时，`requested.ToDictionary`因重复键抛错、回滚成功写入。改为同字段保留最后目标后生成FinalValues；实际写入顺序及原失败回滚逻辑不变。

复核损坏检查点发现原批逐核前值对象存在但核心字典缺失会抛ArgumentNullException。先红复现，再在共用CpuWriteTarget入口拒绝缺逐核／双模式数据；不以异常或默认值接管记录。

## 范围与验证

| 方法组 | 证明范围 |
|---|---|
| `Cpu_batch_intermediate_restores_exact_curve_boost_frequency_and_parking_baselines` | fake停在第1计划后，CO−15、Boost0、频率4400/4300、停泊20/30均有实际值断言；跨服务分别恢复CO退出配置−30、Boost2/4、频率4700/4700、停泊50/50 |
| `Cpu_batch_intermediate_partial_final_restore_retries_without_replacing_original_parent` | CO恢复前4核−30、后4核仍−15失败；保留原父操作，无End计划；新runtime完成 |
| `Cpu_batch_intermediate_missing_foreign_or_scheme_changing_evidence_and_external_values_are_not_recovered` | 缺批计划、外来父操作、计划切换方案、缺逐核前值及外部核心−7全部零写，原记录不变 |
| `Cpu_batch_original_plans_are_durable_before_first_native_dispatch` | native fake首次调用前，原OperationId、计划顺序和数值已在原日志 |
| 上一独立CPU单元5方法 | 精确标记、部分态、失败重试、缺记录／外改和确认后Windows变化回归；沿用已修正fake并有实际部分值断言 |
| `Cpu_batch_repeated_field_reports_last_target_without_rolling_back_successful_writes` | 底层fake transport真实执行4400→4600，2次写入、Applied、FinalValues与最终值均4600，原先重复键错误消除 |

附件目录：`C:/Users/Administrator/AppData/Local/Temp/CpuProtocolAudit/`。

- `cpu-batch-intermediate-red.log`：初始测试集合表达式编译诊断，不计测试结果。
- `cpu-batch-intermediate-red-tests.log`：4新服务方法失败，包含原计划缺失、未知中间值拒绝、未进入部分恢复。
- `cpu-batch-native-red.log`：底层重复MaxFrequencyMhz键导致RolledBack，1失败。
- `cpu-batch-intermediate-final.log`：初轮9通过，早于损坏检查点扩展，不能代替最终结果。
- `cpu-batch-malformed-red.log`：缺逐核前值抛异常，1失败。
- **最终**`cpu-batch-intermediate-verified.log`：服务9/9、退出0；`cpu-batch-native-final.log`：底层1/1、退出0。底层最后通过后只改服务证据计算与对应服务测试，未改该底层测试输入，不重复构建。
- `cpu-batch-build.json`：完整两条命令、配置、日志校验值及5 DLL身份；`cpu-batch-source-state.csv`：829文件独立源码快照。指纹为构建后采集，不冒充构建前冻结；不覆盖前单元快照。
- `cpu-batch-boundaries.json`：20:19十原配置及原GPU日志SHA256不变，无真实会话文件，候选／host为0，109服务Stopped／Disabled。

全部测试注入fake，fixture各自GUID临时目录自清，无实机测试原值需要恢复。保留当前测试运行依赖输出、5 DLL、少量失败／最终日志及快照用于有效构建复用和验收追溯，不重试已拒绝的递归清理。

## 剩余事项

跨方案批写、CPU批与NativeMode/OEM副作用并存、复合／多父操作和自动化仍未闭合；不将本报告概括为全部批操作恢复通过。只改单侧AC/DC时，命令编译、Windows预记录与底层字段配对的规则尚需在后续批范围核对；本轮正向频率／停泊均显式指定AC/DC。旧完成计划与新Active、最终日志／capture完成空隙、worker及客户端交接继续排队。所有结果为隔离证据，实机效果及本机−30设备绑定配置仍待。
