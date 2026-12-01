# Task 1 A — client session finalization

Status: implementation and focused RED complete; root combined GREEN later passed. No commit.

## Changes

- `HomeServiceRuntime.ClientSession.Exit.cs`: verify an older top-level exit plan against a completed archive, including session ID, device key, identity, complete steps, GPU recovery readiness, and exact serialized plan; use the same check during interactive exit. Completed prior plans use read-only GPU reconciliation and skip replaying verified fan recovery.
- `HomeServiceRuntime.ClientSession.Restart.cs`: for an interrupted Active B with an A plan, validate A's archive before live-state checks; recheck the archive and plan before retiring the top-level A copy and starting B's scoped recovery. Invalid archive, changed records, and live-state conflict retain records before any write.
- `ClientSessionExitRecoveryTests.LunaFinalization.cs`: four fake-provider tests for A→B baseline, bad archive, third-party value, and completed Closing fan-plan finalization.

## Focused RED evidence

Command: `dotnet test tests/Jiaolong.Service.Tests/Jiaolong.Service.Tests.csproj --no-restore --filter 'FullyQualifiedName~Archived_A_plan|FullyQualifiedName~Fully_verified_Closing_plan' --logger 'console;verbosity=normal'`, with `Local\Xisura-release108-build` acquired by `WaitOne(0)` and released/disposed in `finally`; `TEMP`/`TMP` set to `C:\Users\Administrator\AppData\Local\Temp`.

- First RED, exit 1: 3 total, 2 pass, 1 fail. `Archived_A_plan_does_not_replace_interrupted_B_baseline`: expected `Applied`, actual `RecoveryRequired`. Log: `C:\Users\Administrator\AppData\Local\Temp\CpuProtocolAudit\luna-stage3\task1-red-66eaeccc2c76467c82a4e82f83d9dd0f.log`.
- Second RED after adding a verified fan step, exit 1: `Fully_verified_Closing_plan_finishes_original_session_without_hardware_writes`: expected `Applied`, actual `RecoveryRequired`. Log: `C:\Users\Administrator\AppData\Local\Temp\CpuProtocolAudit\luna-stage3\task1-redfan-32c56ac7f39a42b6beb363aa3cbeb07f.log`.
- A third focused RED rerun confirmed the same Closing failure (exit 1). It changed only assertion diagnostics. The command did not record per-input hashes; this is an evidence gap.
- First GREEN attempt exited 75 with `MUTEX_BUSY` before invoking dotnet. Per task instruction, no further build/test was attempted. GREEN remains for root's combined validation.

Code input SHA256 before/after the first RED was identical: Exit `5A7C144A133F26B2DE69EEDAAB3D7CD521A95177590489610404819DE3858E99`; PriorResume `4758F22136E0D92D318CA52BCC8E63F60AEAB39E7D2C32407EB93A0855637391`; Restart `467057B1D783A803C55B8D786EA618F58A2250F79C4C80A187304472F62937CD`; new tests `3670D0DB3E71354CB2A69CE6332193085B07BE90C455FEB0DE6B8A5C9578A368`.

Code input SHA256 before/after the second RED was identical for the three source files above; tests `3E8747C92B501755557E4916E7B3115C65AF637490BB8A884F95D57B12625FFE`.

Luna's interim SHA256 after edits: Exit `E917F6E763CCD8153AA683A2AA275B39F8019935821DA2CAFA6138265187401E`; PriorResume unchanged; Restart `0D3D69D5E0F2AF13B0FAE4285A21602DFC6CAD5C886704C39CE1E8B5645E660C`; tests `7C10089FB98935AD87789ABA8725ED54177C243D19B9FE9FAE29A1CC3320F42E`. Final root-integrated hashes are in `code-inputs.csv`.

## Initial concerns for root validation

- GREEN, compilation, and A/B combined tests remain unverified because the mutex was busy. Verify all four new tests plus existing prior-resume/fan/window cases under the mutex.
- The archived A top-level file is deleted only immediately before B's original-scope executor writes B's plan. A's archive remains; if an I/O failure happens between deletion and B plan creation, B capture/journal remain but the top-level A copy is absent. Evaluate this interruption window in combined validation.
- Existing `bin`/`obj` build outputs and RED logs remain because the root's combined validation needs the same worktree and the logs are RED evidence. No unrelated files were cleaned or overwritten.

## Root integration update

- Root acquired the required mutex and passed the A/B combined fake-provider batch: 10/10, exit 0. Log and exact command are recorded in `CODE-RESULT.md` and `code-inputs.csv`; all listed code/test input hashes matched before and after.
- A's call-boundary review found no remaining blocker and withdrew the earlier archive-retirement concern. B review found the unmanaged MUX admission gap; the helper now checks `SetMuxModeCommand`, its regression showed the expected RED, and the post-fix batch passed. Follow-up review found no remaining blocker.
- The MUX test exercises persisted admission directly because the shared fake has no MUX capability; the reviewer checked both runtime call sites and the in-gate route. No hardware/provider-path validation is claimed.
