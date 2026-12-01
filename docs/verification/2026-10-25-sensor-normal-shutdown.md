# 正常停止的传感器清理合同与候选验证

目标active；当前阶段4 **1/6**，仅LIFE4-03完成。完成正常stop的sensor清理缺陷，不新增整项验收通过；无实机调参、睡眠测试、安装或发布。

## 原因与修复

上一候选`ServiceWorker`正常停止复用`HandleLifecycleAsync(false)`，暂停powerLifecycle；DI随后Dispose因paused而延迟关闭。原暂停保护正确，问题在正常停止缺少专用清理权限。

- 新`HandleShutdownAsync`只供正常停止，电源通知继续走原生命周期路径。先注销并等待通知消费者，再暂停、排空硬件门；传感器最终在DI Dispose的sensorGate内关闭。
- Windows provider捕获生命周期引用/版本及legacy暂停代次。只有精确未暂停状态的单次CAS成功，才授予该版本的传感器清理权限；CAS失败不重试，原已暂停/未知状态不能获权。
- 权限仅用于`allowDisposed`的sensor关闭/依赖释放。普通读取、命令和后台任务继续暂停，不调用Resume，也不借恢复读取范围放宽驱动访问。
- 每次不透明Close前后、各CPU transport Dispose之间、package-power transport Dispose前后复核。生命周期替换、任何版本变化或legacy暂停往返都撤权；失效后不能回退普通未暂停清理。
- Close成功先记录opened=false，再复核；Close失败记录unknown，不重派。依赖清理区分started/completed；真正完成后记录`Sensor shutdown completed; opened=False, dependencyCleanupCompleted=True`，重复Dispose不再次关闭。
- `AdaptiveAutomationHardwareProvider`与`ReadOnlyHomeHardwareProvider`均转发新合同；其他provider默认无授权，保持原暂停路径。

已知边界：重复调用`HandleShutdownAsync`会撤销首份权限并保守延迟清理；当前worker只调用一次。不透明Close和单个transport内部多个句柄释放不可在调用中原子撤销；本修复验证其调用前后及transport之间的权限。未声称处理全部进程内/驱动内部竞态。

相较上一EOF候选1319输入清单，恰好8文件变化、无缺失：

- `src/Jiaolong.Service/ServiceWorker.cs`
- `src/Jiaolong.Service/Home/{HomeServiceRuntime,PowerLifecycleState,AdaptiveAutomationBridge,ReadOnlyHomeHardwareProvider,WindowsHomeHardwareProvider,WindowsHomeHardwareProvider.SensorLifecycle}.cs`
- `tests/Jiaolong.Service.Tests/SensorLifecycleTests.cs`

Luna复核输入/运行清单；Sol复核代码调用边界、并发保护与真实原始证据，无阻断。保留全部已有dirty/untracked，无提交/推送。

## 隔离验证与构建

证据根：`C:/Users/Administrator/AppData/Local/Temp/XisuraSensorShutdown-20261025`。

最初假委托参数数量错误导致编译失败，修正后再取得有效RED；未将编译失败当复现。测试前加入的`HandleShutdownAsync`占位只委托旧行为，未修复清理。

- RED：2失败、8通过，正常关闭及中断关闭都因实际Close次数0失败。
- GREEN：**10/10方法**通过。8个SensorLifecycle方法及2个既有runtime暂停/过期恢复方法；无额外扩展测试矩阵。
- 新覆盖：正常stop只关闭一次且三份CPU依赖disposed、普通读仍禁；已暂停/unknown不授权；失效CAS不改状态；power暂停/往返、legacy往返、生命周期替换撤权；Close失败/中途变化记录结果、不重派、不继续依赖清理。
- 复用既有排队采样、采样中断、恢复读取、失败初始化与未知Close保护。真实睡眠未测试。
- Service正式构建 **0警告、0错误**；GUI无源码变化，复用原冻结GUI，不重复构建/复制。

本轮命令（`$unit`为上述证据根）：

```powershell
$filter='FullyQualifiedName~SensorLifecycleTests|FullyQualifiedName~Suspend_callback_pauses_readers_and_background_work_before_consumer_runs|FullyQualifiedName~Earlier_resume_completion_cannot_unpause_a_newer_suspend'
dotnet test tests/Jiaolong.Service.Tests/Jiaolong.Service.Tests.csproj --no-restore --artifacts-path "$unit/artifacts" --filter $filter --logger 'trx;LogFileName=red.trx' --results-directory "$unit/results" -v minimal
dotnet test tests/Jiaolong.Service.Tests/Jiaolong.Service.Tests.csproj --no-restore --artifacts-path "$unit/artifacts" --filter $filter --logger 'trx;LogFileName=verified.trx' --results-directory "$unit/results" -v minimal
dotnet build src/Jiaolong.Service/Jiaolong.Service.csproj --no-restore --artifacts-path "$unit/artifacts" -v minimal
```

## 正式后台与真实GUI

运行目录：本轮`artifacts/bin/Jiaolong.Service/debug_win-x64`；GUI继续复用`XisuraNativeRollbackIntegration-20261025/artifacts/bin/Jiaolong.ControlCenter/debug_win-x64`。

本轮`readonly-current-baseline/latest-gui-admission`：

- GUI37196、Host14324；session `a9a26a25-6fb2-4258-a6f0-96e87e689bc5`；service `1eec4c0d-0424-46f3-92e2-399ff1d85524`；epoch `639285225936994719`。
- 上轮EOF最新Completed边界17文件、恢复计划及空归属通过前检；AUTO及四Follow关闭、server presets空、exitDefaults空。标准RunAs执行，未让用户介入。
- 真实无参数主窗口已由root查看截图`runtime/home-online.png`；两次独立IPC仅hello/getDeviceState，绑定当前service/session/epoch。不是GUI断线重连模拟。
- 正常TrayExit、原session Completed、5步Verified/GPU ready后才停止Host；Host exit0，候选进程/pipe0。
- 日志 **0 warning/failure、0 invalidFrame、0 deferred、1 completed sensor清理**；stderr空。精确完成消息见上，不仅依赖告警缺失判断。
- 13控制组×3后续比较 **39/39**通过，含明确第四参数采集的现存Balanced方案六索引。鲜读当前PPT120W保持，不回写旧65W；Balanced、CO八核−50、常亮#FF7F00/亮度3/速度1/Logo开、GPU core/memory/127 VF偏移0保持；Windows频率4700/4700、Boost2/2、停泊100/17保持。GPU全部差异仅observedAtUtc。
- 初/终generation0；fields/pages/batch/windows proof/pending/unresolved及新native/Fan归属空，旧Fan历史保持。17边界14哈希保持/3会话文件合法推进；旧session 4ddc045c归档内容/hash一致；AUTO44原文件哈希保持。恢复计划无PPT/整机模式步骤。
- 1319源码输入、967运行产物（72新Service+895原GUI）、6本轮脚本与72外部依赖均核哈希。GUI895条路径/hash/size与前候选完全一致。

独立Python原始证据审计通过；既有PowerShell空对象hello数组、MaxValue时间序列化限制仍存在，使用唯一消息提取、UTC七位fraction规范化及原AUTO快照SHA核验，未重写原证据。未采OEM，未跟踪所有瞬态固件/OS写入；清理成功不代替数值/完整实机生命周期验收。

最新权威边界：
`C:/Users/Administrator/AppData/Local/Temp/XisuraSensorShutdown-20261025/readonly-current-baseline/latest-gui-admission/completed-boundary.json`。
上轮EOF边界转历史，原件保留。

## 当前阶段全部项

| ID | 状态 | 已证范围与剩余 |
|---|---|---|
| LIFE4-01 | 部分完成 | 本轮当前会话前检通过；Fan/OEM完整捕获与协议待闭合 |
| LIFE4-02 | 部分完成 | 本机CO−30退出绑定已有证据；其他退出目标仍待 |
| LIFE4-03 | 完成 | 正式候选零显式控制写启动/session绑定；本轮增量真实集成通过 |
| LIFE4-04 | 部分完成 | 已验点与立即恢复证据保留；余8跨native槽/未知高级点及跟随待验 |
| LIFE4-05 | 部分完成 | 正常TrayExit/Host退出与sensor清理通过；全部跟随停止及Fan/OEM准确恢复待验 |
| LIFE4-06 | 部分完成 | 本轮重开/旧Completed归档及空归属保护通过；剩余写入点完成后的完整回归待验 |

下一接回native/Fan/OEM准确恢复合同：native完整隐藏写集合、Fan保存/生效态、STSM准确逆入口及CMEN/FNQS恢复保证，余8跨native槽。无新依据不重做同源静态窗口/已过硬件点；实体效果与最终总验收仍保留。

## 保留与清理

保留本轮正式Service及原冻结GUI供续验/回退；保留RED/GREEN TRX、编译失败记录、构建/运行日志、原始边界/截图、脚本、8份源码及SHA清单。无用测试/重复bin与obj按`cleanup.json`核定后清理；不删除旧候选或用户文件。
