# 第3阶段：会话电源连续性证据

新增只读睡眠/唤醒计数采集，接入生产Begin和旧会话检查；跨服务恢复执行及客户端交接仍未完成，第3阶段保持进行中。

- `WindowsPowerContinuityProbe`仅以空输入查询PowrProf LastWakeTime=14、LastSleepTime=15；按wake/sleep重复两组，成功状态、两组一致、wake≥sleep才返回。失败、缺DLL、读中取消均不产生可用证据。依据：[微软CallNtPowerInformation文档](https://learn.microsoft.com/en-us/windows/win32/api/powerbase/nf-powerbase-callntpowerinformation)。
- capture保存可选PowerContinuity，首次基线前后比较；重试不得替换原证据。生产Program同时注入原启动时间与新计数查询；旧组件未注入可继续使用原同服务路径，不因此取得跨服务恢复权限。
- 新服务检查要求原计数非空且两次当前查询均匹配；缺证据/改变保留原记录。只有这些检查通过仍返回LiveStateVerificationRequired，不恢复、不改epoch、不替换日志；旧未决仍单独保留。
- legacy快照仍能读，但不能凭缺失计数取得跨服务接手权限。SameCapture冻结新属性；存储拒绝wake<sleep。成功查询的0/0不被猜成未知或默认值；它只表示接口此次读数，不能单独证明硬件没有经历电源变化。

## 验证

5项新增方法：冻结/重试及坏快照保留；缺失/无效/采集中变化不保存；服务重启缺失/变化/不稳定/legacy拒绝；原生查询级别/失败/取消；本机实际只读查询。另5项回归旧会话发现、原记录损坏变化、启动变化、读取期间原日志变化、原GPU未决保留。最终10/10、相关项目编译及diff检查通过。

```powershell
$env:TEMP='C:\Users\Administrator\AppData\Local\Temp'; $env:TMP=$env:TEMP
dotnet test tests/Jiaolong.Service.Tests/Jiaolong.Service.Tests.csproj --no-restore --filter 'FullyQualifiedName~Power_continuity_' --logger 'console;verbosity=normal'
dotnet test tests/Jiaolong.Service.Tests/Jiaolong.Service.Tests.csproj --no-build --no-restore --filter 'FullyQualifiedName~Power_continuity_|FullyQualifiedName~Restarted_worker_discovers_original_exited_session|FullyQualifiedName~Restarted_worker_preserves_missing_corrupt|FullyQualifiedName~Restarted_worker_rejects_missing_changed_or_unstable_boot|FullyQualifiedName~Restarted_worker_detects_original_journal_changed|FullyQualifiedName~Restarted_worker_retains_unresolved_gpu' --logger 'console;verbosity=detailed'
```

本机两次结果一致：LastWakeTime=0、LastSleepTime=0。仅查询，没有睡眠/唤醒/重启或电源策略操作；模拟计数变化不替代实机电源转换测试。证据仅证明本机能成功读取该接口；快速启动/平台电源特性与实际硬件变化仍不能由0/0单独判定。后续恢复仍须原启动/身份/日志及新鲜字段CAS，不因本项通过自动开放。

C:临时证据 `CpuProtocolAudit/power-continuity-{first,final}.log`、`power-continuity-boundaries.json`。最终边界：10原配置/原GPU日志哈希不变，无真实会话/候选/host，109 Stopped/Disabled。GUID测试目录自清；必要构建/证据保留。未改本机参数、未安装发布。没有GUI改动，未重复启动只读候选。

下一动作固定为原字段/Windows方案/模式副作用的新鲜比较及有限恢复执行；不把本项证据存在当恢复授权，不再另起界面任务。
