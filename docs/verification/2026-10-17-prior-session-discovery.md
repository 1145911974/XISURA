# 第3阶段：服务重启后发现旧会话

第3阶段进行中。本轮修复进程保护在新服务内存无会话时直接返回、遗漏磁盘恢复待办的问题；**尚未开放跨服务恢复写入，也未完成新会话交接**。

## 实现范围

`RecoverExitedClientSessionAsync` 在无内存会话或旧epoch时，经现有硬件串行门进入只读检查；原同服务退出入口不变。新检查不缓存接手旧会话，不改capture/epoch，不建立新恢复日志，不调用恢复命令：

1. 从原目录读取capture；缺capture但原日志仍有归属/未决/未完成风扇证据时报告待恢复。无记录或Completed会话保持空闲。
2. 原PID及出生时间必须确认Exited。Running等待，Unknown保留；这两条不读硬件身份。
3. 比较原Windows启动时间，两次读取必须相同；legacy无启动证明不能接手。
4. 两次只读诊断设备身份及设备恢复键，检查服务生命周期代次未变。
5. 原日志必须存在；比较缓存/新实例鲜盘，以及检查结束时的鲜盘。核对原服务、会话、SID、字段epoch、Windows归属及风扇scope；需要的Windows分方案记录仍由原校验入口读取。
6. 再核对capture和原进程。确认存在旧未决操作时保留原父操作；无未决也明确仍缺电源连续性/新鲜字段比较，不能仅凭启动时间或元数据恢复。

原因仅写入内部CommandResult错误详情和worker日志；不新增IPC、不增加主页提示文字。原始记录损坏/缺失/变化不被重建或替换。完成会话归档仍由现有Begin路径校验，本轮发现检查不冒充归档成功。

## 验证

8个新增方法：新服务无需Begin发现旧会话；进程仍运行/未知；启动证据缺失/变化/不稳定及legacy；原capture/日志缺失损坏/无scope/缓存或读取期间变化；不同设备键；原GPU未决父操作；空目录/已完成空闲。假硬件值保留、全目录JSON原文不变、旧租约继续拒绝均有断言。

初始8项中7项因发现结果null而失败，1项空闲通过；首次实现编译遗漏Storage命名空间，补齐后8项通过。补充损坏current.fields场景并回归原进程确认/恢复失败与旧epoch两个方法，最终**10/10**。只读硬件和PID判断均是假实现；实际硬件恢复未验，不扩大结论。

```powershell
$env:TEMP='C:\Users\Administrator\AppData\Local\Temp'; $env:TMP=$env:TEMP
dotnet test tests/Jiaolong.Service.Tests/Jiaolong.Service.Tests.csproj --no-restore --filter 'FullyQualifiedName~Restarted_worker|FullyQualifiedName~Process_guard_retains_failed_recovery_and_stale_epoch_does_not_write|FullyQualifiedName~Process_guard_requires_confirmed_exit_and_recovers_with_original_identity_once' --logger 'console;verbosity=normal'
```

服务及依赖编译通过，diff检查通过。C:临时证据 `CpuProtocolAudit/prior-session-discovery-{red,green,final}.log` 及 `prior-session-discovery-boundaries.json`。14:19边界：10原配置/原GPU日志哈希不变，无真实会话、候选或host，109停止禁用。GUID测试目录由fixture自清，必要构建/证据保留。无本机参数写入、睡眠/重启、安装或发布；后端单项未重复启动GUI。

## 同一阶段下一步

先捕获并核对电源连续性，再接新鲜字段比较和有限内部恢复；不再改动第2阶段已验界面。微软[CallNtPowerInformation](https://learn.microsoft.com/en-us/windows/win32/api/powerbase/nf-powerbase-callntpowerinformation)明确LastWakeTime=14、LastSleepTime=15可用空输入查询，返回100ns中断计数；作为下一步只读证据来源，**本轮未实现或实机验证**。不得调用改变电源状态的查询级别，不做睡眠测试；单独的这两个值也不替代启动/身份/原记录与字段CAS。

本轮只是先修复静默漏报。后续必须完成原目标的恢复执行、CPU/模式/复合未决及客户端交接，不能把“保留拒绝”当第3阶段通过。
