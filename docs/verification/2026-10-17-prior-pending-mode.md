# 阶段3：模式未决跨服务接续

2026-10-17 19:08。10项隔离回归通过；仅假provider/MI及临时日志，没有实机模式、CPU、GPU或灯光调节。阶段3尚未完成。

## 范围与行为

- 单个直接SetPerformanceMode未决，原NativeModeAttempt的服务/epoch/SID/客户端/设备、原StepId及Current一致，且不混入GPU尝试或未知字段时，可进入有限内部接续。
- 模式须多轮新鲜原始读回稳定为原Before或Target，CPU精确CO/Boost、Windows方案及其他页面仍按原快照/既有字段归属核对；不重放原模式命令。
- 观察确认后才解除原未决，保留原CommandKind，原模式归属使用原epoch。若实际为Target，沿原会话后续退出恢复；若仅为未改变的外部Before模式，不将其误认作客户端写入或强制恢复启动模式。
- 已有CPU/Windows/GPU/灯光归属保留至原退出计划恢复；普通SessionEpochMatches未放宽。预检查后模式再变化时，原记录保留，Closing无退出计划可在稳定后重试。
- 只确认模式接口状态，仍标SubmittedUnverified，不宣称实际性能策略已独立验收。没有新增CPU副作用默认值或“模式相同即数值相同”的推断。

## 验证

新4方法原先3失败/1通过，修复后加同服务模式接续3项、原生模式日志3项，共10/10：

| 方法 | 范围 |
|---|---|
| Prior_pending_mode_observes_before_or_target_then_exits_under_original_scope_without_claiming_external_before | Before/Target/外部Before三种状态，原scope保持，外部原模式不被客户端接管 |
| Prior_pending_mode_preserves_owned_cpu_windows_gpu_and_light_until_exit_restores_them | 已调CPU/Windows/GPU/灯光的原归属及退出恢复 |
| Prior_pending_mode_rejects_unproven_cpu_change_unstable_mode_and_foreign_record_without_writes | 无法归因的CPU变化、模式不稳定、错原服务、复合kind全部零写保留 |
| Prior_pending_mode_changed_after_preflight_keeps_original_record_and_can_retry_without_replaying_it | 预检查后再次变化不写，稳定后同runtime续跑，不重放原命令 |

同服务旧行为、原生写前落盘、身份/epoch拒绝及原Before保留均回归通过。Service/依赖编译及`git diff --check`通过。无GUI修改，未重复开只读候选。

附件根 `C:\Users\Administrator\AppData\Local\Temp\CpuProtocolAudit`：

- `prior-pending-mode-red.log`：3失败/1通过。
- `prior-pending-mode-green.log`：最终10/10。
- `prior-pending-mode-build.json`、`prior-pending-mode-source-state.csv`：命令、产物与构建后采集的独立源码指纹。
- `prior-pending-mode-boundaries.json`：19:07只读核对十原配置/原GPU日志不变，无真实会话/候选/host，109 Stopped/Disabled。

GUID隔离目录由fixture清理；必要C:构建/日志/指纹保留，不重试此前被拒清理。无实机待恢复数值。

## 未覆盖及下一步

本轮只覆盖关联参数仍符合原基线/已知归属的模式未决。真实模式写入造成CPU/Windows等数值副作用、且没有可靠前后证据时仍拒绝，不能把它解释为已知客户端写入。下一步核对现有模式before/post读取及CPU写前证据，补可证明的副作用归属；不猜原厂值，不无故增加已验模式按钮响应延迟。

独立CPU未决、End内NativeModeAttempt、GPU+模式混合及复合/多未决、旧完成计划与新Active、最终日志完成而capture未完成、worker及真实客户端交接仍属阶段3。实机生命周期、逐页最终验收和用户总验收仍待；不安装、不发布。
