# 第3阶段：部分退出计划续跑

内部受限恢复支持原Closing计划续跑，worker仍未自动接入。适用范围：原计划/归属可信且无待核对原生GPU事务或风扇归属；原生风扇、其他未决及客户端交接继续待办。

- 缺计划、损坏、目标偏离原基线/本机退出配置、必需步骤缺失、其他父未决/原生GPU待办均保留拒绝，不重建计划。
- 两轮新鲜模式/字段按原步骤比较：Verified必须仍是目标，其他步骤只接受原期望或目标；相邻未改CPU/风扇字段及Windows分方案索引也检查。已完成值外改后不重新覆盖。
- CO/Boost按执行器实际使用的精确详情校验目标，不强求未使用的汇总目标存在。GPU目标固定官方零值、灯光/模式/其余CPU目标取原capture；不把当前值当恢复基线。
- 同一runtime续跑须内存字段归属、元数据、原capture与鲜盘完全一致，再重建恢复上下文；新runtime仍走全部进程/启动/电源/设备/原日志检查。
- 继续原plan.OperationId、原步骤状态及未决父操作；不新建退出计划，不改原服务/epoch。完成后原归属清空并允许新Begin；恢复操作仍仅为内部入口，旧租约不开放。

## 验证

4项新增：同runtime重试只写剩余显存；再次服务重启续跑并新Begin；缺/坏/改目标/漏步骤零写且原文保留；待恢复值及已Verified灯光外改均零写保留。6项回归覆盖原受限恢复正向/失败/证据变化、未启用方案外改及同服务失败重试。最终**10/10**，相关项目编译、diff检查通过。

最初漏Models命名空间编译失败，修正后3个功能用例红、原坏记录保留用例通过。接入后发现旧CO步骤只含TargetDetails而Target为空，按原执行语义校验后通过；没有放宽精确逐核目标。最终另补必需步骤及相邻值检查。

```powershell
$env:TEMP='C:\Users\Administrator\AppData\Local\Temp'; $env:TMP=$env:TEMP
dotnet test tests/Jiaolong.Service.Tests/Jiaolong.Service.Tests.csproj --no-restore --filter 'FullyQualifiedName~Prior_resume_|FullyQualifiedName~Prior_restore_|FullyQualifiedName~Prior_live_state_checks_inactive_windows|FullyQualifiedName~End_keeps_failed_restore_evidence_and_retries_after_provider_recovers' --logger 'console;verbosity=normal'
```

C:临时证据：`CpuProtocolAudit/prior-resume-{red,green,final}.log`、`prior-resume-boundaries.json`。收尾核对10原配置/原GPU日志哈希不变，无真实会话、候选或host，109停止禁用。只用隔离假硬件；未写本机参数、切模式、睡眠/重启、安装或发布。GUID目录自清，必要构建与证据保留；无GUI变化，不重复只读开窗。

下一步固定为风扇原生检查点，再处理原GPU/模式/CPU及复合未决、旧已完成计划归档后的新Active恢复与完整worker/客户端接入。当前不支持的分支必须完成或保留明确缺口，不能据本组通过宣称第3阶段完成。
