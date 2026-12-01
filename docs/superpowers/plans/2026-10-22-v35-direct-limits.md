# V35直接有效限制 Implementation Plan

执行结果2026-10-22：步骤1–4后台接线及只读host集成完成，Hardware2＋Service8＝10/10、716输入稳定；实际host读取120W／99°C、17原件不变。见[报告](../../verification/2026-10-22-v35-direct-limits.md)。真实写guard关闭，页面逐字段接入、实机效果／准确恢复、SPL／Fan及完整阶段4待完；下方执行前计划不当作实机通过证明。

**Goal:** 接通PPT／温限的操作持久化、失败及退出恢复，复用V35 MP1 3E／3F；不触OEM配置／CMEN／模式，不扩其他高级权限。
**Architecture:** 现有Advanced plan保留IPC格式；内部拆成`pptWatts`／`mp1TemperatureC`独立scalar。未知高级字段留在不可写aggregate，不丢弃。复用control-execution journal、owner、PendingCpu与退出计划，不增store/worker/驱动。真实写能力保持关闭，待完整效果及立即恢复准入；此单元仅隔离验证，不写本机数值。
**Tech Stack:** C#、现有MSTest、PawnIO、AtomicJsonStore。

1. Transport：snapshot携带PM版本；540105 PPT明确MP1 3E，温限3F，保留540108路由。捕获原PPT需能唯一还原整数mW；拒绝非有限／不精确值。恢复允许可靠原值超出输入范围，不走OEM整瓦路径。2方法RED→GREEN，fake bus证明无OEM访问。
2. Compiler：拆分Set/Official/Keep；Read／Commands／CpuFields／IntendedValues一致，显式冲突拒绝。字段cap分别只读、unknown不开放；验证／范围及热保护保持。2方法验证fractional、residual、Keep／Official与冲突。
3. Runtime：逐字段WAL及首次Baseline；正常退出同消息恢复。PendingCpu独立验证scalar Before／Target／合法batch中间值，不能因Windows proof或空index绕过；外部漂移拒写并保留原parent。退出PPT用double，不受Windows scheme归属限制。最多4方法涵盖正式End、restart pending、external、partial恢复续跑；共≤10方法。
4. Root窄审调用链和持久证据；定向联合测试、必要host重建／只读集成。冻结变更及产物，更新CPU页／CURRENT文件和证据，不重复旧GPU／灯光／恢复矩阵。全软件阶段4、SPL／Fan及用户总验收继续待完，不安装发布。

依据：上单元`XisuraV35EffectiveLayout-20261022/{firmware-field-contract,direct-smu-alternative}.md`；本单元`XisuraV35DirectLimits-20261022/runtime-map.md`。旧OEM setter及其guard保留，直接路径不混native-mode操作；模式／COMM覆盖后按fresh live归属处理，不能持续争抢。
