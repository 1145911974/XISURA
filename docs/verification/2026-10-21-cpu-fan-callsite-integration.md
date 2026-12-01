# CPU OEM 拒写后的实际调用集成

范围：上一单元三处 OEM 门禁的读取、Windows、CO/PBO、capture/restore、controller及服务结果映射。只评审相关调用；不据此重审或验收完整产品。使用 Karpathy、token-diet；索引返回 `stale_index` 的关键符号已按当前磁盘行段复核。

## 发现与处理

P2：拒写发生得晚，公共 controller／直接 provider 调用可能零 MI/native 写却报 `RecoveryRequired`。

1. `PerformanceController.ApplyCpuTuningBatchAsync` 先捕获 OEM PM/CMEN（以及 native callback 场景的 Windows 四字段）。
2. controller 在调用 prepare 前置 `nativeModeAttempted=true`，或字段写前把字段加入 attempted。
3. OEM prepare／字段写必抛 `cpuPowerModeIndependentProtocolUnverified`。
4. controller仍恢复；OEM事务恢复同样必拒，造成 `RollbackFailed`。native场景还会额外恢复四个 Windows 字段。外层据此保留未知修改／恢复待办。

不能通过吞回滚错误、挪动 attempted 到写后、清空快照解除问题：真实写入可能部分成功，旧未决恢复也必须保留。已在 `CaptureTransactionAsync` 首部的生命周期／取消检查之后、任何快照 clear／硬件调用之前拒绝未证 OEM 计划；未改 `PerformanceController` 或旧OEM恢复门禁。

正常 UI/IPC 已由 `HomeServiceRuntime.CanWriteTuningFields` 和 `oemModeSideEffectUnknown` 的 false/Unknown 字段能力拦截；不是当前 UI 绕过。`WindowsHomeHardwareProvider.ExecuteLocked` 的直接分派和公共 controller 无该字段保护，故仍需底层预检。

## 其余调用影响

| 调用 | 当前合同／边界 |
|---|---|
| 温度/SPL/SPPT读取、MI可用性探测 | 不经过写门禁；独立生效读取继续保留。SMU PM刷新有协议交互，不能统称零硬件写。 |
| Windows频率、AC/DC、boost、parking、方案 | 无OEM字段时不捕获OEM；字段写／恢复无新增OEM门禁。Windows原快照、跨方案索引及暂停后的重试合同保留。 |
| CO／逐核CO、PBO Scalar | 独立字段读取、写入、恢复分支不经过OEM门禁；混入OEM的整体计划必须在任何写前拒绝。 |
| `WriteConfirmedOemLimitAsync`／`RestoreFieldAsync` OEM | 都回到受保护的字段写，不可绕过；不存在生产调用 `WriteConfirmedOemLimitAsync` 的独立旁路。 |
| 旧OEM事务恢复 | 门禁仍保留；不能因修复新计划误报而放行未知的旧恢复。 |
| 服务 `NoMutation` | controller在Capture返回Rejected时，现有provider映射可返回NoMutation；无需改Controller的attempted语义。 |

## 回归安排与证据边界

扩展现有 `Oem_limits_remain_blocked_without_exact_firmware_session_recovery`：真实 Windows transport→公共controller单字段与OEM/native batch，要求Rejected/Capture及零MI、SMU、Windows、native callback调用，保留原mode断言。root执行RED/GREEN；本代理不运行build/test/服务/GUI/硬件。

`Cpu_transport_stops_internal_capture_and_windows_recovery_calls_at_pause` 保留两种Windows暂停／异常恢复及原快照重试；旧OEM SMU捕获阶段移除，由预检合同接管。`Blocked_oem_calls_preserve_lifecycle_cancellation_and_do_not_start_recovery` 已覆盖capture暂停／取消优先、被拒OEM capture不清除原Windows快照、先修改频率再准确恢复原AC/DC、boost及parking，恢复完成后释放快照。整数／分数PM解码及读取覆盖保留，只更新不再合法的OEM捕获成功预期；这两个fixture本轮不占额外执行方法，未称本轮通过。

Windows独立现有测试已核查：`Partial_frequency_batch_uses_fresh_selected_scheme_values_and_preserves_prior_axis_writes`、`Exact_boost_policy_applies_and_rolls_back_failed_readback_without_oem_access`、`Windows_scheme_transaction_restores_all_touched_indices_and_original_selection_on_failure`。本轮不重复运行，不能称本轮通过。

root本单元配额：CPU上述3方法＋Fan ownership/WAL 1方法＋ports 3＋adapter 3，共10个不同方法；RED/GREEN复跑同方法不新增方法。Fan指定 `Recovery_open_reconciles_pending_before_or_attempted_values_and_unchanged_capture_never_clears_external_targets`；本报告不代替Fan端口／适配报告。

## 保留待办

OEM可写仍未完成：真实身份接线、ECF2原配置getter及ECAV/一致性证据、CTCL/FPPT精确字段恢复、独立生效读回；SPL另缺MP1命令60原状态与恢复。服务OEM门禁继续保留。风扇可信映射、实际EC控制及原会话准确恢复仍需各自证据；不安装、不发布、不把保护性拒写算功能支持。

root已确认RED：protocol单字段 `batch=False` 预期Rejected、实际RecoveryRequired/RollbackFailed；原lifecycle通过，生产未变时复现。随后应用上述3行首部预检及fixture合同调整。`git diff --check` Exit0。

root统一CPU GREEN：上述3个方法3/3通过、零skip，检查期间sourcechanges0；公共controller单字段/native batch均在Capture阶段Rejected，MI／SMU／Windows读取、写入、恢复及native callback均0；原Windows快照准确恢复与暂停后重试通过。证据：root本单元缓存 `tests/cpu-green/results.trx`（完整目录由root总报告索引）。本代理未运行build/test/硬件，未生成运行产物；CPU代码、测试、此报告已冻结。Fan其余适配观察器的当前验证由root另行登记，不把CPU通过推广为整单元通过。
