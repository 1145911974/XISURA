# 阶段3：跨服务手动GPU未决恢复

2026-10-17 18:44。单个手动GPU原操作的跨服务恢复已接入，10项隔离回归通过。GPU及原生API均为注入假设备，没有加载实机GPU控制传输或调整实机参数。阶段3尚未完成。

## 变更及顺序

- 从原记录识别core/memory/vf三类单个手动未决：原服务ID、epoch、SID、设备/适配器、原StepId、目标字段及原Current State一致；其他命令、缺尝试或混合未知状态拒绝。
- 新服务先验证原capture、进程结束、启动/电源连续性及其他组新鲜值；GPU原生中间态由既有provider按适配器、完整Pstate和127点before/target/允许清零中间值比较，写前再次核对原磁盘记录。
- 在有限内部恢复scope下，将既有同服务GPU恢复绑定到原服务/epoch/父操作；普通`SessionEpochMatches`未放宽，没有给旧客户端新授权。
- 先恢复本次attempt.Before，确认核心/显存/全部127点，再解除原未决；不误用first-parent初始值覆盖早先成功调节。例如早先显存1000，随后核心失败，先恢复显存1000，再由独立整机退出计划按产品要求复位GPU。
- 原操作CommandKind保留，只有确认恢复后才创建End计划。失败或完成确认丢失保留原记录，Closing无计划路径可在同服务或再次重启后继续；已恢复的原生步骤不重复值写入。

`PriorPendingGpuFields`为原记录候选检查，原生CAS比较仍由provider负责；没有新恢复文件/IPC。原所有者/原日志新鲜比较继续保留，读回不是跨进程原子保证，同值外改无法归因。

## 验证

新4方法先3失败/1通过，修复后全部通过：

| 方法 | 范围 |
|---|---|
| Prior_pending_gpu_restores_core_memory_and_vf_under_original_scope_then_factory_exit | 三类动作、原scope绑定、早先显存值保留至退出、GPU最终官方零值、归档/新Begin后旧客户端拒写 |
| Prior_pending_gpu_failure_retains_original_attempt_and_retries_same_or_new_runtime | 恢复失败原记录保留，同服务及新服务可续跑 |
| Prior_pending_gpu_rejects_foreign_service_kind_or_missing_attempt_before_dispatch | 外来服务ID、错命令、缺原attempt零写拒绝 |
| Prior_pending_gpu_retries_lost_native_confirmation_without_repeating_restoration_writes | 原生恢复后丢确认，原记录仍在，重试不重复原恢复值写入 |

加同服务手动GPU恢复2项、原生provider恢复/拒绝/中断/精确核对4项，最终10/10。原生测试使用`GpuVfLifecycleTests.FakeGpu`，包含部分状态、外改/缺磁盘/错scope拒绝和latest-before重试。Service及依赖编译、`git diff --check`通过。没有GUI修改，未重复启动只读候选。

附件根 `C:\Users\Administrator\AppData\Local\Temp\CpuProtocolAudit`：

- `prior-pending-gpu-red.log`：新4方法3失败/1通过。
- `prior-pending-gpu-green.log`：最终10/10。
- `prior-pending-gpu-build.json`、`prior-pending-gpu-source-state.csv`：命令、产物和构建后采集的独立源码指纹。
- `prior-pending-gpu-boundaries.json`：18:44十原配置/原GPU日志不变，无真实会话/候选/host，109 Stopped/Disabled。

GUID隔离目录由fixture清理；必要C:构建/日志/指纹保留，不重试此前被拒的递归清理。本轮无实机待恢复数值。

## 仍待

退出计划内GPU原生步骤中断（End父操作的GpuAttempt/GpuRecovery）仍被跨服务续跑入口拒绝，本报告不覆盖。下一步沿原End计划、原GPU step及已Verified步骤处理，不能套手动单命令恢复或重建父操作。

CPU/模式副作用及复合未决、旧已完成计划与新Active衔接、最终日志完成但capture未完成、worker及真实客户端交接继续阶段3。多未决/自动化/证据不足保持拒绝。实机生命周期、逐页验收和用户总验收仍待，不安装、不发布。
