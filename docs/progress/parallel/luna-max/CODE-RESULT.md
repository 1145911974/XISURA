# Stage 3 code execution result

## Outcome

- **A complete:** completed archive and plan are matched before B recovery; B's captured baseline remains authoritative. Closing finalization verifies all targets, including fan state, and resumes Windows scope verification after the session pointer is cleared.
- **B complete:** unresolved CPU, lighting, managed-control, preset, automatic, and MUX writes are refused before dispatch. Same-operation idempotency and GPU recovery errors remain intact; read-only work, catalog publication, and internal/exit recovery remain available.
- **Root integration complete:** `HomeServiceRuntime.ClientSession.LiveState.cs` accepts an opt-in skip of the top-level archived-plan check. The only caller enables it after exact A archive verification.
- The MUX review found that `SetMuxModeCommand` was outside the managed-command list. It is now explicitly included in persisted-admission checks; the added regression first failed with `expected RollbackFailed, actual null`, then passed.

## Files

Changed production files: `HomeServiceRuntime.ClientSession.Exit.cs`, `PriorResume.cs`, `Restart.cs`, `LiveState.cs`, `HomeServiceRuntime.cs`, `HomeServiceRuntime.LunaPendingAdmission.cs`.

Changed tests: `ClientSessionExitRecoveryTests.LunaFinalization.cs`, `ClientSessionExitRecoveryTests.LunaAdmission.cs`. The existing `ClientSessionExitRecoveryTests.WindowsRollbackRestart.cs` and shared fixture were unchanged and included as validation inputs. Full hashes are in `code-inputs.csv` and `READY-FOR-ROOT.json`.

## Verification

- **MUX RED:** exit 1, expected assertion failure (`RollbackFailed` expected, `null` returned); log: `C:\Users\Administrator\AppData\Local\Temp\CpuProtocolAudit\luna-stage3\red-mux-20261017-235239-129-3fed4fe4.log`.
- **Final combined GREEN:** exit 0, 10/10 methods passed under `Local\Xisura-release108-build`; before/after hashes for all 10 code and test inputs matched. Log: `C:\Users\Administrator\AppData\Local\Temp\CpuProtocolAudit\luna-stage3\final-20261017-235314-844-7fa2642d.log`.
- Exact command and all ten `FullyQualifiedName` filters are recorded in `code-inputs.csv` under `Final fake-provider verification`.
- Passed methods: `Archived_A_plan_does_not_replace_interrupted_B_baseline`; `Archived_A_plan_requires_exact_archive_before_B_restore`; `Archived_A_plan_does_not_authorize_B_restore_over_third_party_value`; `Fully_verified_Closing_plan_finishes_original_session_without_hardware_writes`; `Verified_fan_drift_refuses_Closing_finalization_without_changing_records`; `Pending_cpu_or_lighting_blocks_new_writes_and_internal_recovery_still_allows_next_session`; `Pending_cpu_allows_reads_and_catalog_publication_but_blocks_preset_and_automatic_intent`; `Queued_write_is_rechecked_inside_gate_after_prior_write_becomes_unresolved`; `Pending_operation_blocks_mux_at_gate_and_preserves_same_id_conflict`; `Windows_rollback_restart_preserves_partial_exit_plan_and_retries_without_replaying_parent`.

## Review and limits

- A call-boundary review found no remaining blocker. B review found and then cleared the MUX admission gap; no further blocker remained.
- The MUX regression calls the private admission helper directly because the shared fake does not advertise MUX capability. The reviewer separately checked both runtime call sites and the in-gate route; the test does not claim a full MUX provider-path or hardware run.
- This is fake-provider stage 3 verification only. No real service, hardware, candidate install, restart, or stage 4/5 acceptance was run. No commit or push was made.

