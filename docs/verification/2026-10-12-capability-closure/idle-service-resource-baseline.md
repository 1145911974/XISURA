# 已安装服务空闲资源基线（2026-10-13）

本机 `JiaolongControlService` 运行 `C:\Program Files\Jiaolong Control Center\Jiaolong.Service.exe`，文件版本 `1.0.109.0`，SHA-256 `290FC19640C65E2CFB9A8AFC4A6449851DDF1D5EE0BD00C316DAFE8D9F56D512`。用 `tools/Measure-IdleServiceResources.ps1` 只读采样 6 次、间隔 5 秒；每次确认游戏进程未运行、服务 PID 未变、系统 CPU ≤20%。一轮系统 CPU 曾达 40% 的采样已剔除，以下来自随后满足门槛的一轮。

| 指标 | 6 次读数范围 |
|---|---:|
| 服务 `% Processor Time`（单核百分比计数器） | 0%（计数器精度内） |
| 工作集 | 66.3 MiB |
| 私有字节 | 75.3 MiB |
| 句柄 | 678 |
| 线程 | 16 |
| 系统 CPU 平均负载 | 0–10% |

复测：`& .\tools\Measure-IdleServiceResources.ps1`。脚本直接输出 JSON，不创建临时文件；游戏进程出现、服务重启或系统 CPU 超过 20% 即拒绝。本记录仅是 1.0.109 的约 30 秒后台基线，不证明长时稳定、功耗、温度、噪声或候选版优化。候选版须在同等供电、模式、自动策略和采样门槛下对照；温度、风扇噪声及响应时间另用独立证据核对。
