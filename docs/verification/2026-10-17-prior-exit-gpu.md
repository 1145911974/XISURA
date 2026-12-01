# 阶段3：退出计划内GPU原生步骤续跑

2026-10-17 18:56。10项隔离回归通过；全部使用注入GPU/provider和FakeGpu原生API，没有实机GPU调节或原生控制传输加载。阶段3尚未完成。

## 最终行为

- 校验原End父操作、原服务/epoch/SID/设备/适配器，以及最新attempt的kind、before与原计划Expected、target与官方零值/核心中间曲线的关系；有GPU记录但无法对应原步骤时拒绝。
- 新服务不再凭“内存中无恢复标记”认为旧GPU安全。未Verified步骤先在原scope恢复latest-before，再沿原计划重做该步；原父操作及已Verified步骤保留。
- 非GPU字段仍用真实新鲜读回比较；中断GPU的before投影只用于核对原计划中步骤的前后关系，不作为实机当前值。原生provider写前仍验证完整Pstate/适配器及127点合法中间状态。
- 已Verified原生步骤只读核对attempt.Target，不回滚到Before。新增服务内部`VerifyPendingGpuTargetAsync`，两轮原生目标读取及原磁盘attempt比较，成功仅清内存恢复标记；不改原日志或原生值。默认/只读provider拒绝，Adaptive桥转发，无新IPC。
- 目标核对失败或原生恢复后无法确认时，跨服务续跑立即保留原计划/待办，不进入后续写入；同服务/再次重启均可重试，已恢复值不重复写入。

原生读取与跨进程修改不是原子CAS，同值外改无法归因。普通旧租约及SessionEpochMatches没有放宽。

## 测试证据

新4方法原先3失败/1通过，最终加同服务手动GPU恢复2项及原生恢复/拒绝/重试/核对4项，共10/10：

| 方法 | 范围 |
|---|---|
| Prior_exit_gpu_partial_core_vf_and_memory_resume_original_plan_without_repeating_verified_steps | core/vf/memory中断、合法部分节点/写前状态、原End ID保留、已Verified核心/曲线不重复、最终GPU零值 |
| Prior_exit_gpu_lost_recovery_confirmation_retains_plan_and_retries_same_or_new_runtime | 原生恢复后丢确认，原计划保留，同服务/新服务续跑不重复原恢复写入 |
| Prior_exit_gpu_verified_native_target_is_read_only_and_never_rolled_back_on_verification_failure | Verified目标只读检查；检查失败零后续写入、不调用回滚恢复 |
| Prior_exit_gpu_rejects_attempt_before_or_target_that_does_not_match_original_plan | 原Expected或Target被改，与attempt不一致时零写拒绝 |

原生`Pending_native_recovery_restores_recognized_partial_states_under_original_parent`方法扩展验证：Before不是Target时返回false、实际Target精确一致时true、适配器变化时false，全部原生值写入计数不增加。

假GPU模型补齐每步骤WAL、原日志绑定切换、部分写入及原生待办期间阻止新GPU写入，避免只记录失败步骤造成旧attempt被误当最新。初次串联结果保留，最终以final为准。Service/依赖编译与`git diff --check`通过；没有GUI修改，未重复开只读候选。

附件根 `C:\Users\Administrator\AppData\Local\Temp\CpuProtocolAudit`：

- `prior-exit-gpu-red.log`：新4方法3失败/1通过。
- `prior-exit-gpu-green.log`：初次串联未通过，保留排查现场。
- `prior-exit-gpu-final.log`：最终10/10通过。
- `prior-exit-gpu-build.json`、`prior-exit-gpu-source-state.csv`：最终命令、产物及构建后采集的独立源码指纹。
- `prior-exit-gpu-boundaries.json`：18:56十原配置/原GPU日志哈希不变，无真实会话/候选/host，109 Stopped/Disabled。

GUID测试目录由fixture清理；必要C:构建/日志/指纹保留，不重试此前被拒清理。本轮没有实机待恢复数值。

## 下一步与限度

本轮只覆盖可对应原计划的GPU attempt，不覆盖同时存在NativeModeAttempt的混合原生记录。CPU/模式副作用、复合/多未决、旧完成计划与新Active衔接、最终日志完成但capture未完成、worker及真实客户端交接继续阶段3。实机生命周期、逐页最终验收和用户总验收仍待，不安装、不发布。
