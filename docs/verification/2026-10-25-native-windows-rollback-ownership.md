# 原生模式失败回滚：Windows 写入归属

目标 active；当前阶段4 **1/6**，仅 LIFE4-03 完成。本单元完成具体软件缺陷修复及隔离验证，不新增实机通过。

## 复现与修复

已有合同见 [模式漂移归属](2026-10-23-mode-windows-drift-containment.md)：原生模式调用不能自动认领相邻 Windows 变化。本次覆盖 Hardware transport 即时失败回滚，区别于此前 Service 退出恢复测试。

- RED：原生 prepare 期间产生未归属变化并失败，旧回滚无条件恢复四个 Windows 字段，返回 RolledBack；应保留变化并返回 RecoveryRequired。
- 第二个 RED：prepare 后 DC 变为 4123，随后显式写入及验证失败，旧回滚把 DC 覆盖为 4700。
- 连续写入 RED：第一计划后 DC 被外部改为 4123，第二计划直接覆盖为 4200。最终测试进一步采用仅改 AC 的第二计划，验证其不会把外部 DC 吸收为已知目标。
- 原生捕获及普通 getter 不再登记 Windows 写入归属。原生快照仅核对，不授权整组恢复。
- 明确写入按方案/字段保存紧邻首次写入的前值；重复写入先检查当前索引属于既有前值/目标，未知变化在调用 Windows 写入前拒绝。
- 保留顺序：显式字段恢复 → native 恢复 → scoped Windows 恢复 → 原生 Windows 基线核对。任何失败保留恢复记录，只有完全成功才清理。

生产路径使用 `WindowsPowerSettingsTransport`，具备逐方案/索引恢复接口。没有该接口的适配器也不再因 native 快照执行整组盲写；其既有显式字段恢复接口未扩展为具备逐索引并发保护。

## 验证

实际调用 `PerformanceController` → `WindowsCpuTuningTransport` → `WindowsPowerSettingsTransport`，仅最底层 Windows API 使用内存假件；没有实机控制写入。

| 关键方法 | 结果/范围 |
|---|---|
| WindowsCpuSchemeTransactionTests 既有4方法 | 原多方案恢复、外部值保护、恢复失败续跑、生命周期暂停保持 |
| Native_prepare_failure_preserves_unowned_windows_changes_and_keeps_recovery_pending | 频率/活动方案未归属变化保持；重复恢复仍待办；外部恢复原值后可完成 |
| Native_rollback_restores_owned_writes_without_claiming_intervening_windows_drift | 无漂移正常回滚；prepare 索引/方案漂移及 restore 回调漂移保留；旁路索引保持 |
| Later_explicit_write_rejects_unowned_drift_before_overwriting_it | 第二次部分 AC 写入未调用 Windows；外部 DC4123 保留；已归属 AC 恢复4700；RecoveryRequired |
| Windows_only_capture_needs_no_smu_and_oem_capture_still_requires_a_baseline | 无 scoped 接口时 native-only 不写；漂移保留及续跑；OEM 原门槛保持 |
| Blocked_oem_calls_preserve_lifecycle_cancellation_and_do_not_start_recovery | OEM 拒绝不清前一显式写入快照；只恢复该显式字段 |
| Cpu_transport_stops_internal_capture_and_windows_recovery_calls_at_pause | 核对读/读异常引发暂停后无后续访问；快照保留、漂移不覆盖、成功后释放 |

最终 **10方法通过 / 0失败 / 0跳过**，测试项目及依赖编译成功。独立 Sol 复核生产顺序、调用边界、fallback 和部分写入保护，未发现阻断问题。`git diff --check` 对本单元6文件通过。

证据根：`C:/Users/Administrator/AppData/Local/Temp/XisuraNativeWindowsRollback-20261025`。

```powershell
$taskRoot='C:/Users/Administrator/AppData/Local/Temp/XisuraNativeWindowsRollback-20261025'
$testFilter='FullyQualifiedName~WindowsCpuSchemeTransactionTests|FullyQualifiedName~Windows_only_capture_needs_no_smu_and_oem_capture_still_requires_a_baseline|FullyQualifiedName~Blocked_oem_calls_preserve_lifecycle_cancellation_and_do_not_start_recovery|FullyQualifiedName~Cpu_transport_stops_internal_capture_and_windows_recovery_calls_at_pause'
dotnet test tests/Jiaolong.Hardware.Tests/Jiaolong.Hardware.Tests.csproj --no-restore --artifacts-path "$taskRoot/artifacts" --filter $testFilter --logger 'trx;LogFileName=verified.trx' --results-directory "$taskRoot/results" -v minimal
```

保留 RED/最终 TRX、日志、修改源码副本、编译指纹及复核记录；本轮临时测试 bin/obj 和重复中间日志清理记录见 `cleanup.json`。现有正式 GUI 候选未替换；本轮没有 GUI 启动、硬件写入、固件执行、安装或发布。

## 接续

源码已变，旧正式候选的有效实机证据继续只对应旧候选，不证明本修复已进入 GUI/服务产物。下一在候选集成门重建受影响服务/客户端并做零写启动/只读重连检查；不以本次隔离通过开放未知 native/Fan/OEM 写入。余8跨 native 槽、完整隐藏写集合、Fan 保存/生效关系及准确逆操作仍未验。原包来源已补齐，不再索要同一文件。
