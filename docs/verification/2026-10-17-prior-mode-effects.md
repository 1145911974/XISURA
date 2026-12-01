# 阶段3：模式写后CPU副作用及混合GPU续跑

2026-10-17 19:20。10项隔离回归通过；全部是假provider/MI/GPU与临时日志，无实机数值写入。阶段3尚未完成。

## 复用现有证据

退出流程原有模式步骤在成功后，会把实际CPU写后值及精确CO/Boost详情保存为后续步骤Expected，Target仍为本次启动前可靠值或设备绑定退出目标。本轮复用这些检查点处理副作用，没有给主页模式命令增加CPU读取或改动其快速路径。

隔离场景：启动CO−50，用户调为−5；退出模式恢复产生CO−10副作用，写后快照保存−10，CPU恢复暂时失败。新服务依据原快照恢复至原−50，不猜厂商模式默认值。另覆盖相同End父操作同时持有已Verified模式记录和GPU中断记录的场景。

## 修复与归属

- 新增原End模式记录与计划的对应校验：原服务/epoch/SID/客户端/设备、OriginalBefore与计划Expected、Target与计划目标、合法Observed；Verified模式必须有Target观察确认。
- 修复原来忽略外来NativeModeAttempt归属的缺口：红测中错原服务记录曾被接续并产生写入；现在先拒绝，原值/原记录保留。
- GPU+模式混合记录仅在原模式步骤Verified且上述校验通过时接续；不重放已Verified模式，GPU仍按原attempt/原计划恢复。
- CO检查点必须具备原ExpectedDetails及与Target一致的逐核键；Boost必须保留原AC/DC双模式。拒绝降级用单一标量证明精确恢复。
- Mode步骤未保存写后参数、CPU值无法与原Expected/Target对应时继续零写拒绝；不凭模式相同推断参数来源。

## 验证

新4方法原先2通过/2失败，修复后加`Prior_exit_gpu_`四项和原生模式写前/身份epoch两项，共10/10：

| 方法 | 范围 |
|---|---|
| Prior_mode_exit_uses_saved_post_mode_cpu_values_and_restores_exact_original_curve | 模式写后CO副作用按原快照恢复，Windows频率恢复，Verified模式不重写 |
| Prior_mode_and_gpu_exit_attempts_resume_same_parent_without_replaying_verified_mode | 模式+GPU混合原生记录、原End ID保留、精确CO及127点GPU恢复 |
| Prior_mode_exit_rejects_foreign_native_scope_wrong_observation_and_missing_exact_cpu_checkpoint | 外来原服务、错误Observed、缺精确ExpectedDetails全部零写保留−10 |
| Prior_mode_exit_without_post_mode_checkpoint_does_not_infer_cpu_side_effect_values | 模式未Verified且缺正确写后CPU值，零写拒绝 |

Service/依赖编译、`git diff --check`通过。没有GUI修改，未重开只读候选；模拟恢复不等于实际性能策略验收。

附件根 `C:\Users\Administrator\AppData\Local\Temp\CpuProtocolAudit`：

- `prior-mode-effects-red.log`：2通过/2失败，含原归属漏检现场。
- `prior-mode-effects-green.log`：最终10/10。
- `prior-mode-effects-build.json`、`prior-mode-effects-source-state.csv`：命令、产物和构建后采集的独立源码指纹。
- `prior-mode-effects-boundaries.json`：19:20十原配置/原GPU日志不变，无真实会话/候选/host，109 Stopped/Disabled。

GUID测试目录由fixture清理；必要C:构建/失败日志/最终证据保留，不重试此前被拒清理。本轮没有实机待恢复数值。

## 剩余及边界

直接模式未决只有Before/Target且没有数值写后快照时，真实CPU/Windows变化仍不可归因，继续拒绝；本报告不概括为所有模式副作用可恢复。独立CPU未决、逐核/ACDC部分恢复、复合/多未决、旧完成计划与新Active、最终日志完成而capture未完成、worker及真实客户端交接继续阶段3。

实机生命周期、逐页验收和用户总验收仍待；不安装、不发布。原生调用与跨进程外改非原子，同值外改不能归因。
