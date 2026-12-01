# 主页办公模式→正常退出：真实回包与新鲜读取修复后通过

阶段4仍**1/6**，仅LIFE4-03整项完成；H08c仍10/18流程观察。本轮主模式单点不是Office:1预设槽，不增加槽计数。

## 修复及隔离验证

- 接受真实后台的`InterfaceAcknowledged`，要求RequestedMode/ParsedMode均匹配目标；不将接口确认冒充性能效果已验证。
- 显式`ReadControlBaselineAsync(includeCpuAdvanced:true)`在provider锁内、生命周期检查后失效SMU缓存。普通controls、telemetry及非高级baseline继续原缓存行为。
- 原4个入场测试改用生产回包、不填VerifiedPerformanceMode，包含错误/缺失ack及外部漂移；新增2个缓存测试经真实provider→真实SMU缓存/PawnIO代码→假设备接口，确认高级读120→55→50共3次，普通读仍1次。未访问实际设备。
- RED 3失败/3通过；修后6/6。主对话独立验证10/10，含Windows外部漂移及模式/GPU原会话续跑保护，0失败/跳过。
- 1322输入；相对上一修正版4修改、1新增。967输出，原GUI零改动；7个本项目程序集DLL/PDB重建差额及程序集身份已复核。未重编GUI。

## 本机模式生命周期

原session`a9fb515b-b19c-4368-973d-11ff9545a9d4`，epoch`639285351051781791`。用户仅点主页办公按钮；只读检查程序随后核对状态，确认正确才调用原GUI真实托盘退出。没有直接模式恢复兜底或改写恢复计划。

| 已验证字段 | 启动前 | 办公后真实PM读回/记录 | 正常退出后独立读回 |
|---|---:|---:|---:|
| 原生模式 | Balanced | Quiet | Balanced |
| PPT | 120W | 55W | 120W |
| TDC | 108000mA | 80000mA | 108000mA |
| EDC | 160001mA | 120000mA | 160001mA |
| CO | 八核−50 | 八核−50保持 | 八核−50 |
| 灯光 | #FF7F00、亮度3 | 保持 | 保持 |

- mode owner与三个性能字段均归属本session；baseline保持试前值、lastWritten与独立getter读回一致。其他控制状态保持，切换后13组比较全部一致。
- 真托盘退出无错误，恢复operation`b207bd0a-fe8f-4136-b5a6-96c4c1bc08c3`，同session Completed、17/17 Verified、GPU ready、unresolved/ownership清空。
- GUI退出、后台正常退出HostExit0；最终独立getter13组与启动前全部一致，包含明确捕获的Windows平衡方案六索引及GPU127节点偏移。基础频率自然变化另记，不冒称整个GPU快照字节一致。
- 当前点证明本次模式请求及已知限值变化/恢复；不扩展为所有模式、隐藏固件字节、负载性能效果或全部功能通过。两次旧失败仍保留失败，不能翻案。

证据根：`C:/Users/Administrator/AppData/Local/Temp/XisuraModeAckFreshness-20261025/candidate-admission/latest-gui-admission/`；模式检查目录`mode-checkpoint-20261025-222746701/`。完成边界`completed-boundary.json`固定原17文件。

## 接续

相同Service/GUI产物只读重开已完成：session`ae41c603-fdd5-4792-8998-6b9fe60f1a3a`，启动generation0、fields/unresolved空、batch/pending/owner为null；在线绑定与13组原值比较通过。主页实际截图已复核。再次真托盘退出Completed、5/5 Verified、GPU ready、HostExit0，独立13组全部保持，候选进程0。新完成边界及主对话检查为`reopen-admission/latest-gui-admission/{completed-boundary,root-verification}.json`。

下一按原计划Office:1单槽继续，用户执行性能写入；每点独立捕获并立即准确恢复。不安装、不发布；生成缓存上轮清理被拒，未重试。
