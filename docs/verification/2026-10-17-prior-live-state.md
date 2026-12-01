# 第3阶段：旧会话新鲜值比较

第3阶段仍进行中；本轮只读比较接入原检查入口，**跨服务恢复执行/原未决解决/客户端交接未完成**。

## 当前行为

原capture/进程/启动/电源/设备/日志scope核对后，Active且无未决的会话检查：

- 两轮原生模式证据及高级参数读回；模式枚举须与原始字节、原目标及当前参数一致，证据须新鲜。未知、过期或两轮间变化拒绝。
- 各页以首次会话基线叠加原日志最近写入期望；比较CPU、GPU127点及偏移、灯光、未接管风扇的高层状态。外部改变包括未写过的相邻字段也保留。未知页字段不放行。
- CPU CO/Boost使用逐核/AC-DC精确恢复详情，不能用汇总值冒充相等；应有的详情不可读时拒绝。GPU缺读或错误、灯光缺读/预览活动均拒绝。
- Windows按原scope逐方案读取全部已捕获索引；未启用方案也检查，不切换或激活方案。未改索引须等于基线；已写索引只接受原基线或最近写入值，已标恢复只接受基线。
- 原未决仍保留原父操作；Closing/原退出计划、原生风扇归属返回各自专用待核验原因，不能用高层状态替代原检查点。它们尚未纳入本轮正向匹配结论。
- 完成两轮后继续原启动/电源/设备/原capture/鲜盘/进程复核。正向结果为OriginalOwnershipVerifiedRecoveryRequired，仍不接手旧epoch、不授予普通写入、也不宣称已恢复。

## 验证与修正

6项新增测试最初全部失败（旧入口统一未核对LiveState）。接入后发现缺Wmi命名空间，补齐；4过2失败中，未启用方案用例误用固定Scheme的CpuPlan，已改为真正写OtherScheme再通过命令切回并核对Applied；Closing的原退出未决被泛化为普通未决，已提升专用分类。未用修改测试期望掩盖外部冲突。

最终6项新增+4项旧会话/启动/损坏/未决回归，**10/10**，服务及依赖编译/diff检查通过。多页成功、逐核差异、GPU/灯光外改、未启用Windows方案、模式未知/过期/变化、GPU缺读、读间字段变化、原部分退出/风扇记录保留均有覆盖；全目录JSON原文和假硬件写数核对不变。

```powershell
$env:TEMP='C:\Users\Administrator\AppData\Local\Temp'; $env:TMP=$env:TEMP
dotnet test tests/Jiaolong.Service.Tests/Jiaolong.Service.Tests.csproj --no-restore --filter 'FullyQualifiedName~Prior_live_state_|FullyQualifiedName~Restarted_worker_discovers_original_exited_session|FullyQualifiedName~Restarted_worker_preserves_missing_corrupt|FullyQualifiedName~Restarted_worker_rejects_missing_changed_or_unstable_boot|FullyQualifiedName~Restarted_worker_retains_unresolved_gpu' --logger 'console;verbosity=normal'
```

C:临时证据 `CpuProtocolAudit/prior-live-state-{red,green,final}.log`、`prior-live-state-boundaries.json`。14:43边界：10原配置/原GPU日志哈希不变，无真实会话、候选或host，109停禁用。未写本机参数/切模式/启动真实后台；未睡眠/切显示器/安装发布。GUID测试目录自清，必要构建及证据保留；无GUI改动不重复只读开窗。

## 下一任务

接受限跨服务恢复执行，复用现有原退出计划/逐字段CAS，保留原capture/epoch、父操作及失败待办；不把本轮正向观察变成普通旧租约权限。同步接原风扇检查点、Closing部分计划和CPU/模式/复合未决，最后串联新会话交接。双次读回不是原生跨进程原子CAS，亦不能识别同值外改；不据此宣称所有并发问题已消除。
