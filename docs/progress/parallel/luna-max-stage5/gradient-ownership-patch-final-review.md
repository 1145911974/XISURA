# Gradient ownership patch final review

- **Scope:** read-only review of the three prior preview-restore bypasses and the expiry/Dispose call path; no build or hardware access.
- **No remaining bypass found in this scope.** The competing-control-center branch now calls `StopLightingOwnershipLocked`; the three-frame-failure and `rollbackFailed` branches do the same. That sets sticky loss, clears the Gradient cache, and halts the timer while retaining a preview lease.
- `RestoreLightingPreviewLocked` returns `RecoveryRequired`/`NoMutation` when sticky loss is set, including after the competing process or write failure has gone away. Expiry and unpaused `Dispose` both funnel through this method.
- A preview command is rejected with `NoMutation` while ownership is lost. Only a successful non-preview apply clears the flag, and that same path completes the old preview lease; preview success cannot reset sticky loss.
- **Test-source coverage:** `Gradient_preview_expiry_and_dispose_preserve_unconfirmed_original_without_overwriting_external_state` clears competing/failure conditions before retry, checks all three terminal branches, verifies no added writes on restore/Dispose, and checks later Preview rejection. Read mismatch/unreadable cases also retain the original. Tests were not run in this review.
