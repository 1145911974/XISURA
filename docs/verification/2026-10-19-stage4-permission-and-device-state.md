# 阶段4权限与用户显卡变更

2026-10-19 19:16。已完成只读权限定位，无调参/显示切换/驱动安装或服务启动。

原因：普通工具进程管理员token=false；直接Get-CimInstance root/WMI MICommonInterface返回拒绝访问。PawnIO已经Running，不是未安装。源代码WindowsMiReadTransport将访问异常返回未知，故此前普通进程模式/CO缺读不能判定功能故障。

执行了具体可审阅的一次性管理员只读采集：Capture-Elevated-ReadOnly.ps1固定C: TEMP/TMP，先校验全部探针程序集哈希、十配置和原GPU日志，再调用现有--capture-baseline。未调用IPC/Begin/Execute/恢复，不注册/启动驱动、不启动109。Windows UAC后进程4064结束，elevated-result.json退出码0、配置变动0、原GPU日志未变。

19:11:37新鲜读数：Balanced（游戏）、8核CO逐核均−50、PBO1、常亮#4CFF00/亮度3/速度1/Logo开、固件强冷true。普通19:04快照仅作为原时点记录；不能据此替换当前模式/灯光或恢复目标。

本次管理员读取GPU identity=未知，NVAPI状态gpuVfDeviceNotVerified，当前WMI显卡枚举只剩AMD核显和虚拟显示，19:04仍有RTX4070/127点VF。设备键因此与早先不同。用户已明确回复“我手动更改过显卡或驱动”；该差异按用户外部操作处理，不自动修驱动、不切MUX/显示，不将两个设备状态快照拼为一个完整基线。普通进程读不到与显卡外变是两件事。

device-exit-defaults-proposed.json为早先独显可见时设备键的候选，未写入用户配置、未激活；在身份与当前完整基线不一致时不得启用。当前CO仍−50；没有写成−30。GPU后续须在用户选定并稳定可读状态下重新捕获；不要求用户现在切换。

风扇依赖另一缺口：当前工具目录Drivers/Blding缺DLL/sys，JiaoLongDriver64未注册；既有WinRing0_1_2_0正在运行、路径为用户F:既有工具。仅阅读安装脚本确认其会复制到Program Files及注册驱动，**没有执行**。后续候选只能先审阅/准备依赖清单，不绕过“不安装”边界注册新驱动，也不因为驱动名相似替换正在使用的驱动。

证据目录C:/Users/Administrator/AppData/Local/Temp/XisuraStage4-20261019-1902：baseline-elevated.json、permission-diagnosis.json、elevated-capture-inputs.csv、Capture-Elevated-ReadOnly.ps1、elevated-process.json、elevated-result.json、elevated-capture.log、current-device-state.json。保留当前权限/外变证据，不重建、无额外测试矩阵。下一步准备正式候选host与依赖清单及受当前读取限制的验收顺序；完整实机生命周期仍未通过。
