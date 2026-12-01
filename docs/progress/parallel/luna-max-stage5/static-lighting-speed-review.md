# Static 灯效速度复核

- UI 已将 `SpeedSlider` 限于 Gradient：`LightingWorkspaceV2.xaml.cs:308`；但切换仅改 Effect（`:362`），`LightingDraft.ToPlan` 仍把 latent `Speed` 复制到所有效果（`LightingDraft.cs:29`），故 Gradient 1.5×→Static 会下发 1.5×。
- MI 对非 Cycle 常亮不写速度；读回构造 `Fixed` 且未赋 Speed（默认 1）：`MiKeyboardLightingController.cs:60-62,100-109`。服务仅缓存 Gradient，其余重新读硬件：`WindowsHomeHardwareProvider.Lighting.cs:24,66`。
- 真实风险：退出精确比较 canonical plan（`HomeServiceRuntime.ClientSession.Exit.cs:442-443`），而 `CanonicalLighting` 只规范效果/亮度、不规范 Speed（`ControlPlanCompiler.cs:253-257`）；静态 1.5×对读回 1×会误报冲突。不是实机写速度失败。
- 最小修正：所有 Set 命令投影中仅 Gradient 保留 Speed、Static/Fixed 发 `Speed=1`（覆盖 preset 编译与 `LightingWorkspaceV2.HardwarePreview`）；保留 draft/preset 原始 Speed。仅在退出只读比较时将静态 Speed 视为不可观测，勿改写旧 preset、journal 或日志。
- 控件现状无需再改；未实机验证可调速只适用于 Gradient。
- 关键测试（≤2）：`LightingDraftTests` 覆盖 Static latent 1.5×原 payload 保留、命令为 1×且 Gradient 仍为 1.5×；`ClientSessionExitRecoveryTests.PendingLighting.cs` 覆盖旧静态非 1×记录遇硬件读回 1×可安全恢复/核验，原记录仍保留。
