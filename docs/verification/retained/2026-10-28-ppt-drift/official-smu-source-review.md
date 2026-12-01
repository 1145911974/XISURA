# Official source review: PM table initialization/read path

Scope: source text only; no driver/module binary was downloaded or loaded, and no hardware/GUI operation ran.

## Pinned sources

- LibreHardwareMonitor v0.9.6 tag commit: `3d331e3370efb858411f19511373eff65a218701`.
  - `LibreHardwareMonitorLib/PawnIo/RyzenSmu.cs`: https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/blob/3d331e3370efb858411f19511373eff65a218701/LibreHardwareMonitorLib/PawnIo/RyzenSmu.cs
  - `LibreHardwareMonitorLib/Hardware/RyzenSMU.cs`: https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/blob/3d331e3370efb858411f19511373eff65a218701/LibreHardwareMonitorLib/Hardware/RyzenSMU.cs
  - csproj embeds `Resources/PawnIo/RyzenSMU.bin`; the tag does not record the source commit/hash for that compiled module, so exact binary/source equivalence is unproven.
- Official PawnIO.Modules `main` source commit inspected: `24425a5299e84410751da882c121f322fb030b82`, `RyzenSMU.p`:
  https://github.com/namazso/PawnIO.Modules/blob/24425a5299e84410751da882c121f322fb030b82/RyzenSMU.p

## Raphael / DragonRange mapping (PawnIO.Modules source)

- CPUID family/model `0x1961` maps package type 1 to `CPU_DragonRange`, otherwise `CPU_Raphael` (lines 149-150).
- Both names use PM version query opcode `0x05` (`get_pm_table_version`, 448-450), table-base opcode `0x04` (`get_pm_table_base`, 491-495), and table-refresh opcode `0x03` (`transfer_table_to_dram`, 465-467). DragonRange is class 1: base query arguments are `1,1`; returned base is `(arg1 << 32) | arg0` (526-536). No alternate/fallback opcode is selected for this CPU family.
- `ioctl_resolve_pm_table` invokes version and base queries; `ioctl_update_pm_table` invokes refresh; `ioctl_read_pm_table` maps the base and copies QWORDs via virtual reads (649-740).
- The mailbox helper writes response-clear, argument registers, then command ID before waiting for response (356-415). Those are mailbox command writes, but the PM-table path supplies only `0x05`, `0x04`, `0x03`, with no PPT value or 65/120 parameter.
- The module also exports generic `ioctl_write_smu_register` and `ioctl_send_smu_command` (source ~780-830); LHM's wrapper in v0.9.6 calls only `get_code_name`, `resolve_pm_table`, `update_pm_table`, and `read_pm_table`. No PPT-set operation is reachable from this LHM read path.

## LHM v0.9.6 call path

- Constructor: `GetCodeName` → `ResolvePmTable`; polling: `UpdatePmTable` → `ReadPmTable` (`Hardware/RyzenSMU.cs`).
- `PawnIo/RyzenSmu.cs` uses the four IOCTL names above. The project file marks the `.bin` as an embedded resource.

## Conclusion and limit

The reviewed source path queries PM table metadata, asks SMU to refresh/copy the table, then reads memory. It contains no explicit PPT set or 65/120 value. Because v0.9.6 does not identify the embedded binary's source commit, this is strong source-path evidence, not a cryptographic audit of that exact binary. It cannot by itself explain any external PPT drift.
