# CPU 剩余范围核对

- `docs/progress/parallel` 与 `docs/verification` 未找到名为 `parameter_range_inventory` 的盘点；按 `docs/progress/pages/02-cpu.md:29-205` ID 与现有范围实现复核。CO-08/21 按要求跳过。
- CPU-01：UI/草稿/预设 45–100°C；`CommandResult.cs:102` 接受 40–110，`PerformanceController.cs:116-120` 与 `WindowsCpuTuningTransport.cs:404-407` 实际 OEM 写入口 40–100。确证协议 validator 可放行 101–110、后续拒绝；40–44 仅底层接口可达，UI拒绝。
- CPU-02/03：UI 45–75W；草稿 validator `PerformanceDraftValidator.cs:18-19` 放 20–105/120，命令 validator `CommandResult.cs:103-104` 放 1–200/250；OEM 写入口仍 45–75（`PerformanceController.cs:116-120`）。默认 preset validator 限 45–75，`useOfficialCpuPolicy` 有意用更宽范围但工厂不发自定义值；草稿可存（`PerformancePresetStore.cs:51-57`）并由工厂校验（`PerformanceCommandFactory.cs:39,367`），但底层拒绝。
- CPU-04/05：UI 0–5400、正值 1500–5400MHz；草稿/预设 0 或 1500–5400（`PerformanceDraftValidator.cs:20-22`,`PresetValidation.cs:134-136`）；命令 envelope 放 0 或 500–6000（`CommandResult.cs:105-107`）。Windows writer 仅转换为 uint 并写 power scheme，未见硬件有效上下限；不据此判故障。
- CPU-06：Boost 是开关/AC/DC policy（UI `PerformanceWorkspaceV2.xaml:115`）；preset 校验模式 0–6（`PresetValidation.cs:141-145`）。与 Windows power writer 无数值范围差异；保留模式与具体档位效果待设备证据。
- CPU-07：Power scheme 是 GUID（`PresetValidation.cs:140` 类型校验）；范围不适用，方案存在性/切换结果取决于本机 Windows。
- CPU-09..12：各 UI 45–75W（`AdvancedCpuTuningWorkspaceV2.xaml:27-30`）；草稿/命令放 1–250（`PerformanceDraftValidator.cs:32`,`CommandResult.cs:128-131`），默认 preset 非官方模式限 45–75，官方模式放 1–250（`PresetValidation.cs:156`）；draft存储/工厂分别校验（`PerformancePresetStore.cs:51-57`,`PerformanceCommandFactory.cs:39`）。`RyzenSmuAdvancedLimits.BuildSingle/BuildField` 只接受 45–75（:50-78,97-123）；软件层确证宽 validator 可保存/派发后被底层拒绝。注释称这是软件策略，不是固件最大值（:96）。
- CPU-13..15：UI/preset/底层均 1,000–200,000mA；草稿与命令允许 0（`PerformanceDraftValidator.cs:34`,`CommandResult.cs:132-134`），draft store/工厂接受该草稿（`PerformancePresetStore.cs:51-57`,`PerformanceCommandFactory.cs:39`），`BuildSingle` 拒 0（`RyzenSmuAdvancedLimits.cs:108-112`）。确证校验差异：草稿/命令接受后，底层构造拒绝。
- CPU-16/17：UI/preset/`BuildSingle` 为 40–100°C（`AdvancedCpuTuningWorkspaceV2.xaml:93-94`,`PresetValidation.cs:158`,`RyzenSmuAdvancedLimits.cs:114-118`）；草稿/命令放至 115（`PerformanceDraftValidator.cs:36`,`CommandResult.cs:135-136`），draft store/工厂均调用草稿 validator（`PerformancePresetStore.cs:51-57`,`PerformanceCommandFactory.cs:39`）。确证 101–115 会通过前级校验、在 SMU 写入构造拒绝。
- CPU-18/19：UI、草稿、preset、命令与 Windows writer 均 0–100%（UI `AdvancedCpuTuningWorkspaceV2.xaml:73-74`; writer `WindowsPowerController.cs:201-207`）；范围一致，设备效果仍按原待验。
- CPU-20：UI/草稿/preset/命令一致为 PBO Scalar 1–10（UI `AdvancedCpuTuningWorkspaceV2.xaml:79`; validators `PerformanceDraftValidator.cs:38`,`PresetValidation.cs:159`,`CommandResult.cs:137`）；transport 依赖可选 `IPboScalarTransport` (`WindowsCpuTuningTransport.cs:291-293`)，具体 OEM 支持/稳定性未知。
- CPU-22：非数值范围项；preset 存储/验证已有软件覆盖，18 槽逐项硬件效果与恢复仍待实机（页面:197-205）。
- 已确证软件差异：CPU-01 validator/handler、02/03 草稿与 OEM writer、09..12、13..15、16/17 前级校验宽于底层软件写入边界。硬件/固件实际能力未知；本次只记录范围，不建议扩大上限。未改代码、未构建、未调用硬件。


