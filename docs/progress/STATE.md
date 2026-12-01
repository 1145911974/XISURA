## 2026-12-01 高级 CPU / GPU 排版重平衡、控件样式与互斥逻辑重构、1.0.120.0 构建与 GitHub Release 发布（v1.0.120）
- **布局均衡、控件统一与互斥逻辑重构**：
  - `AdvancedCpuFieldRowV2` 新增紧凑行内操作按钮支持，并将原参数白话作用与读回状态合并展示（不再用“当前值不可读”覆盖原说明）；
  - `AdvancedCpuTuningWorkspaceV2` 左右栏重平衡：将 `温度边界（MP1 / RSMU）` 移至左栏底部消除左栏大块空白；`STAPM`/`Fast PPT`/`Slow PPT`/`VRM`/`RSMU` 改用行内「提交」按钮；`启动逻辑处理器上限` 改用统一滑轨行；曲线优化增加 `沿用 BIOS / 全核统一 / 逐核设置` 三选一互斥切换并与主面板双向联动，每次仅展开当前选中的调节面板；实验性手动全核超频默认折叠并重构为 `ToggleSwitch` + 3 条统一滑轨；修正 `AvailabilityText` 在已有硬件读回时误报“硬件待连接”的问题；
  - `GpuWorkspaceV2` 底部 `电压 Boost (%)` 与 `GPU 绝对电压锁 (mV)` 收纳入统一双栏 `GpuCardStyle` 毛玻璃卡片，新增双向联动滑轨 `GpuVoltageBoostSlider` 与 `GpuVoltageLockSlider`。
- **1.0.120.0 回归测试（当前 Medium 权限）与发布产物**：
  - `Jiaolong.ControlCenter.Tests` **656/656**（含新增布局均衡、互斥曲线与统一滑轨契约校验）、`Jiaolong.Service.Tests` **843 通过 / 0 失败 / 3 跳过**（`XISURA_*_COPY`，过滤排除 10 项管理员命名管道用例）、`Jiaolong.Hardware.Tests` **147/147**、`Jiaolong.Contracts.Tests` **31/31**、`Jiaolong.Installer.Tests` **16/16**、`Jiaolong.Diagnostics.Tests` **15/15**、`Jiaolong.ControlCenter.UiTests` **12/12**、`Jiaolong.IntegrationTests` **10/10**（过滤排除 1 项管理员命名管道用例）、`Jiaolong.Automation.Tests` **9/9**、`Jiaolong.Architecture.Tests` **3/3**，全部 0 失败。
  - 发布目录 `D:\Workspace\Builds\Xisura\release-1.0.120-20261201\release-assets\`：
    - `XISURA-1.0.120-Stable.msi`：`183,475,903` 字节，`ProductCode={323F2C82-8901-4152-B045-5F18E56A56DA}`，`ProductVersion=1.0.120.0`，SHA-256 `169EC72FD58A751E019DF4FB8B295BF4860F62165B7E7A18883C7389F53BD0DD`；
    - `XISURA-1.0.120-Portable.zip`：`200,423,819` 字节，SHA-256 `839793F3F0FE053EAED4D63BA752AC11DC41D01094BFCA120B083AB6820A3AAE`；
    - `Jiaolong.Service.dll`：`1,640,448` 字节，`1.0.120.0`，SHA-256 `B36EC438BE39E0105D409FD037FBF636683A14DBBA7083745C2AB7397F306085`；
    - `Jiaolong.ControlCenter.dll`：`2,178,048` 字节，`1.0.120.0`，SHA-256 `8D406E1F736A529841292BD9CE00DCA6033615D3A337203DBCDF5BB1C325FCEE`。
  - 本地一键升级脚本：`D:\Workspace\Builds\Xisura\release-1.0.120-20261201\Upgrade-To-1.0.120.ps1`。
  - GitHub Release：`https://github.com/1145911974/XISURA/releases/tag/v1.0.120`（标签 `v1.0.120`，`--latest`）。

## 2026-12-01 软件收口（EXT-01 能力完善）、GPU-08 只读探测、1.0.119.0 正式版构建与 GitHub Release 发布（v1.0.119）
- **软件与能力收口**：
  - `WindowsHomeHardwareProvider.FieldCapabilities.cs` 补齐 `bootProcessorLimit` 字段能力报告（`windowsBcdEdit`、`1..InstalledLogicalProcessors`、单位 `"线程"`），并新增 `Field_capabilities_exposes_boot_processor_limit_with_logical_core_bounds` 单元测试；台账 `EXT-08` 正式转为 `Connected`，79 项台账现为 **`71/79 Connected`（89.9%）**、**`8/79 NeedsAudit`（10.1%，均为需现场授权写硬件或物理复核的 `FAN-02/03/04/05/07`、`EXT-03/04`、`GPU-08`）**、**`0/79 Missing`**。
- **GPU-08 严格只读 NVAPI 探测（未执行任何硬件写操作）**：
  - 在 `RTX 4070 Laptop GPU` / `MRID6_23_P_V35` 上实测调用 `NvapiVfInterop.OpenSinglePhysicalGpu()`、`ReadAdapterIdentity()` 与 `ReadVoltageLockV1()` 成功返回完整 780 字节结构（`Adapter={DeviceId=673190110, SubsystemId=318971141, RevisionId=161, ExternalDeviceId=10272, BusId=1, BusSlotId=0}`、`EntryCount=7`、`Domain6Offset=156`、`Mode=0`、`VoltageUv=0`），证实本机支持 V1 电压锁表布局只读探测；物理写入及退出恢复仍保持受控门控，待后续硬件写探针单独授权后验证（`ETA: 无法可靠估算`）。
- **1.0.119.0 回归测试（当前 Medium 权限）与发布产物**：
  - `Jiaolong.ControlCenter.Tests` **655/655**、`Jiaolong.Service.Tests` **843 通过 / 0 失败 / 3 跳过**（`XISURA_*_COPY`，普通权限过滤排除 10 项管理员命名管道用例；含新增 `bootProcessorLimit` 能力测试）、`Jiaolong.Hardware.Tests` **147/147**、`Jiaolong.Contracts.Tests` **31/31**、`Jiaolong.Installer.Tests` **16/16**、`Jiaolong.Diagnostics.Tests` **15/15**、`Jiaolong.ControlCenter.UiTests` **12/12**、`Jiaolong.IntegrationTests` **10/10**（普通权限过滤排除 1 项管理员命名管道用例）、`Jiaolong.Automation.Tests` **9/9**、`Jiaolong.Architecture.Tests` **3/3**，全部 0 失败。
  - 发布目录 `D:\Workspace\Builds\Xisura\release-1.0.119-20261201\release-assets\`：
    - `XISURA-1.0.119-Stable.msi`：`183,475,903` 字节，`ProductCode={25DD86BC-62EE-4C84-9550-81CADDFC82E6}`，`ProductVersion=1.0.119.0`，SHA-256 `2AE307170673BB7DCFAFBB08788963ED0C814AC53CE67A629A7AA47D3C791BF4`；
    - `XISURA-1.0.119-Portable.zip`：`200,419,956` 字节，SHA-256 `4696C3D6763B54597ED19DE1085F109FCF0600C6FA8CDC96A3F52466CCFB3D49`；
    - `Jiaolong.Service.dll`：`1,640,448` 字节，`1.0.119.0`，SHA-256 `E27105CA6EF627B39C8EB3CDBCCA2A6250129CAEF96417C71603D21ADEFD1AC2`；
    - `Jiaolong.ControlCenter.dll`：`2,173,440` 字节，`1.0.119.0`，SHA-256 `B3A629E74FDAC4AAB898ED59D6979C4A5E4EF29FABF1F4CBC7524833A3CAC685`。
  - 本地一键升级脚本（含提权、日志备份与空格路径修正）：`D:\Workspace\Builds\Xisura\release-1.0.119-20261201\Upgrade-To-1.0.119.ps1`。
  - GitHub Release：`https://github.com/1145911974/XISURA/releases/tag/v1.0.119`（推送分支 `codex/read-only-field-clarity-110` 与 tag `v1.0.119` 至 `public`）。

## 2026-12-01 全界面永不置灰改造、误锁死根因修复、EXT-01/EXT-05 补全、1.0.118.0 实机升级与自动解锁验证
- **全界面“永不置灰（Never-Grey）”与误判锁死修复**：
  1. 新增统一交互门控服务 `InteractionGate.cs`，移除全应用工作区（`PerformanceWorkspaceV2`、`AdvancedCpuTuningWorkspaceV2`、`GpuWorkspaceV2`、`FanWorkspaceV2`、`FanCurveWorkspaceV2`、`LightingWorkspaceV2`、`AutomationWorkspaceV2`、`HomeModeBar`、`HomeHero`、`HomeSidebar`、`PagePresetToolbar`、`ModePresetPicker`、`TrayQuickConsoleWindow`）中的所有 `IsEnabled = false` 与降透（`0.45`/`0.48`/`0.58`/`0.42`），并在 `PrototypeThemeResources.xaml`、`PerformanceV2Resources.xaml`、`AutomationWorkspaceV2.xaml` 中覆盖全部 WinUI `*Disabled` 画刷与 `Disabled`/`CheckedDisabled` 视觉状态透明度（保持不降透），统一改为提交时刻前置校验并通过工具栏/托盘瞬态中文提示说明原因，后端服务层安全校验 100% 保留。
  2. 修复 4 处导致“实际可操控但界面误锁死”的真实 Bug：
     - `PerformanceParameterRowV2` / `AdvancedCpuFieldRowV2`：移除 `Value == null` 时禁用 `ValueBox` 的缺陷，使 `MRID6_23_P_V35` 上无回读但支持单向提交的 `SPL`/`SPPT`（`45–75 W`）及 `STAPM`/`FastPPT`/`SlowPPT`/`VRM`/`RSMU` 输入框始终可直接输入提交；
     - `PerformanceWorkspaceV2`：修复新会话 `ExecutionState == null` 时 `currentHardwareEpoch` 未回退读取 `Capabilities.Fields[].HardwareEpoch` 导致“提交已保存未验证项”与“接管当前超频状态”失效的问题，以及 `acPowerConnected` 未回退读取 `Capabilities.IsOnAcPower` 的问题；
     - **强冷开关往返锁死与跨重启 `Closing` 收尾修复**（核查本机 `2026-11-29` `control-journal-110` 现场定位）：修复会话内开启强冷后又手动关闭（`0 -> 1 -> 0`）时 `ExecuteStrongCoolingLocked` 未置 `restoring: true` 且 `ControlExecutionJournal.FanFirmwareComplete` 仅判 `Restoring && Observed == Target` 导致正常退出误判未完成（卡在 `Closing`）并在跨重启后触发 `BootEvidenceMissingOrChanged` 全局只读锁死的问题；同时在 `HomeServiceRuntime.ClientSession.Restart.cs` 中为跨重启（`boot != session.BootStartedAtUtc`）但退出步骤已全部 `Verified` 且硬件寄存器无需补写的 `Closing` 会话补齐零硬件写入自动收尾。
- **台账软件项补全（`70/79 Connected` 88.6%，`9/79 NeedsAudit` 11.4%，`0/79 Missing`）**：
  - `EXT-01`（CPU 启动逻辑处理器上限）：新增 `SetBootProcessorLimitCommand`、`WindowsBootProcessorController`（`bcdedit /set {current} numproc <N>` 写入读回校验与 `/deletevalue {current} numproc` 一键恢复全部核心）及高级 CPU 面板交互入口（提示重启生效）；
  - `EXT-05`（逐核曲线调校联动）：预置 8 核曲线行，编辑逐核偏移时自动切换至 `PerCore` 模式并同步主面板下拉框，明确标注 `7745HX` 平台不支持独立逐核定频（`EXT-02`）。
- **管理员提权全量编译与 10 大测试套件 0 失败（共 1,752 项通过）**：
  - `Jiaolong.ControlCenter.Tests` **655/655**（含新增 `NeverGreyUiContractTests`）、`Jiaolong.Service.Tests` **853 通过 / 0 失败 / 3 跳过**（`XISURA_*_COPY`，含管理员命名管道用例、新增 `WindowsBootProcessorControllerTests`、强冷往返检查点与跨重启 `Closing` 自动收尾回归测试）、`Jiaolong.IntegrationTests` **11/11**、`Jiaolong.Installer.Tests` **16/16**、`Jiaolong.Hardware.Tests` **147/147**、`Jiaolong.Contracts.Tests` **31/31**、`Jiaolong.Diagnostics.Tests` **15/15**、`Jiaolong.ControlCenter.UiTests` **12/12**、`Jiaolong.Automation.Tests` **9/9**、`Jiaolong.Architecture.Tests` **3/3** 全部 0 失败。
- **就地升级 `1.0.117.0 → 1.0.118.0`、自动解锁与真机联调通过**：
  - 候选包：`D:\Workspace\Builds\Xisura\candidate-1.0.118-20261201\installer\Jiaolong.ControlCenter.msi`（`183,451,327` 字节，SHA-256 `974A5CEF79E31BCC2BAD8E3EDFBB760AD8202D03BC2CA0CE7590FA0DE956449D`，`ProductCode={8ACD028A-CBEE-4269-8133-0E78C0F60B2E}`，`ProductVersion=1.0.118.0`）；
  - 先备份 `control-journal-110` 至 `D:\Workspace\Temp\xisura-journal-backup-20261201-preupgrade`，再静默升级（`MsiExitCode=0`，日志 `D:\Workspace\Builds\Xisura\candidate-1.0.118-20261201\install-upgrade-20261201.log`），确认 `WIX_UPGRADE_DETECTED={9A2EB557-1B69-49E8-835D-5BF2CC06A28A}` 并完整延续 `--control-journal-root "C:\ProgramData\JiaolongControlCenter\control-journal-110"`；
  - 安装目录 `C:\Program Files\Jiaolong Control Center\` 下 `Jiaolong.Service.dll`（SHA-256 `4977FA5E8F135B5DC7C30962CCCC3BD963942D7543523B373D9C41E19DDFEB20`）与 `Jiaolong.ControlCenter.dll`（SHA-256 `B483BEB8E422E54F4D4C5048E7B7EBFEAE5ACA9180541C9379D586FAE8450BA2`）版本均为 `1.0.118.0` 且与候选包逐字节一致；
  - `JiaolongControlService`（PID `45392`）启动后**无需任何手工文件干预即自动将 `2026-11-29` 卡住的 `Closing` 会话（`d4c46038-8020-45e6-91e4-5ae38af2abe6`）收尾为 `Completed`（`unresolved=0`）**；通过 Explorer 启动 `1.0.118.0` GUI（PID `20200`）后成功归档旧会话并建立全新 `Active` 会话 `9874da06-fd0c-4b71-9f78-397aab379413`（`unresolved=0`）；
  - 只读 IPC 探针复核 `SupportState=Ready`、`Bios=MRID6_23_P_V35`、`Mode=Balanced`、`InstalledLogicalProcessors=16`、`BootProcessorLimit=null(all)`，快照已保存至 `D:\Workspace\Builds\Xisura\candidate-1.0.118-20261201\live-readonly-state-20261201.json`。
- **下一步**：由用户在已打开的 `1.0.118.0` 主界面直观验收全界面不置灰交互、误锁死解除与新增启动核心数限制入口；若需推进剩余 9 项硬件级 `NeedsAudit` 联调（`ETA: 无法可靠估算`）或发布至 GitHub Release（`https://github.com/1145911974/XISURA.git`），待用户确认后执行。

## 2026-11-18 提权验证、就地升级 1.0.117.0 与真机联调
- **管理员全量测试 0 失败**：提权环境下执行 `Jiaolong.IntegrationTests` **11/11 通过**（`verify-integration-elevated-20261118.trx`）、`Jiaolong.Service.Tests` **848 通过 / 0 失败 / 3 跳过**（`verify-service-elevated-20261118.trx`，3 项均为显式 `XISURA_*_COPY` 离线副本演练），结合前期 8 个测试项目，全部 10 个测试项目 **0 失败**。
- **就地升级 1.0.116.0 → 1.0.117.0 成功**：先备份 `control-journal-110` 至 `D:\Workspace\Temp\xisura-journal-backup-20261118`，再静默安装 `D:\Workspace\Builds\Xisura\candidate-1.0.117-20261117\installer\Jiaolong.ControlCenter.msi`（`MsiExitCode=0`，日志 `D:\Workspace\Builds\Xisura\candidate-1.0.117-20261117\install-upgrade-20261118.log`）。日志证实 `WIX_UPGRADE_DETECTED={9F425322-E0AE-4F3B-8C06-C2B31A8255E9}`、`CaptureUpgradeJournal` 成功捕获并延续 `--control-journal-root "C:\ProgramData\JiaolongControlCenter\control-journal-110"`、`RemoveExistingProducts` 卸载旧版后新安装 `{9A2EB557-1B69-49E8-835D-5BF2CC06A28A}`（`1.0.117.0`）。
- **真机服务与 GUI 联调通过**：`JiaolongControlService` 运行中（`Auto`，PID `41704`，安装目录 `Jiaolong.Service.dll` 与 `Jiaolong.ControlCenter.dll` 版本均为 `1.0.117.0` 且 SHA-256 与候选包逐字节一致）；只读 IPC 探测确认 `SupportState=ready`、`Bios=MRID6_23_P_V35`、`RTX 4070 Laptop GPU`、`PerformanceMode=balanced`、遥测/127 点 GPU V/F/CPU CO/5 项快捷开关与全部核心能力读回正常（快照已保存至 `D:\Workspace\Builds\Xisura\candidate-1.0.117-20261117\live-readonly-state-20261118.json`）。先后验证了 GUI 异常终止后服务自动回收会话（PID `44496` → `Completed`、`unresolved=0`）以及通过 Explorer 启动 GUI（PID `43148`、`Active` 会话 `fe23dc3c-8d14-4cfc-9b2a-5e757824e993`、`unresolved=0`）。
- **下一步**：由用户在已打开的 `1.0.117.0` GUI 上直观验收托盘 6 快捷项、档位切换、风扇/GPU 置灰说明与预设工具栏交互；确认满意后可整理提交并更新 GitHub Release（`https://github.com/1145911974/XISURA.git`）。

## 2026-11-17 接手推进与候选 1.0.117 构建
- **本机基线与环境约束**：已核实本机 `JiaolongControlService` 运行中（`1.0.116.0`，`{9F425322-E0AE-4F3B-8C06-C2B31A8255E9}`，`C:\ProgramData\JiaolongControlCenter\control-journal-110` 为 `Completed`、未决为零、`quiet`）；当前 Shell 为 Medium 权限，管理员管道测试、per-machine MSI 安装及真机服务联调需在提权或用户确认后执行。
- **已完成修复与回归测试**：
  - `RestrictedOcPartialExitRetained` GUI 退出策略与恢复文案同步修复：`Jiaolong.ControlCenter.Tests` `652/652` 通过。
  - 独立 `LidLogo` 状态未知时 UI 清晰显示“仅支持开关 · 状态未读回”并禁用误导性回退：编译并包含于 `Jiaolong.ControlCenter.Tests` `652/652`。
  - **易用性与使用逻辑第二阶段优化**：
    1. `GpuWorkspaceV2` 限频不可用时保持 `CoreTuningGroup` 常驻可见并置灰降透（`0.58`），显式展示 `"驱动限频暂不可用 · 当前上限未知"` 与参数帮助说明；
    2. `FanWorkspaceV2` 固定转速标签区分 `"设定目标（非实测）"` 与 `"当前固定目标"`；
    3. `PrototypeWindow` 主页切模式后通过 `FormatModePageFollowStatus` 汇总多跟随子页的未确认/部分生效/跳过字段状态并同步未确认显式预设；
    4. `PagePresetToolbar` 在 `ContextText` 中显式区分 `"正在编辑预设：… · 保存不改变当前电脑"` 与实时态 `"随模式应用"` / `"不随模式切换"`，且 `UseButton` 保持可见置灰。
  - **测试基架与 D 盘构建解耦**：为 `Jiaolong.Architecture.Tests`（`3/3` 通过）、`Jiaolong.ControlCenter.UiTests`（`12/12` 通过）、`Jiaolong.IntegrationTests`（`10/11` 通过，仅剩 1 项管理员命名管道用例 `Local_named_pipe_completes_v1_hello_round_trip`）、`Jiaolong.Installer.Tests`（`16/16` 通过）注入 `XisuraTestSourceRoot` 元数据，并允许 `CopiedEvidence` 演练测试使用 `D:\Workspace\Temp`。
  - `RyzenSmuOcSubmission` 测试漂移对齐：`Jiaolong.Hardware.Tests` `147/147` 通过。
  - `KeepChanges` 保留退出路径自动释放动态 EC 风扇计划并禁止活跃计划泄漏、`ControlExecutionJournal.FanCheckpointComplete` 校验补强：`Jiaolong.Service.Tests` `838` 通过 / `3` 跳过（`XISURA_*_COPY`）/ `10` 失败（均为非管理员权限命名管道 `Access to the path is denied`）。
  - CPU 未决 + 独立 `SetLidLogoCommand` 双未决 5 场景测试覆盖（成功/失败/正常退出/重启中断/外部状态未知冲突）：已纳入 `Jiaolong.Service.Tests`。
  - 安装包动态服务参数协议与回滚 CA（`InstalledCommandNative.cpp`、`UpgradeJournalCustomAction.cpp`、`Package.wxs` 补全 `PrepareServiceRollback`/`RestoreServiceRollback` 与 `[XISURA_SERVICE_ARGUMENTS]` 支持）：`UpgradeJournalCA.dll` `/W4 /WX` 零警告通过，`Jiaolong.Installer.Tests` `16/16` 通过（`verify-installer-20261117-r3.trx`）。
- **最新候选包构建（D 盘，含易用性优化）**：`D:\Workspace\Builds\Xisura\candidate-1.0.117-20261117\installer\Jiaolong.ControlCenter.msi`（`183,467,711` 字节，SHA-256 `E56283778D7B02A49500AE32835A98B6427CB2E449DE3EED9E8BAC4224129B61`），`ProductCode={9A2EB557-1B69-49E8-835D-5BF2CC06A28A}`，`ProductVersion=1.0.117.0`。
- **下一步**：待提权跑通管理员命名管道测试（`Service.Tests` 10 项 + `IntegrationTests` 1 项）及按需安装/升级验证新 MSI、完成真机 GUI+服务生命周期与允许范围内的真机可逆项验收，再确认是否更新 GitHub Release。

## 2026-11-13 CPU 故障与灯光隔离
- 构造模拟回归复现 CPU 未决导致独立灯光被阻断；初版隔离在灯光成功时支持重复调节、正常退出及重启恢复，但灯光随后也失败时产生两条未决，现有退出恢复不能处理。
- 已撤回不安全的放行实现，保留两条真实红测及日志 D:\Workspace\Builds\Xisura\verify-recovery\results\dual-pending-red.trx；未改本机硬件或安装版本。本机服务 Automatic/Running，旧会话 Completed、未决为零。
- 下一步：先完成双未决记录按独立作用域可重入恢复，并覆盖异常中断，再重新放行灯光；不得删除或忽略红测。

## 2026-11-13 模式读回与快捷项提示
- 已安装 1.0.116 新会话仍 Active、0 未决；只读 IPC 新鲜状态：quiet、PPT 55 W、TDC 80000 mA、EDC 120000 mA，SPL/SPPT 等未知。模式接口证据为 RequestStateUnverified；不可按历史值恢复。
- 模式可能改变不可读的 OEM 功率字段，尚无准确试前值/恢复证据，本轮未切模式。快捷控制源码按恢复未完成、后台断连、依赖缺失区分不可用原因，相关 43/43 测试通过；尚未重建或安装。
- 后续：继续处理可安全隔离的功能、确定模式副作用与恢复后实测；用户可能正在使用 PID 32272，不盲目覆盖或关闭。

## 2026-11-13 恢复已安装版本可用连接
- 已恢复启动 1.0.116 GUI，后台仍为已安装服务且自动启动；当前 Active session 977a0b22-ec81-4494-ba0d-5988202db876，quiet 基线，0 unresolved/fields。用户可使用现安装版本；勿在下一轮盲目退出或覆盖用户新改动。

## 2026-11-13 现场旧会话已收尾
- 正常关闭候选后停止并禁用 1.0.116 服务，核对现场三份文件与备份 SHA；1.0.117 维护入口成功收尾，结果 Applied/NoMutation。旧 capture 与 journal 原始 bytes 在决定内的 SHA 分别与备份一致，归档已存在。
- 使用临时 1.0.117 后台和 GUI 建立 Active 新会话；服务 Ready，模式接口读回 quiet。主界面模式、触控板、Fn 按钮可用；触控板和 Fn 锁分别切换并通过独立 IPC 读回恢复试前 false，Win 键开关恢复试前 On。未测试模式切换或固件功率联动。
- 托盘完全退出、重开建立新会话、再次完全退出均成功；最后 Completed、0 unresolved、0 fields。候选服务通过 D 盘标记正常停止；安装版 1.0.116 服务已恢复 Automatic/Running，仍使用原 journal；未安装或上传 1.0.117。
- 下一步：证明模式切换及固件数值精确恢复、托盘模式显示；继续实现非相关硬件故障隔离，检查 GitHub 版本退化，完成候选打包验证后安装发布。

## 2026-11-13 最新构建
- 已按新增 D 盘候选停止标记修复重建 1.0.117：MSI SHA256 56268DD9D46B2541C8648953501A0A0E9591CA474235BB72332D2CEEEB30E953，3 条 WiX 警告。GUI 候选仍运行并已请求正常退出；未强制结束。
- 已确认安装的 1.0.116 缓存 MSI 的服务参数与 SCM 原 control-journal-110 一致；此前 1.0.117 捕获动作在非安装会话中成功读出该参数，真正升级和故障回滚尚未验证。
- 当前软件仍只读；待候选正常退出后执行现场收尾与候选服务验证，并完成资源隔离、实测、安装及发布。

## 2026-11-13 候选启动与 D 盘停止标记
- 1.0.117 GUI 候选 PID 7780 实际启动、保持响应；现有旧服务因原会话未结清拒绝新会话，候选仍只读。已请求用户通过托盘正常退出候选，未强制结束。
- 对照 GitHub v1.0.113，托盘上限原为 6 项，旧版同样在控制会话未就绪时整体降为只读；不能归因于按钮数量。
- 候选后台停止标记支持 D 盘（日志仍只用原 C 目录），相关恢复及参数测试 13/13，候选独立服务已重新发布；先前 MSI 不含这一最后修改，后续需重建。
- 本机 1.0.116 安装器缓存服务参数与当前 SCM 一致；1.0.117 MSI 的升级检测/捕获顺序与模拟调用均确认，真实故障回滚仍未验证。

## 2026-11-13 1.0.117 候选与排他
- GUI 已正常退出；旧现场三份关键记录与备份 SHA 一致。维护流程在写入前及日志提交锁内复核服务和进程排他；注入中途服务重启后拒绝更新，定向回归 8/8，真实记录副本回归 9/9。
- 托盘无线按钮源码在会话只读但无线能力和状态可用时保持可操作；相关界面和无线控制测试 42/42，未做实机操作。
- 1.0.117 GUI/Service/MSI 已构建，MSI SHA256 22AF56E24FB90773014D1614A4E307A2BEE7389F2F592BEF2B179D47FD5573F3；3 项 WiX 警告。非安装 MSI 会话模拟已安装产品，捕获动作返回 control-journal-110；实际安装与回滚尚未验证。候选尚未实机启动、安装或发布。
- 下一步：验证完整候选运行路径和安装器回滚风险，进行现场收尾与新会话验证；处理其他恢复故障的功能隔离并比较 GitHub 版本。

## 2026-11-13 隔离会话收尾演练
- 现有源码已接入旧风扇收尾维护入口：核对归档绑定、重启、原进程、设备与日志，先持久保存原始证据和保留决定，再释放旧会话；未部署。
- 对经 SHA 校验的 267 个真实记录副本，用模拟硬件完成收尾与新会话，9/9 定向测试通过；模拟中断前后重放、错误 owner、原进程仍运行及原开机时间均被覆盖，未写硬件。
- 较大回归 369 通过、7 管道测试因权限失败、2 跳过；以管理员令牌单独复跑 7 项全部通过。尚需审查收尾代码与运行时排他、实现其他恢复失败的功能隔离、正式构建及实机验收。

## 2026-11-13 收尾决定原型
- 只读探针使用当前 boot、原 capture/journal 和归档验证证据模型，均匹配；capture 内已有前一完成归档 SHA，与归档实际 SHA 一致。
- 隔离模型增加按 capture 固定 SHA 校验归档，以及可重复计算的保留决定：仅接受原 journal 或已释放 journal，冲突拒绝，保留原始 Unknown 证据；7/7 测试通过。该决定尚未持久化、接入后台或部署，不等同完成收尾。

## 2026-11-13 恢复归档关联
- 当前旧 EC checkpoint 与前一已完成会话归档逐字段一致；当前退出计划属于前一会话，现有收尾入口不适用。
- 隔离模型新增归档身份、owner、设备、校验和、已验证步骤与 EC checkpoint 关联检查；相关测试 7/7。尚未接入收尾运行路径，不代表现场已解锁。

## 2026-11-13 旧风扇会话排查
- 本机只读核对：Closing、1 条 ReleaseFanControlCommand、5 个 Unknown 字段，旧 EC 映射租约已恢复、记录中无目标写入及固件 checkpoint；不等同证明全部历史硬件操作无写。
- 隔离证据校验补充拒绝未来验证时间，回归 6/6；尚未接入恢复或现场写入，旧会话仍阻断新控制会话。需完成证据可信绑定、保留决定的持久化与崩溃恢复测试，再验收并部署。

## 2026-11-13 快捷控制回归
- 本机已安装 1.0.116；旧会话仍为 Closing，服务日志持续报 BootEvidenceMissingOrChanged，客户端因此降为只读，模式和硬件快捷入口被禁用；未清理原始记录。
- 用户确认托盘保持六项；误改九项和滚动已撤回。源码尝试允许只读状态下的新鲜模式读数更新图标，尚未运行、打包或安装。
- 下一步：验证六项快捷面板和只读模式显示，安全解决旧会话后实测模式、快捷项及退出；GitHub 1.0.113 与本机功能差异仍须逐项核对。

# XISURA 当前状态

2026-11-12。目标：优先复用成熟同机型方案，交付可实际使用的功能版本，再逐项优化实效、恢复及兼容性。详见 CURRENT-USER-GOAL.md；此前状态保留在 STATE-history-before-20261112-fan-closing.md。

- 2026-11-13 用户确认后续构建、缓存及临时输出全部使用 D 盘，优先于旧 C 盘约束；用户环境 TEMP/TMP、XisuraBuildRoot、NuGet/.NET/npm/pip/Gradle 已指向 D。构建脚本与原生 CA 脚本已改要求 D，MSBuild 4 项路径检查和 D 盘原生 DLL 构建通过。C 盘 uv 旧缓存经官方命令清理 67.3 MiB，pip 旧缓存清理约 2.8 MB；Electron、electron-builder、Yarn 用户缓存及 Codex 环境补充指向 D；后续发现 pnpm store 仍位于 C，已使用 pnpm 自带 prune 清理 572,908,120 字节，并将 store 设置到 D:\Workspace\BuildCaches\pnpm\store。自动审批曾拒绝删除历史日志、测试产物、U 盘备份和雷电预置文件；依用户要求，上述确认存在的对象已移至 C:\Users\Administrator\Desktop\待用户删除-20261113，由用户决定删除。雷电独立卸载未完成；无关安装数据和恢复 journal 保留。此前 C 盘候选 MSI 和 xisura-stop-fan-test 现不可见，原 SHA 仅为历史，不能宣称产物存在；未清理现场 journal。
- 2026-11-13 只读核对：系统本次启动 09:41:24，服务 PID 6004 仍运行，GUI 已退出；原 session 1af31071 仍 Closing，release fe0ca69b 唯一未决。服务 worker 现返回 BootEvidenceMissingOrChanged，原 capture 的 bootStartedAtUtc 为 2026-11-04，不能按重启前快照恢复。最新 D 盘通用 MSI 1.0.116 的 ServiceInstall.Arguments 为空；较早 visible 本机专用包 SHA256 99C7847768484B83034F3B41DA8C7C310318B3AB4C99BEF6699023BCBB2D7EE7，包含 control-journal-110，但尚不解决现场未决及退出异常。用户已授权安装；未执行安装。
- 79项当前线路台账：已接入68（86.1%，含只读/一次操作）、未接入2（2.5%）、待确认9（11.4%）；EXT-04 因 mV/VID 语义冲突由 Connected 调整为 NeedsAudit，EXT-03 已属 NeedsAudit；本机实效证据31（39.2%）、未核验48。线路不等于可调或实效通过；全量收束时间无法可靠估算。
- EXT-05 参考线索：amkillam/ryzen_smu 的 Raphael 文档列出逐核频率命令 0x60 与核/CCX/CCD 编码（https://github.com/amkillam/ryzen_smu/blob/main/docs/rsmu_commands.md）；这是通用资料，并非 MRID6-23/V35 实测。尚缺本机拓扑映射、可靠目标读回及试前值恢复，不据此写入或标为 Connected。EXT-01 仍无同机型方案证据。
- 1.0.116候选风扇布局经用户确认；完全退出报错，Closing 会话 `1af31071-14b6-4177-9945-081e3317919a` 的 `ReleaseFanControlCommand` 未决，五个字段 Unknown。服务 PID 28236 运行；2026-11-12 本轮进程枚举未发现 XISURA GUI，旧记载 PID 32488 实为其他工具，不能用其判断 GUI 状态。
- 原 journal 位于 `C:\ProgramData\JiaolongControlCenter\control-journal-110`；副本 `D:\Workspace\Temp\xisura-fan-closing-20261112` 267 个文件本轮逐文件 SHA 比对一致，原目录无新增文件。旧会话 EC checkpoint 不能证明本次未写；现有两条恢复准入均拒绝本证据。不得清除 Unknown、盲写、强停服务或以空会话替换。
- 源码修复已结算旧 EC transport 未释放的防复发问题；隔离测试 29/29。当前运行服务未部署该修复，模拟测试不证明现场已恢复。实际风扇映射 `bldingFanMappingNotConfirmed` 仍待查。
- 候选 MSI `D:\Workspace\Builds\Xisura\release108\candidate-1.0.116-isolated-package\installer\Jiaolong.ControlCenter.msi` SHA256 `94F102840461578526B1812B79BAB26F48972AB9282367A2DF8731ECD5CC4650`；未运行、安装或发布。安装升级时 journal 参数保留问题尚未解决，不能用于现场升级：已直接查询此 MSI 的 ServiceInstall 表，Arguments 为空；本机服务命令行指定 control-journal-110，无参数时服务转用 ProgramData 根目录的另一个旧 control-execution.json。此结论不依赖源码推断。
- 已用 System.Reflection.Metadata 只读解析安装版 1.0.115 Service DLL：ReleaseFanCoreLocked 的外层 finally 包含对 RestoreStrongCoolingLocked 的条件调用；EC checkpoint 异常堆栈不能证明整次交还无写，也不能证明调用条件在现场成立。独立只读复核：安装 DLL/PDB 的 GUID 和 stamp 一致，强冷、journal、Program 和原子写入源码哈希与 PDB 一致；正常 DI journal 非空，强冷写前持久化，当前 firmware checkpoint 为 null 且无清空路径。若运行模块即磁盘版且记录未回滚，可排除该强冷方法写入；Windows Application 事件 46832 给出原始堆栈：VerifyRecoveryMapping 的 SaveCheckpoint 因 fanCaptureChanged 失败；安装版 IL 和 PDB 匹配的 MappingLease 显示这条 Clear 分支在 EC 控制值写入之前抛出（读取映射仍可能有端口选择）。前提仍为进程加载磁盘版，非提权无法读取模块字节；现场 Application 日志还显示 ClientSessionRecoveryWorker 约每 31 秒尝试并返回 RecoveryRequired/RollbackFailed，至少持续至 20:35；安装版 IL 显示原计划已清空、空计划 tick 不再执行调速，但 finally 可能重启交还 timer；基于安装版 PDB 匹配源码和当前 journal，普通退出恢复因唯一未决 fan 命令不满足同会话 checkpoint 准入，会在风扇 provider 前拒绝；worker 日志曾漏读 clientSessionExit 原因字段，源码已补充回退读取，现有 worker 回归 1/1；未部署，仍无法证明每次历史重试的内存状态或精确拒绝点，不能将首次 Clear 分支无控制值写入推及全部重试。原 control-execution.json 时间仍为 12:04:09，整次交还及现场状态仍保留 Unknown。准备本机 MSI transform 的命令被自动审批阻止，未执行；尚无可用变换。
- 模拟重现 EC 交还 checkpoint 失败后仍恢复强冷；现要求 EC 交还流程成功后才恢复固件，失败时保留重试状态。新增测试先失败后通过，定向 7/7。扩大回归原 70/71：失败测试沿用完成交还后仍持有 transport 的旧假设；现完成并读回映射后释放旧 writer。已核对退出验证要求观测时间新于动作，修正测试并强化重复交还不写 EC/固件、不改 journal、缓存观测不冒充新鲜读回；最终 71/71（fan-release-order-regression.trx）。未部署，不证明现场已恢复。曾误用 D 盘旧构建目录；TRX 保留作为测试证据。
- 2026-11-12：模拟确认 EC 映射 checkpoint 未结算时 StopClientFanDynamicsAsync 错误返回成功；现拒绝未结算映射或已写 transport，结算后可停止。复现测试先失败，相关模拟回归 71/71；未部署、未操作现场。测试结果及生成目录位于 C:\Users\Administrator\AppData\Local\Temp\xisura-stop-fan-test；自动审批拒绝删除其中已检查的生成构建目录，仍保留。
- 补充非映射 EC checkpoint：模拟记录已持久化但回调失败时，HasWritten 尚为 false，停止动态控制曾错误返回成功；新增未结算 checkpoint 判定。新增用例先失败后通过，相关回归 72/72（stop-fan-nonmapping-green.trx）。这是防复发修改，未部署，不证明当前会话安全完成。当前会话 Closing、强冷基线 false、release 为 Unknown。更正：client-session-recovery.json 的 fan Verified 属上一会话 00d01183，并非当前会话；不能以它消除本次未决。
- EXT-05 参考调查：本机同系列参考 third-party-jiaolong-7.3 的 DragonRange 选择 Socket_AM5_V1，表列逐核 OC 命令 0x60；该源码树内该名称只出现在命令表，未发现逐核参数编码、调用或原值读取，亦无本机实际验证或许可结论；不能据命令号宣称已接入。
- CPU OC 语义冲突：GaoXanSheng/JiaolongControl 固定提交 0e5504769aa3f57fb6c5642802db40938b7b0125 CLI 将 RSMU 0x5F 称偏移、逐核 0x60 编码为 coreIdx<<8 | (MHz&255)；ZenMaster 固定提交 2188b22cd3a26c1bb94cecc0ed85c3fce50c8060（GPL-3.0）称 0x5F 强制全核频率，0x60 打包 CCD/CCX/core 与 MHz，二者不一致。本机原值及逆向恢复未证，不能盲选。候选源码临时拒绝 0x5F 的偏移提交并撤销该字段可写能力，其他 OC 字段不变；模拟回归 5/5，未复制 GPL 源码，未部署或操作硬件。需核实真实语义后恢复该入口。
- CPU OC 电压参考冲突：JiaolongControl 0e5504769aa3f57fb6c5642802db40938b7b0125 对 RSMU 0x61 直接发送 mV；ZenMaster 2188b22cd3a26c1bb94cecc0ed85c3fce50c8060 将 oc-volt 描述为 VID 编码；RyzenAdj 5775fc3e6dbb25c7030ee2d100a1bdd6e8bf2d0a CLI 也描述 VID，但其 set_oc_volt 未将 DragonRange 列为支持，不能据此断言本机语义。本机试前值和恢复未知，候选暂拒绝该电压提交并撤销可写能力；模拟 5/5，未部署。
- OC 语义拒绝现提前到服务授权后、持久化和硬件派发前；模拟验证频率/偏移/电压拒绝不产生记录或写入，并保留 OC 开关会话和退出测试，定向 8/8（cpu-oc-runtime-green.trx）。此前 provider 拦截未覆盖模拟替身，不能单凭 provider 测试证明服务层安全。未部署。
- 风扇映射对照现有 V35 实测：0x1060 写 0x80 后读回 0，未开始目标写；此前已查的同机实现未提供可证实的替代初始化，不能以先前尝试证明可调或在当前未决会话重试。CPU OC 扩大回归发现旧电压能力测试期望已失效；更新为断言不发布不确定范围及原因，同时保留 OC 开关能力测试，相关 16/16（cpu-oc-expanded-final.trx）。未部署或操作硬件。
- 新发现同硬件参考 sakura-zsh/mrid6-fans-controler 提交 593cfd8e682290034e85c28466cca3ce532afd19（GPL-3.0）：README 声称 MRID6-23/V35/7745HX/RTX4070 Linux 实机有效；主程序直接写 C83C/C83D、不写 1060 或 B20，退出写零，service 无预初始化。它不读取试前目标，也不校验写回；无法证明 Windows/PawnIO 上已映射或恢复准确原值，不能在当前未决会话盲写。下一步查启动环境的 EC 映射初态及是否有可独立读回的替代协议；仅研究未复制源码。
- 同机参考的历史修订 8c81ba5af5f048d42766fe24bb05081411465bec 将 C83C/C83D 的 CPU/GPU 归属调换；初版文档曾宣称 C83D=35 后 CPU 转速约3500，后续又改称 C83C 对 CPU，未提供同次原始读写记录。其 ecprobe 含可单独调用的 1060 初始化，主 daemon 和安装服务不调用；运行前硬件初态不明。不能据单一文档选择双通道归属或断言映射位为0也可工作。
- GPU-08 源码已接 V1 手动、预设及模式跟随，V2 注入原型与之独立；本轮假 NVAPI 定向回归 13/13，覆盖模式跟随取消/修订和首次基线恢复、外部变化拒绝。真实 Ada 设备的 V1 字段域、允许范围和可恢复读回仍未证（旧 V2 预填原样返回不是证据），不将 GPU-08 计为实机可用；已修正台账中过时的取消路径描述。
- GPU 预设编译增加隔离验证：电压 Boost 与电压锁均为 Keep、能力不可用时，支持的核心偏移仍保留，两个 Keep 不进入执行计划；连同模式跟随相关测试 8/8（gpu-preset-keep-20261112.trx）。仅证明编译及模拟路径，不证明实机或其他组合。
- 风扇实时选择 Curve 现只显示草稿，不再自动提交；新增应用曲线按钮，用户修改曲线仍实时提交。选择 Fixed/Curve 时保留草稿直至操作，自动模式及预设编辑沿用原流程。GUI 相关隔离测试 10/10（fan-curve-select-green.trx），含策略分支、现有布局及预设测试；未启动实际窗口或访问硬件，未部署。
- 风扇预设编辑返回实时模式时，若曲线单选项不变，新增应用按钮曾依赖下次服务刷新才更新；现切换时主动刷新，源码结构检查先失败后通过，相关 GUI 隔离回归 10/10（fan-curve-edit-switch-green.trx）。未启动实际窗口。
- 新源码候选 1.0.116 已独立构建，GUI/Service 输出及 MSI 位于 C:\Users\Administrator\AppData\Local\Temp\xisura-candidate-116-20261112；MSI SHA256 FFCB9B4FB8BCDA02D378CAADFD040C74CB0B8A730E5674CAC51FECBD6952B225，安装器测试 15/15，Wix 3 警告；未启动或安装，非正式版。MSI ServiceInstall.Arguments 仍为空，不能用于当前 journal 路径升级。之前误启动 D 盘构建后中止，残留不完整目录 D:\Workspace\Builds\Xisura\release108\candidate-1.0.116-curve-20261112（约0.23GiB）；不得当候选。当时构建脚本目标为 C 盘；该 C 路径现不可见，后续构建改为 D 盘。
- 当前源码 GUI 全量 645/648：两项旧风扇测试与离线预设可编辑、EC 自动不依赖固定转速、控件不可用时常显置灰的现行要求冲突；更新断言同时保留固定字段不可写检查，风扇相关 10/10。第三项要求未完成 OC 恢复时关闭 GUI，现有恢复专用接管仍未开放，保持失败、未删断言。服务普通权限全量 818/829，10 项命名管道访问拒绝、1 项缺 XISURA_RETENTION_TEST_COPY 未执行；失败记录保留，不能算全绿。
- GUI 全量重验 647/648：失败在 CanCloseGui 对 RestrictedOcPartialExitRetained 恒返回 false；服务仅在独立步骤已核验、风扇与灯光动态停止且记录未变化时返回该状态，生命周期还核对会话句柄。Turbo 释放会恢复 CPU/GPU/风扇拥有字段且可能失败；RunAsync 捕获失败后仍继续退出。新增失败时不得关闭的回归用例通过，原允许关闭用例仍失败。恢复提示已去掉无依据地固定指向 CPU OC 的文字，改为说明未完成项目与动态状态均未确认（源码更改，未部署）；PrototypeWindow.Recovery 恢复操作尚未开放；恢复附着只提供只读权限并绑定进程与连接，ContinueAttachedClientSessionRecoveryAsync 会调用可能写硬件的原恢复流程，不适合用来消除当前 Unknown。直接放行会留下 Closing 并可能令下次启动只读；未部署放行，须先完成安全恢复接续及退出。服务管道10项为 Medium 令牌连接 Access denied，需管理员令牌复核；历史证据副本单项重演结果见下。
- 保留退出证据副本用例已重演：从旧保留证据封存内容还原 36 顶层文件，另按旧计划引用补齐独立 prior archive 并核对 SHA；首次缺归档失败保留，完整副本 1/1、模拟硬件零写且可重开。副本是另一旧 Active 会话，不能用于当前 Closing 风扇会话。测试临时根调整为用户 C 盘 Temp，原证据和现场未改。
- 独立窄审：当前风扇五字段 Unknown、原操作 owner 为用户 SID；既不满足同会话 checkpoint 恢复，也不满足 idle 特例（要求 SubmittedUnverified 与 service owner）。如设计续接需独立无写收敛凭据、进程/身份/连续性与动态状态验证，不能改写 Unknown 冒充已确认。安装升级需在旧产品移除前捕获并验证 SCM 路径，处理首次安装和回滚，MSI 当前缺此流程；均尚未实现。当前只读核实 C 盘剩余约 3.46 GiB；已安装 MSI 登记为 1.0.115.0，运行服务仍指定 control-journal-110，而根目录旧 control-execution.json 存在。安装包尚未保留该参数，不能用于升级；自动审批曾拒清构建目录，避免重复构建。
- 安装升级参数解析已做隔离实现：仅接受引号包裹的预期服务 exe、无参数或单个 control-journal-root，拒绝歧义并复用原目录校验；现另实现 SCM QUERY_CONFIG 只读读取，Windows EventLog 实机查询和不存在服务错误检查通过；合计相关测试 12/12。本机 MsiGetComponentPathW 只读查询：产品 {04C15C74-8EA2-43A9-ABDD-0560BEAFEB6E} 的服务组件 {8AF0AA5E-6AD4-4BC8-8F2F-B0B5F5D3F43F} 返回 Local，key path 与运行服务 exe 路径一致；仅为路径绑定证据。新增产品组件路径查询和 SCM 命令行对比的捕获代码，缺组件或程序不一致时拒绝；新增 MsiEnumRelatedProducts 升级系列归属检查，本机只读枚举确认 1.0.115 产品属于该系列；相关隔离测试 15/15。用编译的 net10 捕获实现只读调用真实产品 GUID，按系列、组件及 SCM 命令行得到原 control-journal-110，服务仍运行；这是捕获代码的本机端到端证据，不代表 MSI 已接入。该捕获仍未接入 MSI：WiX DTF 文档描述其自定义操作使用 .NET Framework 代理（https://docs.firegiant.com/wix/tools/dtf/），现有捕获代码为 net10，不能假设直接加载；本机只读核实 VS 18 的 MSVC 14.51、vcvars64 以及 Windows SDK 10.0.18362 的 MSI 头文件和库均存在，已构建原生参数解析基础并运行独立测试，使用 CommandLineToArgvW、严格接受原服务程序和目录参数形状；新增目录及日志存在和重解析点检查，独立测试覆盖缺失日志与普通文件；重解析点分支模拟测试通过；新增卷根目录重解析点检查，针对缺口测试先失败后通过；创建并清理临时 junction 的命令被自动审批以 blocked by policy 拒绝，未执行，真实重解析点实测及文件身份竞争检查仍缺。原生捕获现已串联 MSI 升级系列、产品组件、SCM 服务命令及目录检查；独立程序只读识别本机 1.0.115 的 control-journal-110，未停止服务。已实现原生 MSI 会话属性写入入口，在现有候选 MSI 打开的非安装会话中实测可写入当前原目录参数且拒绝错误产品；无旧产品但存在同名服务时现拒绝，现场 MSI 会话先红后绿；也验证查询不存在服务。源码已接入 WiX：表检查捕获动作 1499、InstallInitialize 1500、旧版移除 1501，服务参数列引用捕获属性；隔离构建成功（3 条既有 WiX 警告），该验证包 SHA256 18C0A7F9119061B563ECF68C6DE42FF673A2B920F79BEE4B218D4E444C97CB51。随后发现修复安装会被误拒，已加 Installed/ProductCode 分支并通过非安装 MSI 会话回归，验证包已按当前源码重建，SHA256 DAEBB565CB6AB5BD9D3860BBE7FDD4F13A620F4F66C19A4745ED2CF75393C582；安装器测试 16/16，构建 3 条 WiX 警告。使用构建 DLL 对新 MSI 非安装会话实调，返回原 journal 参数，服务仍运行。该包复用旧候选 payload，不代表当前 GUI/Service 新源码；只读打开 Windows Installer 为本机 1.0.115 登记的缓存包 C:\Windows\Installer\26bfe1a2.msi，ServiceInstall.Arguments 已含当前 control-journal-110，和 SCM 一致；现原生入口核对缓存 MSI 与 SCM 参数，前后捕获不一致或旧包不匹配则拒绝；本机非安装会话回归通过。注意新包 ServiceInstall.Arguments 为属性表达式，按字面比较会拒绝未来从新包升级，独立审查与微软文档确认 afterInstallInitialize 的 RemoveExistingProducts 前不得插入生成执行脚本动作（https://learn.microsoft.com/en-us/windows/win32/msi/removeexistingproducts-action）；不能在外层直接注册 rollback CA。候选方案是在本包自身卸载时 StopServices 后、DeleteServices 前注册恢复 ImagePath 的 rollback CA；未来仅识别并验证该协议的包可接受动态参数。现已实现卸载快照准备入口：重复核验已安装产品、组件路径、SCM 配置与原 journal，非安装 MSI 会话可生成当前完整 ImagePath，错误产品拒绝；新增纯回滚决策：匹配原值不写、不同程序/未知参数拒绝、同程序无参数时仅返回候选恢复决定；MSVC 独立测试通过。该判断不证明空参数由本次安装产生，调用方仍须验证事务归属、路径身份和原目录。快照入口现拒绝 MSI 显示禁用回滚，非安装会话先红后绿；独立审查指出快照目前是规范化重建而非 SCM 原始文本，现捕获时验证独立进程与 LocalSystem 账户，模拟错误账户/类型和本机只读捕获通过；恢复执行时停止状态与事务归属仍未验证。快照入口尚未接入 WiX，实际恢复 CA 未实现，目录身份竞争尚在。须隔离 VM 故障注入验证服务与 journal 恢复，不能直接放行；旧包记录一致仍不证明实际回滚成功。升级入口现拒绝 MSI 会话显式标记回滚禁用（DISABLEROLLBACK 或 RollbackDisabled），定向测试先失败后通过；实际策略生效时机仍待验证，验证包早于该修改。完整首次安装、文件身份竞争及真实回滚仍未验证，验证包不可安装。红测失败遗留测试空文件在 C:\Users\Administrator\AppData\Local\Temp\xisura-stop-fan-test\native-parser\journal-fixture，位于此前拒绝删除的测试目录，保留。文件身份变化与回滚也未处理，不能升级。
- 已安装 1.0.115 Service DLL SHA256 4888906B4FEB93AE6ABDF65DA079149A20FC611B858F48EC6A244743DF2124B2，与本地 1.0.115-release/service 产物一致；只能确认磁盘文件身份，不证明实时硬件状态。恢复目录参数新增拒绝 ADS、尾点/空格及点段的歧义路径，相关模拟测试 10/10（journal-path-ambiguity-green.trx）；此校验尚未部署，不能替代安装器捕获旧路径或解决当前未决。候选 MSI 早于该修改。
- 已安装 Service PDB 的文档 SHA 与当前 MappingLease.cs 和 FanBinding.cs 一致；Fan.cs SHA 不同，且该 PDB 未内嵌 Fan.cs 原文。因此可按当前源码解释映射及 checkpoint 堆栈，但不能将当前 provider finally 实现直接认作当时二进制的准确源码；需要核旧版 IL 或取得匹配源码后再判断固件写入。
- 下一步：核实本次失败前后可证明的调用和硬件状态，设计具身份校验及冲突拒绝的恢复续接，先用副本和模拟验证；并解决安装器 journal 路径保留，再进行真实生命周期验收。每次数值测试必须立即恢复准确试前值并独立核验；不改变输入法、不重启或安装驱动。
