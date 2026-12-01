# 2026-10-26 r0 evidence index

## Service.Tests 原始 TRX：20 个失败

原件：`C:\Users\Administrator\AppData\Local\Temp\XisuraUsableRelease-20261026\r0-service-baseline.trx`（只读；未修改）。TRX counters：550 executed、530 passed、20 failed。文件时间：2026-10-26 19:59 (+08:00)；失败测试 startTime 范围 19:59:29.510 至 19:59:42.826 (+08:00)。此 TRX 是 Service.Tests 单工程记录，不代表 ControlCenter 或全套 1,350 项。TRX 未记录启动命令；下表逐条保留测试名、断言/异常摘要及栈首 `path:line`。

交接文档称全套 1,350 项、1,317 通过、33 失败（Service 20、ControlCenter 13、其余 8 工程 0，约 45 秒），但没有附全套原始 TRX。以下 20 项已由本次指定 Service TRX 直接核实；余下 13 项的原始记录仍缺。

### 控制读回次数契约（2）

| 测试 | TRX 错误摘要 | 首个源位置 | 开始时间 (+08:00) |
|---|---|---|---|
| `Interface_acknowledgement_is_not_effective_confirmation_and_delayed_reversion_is_recorded` | Assertion failed. 预期值相等。 expected: 0 actual: 1 Assert.AreEqual(0, provider.ReadControlsCount) | `C:\Users\Administrator\Documents\ChatGPT\蛟龙\.worktrees\release108\tests\Jiaolong.Service.Tests\HomeServiceRuntimeTests.cs:line 44` | 19:59:38.487 |
| `Applied_command_refreshes_controls_from_hardware_after_write` | Assertion failed. 预期值相等。 expected: 1 actual: 2 Assert.AreEqual(1, provider.ReadControlsCount) | `C:\Users\Administrator\Documents\ChatGPT\蛟龙\.worktrees\release108\tests\Jiaolong.Service.Tests\HomeServiceRuntimeTests.cs:line 232` | 19:59:38.494 |

### 生产端口写入安全门（1）

| 测试 | TRX 错误摘要 | 首个源位置 | 开始时间 (+08:00) |
|---|---|---|---|
| `Production_ports_require_chip_mapping_and_durable_checkpoint_before_any_value_write` | Assertion failed. Expected exception of exact type IOException but no exception was thrown. Assert.ThrowsExactly<IOException>(transport.Open) | `C:\Users\Administrator\Documents\ChatGPT\蛟龙\.worktrees\release108\tests\Jiaolong.Service.Tests\BldingPawnIoIntegrationTests.cs:line 18` | 19:59:41.134 |

### 风扇恢复状态、字段退役与日志/基线完整性（7）

| 测试 | TRX 错误摘要 | 首个源位置 | 开始时间 (+08:00) |
|---|---|---|---|
| `Fan_provider_keeps_unreleased_ec_and_original_firmware_until_the_same_parent_can_retry` | Assertion failed. 预期值相等。 expected: Unknown actual: NoMutation Assert.AreEqual(HardwareMutation.Unknown, failed.Mutation) | `C:\Users\Administrator\Documents\ChatGPT\蛟龙\.worktrees\release108\tests\Jiaolong.Service.Tests\MiProviderLifecycleTests.FanRecovery.cs:line 183` | 19:59:38.568 |
| `Fan_release_retires_manual_fields_only_with_ec_release_readback` | Assertion failed. 预期值相等。 expected: 0 actual: 1 Assert.AreEqual(shouldRetire ? 0 : 5, released.ExecutionState!.Fields.Keys.Count(key => key.StartsWith("fan.", StringComparison.Ordinal))) | `未记录` | 19:59:38.498 |
| `Fan_unchanged_provider_preserves_external_targets_without_ec_or_firmware_value_writes` | Assertion failed. 预期值相等。 expected: Applied actual: RecoveryRequired Assert.AreEqual(CommandState.Applied, result.State) | `C:\Users\Administrator\Documents\ChatGPT\蛟龙\.worktrees\release108\tests\Jiaolong.Service.Tests\MiProviderLifecycleTests.FanRecovery.cs:line 50` | 19:59:38.530 |
| `Fan_provider_releases_persisted_ec_before_restoring_original_firmware_flag` | Assertion failed. 预期值相等。 ServiceError { Code = RollbackFailed, MessageKey = rollbackFailed, IsRetryable = False, CorrelationId = 68e06f51-1dc2-4b12-ab4e-66806f703420, Details = System.Collections.Generic.Dictionary`2[System.String,System.String] } expected: Applied actual: RecoveryRequired Assert.AreEqual(CommandState.Applied, result.State) | `未记录` | 19:59:38.563 |
| `Fan_provider_reconciles_lost_firmware_ack_without_repeating_verified_ec_or_firmware_writes` | Assertion failed. 预期值相等。 expected: Unknown actual: NoMutation Assert.AreEqual(HardwareMutation.Unknown, failed.Mutation) | `C:\Users\Administrator\Documents\ChatGPT\蛟龙\.worktrees\release108\tests\Jiaolong.Service.Tests\MiProviderLifecycleTests.FanRecovery.cs:line 229` | 19:59:38.604 |
| `Recovery_writer_preserves_original_scope_and_accepts_only_release_writes_after_observation` | 测试方法 Jiaolong.Service.Tests.FanEcRecoveryJournalTests。Recovery_writer_preserves_original_scope_and_accepts_only_release_writes_after_observation 引发了异常: System.IO.IOException: bldingFanBaselineMappingUnavailable | `C:\Users\Administrator\Documents\ChatGPT\蛟龙\.worktrees\release108\src\Jiaolong.Service\Home\BldingFanEcTransport.cs:line 246` | 19:59:38.337 |
| `Recovery_writer_refuses_changed_first_observation_or_missing_capture_without_replacing_original_journal` | Assertion failed. Expected exception of exact type InvalidDataException but caught IOException. expected type: System.IO.InvalidDataException actual exception: System.IO.IOException: Current store file is missing but recovery backups remain; original evidence retained. at Jiaolong.Service.Storage.AtomicJsonStore.EnsureCurrentNotLost() in C:\Users\Administrator\Documents\ChatGPT\蛟龙\.worktrees\release108\src\Jiaolong.Service\Storage\AtomicJsonStore.cs:line 106 at Jiaolong.Service.Home.ClientControlSessionStore..ctor(String root) in C:\Users\Administrator\Documents\ChatGPT\蛟龙\.worktrees\release108\src\Jiaolong.Service\Home\ClientControlSessionStore.cs:line 32 at Jiaolong.Service.Home.ControlExecutionJournal.ValidateFanCaptureAsync(HardwareIdentity identity, CancellationToken token) in C:\Users\Administrator\Documents\ChatGPT\蛟龙\.worktrees\release108\src\Jiaolong.Service\Home\ControlExecutionJournal.FanBinding.cs:line 69 at Jiaolong.Service.Home.ControlExecutionJournal.<>c__DisplayClass21_0.<CreateFanEcRecoveryCheckpointWriterAsync>g__Writer\|0(FanEcRecoveryCheckpoint checkpoint) in C:\Users\Administrator\Documents\ChatGPT\蛟龙\.worktrees\release108\src\Jiaolong.Service\Home\ControlExecutionJournal.FanBinding.cs:line 21 at Microsoft.VisualStudio.TestTools.UnitTesting.Assert.IsThrowsFailing[TException](Action action, Boolean isStrictType) Assert.ThrowsExactly<InvalidDataException>(() => binding.Writer(pending)) | `C:\Users\Administrator\Documents\ChatGPT\蛟龙\.worktrees\release108\tests\Jiaolong.Service.Tests\FanEcRecoveryJournalTests.Recovery.cs:line 71` | 19:59:38.337 |

### 会话/恢复所有权与重启续接（6）

| 测试 | TRX 错误摘要 | 首个源位置 | 开始时间 (+08:00) |
|---|---|---|---|
| `Runtime_binds_current_session_epoch_and_owner_then_releases_scope_after_zero_write` | Assertion failed. 预期值不应为 null。 actual: null Assert.IsNotNull(provider.Captured) | `C:\Users\Administrator\Documents\ChatGPT\蛟龙\.worktrees\release108\tests\Jiaolong.Service.Tests\GpuRecoveryJournalTests.cs:line 162` | 19:59:38.391 |
| `Prior_live_state_retains_original_partial_exit_plan_and_native_fan_requirements` | 测试方法 Jiaolong.Service.Tests.ClientSessionExitRecoveryTests。Prior_live_state_retains_original_partial_exit_plan_and_native_fan_requirements 引发了异常: System.Collections.Generic.KeyNotFoundException: The given key 'clientSessionRecovery' was not present in the dictionary. | `C:\Users\Administrator\Documents\ChatGPT\蛟龙\.worktrees\release108\tests\Jiaolong.Service.Tests\ClientSessionExitRecoveryTests.Restart.cs:line 36` | 19:59:34.176 |
| `Restarted_worker_preserves_missing_corrupt_and_changed_original_records` | Assertion failed. 预期字符串相等。 字符串长度不同(预期: 21，实际: 22)，且有 1 处不同。首次差异位于索引 0。 expected: "SessionCaptureMissing" actual: "OriginalRecordsInvalid" Assert.AreEqual(reason, result.Error!.Details["clientSessionRecovery"]) | `C:\Users\Administrator\Documents\ChatGPT\蛟龙\.worktrees\release108\tests\Jiaolong.Service.Tests\ClientSessionExitRecoveryTests.Restart.cs:line 36` | 19:59:37.019 |
| `Prior_live_state_matches_original_multi_page_ownership_without_adopting_or_writing` | Assertion failed. 预期值相等。 expected: RecoveryRequired actual: Applied Assert.AreEqual(CommandState.RecoveryRequired, result.State) | `C:\Users\Administrator\Documents\ChatGPT\蛟龙\.worktrees\release108\tests\Jiaolong.Service.Tests\ClientSessionExitRecoveryTests.Restart.cs:line 34` | 19:59:33.956 |
| `Restarted_worker_retains_unresolved_gpu_parent_without_reconciling_or_adopting_it` | Assertion failed. 预期值相等。 expected: 302cc01c-4ab1-4709-9b21-d6a07ae9e44b actual: null Assert.AreEqual(id, ReadRecoveryScope?.Invoke()) | `C:\Users\Administrator\Documents\ChatGPT\蛟龙\.worktrees\release108\tests\Jiaolong.Service.Tests\ClientSessionExitRecoveryTests.cs:line 1430` | 19:59:37.080 |
| `Explicit_handoff_rejects_foreign_requests_uncertain_process_and_changed_original_scope_without_writes` | Assertion failed. 预期字符串相等。 字符串长度不同(预期: 21，实际: 22)，且有 1 处不同。首次差异位于索引 8。 expected: "OriginalScopeMismatch" actual: "OriginalRecordsInvalid" Assert.AreEqual("OriginalScopeMismatch", refused.Error?.Details.GetValueOrDefault("clientSessionRecovery")) | `未记录` | 19:59:32.998 |

### DirectAuthority 暂存/反射调用（1）

| 测试 | TRX 错误摘要 | 首个源位置 | 开始时间 (+08:00) |
|---|---|---|---|
| `Cached_direct_authority_cannot_survive_pause_resume_or_transport_disposal` | 测试方法 Jiaolong.Service.Tests.V35Mp1AdmissionTests。Cached_direct_authority_cannot_survive_pause_resume_or_transport_disposal 引发了异常: System.Reflection.TargetParameterCountException: Parameter count mismatch. | `C:\Users\Administrator\Documents\ChatGPT\蛟龙\.worktrees\release108\tests\Jiaolong.Service.Tests\V35Mp1AdmissionTests.cs:line 99` | 19:59:38.862 |

### Idle 自动档发布行为（1）

| 测试 | TRX 错误摘要 | 首个源位置 | 开始时间 (+08:00) |
|---|---|---|---|
| `Idle_worker_owns_current_session_disable_stops_and_end_restores_declared_targets` | Assertion failed. 预期值相等。 自动预设目录发布失败：ValidationFailed expected: Quiet actual: Turbo Assert.AreEqual(PerformanceMode.Quiet, fixture.Provider.Mode) | `未记录` | 19:59:33.132 |

### 会话默认配置准入（1）

| 测试 | TRX 错误摘要 | 首个源位置 | 开始时间 (+08:00) |
|---|---|---|---|
| `Defaults_must_be_persisted_before_writes_and_fields_keep_session_and_original_values` | Assertion failed. 预期值相等。 expected: Applied actual: Rejected Assert.AreEqual(CommandState.Applied, result.State) | `C:\Users\Administrator\Documents\ChatGPT\蛟龙\.worktrees\release108\tests\Jiaolong.Service.Tests\ClientSessionExitConfigurationTests.cs:line 30` | 19:59:29.760 |

### 暂停期间寄存器事务边界（1）

| 测试 | TRX 错误摘要 | 首个源位置 | 开始时间 (+08:00) |
|---|---|---|---|
| `Pause_during_selection_finishes_one_register_and_prevents_the_next_transaction` | Assertion failed. 预期值相等。 expected: 1 actual: 0 Assert.AreEqual(1, writing.ValueWrites) | `C:\Users\Administrator\Documents\ChatGPT\蛟龙\.worktrees\release108\tests\Jiaolong.Service.Tests\BldingLifecycleTests.cs:line 51` | 19:59:29.462 |

根因组依据失败断言语义初分，尚未由实现/调用链核定；一组里的测试可能有独立原因。

## ControlCenter.Tests 原始 TRX：13 个失败

原件：`C:\Users\Administrator\AppData\Local\Temp\XisuraUsableRelease-20261026\r0-ui-baseline.trx`（只读；未修改）。TRX counters：584 executed、571 passed、13 failed；失败 startTime 20:01:22–20:01:25 (+08:00)。TRX 未记录命令。

| 测试 | 错误摘要 | 位置 |
|---|---|---|
| `Unknown_spl_does_not_block_a_per_core_co_edit_or_add_unedited_targets` | Assertion failed. 预期值为 null。 actual: "fastPptWatts 必须在 45–75 范围内" Assert.IsNull(plan.Error) | `C:\Users\Administrator\Documents\ChatGPT\蛟龙\.worktrees\release108\tests\Jiaolong.ControlCenter.Tests\PerformanceLiveEditTests.cs:line 29` |
| `Lighting_page_does_not_fake_current_keyboard_color` | Assertion failed. 预期字符串包含指定子字符串。 expected substring: "await Catalog.ApplyAsync" actual: "private async void OnUsePreset(object? sender, EventArgs e)\r\n {\r\n if (applying \|\| saving \|\| loading \|\ | `C:\Users\Administrator\Documents\ChatGPT\蛟龙\.worktrees\release108\tests\Jiaolong.ControlCenter.Tests\PrototypeRoughPageContractTests.cs:line 240` |
| `Follow_enable_discards_native_or_logical_targets_changed_while_publication_waits` | Assertion failed. 预期集合为空。 Automation enabled during the apply's own wait must invalidate the old manual follow. expected count: 0 actual count: 1 Assert.IsEmpty(automatic.Requests()) | `C:\Users\Administrator\Documents\ChatGPT\蛟龙\.worktrees\release108\tests\Jiaolong.ControlCenter.Tests\HomeControlSessionFollowEnableTests.cs:line 73` |
| `Performance_page_uses_live_monitoring_and_always_visible_advanced_controls` | Assertion failed. 预期字符串包含指定子字符串。 expected substring: "currentState = available ? snapshot.Controls.CpuTuning : null" actual: "using System.Text.Json;\r\nusing System.Diagnostics;\r\nusing Jiaolong.Con | `C:\Users\Administrator\Documents\ChatGPT\蛟龙\.worktrees\release108\tests\Jiaolong.ControlCenter.Tests\PrototypeRoughPageContractTests.cs:line 425` |
| `Failed_follow_publication_still_requests_automation_resync` | Assertion failed. 预期值相等。 A persisted follow request must remain pending for service reconnect. expected: 1 actual: 0 Assert.AreEqual(1, resyncs) | `C:\Users\Administrator\Documents\ChatGPT\蛟龙\.worktrees\release108\tests\Jiaolong.ControlCenter.Tests\ControlPresetStoreTests.cs:line 308` |
| `Direct_authority_never_unlocks_residual_and_keep_or_unchanged_adds_no_targets` | Assertion failed. 预期值为 null。 actual: "pptWatts 必须在 45–120 范围内，步长 0.001" Assert.IsNull(noOp.Error) | `C:\Users\Administrator\Documents\ChatGPT\蛟龙\.worktrees\release108\tests\Jiaolong.ControlCenter.Tests\ScalarCpuUiTests.cs:line 85` |
| `Unknown_gpu_readback_keeps_a_target_editor_without_claiming_a_live_value` | Assertion failed. 预期条件为 false。 actual: true Assert.IsFalse(code.Contains("CoreRail.SetValue(null)", StringComparison.Ordinal)) | `C:\Users\Administrator\Documents\ChatGPT\蛟龙\.worktrees\release108\tests\Jiaolong.ControlCenter.Tests\AuditRemediationTests.cs:line 70` |
| `V2_core_status_is_read_only_complete_and_future_ready` | Assertion failed. 预期字符串包含指定子字符串。 expected substring: "DefaultPerformancePresets.CreateDraft(key)" actual: "using System.Text.Json;\r\nusing System.Diagnostics;\r\nusing Jiaolong.Contracts.Commands;\r\ | `C:\Users\Administrator\Documents\ChatGPT\蛟龙\.worktrees\release108\tests\Jiaolong.ControlCenter.Tests\PerformanceWorkspaceV2ContractTests.cs:line 311` |
| `Managed_session_keeps_reading_after_service_restart_but_sends_no_old_lease_commands` | Assertion failed. Expected exception of type InvalidOperationException (or derived) but no exception was thrown. Assert.ThrowsAsync<InvalidOperationException>(() => session.EndControlSessionAsync(dead | `C:\Users\Administrator\Documents\ChatGPT\蛟龙\.worktrees\release108\tests\Jiaolong.ControlCenter.Tests\HomeControlSessionTests.cs:line 641` |
| `Latest_mode_click_previews_immediately_and_supersedes_unstarted_presets` | Assertion failed. 预期字符串包含指定子字符串。 expected substring: "intent == Volatile.Read(ref applyVersion) && isCurrent?.Invoke() != false" actual: "using System.Text.Json;\r\nusing Jiaolong.Contracts.Commands;\ | `C:\Users\Administrator\Documents\ChatGPT\蛟龙\.worktrees\release108\tests\Jiaolong.ControlCenter.Tests\PrototypeRoughPageContractTests.cs:line 24` |
| `Gpu_offset_editor_requires_current_values_and_a_usable_driver_range` | Assertion failed. 预期条件为 true。 actual: false Assert.IsTrue(Ready(hardware, memory)) | `C:\Users\Administrator\Documents\ChatGPT\蛟龙\.worktrees\release108\tests\Jiaolong.ControlCenter.Tests\AuditRemediationTests.cs:line 55` |
| `Enabling_one_follow_page_does_not_reapply_other_followed_pages_and_disabling_keeps_hardware` | 测试方法 Jiaolong.ControlCenter.Tests.HomeControlSessionTests。Enabling_one_follow_page_does_not_reapply_other_followed_pages_and_disabling_keeps_hardware 引发了异常: System.InvalidOperationException: Sequence  | `C:\Users\Administrator\Documents\ChatGPT\蛟龙\.worktrees\release108\tests\Jiaolong.ControlCenter.Tests\HomeControlSessionTests.cs:line 351` |
| `Session_records_real_reply_and_restores_on_start_and_only_one_wake_event` | 测试方法 Jiaolong.ControlCenter.Tests.AutomaticRestoreTests。Session_records_real_reply_and_restores_on_start_and_only_one_wake_event 引发了异常: System.TimeoutException: The operation has timed out. | `C:\Users\Administrator\Documents\ChatGPT\蛟龙\.worktrees\release108\tests\Jiaolong.ControlCenter.Tests\AutomaticRestoreTests.cs:line 351` |

五个纯 source-string 合同失败核对（源码只读）：

| 测试 | 当前源码事实 | 判断与替代的精确断言 |
|---|---|---|
| `Latest_mode_click_previews_immediately_and_supersedes_unstarted_presets` | 模式请求仍先预览；`manualModeRevision` 拦截过期请求；Catalog 的 `Current()` 另加 `followApplicationsStopped` 守卫。[PrototypeWindow.xaml.cs:1278](../../src/Jiaolong.ControlCenter/Prototype/PrototypeWindow.xaml.cs:1278) [PresetCatalogController.cs:339](../../src/Jiaolong.ControlCenter/Services/PresetCatalogController.cs:339) | 仅字面合同漂移，且新增守卫更严格。替代行为断言：A 发布被阻塞时提交 B，释放 A 后只允许 B 调用应用；A 不得提交硬件请求。 |
| `Lighting_page_does_not_fake_current_keyboard_color` | 预设使用现在直接 `ExecuteAsync(SetKeyboardLightingCommand)`，成功后更新 slot/预设标记；状态显示仍源自硬件读回。[LightingWorkspaceV2.xaml.cs:119](../../src/Jiaolong.ControlCenter/Prototype/Controls/LightingWorkspaceV2.xaml.cs:119) [LightingWorkspaceV2.xaml.cs:137](../../src/Jiaolong.ControlCenter/Prototype/Controls/LightingWorkspaceV2.xaml.cs:137) | 不足以判定只是重构：该路径绕开 Catalog 的 page/key 应用协调。替代断言应验证命令归属 `PresetUse + Lighting + key`、确认读回前不得标为 Current，确认失败时不得记忆已应用 slot；当前需行为核验。 |
| `Performance_page_uses_live_monitoring_and_always_visible_advanced_controls` | 旧直赋值已由 `CpuReadbackPresentation.From(snapshot)` 抽取，之后 `currentState = presentation.HardwareState`；硬件状态仍来自 snapshot。[PerformanceWorkspaceV2.xaml.cs:389](../../src/Jiaolong.ControlCenter/Prototype/Controls/PerformanceWorkspaceV2.xaml.cs:389) [PerformanceWorkspaceV2.xaml.cs:412](../../src/Jiaolong.ControlCenter/Prototype/Controls/PerformanceWorkspaceV2.xaml.cs:412) | 仅抽取后字面漂移。替代精确断言：对 `CpuReadbackPresentation.From` 输入可用/不可用 capability 与有/无 CpuTuning 的 snapshot，验证 HardwareState 保持原读回、CanWrite 只反映 capability。 |
| `V2_core_status_is_read_only_complete_and_future_ready` | 组件现在经 `DefaultPerformancePresets.Create(...)` 生成 envelope，内部再调用 `CreateDraft(key)`；工作区不再直接调用 draft factory。[PerformanceWorkspaceV2.xaml.cs:1055](../../src/Jiaolong.ControlCenter/Prototype/Controls/PerformanceWorkspaceV2.xaml.cs:1055) [DefaultPerformancePresets.cs:12](../../src/Jiaolong.ControlCenter/Services/DefaultPerformancePresets.cs:12) | 此断言只是调用层搬移。替代精确断言：`Create(key).Payload` 的公开字段匹配 `CreateDraft(key)`，并确认 capability/baseline 投影只覆盖可用字段、不发硬件命令。 |
| `Unknown_gpu_readback_keeps_a_target_editor_without_claiming_a_live_value` | 失败命中构造器中的初始 `CoreRail.SetValue(null)`；这是隐藏控件初始化，非未知读回处理。运行时另显示“当前上限未知”，按能力/读回设置编辑控件。[GpuWorkspaceV2.xaml.cs:76](../../src/Jiaolong.ControlCenter/Prototype/Controls/GpuWorkspaceV2.xaml.cs:76) [GpuWorkspaceV2.xaml.cs:283](../../src/Jiaolong.ControlCenter/Prototype/Controls/GpuWorkspaceV2.xaml.cs:283) | 源字符串断言范围过宽，当前证据不指向功能缺陷。替代精确断言：`ApplyState` 输入无有效最大值时仍显示“当前上限未知”，且目标 draft 值保持；不应全文件禁止对 CoreRail 设 null。 |

前四项的失败点与当前改动后的调用形态相符，属于强烈的旧 source-string 漂移迹象；未通过行为测试验证其全部合同。Lighting 路径不能只凭字符串失败定为重构，需核对协调语义与应用确认。

run3 生命周期执行入口：`C:\Users\Administrator\AppData\Local\Temp\XisuraAutoApplicationContext-20261026\candidate-admission\auto-toggle\Invoke-ContextRun3.ps1`。脚本将调用转交 `Test-AutoApplicationContext.v4.ps1`，输出写入对应 `run3`；这里只记录路径，未执行。

## 71 项验收库存索引

最终增量：2026-10-27 [1.0.110.0 Release R3报告](2026-10-27-usable-release-r3.md)。`XisuraUsableRelease-20261026/final-r3-20261027-004158-896`独立运行10工程1358/1358，0失败0跳过；三个Release publish成功，冻结1413输入一致。`published-lifecycle3`两轮、`published-keep-logo1`三会话均通过/协作停止0；`external-restart-retirement`按用户决定保留重启后状态并退役旧无写记录。原始失败和恢复证据保留。以下历史统计不是最终构建统计；主页18/18 Partial观察已替代旧10/18，不代表实效全通过。

库存明细仍以 [CURRENT-ACCEPTANCE.csv](../progress/CURRENT-ACCEPTANCE.csv) 为唯一逐项来源：71 项；按 ID 范围为 HOME-01–09（9）、CPU-01–22（22）、GPU-01–09（9）、FAN-01–07（7）、LIGHT-01–06（6）、AUTO-01–12（12）、SET-01–06（6）。各行的 ProvenScope、Remaining、NextAction、Gates 保留用户既定授权/降级与具体字段证据；此处不复制 71 行，不从禁测门推导产品支持等级。
## 范围与可信度

全套 1,350 项及约 45 秒仍来自 2026-10-26 DeepSeek 交接文档；原始 Service、ControlCenter 两份 TRX 已分别核实 550/20 failed 与 584/13 failed（合计 1,134 项、33 failures）。其余 8 工程 216 项全通过仍仅有交接文档汇总。两份 TRX 均未记录完整启动命令；全套墙钟耗时也不能从分工程 TRX 还原。Inventory 仅整理验收快照已有证据和用户授权/降级文字，不独立复核其引用文档或硬件结果。







