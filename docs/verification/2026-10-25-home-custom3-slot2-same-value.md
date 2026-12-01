# HOME Custom3 槽2同值应用与正常退出（2026-10-25）

## 结果

本轮在真实 GUI 对 `Performance / Custom3 / 槽2` 执行一次 `Use`。在线解析为 Balanced，8 个已知字段为 `Set`，温度/SPL/SPPT 为 `Keep`。UI 返回 `Verified=true`；root 边界审核确认前/后 fresh 控制组一致。目标与fresh selected mode同值，`NoRestorationWriteRequired=true`，因此此点无需制造恢复写入。

自动化配置revision由37到38，3份轮转备份按预期更新；其他10项受保护配置不变。17项边界中7项为本会话合法变化（4个自动化文件轮转及3个journal/current/recovery正常归档变化），10项不变。前轮归档SHA已绑定且旧session/plan保留。root核验 `Verified=true`、30/30比较匹配、session Completed/5Verified、GPU recovery ready、Host exit 0、GUI Gone、候选/进程/pipe均为0；独立current_host审查一致。

隔离软件最终9个不同方法全部通过（9/9）。GUI构建成功，0警告、0错误。真实GUI无启动参数、无acceptance preview启动，执行单次slot Use及正常TrayExit。

## 失败尝试与修复证据

首两次UIA定位均未调用Use：第一次因ProcessId条件类型不是Int32失败；第二次未能唯一定位slot2按钮。两条结果均为`Invoked=false`、`Verified=false`并保留。随后准确定位的单次Use才返回Verified。

竞态RED复现第二次baseline读取期间模式发生变化、结果却错误Applied；测试预期Rejected、实际Applied。最终修复把新鲜模式核验及相关竞态路径纳入9/9。三项源码/测试差异见`source-delta.csv`；设计边界见[同模式免重发设计](../progress/designs/2026-10-25-performance-preset-same-mode.md)。改动限于相同模式的单Performance页：同值native mode不重复提交；fresh证据不满足时保留原路径，ManualMode、多页及其他流程不扩大。

## 证据边界

`slot-execution.json`中`nativeModeOwnerClientSessionId=null`，root结果也标记`NativeModeEffectiveConfirmation=false`。因此不确认native mode有效变化，也不把本次写成模式切换效果。单点支持Custom3槽2同值Use的UI/会话结果与独立设置保持，不外推其余17槽、其他模式/子档或完整H08c恢复。

H08c目前按CPU-22的18槽范围暂记1/18已观察；本点同值，无恢复写需求。其余17槽及完整效果/恢复范围仍待。Fan/OEM准入限制、CO−30退出绑定和全功能验收前不安装/发布限制均保持。阶段4仍为1/6，仅LIFE4-03完成。

## 原始证据

根目录：`C:\Users\Administrator\AppData\Local\Temp\XisuraPerformancePresetSameMode-20261025`。核心记录包括`final-result.json`/`final.log`、`gui-build-result.json`/`gui-build.log`、`race-red.log`、`source-delta.csv`；`latest-gui-admission`中的`first-uia-type-slot-result.json`、`second-uia-label-slot-result.json`、`slot-result.json`、`slot-execution.json`、`fresh-before.json`、`fresh-after.json`、`TrayExit-result.json`、`result.json`、`completed-session.json`、`completed-boundary.json`和`root-verification.json`。
