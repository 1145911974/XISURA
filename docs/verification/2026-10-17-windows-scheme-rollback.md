# 原生Windows跨方案事务回滚

2026-10-17 20:50，阶段3底层分支10方法隔离通过。生产PerformanceController→WindowsCpuTuningTransport→WindowsPowerSettingsTransport三层，仅最后IWindowsPowerSettingsApi为fake；没有系统电源API调用、本机方案切换、参数写入、候选启动、安装或发布。

## 已复现与修改

旧transport按字段保存一个powerSnapshots，跨方案重复频率/Boost/停泊写入时丢失其他方案的准确原值。RestoreField没有独立核对恢复结果，Windows-only RestoreTransaction直接返回；因此其他方案未恢复、或恢复写入被忽略，仍可能返回RolledBack。4新方法修复前均失败。

新增独立IWindowsPowerSettingsRecoveryTransport接口，生产WindowsPowerSettingsTransport直接提供其已有ReadSchemeAsync和RestoreSettingAsync，未改硬件协议。CPU transport在每次原生窗口字段派发前按(方案,字段)保留首次准确原值及本次观察/目标，不用最后访问方案替代第一次快照。跨方案字段恢复复用原逐索引比较写入，未启用方案不被激活；只接受原准确值或本事务已知前值/目标，未知外改索引保留并返回恢复失败。恢复后按原方案独立读回，原选中方案最后恢复并核验；实际调用全部仍过生命周期门。

失败及生命周期中断保留底层原快照，只有全部恢复成功才释放。重复RestoreField及事务末核验遇到已在目标的索引只读跳过，不重复值写。旧非scoped测试transport兼容路径及NativeMode/OEM原处理保留；此次正向生产链证据限Windows-only跨方案事务，不能据此概括混合OEM模式回滚完成。

## 验证

4新`Windows_scheme_transaction_`方法：

1. A→B→A批写，在第7或13次原生索引写入后故障，确认故障确实触发；两方案全部12个频率/Boost/停泊索引及原选中方案均恢复准确试前值，才返回RolledBack。
2. 故障同时把A/DC频率外改4123，保留该值；其余可证明索引恢复，返回RecoveryRequired，不假报RolledBack。
3. fake忽略恢复4700的写入，独立读回发现后返回RecoveryRequired；解除故障，用同一transport原快照继续恢复并完整核对。
4. 恢复中首次值写使生命周期暂停，最后native调用标记为paused；没有后续native API调用。重新准入后用原快照完成全部恢复。

6旧方法：单侧频率及方案变化、写后失败/鲜读失败3项；CPU transport内部暂停1项；取消后准确恢复1项；未启用方案单索引恢复不动选中方案和兄弟值1项。最终10/10、退出码0。

证据目录`C:/Users/Administrator/AppData/Local/Temp/CpuProtocolAudit/`：

| 附件 | 范围 |
|---|---|
| `windows-scheme-rollback-red.log` | 原4方法失败，含原生回滚不全、忽略写误报成功 |
| `windows-scheme-rollback-green.log` | 3通过、1失败；原第二故障点15因相同值跳过未触发，测试纠正为13并新增FailureTriggered断言，不算生产缺陷 |
| **`windows-scheme-rollback-final.log`** | 最终4新＋6旧，10/10、退出0 |
| `windows-scheme-rollback-build.json`、`windows-scheme-rollback-source-state.csv` | 完整命令、2 DLL校验值及833文件独立快照；构建后采指纹，不冒充构建前冻结 |
| `windows-scheme-rollback-boundaries.json` | 20:50十原配置及原GPU日志哈希不变，无真实会话、候选/host为0，109 Stopped/Disabled |

只编译底层与测试；Service中的Hardware副本仍为20:38版本，集成时须按依赖变化重建，不能混称最新完整候选。fake仅测试内存，无实机试前值需恢复。保留必要单元输出/依赖和小型日志、快照供复用；不重试已拒绝的清理。

## 上层边界与下一项

调用核对：WindowsHomeHardwareProvider将底层RolledBack传回；HomeServiceRuntime.ExecuteTrackedCommandAsync会把字段归属退到previousOwnership，而CompleteWindowsWriteAsync当前仅在Mutation.NoMutation时回退原分方案Writes。若本次回滚到之前用户已调的4400，但分方案元数据仍保存新目标4300，后续退出可能冲突。此为源码定位风险，尚需上层故障注入证明并修复；不能以本报告宣称整条RolledBack归属清理完成。

接着处理CPU批与NativeMode/OEM混合、复合父操作/自动化、完成空隙及worker/客户端交接。阶段3仍进行中；没有实机验收或本机CO退出配置落地声明。
