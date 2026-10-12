# 已安装服务空闲热态遥测基线（2026-10-13）

使用 `tools/Measure-IdleThermalTelemetry.ps1` 对本机已安装 1.0.109 服务连续只读采样 6 次、间隔 5 秒。每次通过 IPC `getDeviceState` 获取新于 3 秒的遥测，确认 AC 供电、`balanced` 模式、自适应关闭、服务 PID 不变、`007FirstLight.exe` 未运行且系统 CPU ≤20%。OpenHardwareMonitor WMI 命名空间在本机不可用；以下数值均来自 XISURA 服务遥测，不是独立传感器读回。

| 指标 | 范围 | 平均 |
|---|---:|---:|
| CPU 温度 | 59–64°C | 60°C |
| GPU 温度 | 50°C | 50°C |
| CPU 风扇 | 2671–2681 RPM | 2675.3 RPM |
| GPU 风扇 | 2665–2691 RPM | 2681.3 RPM |
| 系统 CPU | 1–7% | 4.3% |

复测：`& .\tools\Measure-IdleThermalTelemetry.ps1`，输出 JSON，不写文件或硬件。风扇 RPM 不能代替声压/主观噪声；此短窗口不能证明温度稳定性或性能改善。候选版须在相同供电、模式、自动策略、室温与空闲门槛下测量，再做前后对照；独立传感器、噪声和受控负载证据仍待补充，游戏测试继续暂缓。
