# 同机型实现优先版本 Implementation Plan

**Goal:** 将79项按各自语义逐项接通，尽快形成正式可调版本，再完成本机兼容和实效验证。

**Architecture:** 现有GUI、IPC、服务、PawnIO和控制日志为主线；逐项引用固定版本成熟项目，移植完整控制事务并区分已接入、待验、已实效。已有可靠功能与恢复证据保持。

**Tech Stack:** C#/.NET 10、WinUI 3、PawnIO、NVAPI/NVML、WMI、MSTest。

## Global Constraints

遵守`docs/progress/REUSE-FIRST-GOAL.md`的即时恢复、禁测、副屏、输入法、许可、D盘和交付边界。工作树有大量既有改动；单独审查目标文件，不reset/clean。

## 1. 固定清单与来源

- [ ] 从`docs/progress/FEATURE-COMPLETION-LEDGER.csv`导出79个固定ID；逐项检查GUI、命令、服务和硬件实现，记录可调、未接入或待确认，以及证据来源和兼容状态。
- [ ] 对风扇、CPU、GPU三类对照已知固定提交与本地参考，记录接口语义、设备/BIOS、许可、读回、交还及可复用的完整事务；明确哪些尚未有实现。
- [ ] 统计真实线路核对结果；原实效完成率与新可调覆盖率分开。

## 2. 风扇及联动

- [ ] 对比`src/Jiaolong.Service/Home/BldingFanEcTransport.cs`、`WindowsHomeHardwareProvider.Fan.cs`及同机型参考；在现有PawnIO通路中实现可证明与参考一致的目标写入、交还和错误传播，保留用户数据/恢复记录。
- [ ] 接通固定、曲线、双通道、自动最大及预设/跟随；用隔离测试覆盖目标、失败、退出与固件交还。实际设备效果及缺独立恢复字段另标待验，不做EC盲写。

## 3. CPU与GPU

- [ ] 在`WindowsHomeHardwareProvider.CpuAdvancedLimits.cs`、`RyzenSmuAdvancedLimits.cs`及相应GUI/命令中对照成熟同机型实现，逐字段接通真实setter、单位及错误反馈；独立getter未知时显示未知，准确恢复测试不造默认值。
- [ ] 在`WindowsHomeHardwareProvider.GpuClock.cs`、`GpuVf.cs`及对应GUI中接通参考项目实际支持的频率上限、曲线和电压控制；核对驱动返回及来源实现，缺任意电压实现继续寻找，不以空函数补齐。
- [ ] 每类运行对应隔离软件回归；不同显卡/BIOS的兼容状态如实记录，不把其他机器经验当本机实测。

## 4. 预设、自动化和交付

- [ ] 复核主页、预设、自动化直接/间接调用同一实现及失败反馈；全退出停止动态跟随。
- [ ] 冻结目标版本，执行必要软件回归；副屏可用且试前归属清楚后完成启动、操作、托盘、退出与重开；受禁测限制的场景保留待验。
- [ ] 生成Release GUI/Service、安装包、版本/SHA和功能矩阵；正式可用后安装本机、上传GitHub并核对实际产物。
- [ ] 后续按真实使用与设备证据补兼容、读回和准确恢复，逐项更新79项已核验状态。
