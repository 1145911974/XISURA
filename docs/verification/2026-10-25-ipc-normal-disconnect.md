# 正常 IPC 断线分类修复与正式候选集成

目标active；阶段4 **1/6**，仅LIFE4-03完成。未调整实机参数，未安装/发布。V35用户原包来源已闭合，不重复解包。

## 问题与最小修复

前候选正常生命周期有4条`invalidFrame`。`FrameCodec.ReadExactlyAsync`将任意EOF判为坏帧，连新帧prefix尚未读入任何字节时也拒绝。唯一生产调用者`NamedPipeServiceHost`已静默处理`EndOfStreamException`，并保留原连接清理。

仅新prefix的offset0允许抛`EndOfStreamException`；部分prefix、声明正长度后的空/部分body仍为`InvalidFrame`。无效长度、UTF8、JSON及取消原语义保留。删除此次不再使用的byte[]私有重载。GUI使用独立codec，未修改。

相较上一候选1319输入清单，恰好3文件变化，无缺失：

- `src/Jiaolong.Service/Ipc/FrameCodec.cs`
- `tests/Jiaolong.Service.Tests/FrameCodecTests.cs`
- `tests/Jiaolong.Service.Tests/NamedPipeServiceHostTests.cs`

Luna独立比对输入，Sol复核调用边界与diff，无阻断。原工作树其他改动全部保留。

## 隔离验证

证据根：`C:/Users/Administrator/AppData/Local/Temp/XisuraFrameEof-20261025`。

- RED：2失败、8通过，分别复现空流异常类型错误、正常断线误报警告。
- GREEN：10/10关键方法通过，未新增其他测试方法；复用原碎片/超长帧/遥测连接测试。
- 新覆盖：空流及有效帧后EOF；部分prefix、空/部分body；坏UTF8/JSON；预取消；真实隔离pipe正常断开静默、截断仍报警。
- host logger用例发生在hello前；持久请求循环的断线无独立logger测试。它与hello共享异常处理，codec已覆盖有效帧后EOF。取消仅验证预取消，中途取消继续委托底层stream。
- Service正式构建0警告、0错误。GUI源码/产物未变，复用上轮冻结GUI，没有重复全量构建。

命令留于日志及本轮准备器；实际测试命令：

```powershell
dotnet test tests/Jiaolong.Service.Tests/Jiaolong.Service.Tests.csproj --artifacts-path "$unit/artifacts" --filter 'FullyQualifiedName~FrameCodecTests|FullyQualifiedName~NamedPipeServiceHostTests' --logger 'trx;LogFileName=red.trx' --results-directory "$unit/results" -v minimal
dotnet test tests/Jiaolong.Service.Tests/Jiaolong.Service.Tests.csproj --no-restore --artifacts-path "$unit/artifacts" --filter 'FullyQualifiedName~FrameCodecTests|FullyQualifiedName~NamedPipeServiceHostTests' --logger 'trx;LogFileName=verified.trx' --results-directory "$unit/results" -v minimal
dotnet build src/Jiaolong.Service/Jiaolong.Service.csproj --no-restore --artifacts-path "$unit/artifacts" -v minimal
```

## 真实无参数 GUI 与只读生命周期

运行目录：本轮`artifacts/bin/Jiaolong.Service/debug_win-x64`；GUI复用`XisuraNativeRollbackIntegration-20261025/artifacts/bin/Jiaolong.ControlCenter/debug_win-x64`。

本轮`readonly-current-baseline/latest-gui-admission`：

- GUI39888，Host33780；session `4ddc045c-281d-4607-ac68-2fdc081d38cf`；service `5250fd6f-e104-4101-9ffc-db03214b21f8`。
- 按上轮最新Completed边界核17文件、恢复计划与空归属；AUTO与四Follow关闭、server presets空、exitDefaults空。标准RunAs执行，未让用户额外介入。
- 前检及启动后鲜读保持当前PPT120W、Balanced、CO八核−50、常亮#FF7F00/亮度3/速度1/Logo开、GPU core/memory/127 VF偏移0。Windows明确采现存Balanced方案，频率4700/4700、Boost2/2、停泊100/17。未把历史65W写回。
- 实际主窗口截图`runtime/home-online.png`已由root查看。两次独立IPC连接仅hello/getDeviceState，绑定当前service/session/epoch；不声称模拟GUI断线重连。
- 正常TrayExit、原session Completed、5步Verified/GPU ready，再停Host，exit0；候选进程/pipe0。
- 初/终generation0，fields/pages/batch/windows proof/pending/unresolved及新native/Fan归属空；旧Fan历史保持。恢复步骤无PPT/整机模式项。
- 13控制组×3后续检查 **39/39**通过，含Balanced六索引；GPU全部差异仅observedAtUtc。17保护文件14哈希保持、3会话文件合法推进，前session a843e899归档内容/hash一致；AUTO44原文件哈希保持。
- stdout **0条invalidFrame**，stderr空；仍有 **1条Sensor shutdown deferred**。坏帧仍报警由隔离pipe用例证明，未向正式实机后台注入坏帧。

PowerShell已有空对象hello数组及MaxValue时间序列化限制保留；独立Python审计提取唯一消息、UTC规范化保留7位fraction，以原AUTO文件/快照SHA证明哨兵不变，未改写原证据。

本轮最新权威边界：
`C:/Users/Administrator/AppData/Local/Temp/XisuraFrameEof-20261025/readonly-current-baseline/latest-gui-admission/completed-boundary.json`。
上轮NativeRollbackIntegration边界转历史。未独立采OEM，未追踪所有瞬态固件/OS写入；不由这些观察外推全硬件无写。

## 传感器待修合同

正常ServiceWorker finally调用`HandleLifecycleAsync(false)`，暂停powerLifecycle；后续DI Dispose看到`BackgroundWorkPaused`而延迟Close及CPU依赖释放。当前opened=True/lifecycleUnknown=False/paused=True可由正常停止顺序产生，不证明发生睡眠。

现有`Close_is_deferred_while_paused_and_failed_initialization_is_not_reissued`明确禁止paused时访问驱动。此次不移除门、不恢复运行态、不降级警告，也不称完整sensor teardown通过。后续须单独设计终止清理权限，并保留真实电源暂停/未知驱动状态的拒绝保护。

## 当前阶段全部项

| ID | 状态 | 已证范围与剩余 |
|---|---|---|
| LIFE4-01 | 部分完成 | 当前会话前检通过；Fan/OEM完整捕获及协议仍待 |
| LIFE4-02 | 部分完成 | 本机CO−30绑定退出已有证据；其余恢复目标未闭合 |
| LIFE4-03 | 完成 | 正式候选真实零写启动、session/epoch绑定已过；本轮增量集成通过 |
| LIFE4-04 | 部分完成 | 已验点及立即恢复证据保留；余8跨native槽/未知高级点及跟随待验 |
| LIFE4-05 | 部分完成 | 正常TrayExit及本轮Host exit0；全部跟随停止、Fan/OEM准确恢复和sensor teardown待验 |
| LIFE4-06 | 部分完成 | 本轮重开/旧Completed归档与空归属保护通过；剩余写入点完成后的完整回归待验 |

下一：传感器终止清理合同；native完整隐藏写集合、Fan保存/生效态、STSM逆入口及CMEN/FNQS恢复保证继续保留。未新增整项通过，不重做未受影响的硬件点。

## 保留与清理

保留本轮Service运行目录供后续候选/回退，GUI复用原冻结目录；保留RED/GREEN TRX、构建/运行日志、原始快照/边界、截图、脚本、3份源码和SHA清单。无用测试bin、重复依赖bin及obj按`cleanup.json`检查后清理；具体数量/字节见本轮清单。
