# GPU ModeFollow 实际应用与恢复准入

2026-10-21；仅静态复核。未运行硬件、GUI、候选进程、构建或测试，未改生产代码、原配置、旧报告或总表。使用 Karpathy／token-diet；jCodemunch 索引返回 `stale_index`，以下以当前源码指定位置为准。

结论：**新 ModeFollow 的页字段归属、客户端 End、GPU 官方退出复位链没有按 origin 漏接；可条件准入“当前模式、仅显存小步 Set、立即正式退出”的单点。当前没有本次新鲜准确前值，因此本报告本身不授权开始写入，也不宣布实机通过。** 不切整机模式、不动 CPU／Fan。遇任何前值、配置或恢复门槛不满足即停，不用旧零值或默认值代替。

## 调用与恢复链

| 环节 | 当前调用／约束 |
| --- | --- |
| GPU 开关 | `GpuWorkspaceV2.FollowPreset.cs:46` 保存 `GpuFollowPreset` → `PresetCatalogController.FollowPreferenceChangedAsync(ControlPageId.Gpu, enabled)`；开启且自动化未 Enabled 才立即 `ApplyAsync(... ModeFollow, applyOnlyPage: Gpu)`（controller`:253`）。关闭仅发布配置，不恢复已写显存。 |
| 请求范围 | controller`:235` 过滤 Follow=true 且当前 GPU 单页；`HomeControlSession.cs:133` 以真实客户端会话绑定 `ApplyControlRequestCommand`，ModeFollow 可通过，不能用无会话直发替代实际 UI 验收。 |
| 模式保护 | `HomeServiceRuntime.Control.cs:28` 仅允许非自动化、单个 CPU／GPU／Fan 页且 Follow=true，强制 `applyNativeMode=false`；最终基线后核对 `ReadNativeModeEvidenceAsync` raw 非空、模式相同、证据年龄 0～1 秒（`:117`）。不符 `CancelledBeforeApply`，不得改走 PresetUse 绕过。不会产生新的模式确认／模式恢复 owner。`AdaptiveAutomationBridge.cs:397` 排除人工切模式准备分支。 |
| 字段归属 | `.Control.cs:175` 起按实际命令字段先登记原值、ModeFollow origin、OwnerSid、ClientSessionId、epoch及 WAL，再派发；读回后更新 LastWritten／Confirmed。没有 ModeFollow 排除。显存命令仅跟踪 `memoryOffsetKhz`（`:502`）。值已相同会 Unchanged，不足以证明真实跟随写入。 |
| 显存事务 | `ControlPlanCompiler.cs:215` 生成 `SetGpuMemoryOffsetCommand(expected=current, target, true)`；`WindowsHomeHardwareProvider.GpuVf.cs:380` → `ExecuteGpuPstateOffsetLocked(core:false)`：核对准确 expected、驱动范围、127 VF，持久化恢复镜像后写 Pstate。驱动可能重建 VF，代码必要时写回原 VF，再核对完整 Pstate／127 VF（`:413` 起）。“仅显存意图”不等于驱动层绝不写 VF；必须独立确认原曲线和相邻 Pstate。 |
| 正式退出 | `HomeControlSession.EndControlSessionAsync` 停止并排空前台后台任务 → `ClientControlSessionLifecycle.EndAsync` 封提交并排空 gate → `EndClientControlSessionAsync` → `FreezeClientSessionWritesAsync` 先封入场、等硬件门、落盘 Closing（`.ClientSession.cs:23`）。自动运行要求 Active／未 Closing，晚到控制拒绝；不能仅凭进程消失断言生产者已停止。 |
| GPU 退出目标 | `.ClientSession.Exit.cs:171` 的 `BuildExitPlan` 按会话归属取 LastWritten，不按 origin 过滤；`:209` 起对 baseline 可读的 core／VF／memory 均建立官方零目标，即使本轮只拥有显存。`:463` 的 `ExitCommands` 依次使用核心 Set0、VF 全零、显存 Set0 的原 GPU 事务通路。当前已匹配目标则标 Verified 而不派发；冲突／未知不强写。 |

## 单页预设必须显式收窄

普通 factory GPU 预设含 core limit／core offset／memory／VF 的 `Official`，不是“其余不动”。`ResolveSettings` 在无 owner 时仅 Unchanged，但存在 owner 时可恢复其基线；UI `MergeDraft` 保留旧 Settings，单改显存不会清除这些意图。禁止以“界面只改了一格”判定单字段。

可靠构造为：先保存所选 GPU 页预设和用户偏好原字节／哈希；仅在已隔离的验收配置中准备完整 schema2 `PagePresetEnvelope`，`UserModified=true`，保留完整合法 Payload 五字段（coreFrequencyLimitMhz、resetCoreFrequencyLimit、memoryOffsetKhz、coreOffsetKhz、vfOffsetsKhz），其中显存 Payload 与目标一致；**非空 Settings** 明确：

- `memoryOffsetKhz = SettingRequest.Set(targetKhz)`。
- `coreFrequencyLimitMhz`、`coreOffsetKhz`、`vfOffsetsKhz`、`voltageBoost`、`powerLimit`、`muxMode` 全部 `SettingRequest.Keep`；无其他 Set／Official。

`ControlPresetStore.SaveAsync` → `LoadAsync`／`DefaultControlPresets.Complete` → catalog publish 后核对实际保存和发布的 Settings、Key、Revision，必须仍只有显存可执行。Settings 非空才避免 `InferSettings` 从完整 Payload 推导隐藏意图（`ControlPresetStore.cs:76`、`DefaultControlPresets.cs:165`）；编译器跳过 Keep 和缺省字段（`ControlPlanCompiler.cs:52`）。不要直接拼不完整 Payload、清空 Settings、复用 UI copy-current 或调用明确 Use 预设来代替开关。

选中的页由 `GpuPresetSlots[CurrentLogicalMode().ToString()]` 决定，缺省槽2（controller`:367`）；必须把准备的预设与此真实选择绑定，防止界面编辑槽和跟随槽不一致。开关只过滤页，不过滤 GPU 页内字段。MUX／voltage／power 当前没有对应 GPU Commands 派发分支，仍显式 Keep，不把当前未实现当永久保护。

## root 执行前门槛与立即恢复

1. 使用真实可写客户端会话及当前候选，旧会话已结算、无未决恢复；自动化 Enabled=false，GPU 开关试前 false，无其他控制器／待提交 GPU 草稿。保留准确模式证据、所有会改变的预设／偏好／catalog／会话权威原件及恢复方式。其它页开关不必改；任何自动化／外部写入竞争则停。
2. 同时新鲜读取独立 NVAPI 127 VF 和原厂签名 DLL Pstate：核心、显存、VF127、相邻电压／Pstate 参数完整一致、身份正确、可准确恢复。本窄方案要求试前 core=0、memory=0、VF127全零，且实际会话 capture 与之相符；**任何非零／不可读就停**，不得沿用10-20零值。产品退出固定回官方零，不能把它误认为非零试前状态恢复。
3. 核查退出额外目标：`BuildExitPlan` 也总加入可读 CO 校验和已有灯光 baseline；若 `ExitDefaults.CurveOptimizerAll` 存在，会覆盖 CO 目标。须确认其目标等于本次准确逐核 CO、灯光非预览且计划仍等于 capture，无 mode／CPU／Fan 既有 owner和 Windows 恢复负担；否则不能保证本轮“不动 CPU／Fan”及准确恢复，停止此点。
4. 新鲜驱动范围包含目标，选零基线上 `targetKhz=-1000`（−1MHz）且校验能力仍 VerifiedWritable；目标必须不同原值。开启 GPU 实际开关后确认 ModeFollow、唯一 GPU 页、memory Confirmed／真实 mutation及同会话 owner；独立读到 −1000、核心0、127 VF全零、相邻 Pstate保持。拒绝／Unchanged 不能记真实应用通过。
5. 确认后立即正常托盘完全退出，不等整轮结束；此次退出本身承担本点的立即恢复。finally 也优先同一会话正式退出／既有准确恢复通路。若先手动恢复准确0再退出，只能记立即恢复及空目标退出，不能记“非零跟随退出复位”。不得以关闭开关当恢复。
6. 原请求进程退出后，独立双读核对 core=0、memory=0、VF127全零及相邻 Pstate／模式／CPU／Windows／灯光与试前一致；原 session Completed、所有退出步骤 Verified、WAL unresolved=0／owned fields=0且无后续自动写，再恢复本点改过的原配置并核对原哈希。异常立即停止扩测，保留同会话证据优先恢复，不强杀／新建会话掩盖 Closing。

依据：`2026-10-21-mode-follow-no-mode-write-unit.md` 只证明新 guard 软件与只读集成；`2026-10-20-gpu-memory-ui-exit.md` 证明旧显存 −1MHz→立即正式退出的官方零恢复，独立 NVAPI 复用产品解析、原厂 DLL 独立解析 Pstate，不是两个独立协议实现。二者均不能替代本次准确前值或新的 ModeFollow 实机证据。

即使本点通过，也只闭合当前模式 GPU 显存跟随应用及退出恢复，不补跨模式触发、活动自动化 worker 全部停止、其它 GPU 字段／私有锁表、CPU／Fan原配置／固件门槛或最终用户验收。禁止切模式、MUX／显示路由、游戏／跑分／轨迹、睡眠／重启、安装／发布；本次无生成缓存需清理。
