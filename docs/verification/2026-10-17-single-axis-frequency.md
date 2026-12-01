# 单侧频率保留未指定侧：跨方案恢复前置修复

2026-10-17 20:25，阶段3继续；10个方法隔离通过，无原生系统调用、实机参数写入、候选启动、安装或发布。

## 根因与修改

服务`PrepareWindowsWriteAsync`及界面意图均为未指定AC/DC保留当前值。但`PerformanceController.Fields`将缺失侧回退到指定侧，导致仅AC3600也向DC写3600，原预记录与实际写入不一致；批量切换方案后仍存在同一问题。此为跨方案恢复的前置一致性缺口，优先修复，不将其单独通过概括为跨方案恢复完成。

仅在缺一侧时保留私有`PartialFrequencyValue`，到该字段真正派发前经现有生命周期门读取当前方案频率对，再将未指定侧补齐为准确当前值。已解析目标写回原requested数组，最终返回准确完整频率对；后续批步骤重新读取，避免复用旧方案或前一步之前的数值。旧MaxFrequencyMhz仍指定两侧；明确AC/DC保持原行为。正常双侧写入无新增读取。

仍使用原WindowsCpuTuningTransport写入与独立读回；失败按原事务恢复捕获值，普通取消使用未取消恢复token且仍受生命周期门控制。未引入新公开API、IPC权限或硬件协议。核心停泊单侧本来就被CommandValidation拒绝，本单元不扩大其可写范围。

## 测试及边界

3新方法使用生产PerformanceController＋WindowsCpuTuningTransport，注入fake Windows电源接口；不调用本机powercfg或电源API。

- `Single_axis_frequency_preserves_other_side_and_legacy_frequency_still_sets_both`：试前3800/3000，AC→3600保留DC3000，DC→2200保留AC3800，legacy3600仍写3600/3600；返回值为准确频率对，无其他快照字段变化。
- `Partial_frequency_batch_uses_fresh_selected_scheme_values_and_preserves_prior_axis_writes`：方案A3800/3000仅改AC3500；fake切到B4900/2100仅改DC1800再改AC4200；实际三次写入严格为3500/3000、4900/1800、4200/1800。
- `Partial_frequency_readback_failure_restores_original_pair_and_unreadable_pair_prevents_write`：模拟写后另一侧读回错误，恢复准确试前3800/3000；另验证首次捕获成功、第二次派发前读取失败时零写入。

7旧方法：精确Boost失败回滚、无效Boost写前拒绝、Windows-only无SMU捕获、鲜读快照、重复字段最终值、相同值跳过/模式复位后再核对、取消后恢复原快照。

附件均在`C:/Users/Administrator/AppData/Local/Temp/CpuProtocolAudit/`：`single-axis-frequency-red.log`原2失败/1通过；`single-axis-frequency-final.log`最终10/10、退出0；`single-axis-frequency-build.json`含完整命令、2 DLL身份及独立829文件`single-axis-frequency-source-state.csv`。指纹为构建后采集，不冒充构建前冻结。

`single-axis-frequency-boundaries.json`于20:25确认十原配置及原GPU日志哈希不变，无真实会话文件，候选/host为0，109服务Stopped/Disabled。没有实机试前值需恢复；fake仅在测试内存中生效。保留必要当前单元输出及小型证据以复用构建，不重试已拒绝清理。

## 未完成

跨方案批量未决的原每索引before/target证明、恢复中断接续、与NativeMode/OEM并存、复合待办、完成空隙及worker/客户端交接仍待。该底层单元没有重建Service/ControlCenter；它们目录中的Hardware依赖仍来自此前批单元，不能混称同一最新候选。后续服务改动或集成验证需按依赖变化重建相应目标，不重复本单元未受影响测试。
