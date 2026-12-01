# 七页收尾准备清单

70个稳定ID已从原账本逐项提取，CSV保留原验收范围、待项及来源。不是70个软件缺陷，也不是70项已重新验收。Luna两次transport断流后由主线程接手落盘；未交付的深度源码核对不算完成。

| 页面 | ID数 |
|---|---|
| 01-home.md | 9 |
| 02-cpu.md | 22 |
| 03-gpu.md | 9 |
| 04-fan.md | 7 |
| 05-lighting.md | 6 |
| 06-automation.md | 12 |
| 07-settings.md | 5 |


当前仅阶段4准备进行中。20:31新鲜采集GPU已重新可读、VF127点全零；风扇EC仍未知，共享实机退出恢复仍待。未知OEM/历史多父/自动化未决正向恢复保留产品缺口。禁负载/跑分/轨迹、MUX/显示、睡眠/重启，不安排这些实机操作。

可独立分派的软件切片（先查重，不能据此宣称对应功能达标）：

| ID | 文件/动作 | 验收边界 |
|---|---|---|
| GPU-09 | GpuWorkspaceV2.FollowPreset.cs：模式/键盘、过期修订、拒绝结果链路 | 仅本页GPU目标；实机另验 |
| FAN-03 | FanCurveMath.cs：核对已有插值/边界覆盖，确有缺口才补 | 纯算法，不证明温噪/实际风扇 |
| FAN-07 | FanWorkspaceV2.FollowPreset.cs：拒绝/强冷/偏好保持 | 不假报应用；隔离与实机分开 |
| AUTO-10/11/12 | AdaptiveFilteredSession.cs：候选重置及持续/空闲边界 | 先核对已有测试，不代替正向恢复 |
| SET-03 | LogoStyle.cs→Branding.cs→TrayIconService.cs事件传播 | 已源审阅链路接通；真实tray效果待 |
| SET-05 | DiagnosticExportRetentionTests.cs | 新2＋旧1方法通过；仅真实临时文件，不是UI验收 |

启动安全2方法及只读预检脚本已由主线程集成验证。SET-05软件准备已轮转完成。具体安全/预检/诊断证据见同目录报告及当前执行位置。

估时仍是条件粗估2–4工作日，不含外部条件/用户等待；未按ID数量虚构百分比或每项工时。
