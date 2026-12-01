# GPU 跟随实际 producer 静态审计（2026-10-21）

- 工作树：`.worktrees/release108`；读取时 HEAD：`aaf9418ed7ed480162526a283e8ffa237d2fad5f`。
- 方法：jCodemunch 定位；索引为 2026-10-13，所有下述关键路径另读当前磁盘源码。采用 Karpathy/token-diet：只审计、只新增本文件。
- 范围：GPU 跟随的事件生产与服务消费。未构建、运行测试、触碰 GUI/硬件；不替代真实 GPU 单页应用/退出恢复验收。

## 结论

**缺陷已静态确证：开启 GPU 跟随会发一个 `ModeFollow` 单页请求；保持跟随开启后，键盘/Fn 或其他外部模式变更没有 producer 生成新的 GPU 跟随请求。** 服务端具有不重写模式的 `ModeFollow` 消费路径，事件接线缺失。

主界面/托盘主动选择模式有另一条真实 producer，会把 GPU 跟随页加入 `ManualMode` 请求；这条路径能申请模式写入，不能证明外部模式变更仅应用 GPU。

## 已存在的调用链

| 触发 | 当前源码调用链 | 结果 |
| --- | --- | --- |
| 打开 GPU 跟随 | `GpuWorkspaceV2.FollowPreset.cs:46-53` 保存偏好 → `PresetCatalogController.FollowPreferenceChangedAsync:253-277` → `ApplyAsync(..., ModeFollow, applyOnlyPage: Gpu)` → `HomeControlSession.ApplyControlRequestAsync:133-145` | 发 `ApplyControlRequestCommand`，仅 GPU 一页；自动模式开启时不会走此启用应用分支。 |
| 主界面/托盘选择模式 | `PrototypeWindow.xaml.cs:151,725` 绑定 → `OnModeRequested:1248-1264` → `ApplyCatalogModeAsync:1287-1299` → `PresetCatalogController.ApplyAsync:202-235` → `HomeControlSession:144-145` | `ManualMode`（显式性能预设则 `PresetUse`）；`SelectionKeys:367-380` 按目标模式读取 `GpuFollowPreset`、`GpuPresetSlots`，把 GPU 页加入请求。 |
| 键盘/Fn 或其他外部模式变化 | `HomeControlSession.ConsumeControlStateAsync:578-595` 每 250 ms 拉取 → `RefreshStateAsync:492` → `HomeServiceRuntime.GetHomeStateAsync:192-194` → `ObserveExternalModeAsync:461-492` | 外部变化观察仅做手动模式上下文处理、使 intent 失效、释放不匹配 ownership、将原模式状态标记 `Superseded`；没有创建/执行 GPU 计划。该观察还受 idle、已有 `lastSubmittedMode`、两次一致读回约束。 |
| 状态回到 UI | `HomeControlSession.RefreshStateAsync:561-562` 发 `StateChanged` → `PrototypeWindow.OnHomeStateChanged:892-898` → `ApplyHomeState:952-975` → `ReconcileConfirmedBranding` / `PublishConfirmedMode` → `GpuWorkspaceV2.SetFollowPresetTarget` | `ApplyState` 仅显示读回；`SetFollowPresetTarget:56-65` 明确只更新 presentation，无请求。Branding 还有 `Confirmed` / `EffectiveStateConfirmed` 门槛，不能用视觉变化作为 producer。 |

路径均相对于仓库；`PrototypeWindow` 文件位于 `src/Jiaolong.ControlCenter/Prototype/`，GPU 控件位于该目录 `Controls/`，控制器和会话位于 `src/Jiaolong.ControlCenter/Services/`；服务文件位于 `src/Jiaolong.Service/Home/`。

`ObserveExternalModeAsync:476` 构造的 `SetPerformanceModeCommand` 仅传给 `PrepareManualCommandAsync`。后者在 `AdaptiveAutomationBridge.cs:395-400` 调用状态存储 `MarkManualModeChangeAsync`，没有发送/执行硬件命令，也没有 GPU follow producer。

对 `src/**/*.cs` 搜索 `ControlOrigin.ModeFollow`：真正传出该 origin 的位置只有 `PresetCatalogController.cs:277`；其余为服务消费判断与自动策略豁免。`ControlPresetCatalog.Selections(user, mode):59-62` 虽提供查询接口，当前服务源码没有调用点。服务现有原生模式跟随 worker 是 `NativeModeLightingFollowWorker`（`:68-74` 只解析/执行 Lighting），不能承担 GPU。

## 服务消费路径：可复用且禁止模式重写

`HomeServiceRuntime.Control.cs`：

1. `:28-32`：`ModeFollow` 只接受非 automatic admission、恰好一个 Follow=true 的 Performance/Gpu/Fan 页，随后强制 `applyNativeMode=false`。
2. `:85`：不把跟随请求提升为 native mode confirmed。
3. `:99-104`：模式硬件写入由 `applyNativeMode` 门控，因此真正的 `ModeFollow` 不走此处。
4. `:119-126`：写页前再读原生模式证据；目标一致、raw value 存在、时间在 0–1 秒内、generation/catalog/lifecycle 仍有效，否则 `CancelledBeforeApply`。
5. `ControlPlanCompiler.cs:25-42`：验证页 key 属于逻辑模式，按已发布 selection/revision 编译；GPU 页选择仍应使用 `GpuPresetSlots`。

`ManualMode` 的消费不能据“客户端没发 `SetPerformanceModeCommand`”认定不写模式：服务接收复合请求后可在 `:104` 自行执行该命令。

## 最小接线建议（未实施）

在现有会话读回事件旁给 `PresetCatalogController` 增加一个 GPU 外部模式观察入口，由 `OnHomeStateChanged` 的原始 snapshot 驱动；不接在 `SetFollowPresetTarget` 或 Branding 视觉确认后。这样不新增服务 worker/协议，也能复用现有 client session、发布、编译与退出恢复链。

- 首次启动/重连只建立模式基线；稳定的原生模式变化才触发。已开启 `GpuFollowPreset`、会话可写、自动策略关闭、未退出/未执行手动模式请求时才允许提交。等待后台恢复结束，避免启动读回被误认为用户外部变更。
- 从新 snapshot 取原生模式；外部 Quiet/Balanced/Turbo 对应 Office/Gaming/Turbo。只有仍确认且 native 一致的现有 execution 可保留自定义逻辑身份，不能沿用已 `Superseded` 的旧逻辑模式或 UI 性能档位。
- 对外部变化做连续稳定观察并去重；等待服务外部模式失效处理完成，再投递请求。每次送出前检查最新模式/偏好/会话仍匹配；新模式、关闭跟随、手动操作、退出使旧 intent 过期。跟随自身回包/同模式轮询不得再次触发。
- 复用 `ApplyAsync(logical, observedNative, ControlOrigin.ModeFollow, token: ..., isCurrent: ..., applyOnlyPage: ControlPageId.Gpu)`。此处不传 `explicitPage/explicitKey`，让 `SelectionKeys` 读取该模式的 **GPU** 记忆档位；不要从 Branding 传入性能页 key。
- 不调用 `OnModeRequested`、`ApplyCatalogModeAsync`、`ExecuteAsync(SetPerformanceModeCommand)`，不复用 `ManualMode/ PresetUse` origin。保留服务单页及新鲜原生模式检查；失配拒绝后由下一次稳定的新状态决定是否重试，不能循环重放旧目标。

该最小方案覆盖控制中心会话存活时的键盘/外部跟随。若产品要求进程关闭后继续跟随，需要另做服务端 producer 与配置/owner 生命周期设计，不能把本建议当成已有服务后台能力。

## 旧证据边界与后续准入

- `HomeControlSessionGpuFollowTests.cs:11-31` 真实覆盖“启用时发单页 `ModeFollow`”的客户端组包。
- 同文件 `:35-76` 手动调用 `catalog.ApplyAsync(..., ManualMode)`，fake peer 返回 `Rejected`；只检查 catalog/selection 组包及客户端未单独发 MUX/模式命令，不能证明外部事件接线、服务内部不写模式或 GPU 硬件应用。
- 接线后的关键验证：由真实 snapshot/event 触发稳定外部模式变化，出现且仅出现一个 GPU `ModeFollow` 请求，key 使用该模式 GPU 槽；重复读回、初始基线、关闭跟随、自动策略与过期目标不发送；真实服务保持模式/MUX不变，GPU字段按请求应用且退出恢复。后两项须由 root 独占硬件验收完成。

本次仅新增本审计；未修改生产代码、旧证据或总表；未生成需清理的构建/测试产物。
