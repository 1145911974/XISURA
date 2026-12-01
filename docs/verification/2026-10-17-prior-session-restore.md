# 第3阶段：受限跨服务退出执行

16:21阶段状态：服务内部执行入口已接入现有退出执行器，正向和中断链路通过；**后台worker仍仅检查旧会话，未自动调用新恢复入口**。部分退出续跑、原生风扇、原未决及真实客户端交接仍未完成，不把本轮组件结果当第3阶段通过。

## 实现

- 内部 `RestorePriorClientSessionAsync`持有原硬件门，复用全部进程/启动/电源/设备/鲜盘/两轮字段检查。只对Active、无未决、无原生风扇归属的已核对会话进入执行；旧RPC与旧租约仍由原SessionEpochMatches拒绝。
- 沿用原capture，仅转Closing；重建内存字段归属时保留原OperationId、SID、会话、epoch、Windows方案、首次基线和精确详情，不把原capture改成新服务epoch。
- 复用BuildExitPlan/RunExitPlanAsync、原窗口方案及完成归档机制。可撤销的内部异步作用域仅使恢复日志及GPU/模式原生事务绑定原服务/epoch；服务自身SessionId和普通会话门禁不变。作用域结束撤销，捕获它的异步上下文也不能继续使用。
- 每次实际恢复写入前重查进程、启动、电源计数、设备键、原capture及鲜盘日志，同时检查当前服务epoch/生命周期。正常指令没有这个恢复作用域，不增加这些查询。
- 成功后清原归属/未决并完成；下一Begin归档旧会话后使用新服务身份/epoch及新基线。失败留Closing、原计划及父操作；中断若曾写入必须返回Unknown，不能误称NoMutation。

## 验证

4项新方法+6项现有同服务/真实管道/进程/Windows方案/只读/电源回归，最终**10/10**，相关项目编译及diff检查通过：

| 新场景 | 证据 |
|---|---|
| 旧会话CPU/GPU/灯光/模式恢复→归档→新Begin | 假硬件回4700MHz、CO−30、GPU官方零曲线/偏移、原灯光和Turbo；写前磁盘原服务/epoch/会话、Closing及原归属核对；Completed仅phase改变，原capture其他属性全部相同；新Begin使用新服务身份和epoch且零硬件写 |
| GPU恢复失败 | 灯光仍可独立恢复，GPU原值保留；原scope、计划和父未决保留；Begin及旧指令均不获写入权限 |
| 进程Running/Unknown、外改、电源证据变化 | 零写入，所有原记录原文不变 |
| 执行中电源证据变化 | 先VF复位再显存复位，证据随后变化，灯光保持修改色；立即停止后续写，返回RecoveryRequired/Unknown及原Closing待办 |

最初仅检查入口的正向/恢复效果测试失败，接执行后正向通过。失败后旧指令返回RecoveryRequired而非测试原设Rejected，已核对其NoMutation及无额外写入，保留真实恢复待办语义。中断用例初有nullable颜色断言编译错误；修正后发现原假GPU基线有节点+75MHz，因此准确命令顺序为VF→显存，已用显式命令序列及127点零值核对，未放宽“证据变化后零继续写入”的要求。

```powershell
$env:TEMP='C:\Users\Administrator\AppData\Local\Temp'; $env:TMP=$env:TEMP
dotnet test tests/Jiaolong.Service.Tests/Jiaolong.Service.Tests.csproj --no-restore --filter 'FullyQualifiedName~Prior_restore_|FullyQualifiedName~End_restores_session_fields_and_device_curve_default_once|FullyQualifiedName~Process_guard_requires_confirmed_exit_and_recovers_with_original_identity_once|FullyQualifiedName~Lifecycle_over_real_pipes_restores_all_pages_and_reopens_with_a_fresh_baseline|FullyQualifiedName~Prior_live_state_matches_original_multi_page|FullyQualifiedName~Power_continuity_restart_rejects|FullyQualifiedName~Windows_scopes_restore_first_baselines_after_repeated_scheme_visits' --logger 'console;verbosity=normal'
```

证据：C:临时 `CpuProtocolAudit/prior-restore-{red,green,final}.log`、`prior-restore-interrupted-red.log`、`prior-restore-boundaries.json`；中断red文件记录初次断言编译失败，不冒称行为先红。最终以10项执行结果为准。

16:21:34边界：10原配置/原GPU日志SHA256不变，无真实client-control-session.json、候选或host；109停止禁用。测试只用假硬件及C:GUID隔离日志，目录自清；必要构建及证据保留。无本机调节、模式/灯光变更、睡眠/重启或安装发布；未改GUI，不重复只读开窗。

## 下一动作

先接原Closing计划续跑：沿原plan.OperationId与原检查点比较，不生成替代计划；再补原生风扇/未决恢复与客户端退出交接，完成后才把内部恢复入口接到worker。该顺序不允许通过长期保留拒绝来冒充完成，也不允许提前在真实设备上调用内部恢复入口。原生跨进程调用并非原子CAS，同值外改无法归因，限制继续保留。
