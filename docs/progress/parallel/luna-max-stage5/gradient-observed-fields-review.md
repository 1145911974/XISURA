# Gradient observed-field review

- Scope: read-only call-site review of the active Gradient cache path; no build or hardware access.
1. **Source:** `ReadLightingLocked` now refreshes only `LogoEnabled` when `appliedLighting` is set. Effect, brightness level, speed, and RGB still come from the cached command plan (`WindowsHomeHardwareProvider.Lighting.cs:22-33`).
2. **Source:** `OnLightingFrame` periodically checks for a competing control-center process, then writes generated RGB frames. `WriteColorAsync` calls `WriteChecked`, which reads RGB back after each write and rejects a mismatch (`MiKeyboardLightingController.cs:110-126`). That verifies our write, but does not inspect pre-write RGB or current mode/brightness; an external RGB change may be overwritten before the post-write check, while external mode/level changes remain hidden by the cache.
3. **Coverage gap:** `Cached_gradient_reads_current_logo...` exercises only fresh/unknown Logo and zero writes. Session color/level conflict tests use a fake provider, not this cache branch. The minimal missing evidence is a cache-path pre-write/exit ownership check: compare observed mode (Gradient uses firmware mode 2/Fixed), brightness level, and RGB with the expected current frame; on mismatch expose fresh state or fail closed before restoring.

- **Reported as verified by the main thread:** the original session is Completed, 5 steps Verified, unresolved count 0. This verifies session completion, not detection of an external mode/brightness/RGB change while the Gradient cache is active.
