# 灯光随模式应用开启后完全退出：单点验收准备

**安全结论：** UI路径不会发 `SetPerformanceMode`、CPU、GPU或风扇命令；它会应用灯光，并可能写独立的 `adaptive-automation.json` 手动接管标记。只有把该文件也纳入本点独立前后边界/准确恢复后，才适合执行。

- UIA：灯光页工具栏 `MoreButton`（Name“更多预设操作”）打开菜单；`FollowPresetButton`（x:Name/AutomationId；Name“随模式自动应用本页预设”）是 `ToggleMenuFlyoutItem`。事件绑定在 `LightingWorkspaceV2.xaml.cs:209`，UI定义在 `PagePresetToolbar.xaml:32,41`。
- 开关调用链：`LightingWorkspaceV2.FollowPreset.cs:54–87` 先冲刷可能挂起的灯光预览、写 `LightingFollowPreset` 偏好；`PresetCatalogController.FollowPreferenceChangedAsync:237–263` 发布预设目录，然后因 `page != Lighting` 守卫不成立而跳过通用 `ApplyAsync`（该调用链才可能送模式请求）。
- 启用且当前状态/目标可解析时，`LightingWorkspaceV2.xaml.cs:119–146` 只读取所选灯光预设并发送 `SetKeyboardLightingCommand`；类型定义 `CommandTypes.cs:52–54` 只有灯光计划/Preview，没有 `NativeMode`/RequiredMode。随后 `Catalog.PublishAsync` 是目录发布；服务 `ControlExecutionCoordinator.cs:117` 对 `PublishPresetCatalogCommand` 直接更新目录并返回。
- 服务模式门槛仅在另一条 `ApplyControlRequestCommand` 路径：`HomeServiceRuntime.cs:282–285` 只对该类型调用 `ExecuteControlRequestAsync`；其 `HomeServiceRuntime.Control.cs:21–100` 才检查/按需下发 `SetPerformanceModeCommand`。灯光开关链不构造该请求。灯光直接命令归属 `ControlPageId.Lighting`，字段为 effect/brightness/hex/speed/logo（`HomeServiceRuntime.Control.cs:483,492,496`）。无其他CPU/GPU/风扇硬件写入口。
- 需单列的配置副作用：服务把 `ControlExecutionCoordinator` 的 `prepare` 回调绑定到 `AdaptiveAutomationHardwareProvider.PrepareManualCommandAsync`（`HomeServiceRuntime.cs:80–85`）。`SetKeyboardLightingCommand` 属于 managed 命令，故非自动请求会调用 `MarkManualModeChangeAsync(..., modeChanged:false)`（`AdaptiveAutomationBridge.cs:389–393,210–233`）：除“已关闭且手动覆盖哨兵已是 MaxValue”的早退外，会保存 `adaptive-automation.json` 手动覆盖标记/修订，即使自动化关闭。
- 原边界 `C:/Users/Administrator/AppData/Local/Temp/CpuProtocolAudit/candidate-stop-boundaries.json` 的十项含 `preferences.json`、performance/GPU/fan/lighting presets及各 `.bak`、`last-applied-controls.json`；不含 ProgramData `adaptive-automation.json`。`startup-config-state.md:4–7` 将后者另列，记录路径、enabled=false、recovery/ownerSid=null及独立SHA；手动覆盖字段未在该摘要中，运行前需检查实时哨兵和SHA。

最小步骤：封存原权威journal、十项边界及 adaptive 文件/哨兵；确认无挂起灯光预览并记录当前模式与CPU/GPU/风扇、灯光独立读数；不切模式，只在灯光页用上述UIA开关一次，等灯光确认；走正式托盘“退出”。检查同会话 Completed、5步Verified、未决/字段0、host正常停止；新鲜独立读数确认灯光回原值且模式/CPU/GPU/风扇无差异。十项逐哈希复核；adaptive文件单独比较，如本点手动标记有变化，在 host 停止后按原哈希保护精确恢复并留差异证据。未执行本方案。

