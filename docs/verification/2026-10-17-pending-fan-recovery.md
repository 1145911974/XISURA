# 阶段3：原手动风扇未决恢复

2026-10-17 18:34。10项隔离测试通过，含强冷、固定风扇方案和手动释放三种原操作；没有打开本机原生驱动或修改实机参数。阶段3继续进行，worker未接入。

## 最终行为

- 仅接手单个手动风扇未决记录：原owner/identity、原capture及原EC/固件scope可靠；未决State与Current相等，相关字段归属仍在，所有未确认字段与页面仅限Fan，且没有GPU/模式原生尝试混入。未知/混合/自动化父操作不猜测。
- 原会话转Closing后，先在原手动OperationId授权下调用原生风扇恢复。原记录CommandKind保持原强冷/方案/释放类型，确认EC及固件恢复后，才将原字段更新为真实读回并解除原未决记录；不把原操作改名为End。
- 原手动恢复完成后才创建独立退出计划及父操作，继续原整机会话恢复。CO/GPU/灯光等仍按原退出目标执行，不借风扇恢复扩大调节范围。
- 原生恢复已完成但完成确认丢失时，保留原手动父操作、原生检查点及Closing capture；同服务/再次启动服务可沿原记录续跑。
- 处理“原手动恢复已确认、退出计划尚未创建”的中断点：只有无退出计划、无未决或仍为已验证单个Fan未决时，重新做完整新鲜值比较后恢复；已有退出计划仍沿原计划，不重建替代。原End未决但计划缺失仍拒绝。
- generic字段落盘失败时回退内存字段，原生恢复证据不清空；继续沿现有AtomicJsonStore与原日志处理，没有新IPC或恢复文件格式。

## 验证

新4方法先3失败/1通过，最终加`Prior_native_fan_`两项及`Fan_provider_`四项，共10/10：

| 方法 | 关键范围 |
|---|---|
| Prior_pending_fan_restores_under_original_operation_before_creating_exit_parent | 强冷写前中断记录，以及实际固定方案/释放请求注入中断；原CommandKind/OperationId保留，原恢复前无退出计划，恢复后才有新End父操作 |
| Prior_pending_fan_lost_completion_resumes_original_record_in_same_or_new_service | 原生恢复后丢完成确认，原记录不消失，同服务/新服务可续跑 |
| Prior_pending_fan_rejects_foreign_kind_owner_and_unrelated_unknown_fields_before_any_write | 错命令类型、外来owner、非Fan未知字段全部零写拒绝 |
| Prior_closing_without_exit_plan_rechecks_live_state_and_builds_plan_after_manual_recovery_completed | 原手动恢复确认后、尚未创建退出计划的Closing空隙续接 |

Service及依赖编译、`git diff --check`通过；没有GUI修改，未重复启动只读候选。真实整机效果属于阶段4。

证据根：`C:\Users\Administrator\AppData\Local\Temp\CpuProtocolAudit`：

- `pending-fan-recovery-red.log`：原缺口，3失败/1通过。
- `pending-fan-recovery-green.log`：初次10项通过。
- `pending-fan-three-actions.log`：扩展同一方法覆盖三类实际操作。
- `pending-fan-recovery-final.log`：最终10项通过，含三类操作。
- `pending-fan-recovery-build.json`、`pending-fan-recovery-source-state.csv`：命令、产物及构建后采集的独立源码指纹。
- `pending-fan-recovery-boundaries.json`：18:34十原配置/原GPU日志哈希不变，无真实会话/候选/host，109 Stopped/Disabled。

GUID测试目录由fixture清理；必要C:构建、失败/最终日志和指纹保留。不重试此前被拒的清理。

## 下一步及限度

原生GPU待办→CPU/模式副作用及复合未决→旧完成计划与新Active衔接、最终日志已完成但capture未完成→worker及真实客户端交接。当前仅单个、证据完整的手动Fan未决；多父操作/自动化/缺记录仍拒绝并保留。跨进程原生写入非原子，同值外改无法归因。实机生命周期、逐页验收及用户总验收仍待，不安装、不发布。
