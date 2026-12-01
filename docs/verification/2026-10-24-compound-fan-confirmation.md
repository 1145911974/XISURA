# H07：混合预设风扇恢复后丢确认

2026-10-24，阶段4/7 active。本轮一个新测试、三个既有回归，最终4/4、失败0/跳过0。未发现该路径产品缺陷，不修改生产代码；无实机访问、无GUI/host启动，不安装发布。

## 小步骤与结果

| 步骤 | 已证范围 / 剩余 |
|---|---|
| H07a 既有证据归并 | CompoundCpu已含确认模式副作用、逐核/Boost失败跨runtime恢复；CpuBatchIntermediate已含普通批中间态；ModeWindowsEffects已含外部Windows漂移冲突。引用旧证据，不重复全量测试 |
| H07b NativeMode批次准入 | ValidPendingCpuBatch继续拒绝batch.NativeMode!=null；当前ControlPlanCompiler生成批次不设NativeMode，PerformanceWorkspaceV2的ApplySavedDraftAsync当前唯一调用传presetKey:null。没有证据需为当前GUI放宽未知分支；不宣称直接API此类批次可恢复 |
| H07c 可达混合窗口 | 生产FanRecovery硬件/WAL完成后仍可能因末次生命周期检查失败返回Unknown；PendingFan此时不结清原parent。已有NoMutation重试不能证明本窗口 |
| H07d 新增隔离验证 | 真正ApplyControlRequest已完成CPU/GPU、Fan child失败；首次恢复完成fake风扇硬件/双WAL后返回Unknown，原Apply parent保留，尚未创建退出计划，CPU/GPU保持预设值 |
| H07e 跨服务续跑 | 新runtime仍沿原scope回调原parent；回调计数证明必达，完成检查不重复fan写；禁止回放模式/风扇预设，所有GPU命令只能官方零目标；最终CPU/Windows/灯光恢复原值，GPU全零，fan原固件标志、无未决/字段、会话Completed |
| H07f 回归与冻结 | 新1+旧3方法最终4/4；823输入/342测试产物全SHA、17原件及备份保持；GUI491输入/895产物、host232相关输入/77产物重新核SHA后复用 |

## 测试及证据

新增：`tests/Jiaolong.Service.Tests/ClientSessionExitRecoveryTests.CompoundFanConfirmation.cs`。复用已有SeedCompoundGpuFan/CompleteRuntimeFan假provider与临时日志，使用正式requireClientSessions:true。风扇寄存器是既有fixture字典，不访问实机，不证明真实EC映射、写前WAL或恢复效果。

根目录：`C:/Users/Administrator/AppData/Local/Temp/XisuraCompoundFanConfirmation-20261024`。initial首轮1/1；随后补GPU目标断言，final执行：

- 新增Compound_fan_completed_before_lost_confirmation_resumes_original_parent_without_replaying_gpu_child。
- 既有Compound_gpu_fan_fan_failed_recovery_preserves_original_parent_then_retries。
- 既有Compound_gpu_fan_gpu_recovery_lost_confirmation_keeps_original_parent_and_retries。
- 既有Compound_cpu_pending_verified_mode_side_effect_has_exact_before_and_partial_restore_can_retry。

首次runner改写发生PowerShell解析错误，测试未启动；已更正脚本字面替换，非产品RED。独立审查识别的GPU普通命令回放漏检已补；root独立核TRX/源码输入/产物，不只引用代理结论。

## 下一步与边界

H07本轮登记的三类核对已收口；不扩大为所有混合/未知OEM/NativeMode批次通过。[小任务台账](../progress/STAGE4-SUBTASKS.md)保留未证明范围。

下一H08先核最新候选在线联调的合法可用入口与只读会话状态，再按准入处理逐槽/子档实际效果；此前host启动审批拒绝不得重试或换通道。Fan1060/OEM/GPU/AUTO依赖仍待，不以移除字段或fake替代实机证据。已过H01～H06不重跑。

17原件及备份不变、实机写0、候选进程0/pipe=false；本轮未尝试旧拒绝类别的清理。测试来源/失败记录及必要产物保留供溯源，分类见cleanup-retained.json。70ID/Gates保持，用户最终验收前不安装发布；未来数值点仍须准确前值、小步、立即精确恢复、独立确认。
