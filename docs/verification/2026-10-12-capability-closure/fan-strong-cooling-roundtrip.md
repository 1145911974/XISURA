# 本机强冷往返

2026-10-13 20:08–20:09 北京时间，MRID6-23 / V39，已安装 **1.0.109** 服务 PID 5940，候选版未安装。经 [Verify-WinRingFan-Ipc.ps1](../../../tools/Verify-WinRingFan-Ipc.ps1) 从强冷关闭、无活动风扇方案的基线，短暂提交 `SetStrongCooling(true)`，15 秒采样后提交 `ReleaseFanControl`。原始[试验报告](fan-strong-cooling-roundtrip.json) SHA-256 `E781DC39F1E9E5964F590D65F59219EE4B3D0961EB562EEE802DED33EDB50928`。

试前 AC 供电、CPU/GPU `59/51°C`、双扇 `2218/2232 RPM`，第三方风扇任务和进程未运行。提交后服务的强冷状态读回为 True，EC 两目标字节为 `68/68`；独立转速计峰值 `5259/5195 RPM`，采样最高 CPU/GPU 温度 `59/52°C`。释放后 EC 控制位和两目标清零、初始化位恢复、强冷状态 False，双扇在 20 秒内回到 `2691/2681 RPM`（各距试前 <500 RPM）；再一次只读预检为强冷关闭、无活动方案、双扇约 `2220 RPM`。模式保持 Balanced，原厂配置 SHA-256 `74170798194F7B659CE3E2A876D5AAF568315F7610C2FB1C9A39B1503444ABC9`、应用偏好 SHA-256 `32508DE8584E3E94428CEEEE5FBEEEBA872FB795A5C5EE03250FE48AA7027A06` 均未变，服务仍运行。

109 的**释放即时回包**仍保留 6 项 `fan.*` 手动归属，包括 `fan.strongCooling`，与实测关闭状态不一致。候选服务已改为仅在成功释放、EC 新鲜读数确认目标与控制位清零、且强冷状态明确为 False 时清除强冷归属；缺失/过期 EC 读数或强冷仍开启时保留归属。该修复仅有回归测试，尚未安装实机复验。此前强冷从 True 变为 False 的来源依然未知；本次往返不能解释历史变化，也不证明 UI 开关、持续温噪或长期稳定性。
