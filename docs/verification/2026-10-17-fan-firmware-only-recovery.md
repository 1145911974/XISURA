# 阶段3：仅固件风扇恢复

2026-10-17 18:11归档。代码及10项隔离测试已完成；本次接续复用原测试结果，不重新构建。全部EC/MI为注入假设备，未打开本机原生驱动，未调整实机参数。

## 问题与最终行为

关闭强冷或在EC接管前中断时，可能只有原固件标志1→0的写前记录，没有EC接管记录。原恢复入口一律要求EC记录，导致合法的固件恢复被拒绝，无法完成会话。

现在仅在capture原强冷为true、原固件记录OriginalBefore=1且完整scope匹配、原日志中没有EC记录时，才走仅固件分支。仍要求Closing、原退出父操作、身份/生命周期和原日志归属。只恢复原固件标志，绝不创建EC传输、虚构EC归属或清除外部EC目标。

退出步骤保存`FanFirmwareOnly`，仅fan步骤可使用。跨服务Closing续跑重新用原日志推导并比较该标志，不单凭计划文件放宽恢复。此分支恢复确认要求原固件实际读回true和无客户端风扇计划；不要求虚构一个EC零值读回。普通EC恢复路径继续检查EC释放及原初始化位。

首次恢复、同父操作失败重试、实际固件写入后丢失确认、归档及新Begin均已隔离串联。丢失确认后重试只观察现值，不重复写入；原固件记录及scope保留，EC记录保持null。无可靠证据或外部固件值异常时，零值写入并保留原日志。

## 调用边界复核

- 两个BuildExitPlan调用点：普通End与内部PriorRestore，均从原session和原saved journal计算分支；没有默认参数掩盖漏接。
- Active准入与Closing原计划续跑均使用同一原记录判定。非fan步骤不能携带该标志，续跑时必须与原记录一致。
- provider在授权、capture、父操作与原固件检查通过前不进入恢复；仅固件分支拒绝已有transport/activePlan/touched/strongCoolingActive，不替其他EC所有者清理。
- 固件写前仍通过原日志落盘，丢失确认保留Unknown。普通旧租约与新epoch无新增授权，worker尚未自动调用内部恢复入口。

以上是源码调用边界复核；不能代替并发外部进程下的原子CAS保证，同值外改仍无法归因。

## 测试与附件

新3方法：

- `Fan_firmware_only_provider_restores_or_reconciles_without_opening_ec`
- `Fan_firmware_only_provider_rejects_missing_evidence_and_external_flags_without_mutation`
- `Prior_firmware_only_restore_and_retry_archive_without_inventing_ec_ownership`

加既有`Fan_provider_`四项、`Prior_native_fan_`两项及`End_restores_original_firmware_cooling_flag_after_enabling_or_disabling_and_retry`，最终共10/10通过，Service及依赖编译成功。新正向provider和runtime先红，拒绝分支先通过；修复后整组通过。本次未再次运行测试或构建。

附件均位于 `C:\Users\Administrator\AppData\Local\Temp\CpuProtocolAudit`：

| 文件 | 状态及用途 |
|---|---|
| fan-firmware-only-red.log | 3项中2失败/1通过，证明原合法恢复被拒绝 |
| fan-firmware-only-final.log | 中途编译缺参失败，已修；文件名final不代表通过 |
| fan-firmware-only-green.log | 最终10/10通过；本轮复用 |
| fan-firmware-only-build.json | 命令、最终产物身份与源码指纹，指纹为构建后采集 |
| fan-firmware-only-source-state.csv | 本单元独立源码指纹快照，避免后续覆盖 |
| fan-firmware-only-boundaries.json | 18:11只读核对10原配置/原GPU日志哈希不变，无真实会话、候选、host，109 Stopped/Disabled |

`git diff --check`通过。GUID隔离目录由fixture清理；保留必要C:日志、指纹和Debug产物用于后续集成，不重试此前被拒的递归清理。

## 剩余范围

仅固件分支目前不接手带历史其他scope EC记录的情况，即使该记录声称终态也不单凭终态跳过归档核验。Unchanged、原手动风扇未决、原生GPU/CPU/模式/复合未决、旧完成计划和新Active衔接、日志先完成而capture未完成、worker及真实客户端交接仍按阶段3队列推进。缺证据分支明确拒绝，不宣称已完成。

实机生命周期、逐页最终验收及用户总验收仍待；不安装、不发布。新增“逐点数值测试后立即恢复试前值”规则继续生效；本轮全为假设备，无实机待恢复数值。
