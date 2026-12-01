# Stage 3 incremental artifact audit

The existing 70-feature / 69-attachment audit is retained. This pass addresses only its nine recorded missing artifacts. Missing historical files are not reconstructed or copied. `artifact-audit.csv` remains the source of existence checks; `feature-evidence.csv` and `NEXT-ACTIONS.md` carry current scope and next actions.

| Missing artifact | Stable ID | Alternative evidence and limit | Minimum next action |
|---|---|---|---|
| `range-candidate-start.json` | CPU-08 | Existing range source review and read-only CO diagnostics are related, but do not establish this candidate's start snapshot. `feature-evidence.csv:18`; `2026-10-16-curve-optimizer-range.md`. | Do not recreate the old snapshot. At stage 5, if the final candidate still exposes this control and numeric writes are separately authorized, capture a fresh start value before the candidate check. |
| `range-final-readback.json` | CPU-08 | Recorded UI `-50` and fresh 8-core `hardwareReadback=-50` support the range behavior, but are not the missing attachment or a final-install result. Same sources as above. | Reuse existing evidence; capture a fresh final readback only for the authorized final-candidate check. |
| `range-final-verification.json` | CPU-08 | Five offline range regressions and source/read-only evidence do not replace final-candidate verification. | Do not rerun the historical candidate. Verify the final candidate only after stages 3/4, with exact restoration and no guessed unknown values. |
| `range-uia-performance.json` | CPU-08 | The recorded visible `-50` result is not a UIA/performance measurement. | Keep the measurement gap explicit; capture it only if still required for the final candidate. |
| `brightness-retest-restored.json` | LIGHT-02 | `feature-evidence.csv:50` records user-confirmed 3→2→3 and fresh readback 3; ledger line 72 and `2026-10-16-manual-lighting-acceptance.md` support that result. Raw JSON remains missing. | Reuse the accepted retest; stage 5 checks only final-install brightness display/readback. |
| `color-restored.json` | LIGHT-03 | `feature-evidence.csv:51`, ledger line 73, and `2026-10-16-lighting-input-acceptance.md` record HEX/RGB/color-wheel acceptance and fresh `#CCFF00` readback. This is not the raw attachment. | Do not repeat accepted color entry. In stage 5, supplement readback only if the final candidate changes the current entry. |
| `cycle-failed-restored.json` | LIGHT-01 | The failed cycle result has no replacement raw attachment. The later explicit user decision removed cycle; current scope is steady and gradient only (`feature-evidence.csv:49`, ledger line 71). | No cycle retest or repair. Stage 5 checks steady/gradient only. |
| `gradient-restored.json` | LIGHT-01; LIGHT-04 | `feature-evidence.csv:49,52`, ledger lines 71/74, and `2026-10-16-manual-lighting-acceptance.md` record steady/gradient acceptance, 0.5×/2× comparison, and restoration to 1×/steady. Raw JSON remains missing. | Reuse the comparison; stage 5 checks only final-candidate steady/gradient and speed. Stage 4 must stop and restore all follows, including lighting. |
| `baseline-hashes` | SET-05 | `host.log`, `verification.json`, the exported ZIP, `diagnostic-export-ui.md`, `2026-10-16-offline-diagnostics-core.md`, and `feature-evidence.csv:71` preserve adjacent test evidence, but not the missing baseline-hash file. | Do not synthesize historical hashes. Stage 5 checks final-install GUI/persistence; reuse the existing eight failure-retention regressions unless the candidate changes that path. |

## Superseded evidence rules

- LIGHT-05's older 15:08 “shortcut entry pending” note is superseded by the later 19:28 home Logo toggle/readback. Reuse that result; only final-install verification remains (`NEXT-ACTIONS.md:82`).
- LIGHT-06's old “lighting continues after full exit” result no longer satisfies the current rule. Stage 4 must verify all follows stop and restore, including lighting (`NEXT-ACTIONS.md:83`).
- Do not repeat already accepted Logo, Win-key, or color-entry checks. Do not begin stage 4/5 hardware acceptance as part of this stage 3 audit.

