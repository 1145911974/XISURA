# AUTO trigger remaining review

Scope: AUTO-11 application rules and AUTO-12 idle rules only; Worker/Bridge/recovery closure remains with root.

Contract evidence:
- `docs/verification/2026-10-07-adaptive-official-defaults.md:9` defines missing-context behavior: pause the corresponding app/idle rule, allow fresh-telemetry downshifts, and constrain upgrades.
- `AdaptiveFilteredSession.cs:187-188` waits for the configured idle duration only when idle context is present and below threshold. Missing context does not invent idle time or veto the intentional fresh-load Office fallback.
- `HomeServiceRuntimeTests.cs:1002-1024,1045-1077` covers missing client context with app/idle rules, fresh low-load telemetry, and an Office submission (scenario 3). Scenario 7 separately asserts stale-app-context fallback to fresh service load (`:1058`).
- These software assertions do not verify real Windows process/last-input collection, trigger scheduling, or confirmed restoration.

Finding:
- No confirmed new production defect in the reviewed paths; the existing software evidence supports the documented contract.
- Real OS acquisition, trigger, and verified recovery remain pending. Keep automation disabled until those paths are verified.
