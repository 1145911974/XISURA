# 只读截图的预设上下文根因（2026-10-21）

结论：本轮“当前使用：狂飙模式 · 安静”来自 **`--accept-page=Performance` 的确定性样图注入**，不能据此判定普通运行把已保存预设误当实际。root 已确认该启动参数并纠正观察入口：后续普通无参启动，再以同 EXE 第二次启动唤醒窗口，通过托盘导航。旧窗口仅保留只读退出/无 mutation 证据，不作为当前 CPU 数值或模式显示验收。按 root 指示不改现有 acceptance 行为、不改生产或测试。

## 精确调用链

1. `App.xaml.cs:104–111` 解析的是 `--accept-page=`，传入 `PrototypeWindow(acceptancePage, ...)`。
2. `PrototypeWindow.xaml.cs:563–573` 在 `acceptancePage != null` 时延迟执行 `RequestModeVisuals(Turbo,false)` → `PerformanceWorkspaceV2Preview.ApplyAcceptancePreview()` → `ShowPage(acceptancePage)`。它是样图入口，不是仅导航入口。
3. `PerformanceWorkspaceV2.xaml.cs:330–354` 写入固定 `CpuTuningState`、固定遥测；`340–342` 将编辑选择设为 Turbo/2，同时调用 `PresetToolbar.SetActivePreset(Turbo/1)`。后者正是截图的“狂飙模式 · 安静”来源。
4. `PagePresetToolbar.xaml.cs:136` 的 `SetActivePreset` 同时调用 `SetCurrentPreset`；`83–90` 将 `CurrentSourceKey` 设为 Turbo/1；`104–113` 据该字段输出“当前使用”。`PagePresetToolbar.xaml:46` 的 AutomationId 为 `PagePresetContextText`。
5. 后续 `PerformanceWorkspaceV2.ApplyState:378–408` 会更新硬件编辑行，但不负责清理 acceptance 的 `CurrentSourceKey`。即使壳层之后 `SetConfirmedActivePreset(null)`，toolbar `137–141` 也只保留来源并标记“已调整”。因此真实 Balanced 与样图标签可共存；不能把该截图解释成物理模式冲突。

`PrototypePageWorkspace` 是其他粗版页面容器；本 CPU 页的实际上下文控件位于 `PerformanceWorkspaceV2`，不是 `PrototypePageWorkspace` toolbar。

## 普通运行：当前电脑与草稿分离

- `CurrentSourceKey` 默认 null；壳构造 `PrototypeWindow.xaml.cs:132` 调用 `SetConfirmedActivePreset(null)`，不会自行产生 Turbo 来源。`PerformanceWorkspaceV2:56` 初始 selected 仅 Office/1；没有从上次 selected 自动调用 `SetCurrentPreset` 的初始化路径。
- `PerformanceWorkspaceV2:411–423` 加载 selected 存档时以 `IsEditingPreset` 决定是否写入编辑器。`OnEditingModeChanged:164–184` 进入编辑读取草稿，退出编辑重新用 `currentState` 刷新当前电脑；不执行预设硬件应用。选择键、草稿加载和当前来源不是同一状态。
- 普通 `CurrentSourceKey` 的正向来源是已确认应用：`ApplyStoredPresetAsync:755–763` 检查 Performance page `ApplyState.Confirmed`；未确认时走 `SetSubmittedPreset`，该 V2 包装器先清 current 来源。
- 壳层 `PrototypeWindow.Branding.cs:116–139` 用独立 mode evidence / confirmed execution 才对齐实际；从 execution 的 Performance page 取 Confirmed key，经 `PublishConfirmedMode:46–52` 传给 V2。`RememberedPerformancePreset:180–185` 用于后续选择，不在启动时直接认定实际。
- toolbar 的 `IsEditingPreset` 管理布局、保存目标；`UpdateContext` 当前仍展示当前电脑来源，编辑目标由 picker 的 selected/“正在编辑”徽标表示。这是现有表达方式；不能仅因草稿选择与实际不同便覆盖当前来源。

静态核查未证明普通无参启动存在本次 Turbo/1 错标。root 尚需完成普通窗口观察；若仍错，先收集真实 Performance page execution key、ModeEvidence、是否曾已确认应用后外部改动及 `PublishConfirmedMode` 调用链，再决定产品改动。

## 最小处置与现有纯测试入口

本次最小处置为**纠正观察入口，不改产品**。保留 `--accept-page` 样图注入；正式实际状态检查禁用该参数。无需将已确认预设身份替换成仅凭 Balanced 推断的任意槽位：物理模式无法确认预设槽位。

可由 root 按既有离线/pure runner 选择下列现存测试；本代理未运行，不能宣称通过：

| 现存测试 | 能证明什么 / 不能证明什么 |
|---|---|
| `PerformanceWorkspaceV2ContractTests.Acceptance_routes_use_deterministic_turbo_visuals_without_touching_normal_runtime` | 源码明确保留 acceptance Turbo 与 `ApplyAcceptancePreview`；不证明实时物理状态。 |
| `PerformanceWorkspaceV2ContractTests.Replacement_workspace_preserves_the_window_integration_contract` | V2 保留 `ApplyState/ApplyTelemetry/ApplyAcceptancePreview` 公共接线；不验证具体标签。 |
| `PerformanceWorkspaceV2ContractTests.V2_preset_selector_keeps_save_and_use_actions_separate` | 保存/应用 UI 入口分离；不等于未应用草稿永不影响标签的行为证明。 |
| `ModePresetPickerTests.Preset_picker_uses_a_downward_two_column_panel_for_all_six_modes_and_three_slots` | `confirmedActiveKey` 与编辑/正在使用徽标存在，且禁止初始化全部 active；只做源合同检查。 |
| `GpuWorkspaceV2ContractTests.Gpu_and_performance_render_the_same_preset_toolbar_component` | 共用 toolbar；后续任何共享上下文修改都需考虑 GPU/Fan/Lighting 调用方。 |

无需为本次观察错误增加测试。若普通运行后续确认是实际产品缺陷，先补针对具体状态序列的行为回归；现有文本合同测试不能代替实时回读或状态行为证明。

## 边界

jCodemunch `resolve_repo/get_ranked_context/search_symbols/get_file_outline` 优先定位；索引时间早于当前修改，关键结论均以当前工作树目标行复核。仅新增本报告，未修改生产、测试、旧报告、索引或缓存；未执行硬件、WMI 方法、GUI、服务、构建、测试或安装。
