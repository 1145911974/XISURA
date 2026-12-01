# 复合预设CPU未决与模式副作用恢复

2026-10-17 22:17，阶段3进行中；5新＋5旧共10方法隔离通过，未实机调参、未开候选、未安装发布。

## 具体行为

原ApplyControlRequest只留下父操作Kind，CPU子命令缺派发前准确标记；出现未确认写入后仍可能进入下一页面。新增PendingControlStep记录准确命令/子ID/会话/字段集，CPU批计划及Windows证明归属原父OperationId。仅当前CPU步骤的字段参与恢复，其他已确认归属继续保留；命令目标、字段、当前状态、原身份和模式确认须匹配。

编译器补齐的另一侧Windows值也进入真实命令目标与归属，不再仅记录原选择器里显式出现的字段。CPU字段完整保留WriteBefore、逐核/Boost精确Before/Target和最终读回。RecoveryRequired后停止后续页面。已可靠确认的同父模式步骤可与CPU恢复共存；CPU请求内覆盖的CO副作用必须有模式后准确Before，不推断未记录的OEM标量。

同服务End现可先结清已证明的CPU未决，再执行独立退出计划；跨服务接续复用相同恢复器，不重放整份预设。CPU只恢复成功一部分时仍保留原父操作。Windows确认归档文件名改按原父ID，字段集合按当前步骤核对；不以本次旧回归概括复合混合RolledBack已通过。

## 验证与限制

5新方法：

- CPU中断时保留之前手动灯光（或原灯光），后续灯光页不执行；重启接续后频率、CO、灯光回精确启动值，不重放原预设。
- 同父模式先确认，fake模式将CO改为−10，CPU步骤请求−5；原−10逐核Before在派发前落盘。DC恢复失败仍留原父操作，换runtime续跑后退出回fixture原值和原模式。
- 命令/字段/原父ID、Windows hash、CO目标在首个CPU派发前已经落盘。
- 缺子步骤、字段集或命令目标篡改、外部CO−7均零写，原父操作保留。
- 同一服务无需重启即可执行End并恢复原CPU/Windows/灯光。

5旧方法：独立CPU部分恢复、模式＋已拥有CPU/GPU/灯光、跨方案全部前缀、确认归档中断、编译预设/NoMutation。最终10/10退出码0。

测试fixture最初缺完整预设payload，后续又发现编译器按页面排序，不能用请求数组顺序声称同父灯光已先完成；均已更正。早期失败日志不是有效的原产品故障复现证据。最终灯光前态由真实手动请求建立，同父前置步骤由真实模式请求建立，未伪造成功步骤。

附件位于`C:/Users/Administrator/AppData/Local/Temp/CpuProtocolAudit/`：`compound-cpu-red.log`、`compound-cpu-targeted.log`、`compound-cpu-targeted2.log`、`compound-cpu-targeted3.log`、**`compound-cpu-final.log`**、`compound-cpu-build.json`、`compound-cpu-source-state.csv`、`compound-cpu-boundaries.json`。4 DLL（含变更Contracts）和838源码指纹构建后采集；Service的Hardware副本已核对，ControlCenter未构建/运行。保留当前必要输出及日志供集成；fixture自清，无本机数值需恢复。

22:17只读核对10原配置/原GPU日志哈希不变，无真实会话或候选/host，109 Stopped/Disabled。

尚未闭合：复合GPU/风扇/灯光正在写的子步骤、未知OEM/原生CPU批NativeMode混合、自动化归属、多父操作、完成空隙和worker/客户端交接。PendingStep已通用落盘，不代表这些恢复分支已开放或通过；证据不足仍拒绝。下一批先接复合GPU/风扇及前置CPU归属，再进入完成空隙/后台集成，Luna并行整理不改主线源码。
