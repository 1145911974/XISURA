# 阶段3：未改写EC及历史终态记录衔接

2026-10-17 18:21。10项隔离回归通过；全为注入假EC/MI及临时日志，没有打开本机原生驱动或修改实机参数。阶段3尚未完成。

## 结果

- 既有Unchanged路径无需生产修改：恢复重开后验证原寄存器，保留Unchanged；原目标为0或外部非零目标20时均零EC/固件值写入，保留外部目标。原目标为自动零值的整机会话可完成，原Unchanged证据不伪造为Released。
- 复现历史EC终态记录阻断新会话仅固件恢复：原静态判定要求日志完全没有EC记录，即使记录属于已完成归档的旧会话也拒绝。新增provider/runtime正向测试先失败。
- 现在允许同设备、不同client session、EC终态的历史记录作为候选；实际恢复前必须使用既有`VerifyArchivedFanEcAsync`核验原会话Completed、设备键及身份、恢复步骤Verified、归档EC记录与原日志精确相等。仅凭终态标志不放行。
- 普通End、跨服务恢复准入以及provider原生恢复均接归档检查。坏归档在跨服务恢复写入任何组前拒绝；新会话只恢复自身固件，不重开、不改写、不替换旧EC记录。

`IsFanFirmwareOnlyRecovery`仅判定分支候选，历史记录校验由`VerifyFanFirmwareOnlyHistoryAsync`执行；当前涉及写入的入口均接入。普通旧租约仍无新epoch授权，未接自动worker。

## 验证

新4方法：

- `Fan_archived_ec_provider_requires_exact_completed_archive_before_firmware_only_restore`：完整归档通过；缺失、错配、非终态拒绝，旧EC记录保持。
- `Fan_unchanged_provider_preserves_external_targets_without_ec_or_firmware_value_writes`：自动0及外部20原目标均不改写。
- `Prior_archived_ec_restore_checks_archive_before_any_dispatch_and_preserves_old_record`：原服务/客户端归属保持，坏归档不触发其他组写入。
- `Prior_unchanged_fan_restore_retains_unchanged_ec_proof_and_completes_session`：自动零目标下整机会话完成，Unchanged原样保留。

加`Fan_provider_`四项、`Fan_firmware_only_`两项，共10/10；Service/依赖编译成功，`git diff --check`通过。4项新测试先2通过/2失败；归档衔接修复后10项通过，普通End补齐同一校验后重跑相同10项通过，没有扩展方法矩阵。

附件位于 `C:\Users\Administrator\AppData\Local\Temp\CpuProtocolAudit`：

| 文件 | 用途 |
|---|---|
| fan-terminal-history-red.log | 首次测试辅助代码编译错误，已修，不是行为红测 |
| fan-terminal-history-red-tests.log | 行为红测，4项中2通过/2失败 |
| fan-terminal-history-final.log | 归档衔接修复后10项通过 |
| fan-terminal-history-exit-final.log | 普通End接同一归档检查后最终10项通过 |
| fan-terminal-history-build.json | 最终命令、产物/源码指纹，指纹为构建后采集 |
| fan-terminal-history-source-state.csv | 独立源码快照，后续不得覆盖为其他构建输入 |
| fan-terminal-history-boundaries.json | 18:21十原配置/原GPU日志不变，无真实会话/候选/host，109 Stopped/Disabled |

GUID测试目录由fixture清理；必要C:构建/失败日志/最终证据保留，不重试此前被拒的清理。

## 仍待

Unchanged只证明未接管，不代表外部非零目标已交回自动。此时provider保留外部值，整机退出仍要求可核验的自动目标，不假报恢复完成；本轮整机正向只验原自动零值。

原手动风扇未决、原生GPU/CPU/模式及复合未决、旧完成计划与新Active衔接、日志完成但capture未完成、worker及真实客户端交接仍待阶段3。实机生命周期和逐页最终验收未完成，不安装、不发布。普通数值测试后立即恢复试前原值的规则继续有效；本轮没有实机待恢复数值。
