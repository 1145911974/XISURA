# 阶段5纯软件复核：主页及跨页候选

- 对照 `docs/progress/pages/01-home.md:12-80` 的 HOME-01..09；未发现现有证据支持的纯软件缺陷，故无源码补丁建议。
- HOME-01：主模式响应/动画已实物认可；`src/Jiaolong.ControlCenter/Prototype/PrototypeWindow.xaml.cs:1244,1283` 处理入口及目录应用。候选总体同步/性能仍待验，不据此推断代码缺陷。
- HOME-02：三子档功耗、温度、撤销仍待设备确认（本页:20）；暂无纯软件缺陷证据。
- HOME-03：存储往返有回归；`src/Jiaolong.ControlCenter/Services/PerformancePresetStore.cs:51` 保存，`tests/Jiaolong.ControlCenter.Tests/PerformancePresetStoreTests.cs:10,43` 覆盖保存/多槽往返。实际应用/恢复仍待实机（入口 `PrototypeWindow.xaml.cs:1442-1460`）。
- HOME-04/05：`src/Jiaolong.ControlCenter/Services/WindowsInteractiveRadioController.cs:20-55` 调系统 Radio API；实际无线电开关/恢复待验（本页:36,44），属于 OS/设备条件，未见软件故障证据。
- HOME-06/07：反向位语义 `src/Jiaolong.ControlCenter/Prototype/HomeQuickSettingSemantics.cs:7-11`，转换测试 `tests/Jiaolong.ControlCenter.Tests/HomeQuickSettingSemanticsTests.cs:10-32` 已覆盖；触控板/Fn 实体效果与恢复仍待验（本页:52,60）。
- HOME-08/09：Logo、Win 键已有用户实物通过（本页:68,76）；按要求复用结果，不重复操作。最终候选安装门槛未结。
- 快捷命令共用 `src/Jiaolong.ControlCenter/Prototype/PrototypeWindow.xaml.cs:1633-1675,1722-1744`：输入转换、命令、确认读回/失败回滚路径存在；没有足够证据建议补丁。
- GPU-09：页面仅同模式跟随已有实机覆盖；跨模式/键盘待（`03-gpu.md:78`）。`GpuWorkspaceV2.FollowPreset.cs:46-60`接收偏好/目标，现有`HomeControlSessionTests.cs:320-341`测服务按页隔离；`GpuWorkspaceV2ContractTests.cs`无键盘跟随路径。可加无硬件UI/模拟测试：键盘选模式/槽位后只提交GPU页，且不触碰MUX；不据此声称实机通过。
- FAN-07：页面说明拒绝分支未实窗覆盖（`04-fan.md:62`）；代码只在成功结果后保存槽位/退出跟随（`FanWorkspaceV2.xaml.cs:495-512`），现有合同测试只核对成功判定（`FanWorkspaceV2ContractTests.cs:76`）。可加模拟Rejected/Error路径测试：跟随偏好与槽位不变、无手动提交发布、失败状态可见；当前无证据表明生产代码有缺陷。
- 汇总：确认的软件缺陷 0 项；可直接排队的纯软件测试缺口 2 项（GPU-09、FAN-07），均不替代实机验收。HOME 待项仍是 HOME-01 候选同步/性能、02-07 实机/OS；08/09仅候选安装闭合。SET-03/05、FAN曲线及其他实际效果仍待候选/实机生命周期，无可确证的独立代码任务。未运行客户端、硬件或测试。
