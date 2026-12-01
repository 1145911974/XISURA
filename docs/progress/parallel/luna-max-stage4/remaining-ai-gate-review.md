# 阶段4剩余 AI 安全收口

对照 `REMAINING-ACCEPTANCE.md` 与七页账本；未发现新的已证实纯软件缺陷。只保留以下未闭合证据，不提升为实机通过。

- **FAN-07｜仅缺拒绝分支行为证据，可离线补测。** `FanWorkspaceV2.xaml.cs:495-533` 仅在 `Applied && Error is null` 后保存跟随/槽位；`FanWorkspaceV2ContractTests.cs:71-77` 只检查源码条件。若现有测试设施可注入 Rejected/Error，验证跟随、槽位不变且失败可见；不写风扇。当前无生产缺陷证据。
- **SET-03｜仅缺安全 GUI 证据。** 页面称 explore/classic 首页预览和重开已验，托盘图标仍待（`pages/07-settings.md` SET-03）；`PrototypeWindow.Branding.cs:39-44,67-77` 已连接偏好与托盘图标。候选窗口临时切换两样式、检查托盘图标并还原偏好原值/哈希；不安装、不重验已认可 Logo。
- **SET-05｜仅缺候选客户端独立流程证据。** 已有 fake IPC/离线打包及历史 UI 记录，但页面明确无独立客户端留存/本轮 GUI 验收（`pages/07-settings.md` SET-05）。有安全会话时用惰性诊断样本检查导出、取消清理和原配置不变；当前不启动客户端或服务。
- **已闭合，勿重复派单：** AUTO 启用意图会先求有效 Enabled 再校验（`AdaptiveAutomationBridge.cs:119-129`），错误 DC Turbo 负载及原状态保留已有 `AdaptiveAutomationConfigurationIntentTests.cs:13-35` 覆盖；GPU-09 键盘槽位与仅 GPU 请求已有 `HomeControlSessionGpuFollowTests.cs:11-` 覆盖；灯光随模式正式退出见本队列 15:02 条目。
- **外部/物理或禁测：** 自启提权/登录、风扇 EC 温度响应、真实自动化触发/恢复、物理键盘效果、未知 OEM/FanEC/电压协议及独立自动快照语义仍需外部证据或范围决定；游戏/负载/跑分/轨迹、MUX、睡眠、重启、109 服务保持禁测。见 `stage4-manual-last-list.md` 与 `REMAINING-ACCEPTANCE.md`，不转成 AI 执行项。
