# Protocol evidence closure (release108)

Scope: repository docs/source/tests only; no build, test run, GUI, host, driver, hardware, personal files, or downloads; no fan/GPU/lighting recovery matrix repeated.
Latest `docs/verification/2026-10-20-stage5-cpu-ranges.md`: software range suite 7/7 + client 2/2; ordinary CPU page showed unknown/disabled; no hardware host or write.

## OEM temperature/SPL/SPPT (CPU-01..03)
- Classification: not wholly unknown protocol and not a missing driver. Signed OEM IL records method-23 selectors `[4,2,3]` and `[selector,value]`; `MiCpuPowerCodec`/WMI transport exists. Mode side effects and per-field recovery remain Unknown.
- Independent readback: OEM `GetValue` returns mode only; local `AppMachineInfo` is cache. SMU table can observe temperature/SPL/SPPT, but prior evidence is mode-switch sampling, not arbitrary single-field write/readback; aliases also prevent proving several advanced fields independently.
- Gate/source: `src/Jiaolong.Service/Home/WindowsHomeHardwareProvider.FieldCapabilities.cs` keeps these writes disabled (`oemModeSideEffectUnknown`, side effect `Unknown`); transaction/rollback code alone is not device evidence.
- Existing proof/tests: `docs/verification/2026-10-12-capability-closure/oem-cpu-protocol-static.md` (15 CPU transaction + 31 service simulated tests); `docs/verification/2026-10-15-fractional-cpu-readback.md` (10 simulated); Oct-20 range tests do not touch this gate.
- Minimum next action: request official Mechrevo/Bitland service SDK or exact-model/BIOS protocol spec for method-23 selectors, independent getter, and native-mode effects. It would clarify protocol only; hardware effect/recovery still needs a separately authorized isolated capture/write/readback/restore.

## PBO Scalar (CPU-20)
- Classification: protocol/transport exists; not a known missing driver. Provider advertises `hardwareReadback` only for scalar 1..10. Oct-12 `candidate-readonly.json` (`pboScalarReadFailed`) is stale: Oct-19 elevated read says PBO=1; page records historical 1→2→1.
- Provider/recovery: `PawnIoCurveOptimizerTransport.cs` uses Get `0x6D` / Set `0x5B` (scalar ×100); `PerformanceController` captures, verifies readback, and restores. `WindowsHomeHardwareProvider.FieldCapabilities.cs` gates on valid readback.
- Existing tests: `tests/Jiaolong.Service.Tests/AdaptivePboRecoveryTests.cs` covers valid current readback and serialized original-value recovery; `docs/verification/2026-10-14-device-scheduling-baseline.md` records simulated PBO-only and PBO+CO paths. `docs/progress/pages/02-cpu.md` queues phase-5 current-page check/new authorized roundtrip; do not repeat the old point or load/stability tests.
- Minimum next action: if official protocol closure is needed, ask AMD for the Raphael SMU Get/Set PBO Scalar command/encoding reference; repository code/tests cannot close target-device UI/readback. Otherwise retain the 1→2→1 proof and await authorized phase-5 UI/restore evidence.

