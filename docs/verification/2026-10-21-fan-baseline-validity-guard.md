# FAN-P01：DLM 映射基线有效性防护

范围：`BldingFanEcTransport`、`BldingLifecycleTests*.cs`。保留进入本单元前的全部 dirty；未修改 journal schema、PawnIO adapter 或硬件写入 gate。协议依据见 [风扇协议审计](2026-10-21-sol-fan-protocol.md)。

## 行为

- 新 lease 在互斥事务内先读 1060。bit7=0 时，在读取 C83C/D、基线 checkpoint 和任何 EC 数据值写入之前抛出 `bldingFanBaselineMappingUnavailable`。已 ready 的测试构造入口也检查。
- ready 的初次显式 Open 在 OpenCore 返回后、尚无原始快照时验证；OpenCore 的 ready 分支仅恢复路径验证。实际生产 OpenCore 的首次初始化已验证，不重复抓取；SetTargets 保留自身的一次抓取。
- 导入恢复记录时，在采纳字段、访问端口或重写 checkpoint 前拒绝 baseline.1060.bit7=0；覆盖 Pending、Released、Unchanged。原始证据由调用方保留，不生成可信完成记录，不重新开启映射。
- 已归属 lease 的当前映射关闭时，在读取目标前抛出 `bldingFanOwnershipChanged`，保留 HasWritten 和恢复待办；不能用不可访问目标返回的零完成 Clear。
- 移除 Open/SetTargets/Clear 的全部 1060 数据值写入。可接受路径要求初始映射已开启，并保持映射；有效映射路径继续使用原 WAL、before/attempted 候选值、归属校验及取消边界。
- 旧测试中自动开关映射的假设改为映射已开启的 fixture。Clear 不再写 1060，对应取消断点由第 1/4 次写改为第 1/3 次写。

## 测试与证据

新增三方法（fake 可令关闭映射后的目标返回诱导性零或抛出无效读取）：

1. `Unmapped_new_lease_rejects_before_target_reads_checkpoints_or_value_writes`：Open、SetTargets 均无目标读取/checkpoint/值写入。
2. `Legacy_unmapped_baseline_pending_released_and_unchanged_are_rejected_without_rewriting_evidence`：三类旧记录均无端口访问、无 checkpoint 重写，保留原 Pending。
3. `Mapping_loss_during_owned_lease_cannot_complete_clear_using_unmapped_zero_targets`：丢失映射不能清除恢复待办或重开映射。

root 已执行生产修改前 RED：三方法均实际失败，零跳过；编译成功，运行期间源码变更为零。证据位于 `C:/Users/Administrator/AppData/Local/Temp/XisuraProtocolImplementation-20261021/tests/fan-red/results.trx`。

root 随后统一 GREEN：上述三方法＋原 `Interrupted_clear_preserves_snapshot_and_shutdown_is_not_repeated_after_completion`、`Failed_ec_checkpoint_prevents_the_next_value_write_and_keeps_recovery_state`，5/5通过、零跳过。证据为同根 `tests/fan-green/results.trx`、`run.json`；构建持统一mutex，702输入运行中及结束后零变化。其他旧fixture仅编译，未把整个旧测试类记为已重验；全部为fake端口，未接触本机EC。

本单元源文件变更前备份与精确差异保留在 `C:/Users/Administrator/AppData/Local/Temp/XisuraProtocolImplementation-20261021/fan`，用于区分既有 dirty 与本次变更；根 `baseline` 未覆盖。备份因复核及回滚需要保留。

## 限制

bit7 已开仅为必要条件，不能证明本机型号、协议资格、独立读数一致性、外部控制者处置或旧记录来源可信。当前 schema 无法表达关闭映射前的独立释放证据；不迁移旧记录，不实现关闭映射后的完成推断。现有 B20 解释未获硬件验证；本防护不授权接管或开启 gate。

本报告作者未操作硬件、服务、GUI或构建；root统一构建/验证见上。实际调速及EC交还仍未通过，未安装、发布或提交。
