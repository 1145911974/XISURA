# Pinned RyzenSMU module callback review

- Source: https://raw.githubusercontent.com/namazso/PawnIO.Modules/24425a5299e84410751da882c121f322fb030b82/RyzenSMU.p
- Commit: `24425a5299e84410751da882c121f322fb030b82`.
- Retained text: `pinned-RyzenSMU.p`.
- SHA256: `1AED03FE369AFC49CF154A83BDE104920A34BC37872C68190D686B99F34DE7B5` (downloaded bytes).
- Scope: source text only; no binary download, assembly load, build, module execution, or hardware access.

## Result

No SMU mailbox command, PPT target write, performance-mode write, or CMEN write is reachable through the explicit `main`/`unload` callback bodies in this pinned module source. This closes the module-source callback branch, not the deployed-binary or PawnIO-driver implementation branch.

## Callbacks and transitive calls

Line numbers below refer to retained `pinned-RyzenSMU.p`.

- `main` (864–914): architecture/vendor/FMS/CPUID checks (865–884); `get_code_name` (886); `is_carrizo_family` (887); optional Carrizo mapping (891–895); PCI vendor/device read (897–905); address-table validation and assignment of `g_code_name` (908–913). It never calls `send_command`, `send_command2`, `write_reg`, or an exported setter.
- `get_code_name` (93–180): CPU identification switch; family/model `0x1961` maps package type 1 to DragonRange and others to Raphael (149–150).
- `is_carrizo_family` (182–190): only Carrizo/BristolRidge/StoneyRidge return true. DragonRange/Raphael therefore skip `locate_smu_xgmi_base` entirely.
- Other supported CPUs: optional `locate_smu_xgmi_base` (323–354) reads PCI IDs/BAR5 (329–337), assigns the base (347), and calls `map_smu_mmio` (349). `map_smu_mmio` (311–321) calls `io_space_map` and stores the returned virtual address. No mailbox transaction or register data write occurs in these source bodies either.
- `unload` (916–920): calls only `unmap_pm_table` and `unmap_smu_mmio`.
- `unmap_pm_table` (593–599): `io_space_unmap` plus resetting module globals. `unmap_smu_mmio` (304–309): the same unmapping/reset pattern. No mode restoration or SMU command.
- `send_command` (356 onward), PM-table operations, and generic write exports exist elsewhere in this file; neither callback calls them. Their presence alone does not make them load/unload operations.

## Remaining limits

- `#include <pawnio.inc>` (20) and native functions such as `io_space_map`, `io_space_unmap`, PCI reads and CPU helpers cross into external runtime/driver code. This review does not audit those implementations or prove that a driver has no independent side effects.
- This commit is a reference source. No source-to-binary provenance, reproducible build, signature mapping, or exact equivalence to the application's embedded `RyzenSMU.bin` has been established here. A resource hash alone identifies bytes; it does not establish source equivalence.
- Explicit managed read operations issued after module loading are separate from these callbacks and can write SMU mailbox registers. This callback result does not exclude firmware side effects from those operations.
