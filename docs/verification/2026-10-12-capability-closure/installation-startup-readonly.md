# 安装与自启只读基线

2026-10-13 00:47–00:49 北京时间，本机注册的 XISURA 产品为 **1.0.109.0**（2026-10-12 安装）。`JiaolongControlService` 为 LocalSystem、自动启动、Running，路径指向 `C:\Program Files\Jiaolong Control Center\Jiaolong.Service.exe`。`sc.exe qfailure` 读回 24 小时重置周期及 1 秒、5 秒、30 秒三次重启计划，与候选源码恢复计划一致；未停止、重启或改配置。

客户端自启源码使用当前用户 SID 命名的计划任务，或兼容旧版 HKCU Run 项。本机没有匹配的 XISURA 计划任务，也没有 `JiaolongControlCenter` Run 项，当前相当于**自启关闭**；这是现有用户设置，不视为安装失败。安装目录存在客户端和服务程序、WinRing 驱动文件及 `vcruntime140.dll`；仅按安装目录查找，不能据此判断其他外部驱动或系统运行库缺失。安装目录中先前用户/厂商文件未更改。

此记录只证明当前 109 注册状态与恢复配置；首次安装、自启开关的真实创建/移除、登录启动、服务故障重启、升级/修复/回滚及候选版重连仍未验收。未运行睡眠、断电或服务故障注入。
