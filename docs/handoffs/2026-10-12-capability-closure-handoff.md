# XISURA 交接：正式版功能闭合（2026-10-12）

## 用户验收标准

用户明确更正：**正式版应是所有功能都可使用**；所有已承诺及界面呈现的功能至少应在本机可用、可验证。先前称 1.0.109「全部完成」不准确。后续不得把安装/发布、`Applied`、按钮颜色、同一接口读回或单测通过等同于硬件功能验收；未知协议不得强行开放。按已安装的 `andrej-karpathy-skills:karpathy-guidelines` 与仓库 token-diet 约束做最小改动和针对性验证。

## 当前基线

- 本机 MRID6-23、Ryzen 7 7745HX、RTX 4070 Laptop、V39 BIOS；7940HX/4060/V38 仅做能力探测兼容，未实测。
- 本机已安装 **1.0.109.0** 客户端/服务，服务 Running、客户端运行；GitHub 公开正式版 [v1.0.109](https://github.com/1145911974/XISURA/releases/tag/v1.0.109)，tag/源码锁提交 `2a45b3730cf33098ed9df964dc7a8c53eec68c46`，含 MSI、source-lock、SHA256SUMS。不要把新改动说成已安装/发布。
- 干净工作树 `C:\Users\Administrator\Documents\ChatGPT\蛟龙\.worktrees\release108`，分支 `codex/read-only-field-clarity-110`，代码提交 `ed893d1`：CPU 数值编辑器改为按单字段可写性和 OEM 安全条件启用，并显示只读原因；**源码修正未打包/安装/发布**。该轮先红后绿，ControlCenter.Tests 466 项与 UiTests 12 项通过；测试产物已 `dotnet clean`。
- 原开发工作树 `C:\Users\Administrator\Documents\ChatGPT\蛟龙\.worktrees\approved-home-reconstruction` 有大量既有未提交改动和实机证据，勿整体清理或覆盖。

## 本机实时能力与证据

- 服务总体 `Ready`、接 AC。**只读/不可用字段**：CPU `temperatureLimitC`、`splWatts`、`spptWatts`（`oemModeSideEffectUnknown`）；`advancedCpuTuning`（`advancedProtocolUnsupported`）；GPU `coreFrequencyLimitMhz`（仅 NVIDIA-SMI 范围，无当前上限独立读回）。GPU 功率/电压写入当前未暴露。上述字段不能靠去掉 UI 禁用或篡改 manifest 宣称可用。
- **可写字段**包括 Windows AC/DC 频率、Boost、Windows 电源计划/核心停放、全核 CO 与 PBO scalar、GPU 核心/显存偏移与 127 点 V/F 曲线、EC 风扇策略/固定 RPM/自动上限/曲线、灯效。风扇字段为提交型而非实际 RPM 读回，固定 RPM 只在固定策略可调，自动上限只在自动策略并开启开关后可调。18 个性能预设已迁移为 control-v3，默认全核 CO=-30。
- D0：软件模式往返读到办公/游戏/狂飙 WMI 字节 `02/00/01` 与 OEM SPL/SPPT `45/55、60/120、82/120W`；用户实体 Fn 的 330 次只读采样独立捕获办公→游戏→狂飙→办公同样序列，期间无 XISURA 命令。证明本机映射与接口能观察 Fn，**仍不证明任意 OEM 限值写入、GPU 限值或持续性能**。详见 `C:\Users\Administrator\Documents\ChatGPT\蛟龙\.worktrees\approved-home-reconstruction\docs\verification\2026-10-12-stable109\README.md` 及原始 JSON。
- 109 正式包 10 组 754 项测试和模式往返通过；短 CPU 负载办公/游戏均值 46.6/49.0W，狂飙首样 95.4°C 后安全停止。用户暂缓游戏实测；曾因主动睡眠测试无法唤醒，**不得自行再次运行睡眠测试**。V38/4060 未实测。

## 接续任务（按此顺序）

1. 建立本机各页**可见控制项→字段能力→禁用原因→实际读回/恢复证据**清单；重点查服务粗粒度 `cpuTuning:smu`、`gpuFrequencyLimit` 显示 Available 而字段不可写的矛盾，以及其余 UI 是否存在「可编辑但提交被拒」或「有可靠能力却误禁用」。先复现，最小修复。
2. 对 CPU 任意温限/SPL/SPPT、高级 SMU、GPU 绝对锁频、功率/电压分别寻找**本机安全写入协议、独立读回、模式副作用及失败恢复**；没有证据就保持禁用。若确实无法实现，先向用户说明并重新界定正式版范围，不能自行删改承诺或继续宣称全功能。优先解决用户真正需要的调节，不添加形式上的开关。
3. 按原 `C:\Users\Administrator\Documents\ChatGPT\蛟龙\.worktrees\approved-home-reconstruction\docs\reviews\2026-10-08-user-diagnostics-7940hx-4060.md` 的 D0–D7 与原 A/B/C、G1–G10 对照实际本机验收；109 有源码修复但不能推断每项实机闭合。候选版在副屏测试（副屏未连接才主屏），正式安装后默认主屏。只有达到用户的新正式版标准后再构建、安装、发布下一版；不得宣称 109 已满足全功能。

新对话先读本文件、109 实机 README、上述 D0–D7 报告与 `ed893d1` diff，按需读目标代码；不要重读全仓或重做已验证的 Fn 对照。
