# PawnIO.Modules 0.2.2 source: callbacks and DragonRange PM path

- Source commit: `e12a858d952461ee2e919897cacbff7f905fe370` (annotated release tag `0.2.2` target; provenance recorded separately in `module-provenance-extra.json`).
- URL: https://raw.githubusercontent.com/namazso/PawnIO.Modules/e12a858d952461ee2e919897cacbff7f905fe370/RyzenSMU.p
- Retained text: `pinned-RyzenSMU-0.2.2.p`.
- SHA256 of downloaded bytes: `072AF741E2F0AE6E8730133E5EADF6D257400923AD62BD63D24C7523FAF0914C`.
- Compared with retained main-source commit `24425a5299e84410751da882c121f322fb030b82` (`pinned-RyzenSMU.p`).
- Scope: text download/static inspection only. No binaries downloaded or executed; no build, assembly loading, or hardware access.

## Result

Release source has no explicit SMU/PPT/mode/CMEN write reachable from `main`, and no explicit `unload`, `init`, or `exit` callback. DragonRange PM commands remain `0x05` (version), `0x04` with arguments `1,1` (base), and `0x03` (refresh). These commands still write mailbox registers; source inspection does not exclude firmware side effects.

## Release source evidence

All line numbers in this section refer to `pinned-RyzenSMU-0.2.2.p`.

- `main` (649–692): architecture/vendor/FMS/CPUID checks (650–668), `get_code_name` (671), PCI ID read (676), vendor/address-table checks (683–687), and assignment of `g_code_name` (689). No `send_command`, `write_reg`, setter, PM-resolution, or refresh call occurs. `get_code_name` is a CPU identification switch (90 onward); `0x1961` maps to DragonRange/Raphael (140–141).
- File ends at 692 after `main`; there is no explicit unload/init/exit callback. Therefore no source-authored unload command exists here; implicit runtime teardown remains outside this file's audit.
- DragonRange/Raphael use address-table index 0 (199,211), whose mailbox is command `0x3B10524`, response `0x3B10570`, arguments `0x3B10A40` (175–180).
- `get_pm_table_version` (327–345): DragonRange case sends `0x05` (338–340).
- `get_pm_table_base` (368 onward): DragonRange selects `0x04`, class 1 (373–376); arguments 0 and 1 are set to 1 before `send_command` (401–410).
- `transfer_table_to_dram` (347–366): DragonRange sends `0x03` (352–354).
- `ioctl_resolve_pm_table` (475–493) calls version/base queries and stores the resulting address; `ioctl_update_pm_table` (503–505) calls the transfer helper. Neither is called by `main`.
- `ioctl_read_pm_table` (514–538) maps the resolved base per invocation (521), reads qwords (525–529), then unmaps (532). No SMU command is sent by this memory-read function.
- `send_command` (247–307) writes response-clear (269), arguments (275), and command ID (281). `read_reg`/`write_reg` (229–245) use PCI address selector `0xC4` and data `0xC8`. Hence even register reads use selector writes; this is not a no-hardware-write claim.

## Differences from previously reviewed main commit

- Main-source revision adds Carrizo-family identification/MMIO initialization and explicit `unload` (main-source 891–895,916–920); release 0.2.2 has neither. DragonRange is unaffected by the Carrizo branch.
- Main-source revision changes PM-table memory access from per-read mapping/unmapping to cached mapping plus explicit unload cleanup (main-source 593–611,692–749). Release performs cleanup within each PM read (521–532). This changes mapping lifetime, not DragonRange mailbox opcodes or PPT arguments.
- CPU identification/vendor validation also differs outside the target PM sequence; no new load-time SMU command appears in either inspected `main` body.
- No key difference was found in the DragonRange version/base/refresh command IDs, mailbox address triplet, or base-query arguments. Neither source introduces a PPT target, mode selection, or CMEN write through the inspected callbacks/PM path.

## Provenance and unresolved limits

`module-provenance-extra.json` records a strong release association: installed resource bytes match the LHM fixed-tag Git blob; LHM resource update commit `4b3ed8bb4623128927480aaa8cdf0d9e09ebc999` explicitly links PawnIO.Modules release `0.2.2`; its annotated tag resolves to this source commit. This is stronger than using a later main-source snapshot.

It is not binary/source equivalence proof. This review did not download the official release ZIP, compare its internal RyzenSMU binary with the embedded resource, or perform a reproducible compilation. PawnIO include/runtime/driver implementations and firmware-internal effects remain outside this source review.
