# Legacy adaptive automation producer history

- `AdaptiveAutomationBridge.cs` has history from `0fd5e36` (2026-10-05); it defines the record/store, but no historical producer constructs recovery there.
- The real producer is `AdaptiveAutomationWorker.cs` in `0fd5e36`: `CaptureRecovery(controls)` stores `OriginalMode` and `CaptureRestorableCpuPlan(controls.CpuTuning)`; before the write, it sets `LastAppliedMode=target`, `Pending=true`, `Active=true`, then calls `TryBeginRecoveryAsync`.
- Historical recovery fields: `OriginalMode`, `OriginalCpuWindowsTuning`, `LastAppliedMode`, `Pending`, `Active`. `CompleteRecoveryAsync` clears `Pending` after apply.
- Before = original mode plus restorable CPU plan; target = mode only. The CPU plan includes `WindowsPowerSchemeId` and selected restorable CPU values.
- Recovery has no owner/device/session ID, recovery epoch, boot ID, or power-continuity evidence. `Pending`/`Active` are phase flags; store `Revision` is a concurrency counter, and `ManualOverrideUntilUtc` is separate.
- Outer `ClientContext` is foreground executable, idle time, battery-saver state, and running executables; it is telemetry, not recovery ownership. No battery/AC continuity is bound to the snapshot.
- Therefore a legacy row alone cannot authorize automatic hardware writes. Minimal fake: seed the exact legacy shape, assert it is retained/gated and the fake hardware sees zero writes; do not assert successful restoration.
- Missing original 852E source material does not prove current recovery failure; the historical row simply cannot establish a trusted live baseline.
