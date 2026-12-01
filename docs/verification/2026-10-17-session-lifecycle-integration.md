# 完整会话链路隔离集成

主计划第1项通过，进入第2项真实候选检查。此结果不等于实机退出恢复通过。

## 执行链路

新增3个集成方法：直接编译生产 `ClientControlSessionLifecycle.cs`，经过真实 FrameCodec、NamedPipeServiceHost、RequestDispatcher、HomeServiceRuntime 和落盘原会话/恢复日志；仅硬件提供者及管道身份验证器使用隔离假实现。不启动真实服务或调用硬件写入。

| 场景 | 核对结果 |
|---|---|
| 启动→跨连接调节→退出→重开 | Begin/Configure重复调用不重复、启动写0；CPU/GPU/灯光/强冷/模式成功；断开一个连接不结束会话；退出恢复CPU AC/DC、逐核CO、GPU127节点及偏移、原灯光、原模式、EC自动；原日志归属及未决清空，重复End不写；重开归档原记录并按新的4400MHz假基线恢复 |
| 在途写入→退出→部分恢复失败→重试 | End等待已提交灯光写完成，拒绝后续客户端写；GPU恢复失败保持Closing及原GPU待办，灯光可独立恢复、自动写门禁关闭；恢复提供者后同会话重试完成 |
| 全连接断开→进程判定→恢复失败→重试 | Running不恢复，Unknown零写且保留；仅确认Exited使用原进程/会话记录恢复；失败保持原会话，重试成功后不重复恢复 |

其他6项：服务Freeze排空并拒绝排队/新工作、保留外部更改同时恢复独立字段、手动/自动编译风扇预设父操作与退出归属；客户端配置失败、启动顺序/共享handle、退出排空与失败重试。共9个方法通过，服务和WinUI依赖项目构建通过。

## 复现与证据

PowerShell先将TEMP/TMP设为 `C:\Users\Administrator\AppData\Local\Temp`。在release108执行：

```powershell
dotnet test tests/Jiaolong.Service.Tests/Jiaolong.Service.Tests.csproj --no-restore --filter 'FullyQualifiedName~Lifecycle_over_real_pipes|FullyQualifiedName~Lifecycle_pipe_disconnect' --logger 'console;verbosity=normal'
dotnet test tests/Jiaolong.Service.Tests/Jiaolong.Service.Tests.csproj --no-build --no-restore --filter 'FullyQualifiedName~Freeze_drains_inflight_write_and_rejects_queued_or_new_work_without_reopening|FullyQualifiedName~End_preserves_external_change_and_restores_other_owned_fields|FullyQualifiedName~Compiled_manual_and_automatic_fan_presets_keep_parent_and_session_authority_through_exit' --logger 'console;verbosity=normal'
dotnet test tests/Jiaolong.ControlCenter.Tests/Jiaolong.ControlCenter.Tests.csproj --no-restore --filter 'FullyQualifiedName~ClientControlSessionLifecycleTests' --logger 'console;verbosity=normal'
```

日志保留在C:临时目录 `CpuProtocolAudit/session-lifecycle-{integration-first,service-regression,client-regression}.log`。`XisuraLifecycleCandidate-20261017-1324/before.json`核对10原配置/原GPU journal哈希未变，无真实会话文件、候选/host0、109停止禁用。GUID测试目录由fixture自清；必要构建产物保留供第2项启动检查。

## 仍待验证

真实WinUI托盘隐藏/退出入口、实机参数和实际恢复效果、真实进程安全验证及服务重启接手不能由本组假硬件测试代替。分别在主计划第2～4项推进；不因此安装或发布。
