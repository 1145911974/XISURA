# Fan 映射租约 Transport 集成计划

**目标：** 完成映射租约跨 transport、provider、runtime 的持久化、释放与独立恢复观察。

**边界：** 阶段4仍为4/7；实机写操作未执行。17原件边界以 `XisuraV35PptRoundtrip-20261023-completion/boundary.json` 为准。

## 恰好10个指定方法

- Transport，`BldingLifecycleTests.MappingLease.cs`：`Mapping_lease_persists_before_mapping_and_target_writes_and_rejects_capture_loss`；`Mapping_lease_ordinary_release_reuses_ownership_and_finally_restores_only_mapping_bit`；`Mapping_lease_new_process_reconciles_opening_lost_ack_without_touching_external_targets`；`Mapping_lease_partial_target_recovery_rejects_external_owner_and_releases_before_unmapping`；`Mapping_lease_restore_lost_ack_reconciles_unmapped_state_without_reading_targets`。
- Legacy，`BldingLifecycleTests.Mapping.cs`：`Legacy_unmapped_baseline_pending_released_and_unchanged_are_rejected_without_rewriting_evidence`。
- Provider，`MiProviderLifecycleTests.MappingFan.cs`：`Mapping_fan_provider_keeps_lease_on_release_and_observes_final_unmapped_state`；`Mapping_fan_provider_new_process_restores_mapping_only_or_partial_target_checkpoint`。
- Runtime，`ClientSessionExitRecoveryTests.MappingFan.cs`：`Mapping_fan_ordinary_release_retains_mapping_owner_until_verified_end`；`Mapping_fan_prior_pending_recovers_mapping_only_and_partial_target_leases`。

## 状态

- [x] **1. 建立恰好10个RED方法**：全部方法已完成；Final 10/10 通过，零跳过。
- [x] **2. 接通映射租约**：实现及调用链复核完成。legacy map1 保持兼容，legacy map0 拒绝；不得泛称新 metadata 缺失时一律端口前拒绝。
- [x] **3. 软件验证**：测试输入785；host/GUI输入788；19项产品。Fan/CPU高级页只读检查及正式 TrayExit 完成：205请求全为 `getDeviceState`，17原件无差，进程/IPC均为0。
- [ ] **4. V35 实机准入与写操作**：当前构建及只读 GUI 集成、退出观察已完成；实机写未做。先接通 production trusted Pawn factory，再按17原件边界完成V35准入及受控Fan单点；逐点恢复并独立确认，之后再更新阶段状态。
