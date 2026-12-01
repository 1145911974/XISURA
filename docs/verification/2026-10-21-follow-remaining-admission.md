# CPU/GPU跟随与自动化：剩余实机验收准入

日期：2026-10-21。仅静态核对当前源码；未运行硬件、GUI、候选进程、构建或测试，未写配置。只新增本报告，不升级阶段4或各页通过状态。

结论：**本轮没有可独立闭合剩余“实际跟随/自动化启停及退出停止”、同时保证不改模式/性能值的真实验收点；停止扩测。** 无新确证产品缺陷，不提出为补证新增生产接缝。

## 两个决定点

源码路径以下均相对仓库根。

| 动作 | 当前实际链路 | 零写及验收边界 |
|---|---|---|
| CPU开启跟随 | `PerformanceWorkspaceV2.xaml.cs:137..159`先保存偏好，再调用`PresetCatalogController.FollowPreferenceChangedAsync`；后者`:253..277`在自动化未启用时立即提交当前逻辑模式、当前CPU槽位的`ApplyControlRequest`，仅选择CPU页。 | 不是只登记开关。当前模式是否重写、CPU字段是否写入由服务预检/模式确认/字段比较决定；不能预先承诺零写。 |
| GPU开启跟随 | `GpuWorkspaceV2.FollowPreset.cs:46..53`同样进入上述目录入口，立即提交当前模式GPU预设；不是等待下一次模式变化。 | 仅GPU请求不等于无setter。当前模式有新鲜独立证据时可跳过模式写；预设差值仍执行GPU写。 |
| 自动化启用 | `AdaptiveAutomationBridge.cs:107..155`持久化有效Enabled并清除原人工驻留；配置命令自身不立即执行模式/数值setter。`AdaptiveAutomationWorker.cs:45..54`每秒评估，`:244..269`发布快照并提交Adaptive模式/预设请求。 | 不是开启后永久空闲。通过遥测、条件及准入后异步执行，不能把“启用→很快关闭”当安全零写窗口；可能涉及模式及选中CPU/GPU/Fan页。 |
| 自动化关闭 | 同一配置入口保存Disabled；worker`:97..102`停止调度，不恢复旧整机快照；自动提交执行前另复核配置代次/Enabled（`AdaptiveAutomationBridge.cs:382..389,417..421`）。 | 关闭本来已关的自动化只证明幂等空闲；没有先前真实触发，不能证明活动worker停止或原已归属字段恢复。 |

### “预设正好等于当前值”是否仍产生恢复归属

`HomeServiceRuntime.Control.cs:304..307`把实际可读且匹配的Set字段归为`Unchanged`；`ControlPlanCompiler.cs:163`在无差值时返回空命令。字段归属和待恢复步骤在非空命令循环内才建立并持久化（`HomeServiceRuntime.Control.cs:151..189`）。因此匹配预设**不会仅因开启跟随就新增该字段的restore归属**。已有归属另论，不能将其计作本次新触发。

仍有独立模式分支：`HomeServiceRuntime.Control.cs:80..99`仅在可复用原生确认，或GPU单页PresetUse且当前模式独立证据在一秒内匹配时跳过模式写。CPU没有该GPU专例；确认不足会进入`SetPerformanceModeCommand`。数值相同不等于模式请求没有副作用。未知CPU/OEM预设还可能在预检阶段直接被拒绝（`:48..68`），这种拒绝也不算真实跟随成功。

GPU全匹配且模式证据满足时，理论上可提交一个无数值写、无新字段归属的请求。但该情形没有可观察的新恢复负担；退出零差异只能证明该空操作未改值，不能补足跨模式/键盘跟随或活动producer停止。跨模式事件则需要实际模式变化，超出本轮“不改模式/性能值”边界。`GpuWorkspaceV2.FollowPreset.cs:56..64`也明确状态通知只更新显示，服务负责实际计划，不能用显示变化代替执行。

## 只读host及退出证据

- `tools/Xisura.ReadOnlyHost/Program.cs:82..95`只放行读取，拒绝Begin/控制；pendingSessionProbe的RecoveryRequired是模拟拒绝。该host没有真实可写会话/自动化worker。`ReadOnlyHomeHardwareProvider.cs:45..52`也拒绝实际控制。它可证明只读/拒绝呈现，**不能证明实际启用、触发、活动停止或恢复**。
- 正式退出入口`PrototypeWindow.xaml.cs:781..788`停止前台自动化客户端后调用End；`HomeServiceRuntime.ClientSession.Exit.cs:105`调用Freeze。Freeze先关闭入场，再等待硬件门并持久化Closing（`HomeServiceRuntime.ClientSession.cs:31..43`）；`CanRunClientAutomation`要求Active且未Closing（`.ClientSession.Process.cs:9..13`），晚到控制同样拒绝（`.ClientSession.cs:59..73`）。这些是静态机制证据，本轮没有新增实际停止证明。
- 将来补活动退出证据须有同一真实会话内、退出前已确认的真实producer/操作ID及字段归属，正常Freeze/End后保留原Completed/恢复步骤；原请求进程退出后由独立读者核对准确目标、无未决/归属、原配置及无后续自动写。只看窗口关闭、进程消失、Enabled=false或Completed均不足以证明此前确有触发。当前本轮边界不允许先制造这些模式/数值事件；不重复既过灯光跟随退出或空闲只读生命周期。

## 范围与方法

已核对`2026-10-21-remaining-safe-scope.md`、自动化/GPU页近期限定、`STAGE4-LIFECYCLE.md`核心表；保留LIFE4-05全部跟随停止及页面真实触发缺口。jCodemunch已确认索引，但相关符号返回`stale_index`；调用/比较/归属结论均以当前文件指定行的只读内容为准，未以索引缺项推断代码不存在。未重审或覆盖历史恢复证据，未将fake/空跑当实机通过；无本轮生成缓存需清理。
