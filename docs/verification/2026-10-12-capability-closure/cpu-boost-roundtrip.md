# 本机 CPU Boost 往返

2026-10-13 19:20 北京时间，MRID6-23 / V39，已安装 1.0.109 服务；候选版未安装。[试验脚本](../../../tools/Test-WindowsCpuBoostRoundTrip.ps1) 经服务提交 `setCpuTuning(boostEnabled)`，使用 Windows `powercfg /qh` 独立核对 AC/DC 模式。[原始往返报告](cpu-boost-roundtrip.json) SHA-256 `5F9C9E37BA738F495C4E6C1B4924D5AF8599B668CA723E0C76F878250C374273`；[事后只读报告](cpu-boost-postflight.json) SHA-256 `B9318CDDBE536DC73111F82C1B019035CEE8E18CB50CE4159D091F8206D0FC8C`。

预检确认 Balanced 计划、AC 供电、CPU <75°C、自适应关闭、客户端未运行，Boost AC/DC 均为模式 `2/2`，服务与 Windows 一致，Boost 无既有手动归属。短暂关闭后服务回 `applied`，Windows 独立读回 `0/0`；随即开启并读回原 `2/2`，服务读数也恢复。AC/DC 最大频率始终 `3200/3200 MHz`，核心停泊始终 `100/17%`，偏好 SHA-256 保持 `32508DE8584E3E94428CEEEE5FBEEEBA872FB795A5C5EE03250FE48AA7027A06`。本次证明设置模式及撤销链路，未施加受控 CPU 负载，不能据此断言实际加速幅度、温噪或长期稳定性。

109 事后仍留下 `performance.isBoostEnabled` 的 `manualLive` 归属，布尔基线与最后写入均为 `true`，详细 AC/DC 模式均为 `2/2`。候选服务已改为仅在读回确认且**原始 AC/DC 模式索引均精确恢复**时清除归属；若原始模式例如 `2/5` 而重新开启只得到 `2/2`，保留归属以便后续精确恢复。候选回归通过，安装版及最终版实机复验仍待。当前交流最大频率较早前 `4700 MHz` 记录已是 `3200 MHz`，来源未知，本轮未改动。
