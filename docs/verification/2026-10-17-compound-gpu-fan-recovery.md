# 复合GPU/风扇未决接续

2026-10-17 22:30，阶段3进行中。5新＋5旧共10方法隔离通过；没有实机参数写入、候选启动、安装或发布。

## 修复

将现有PendingControlStep验证扩展到GPU核心/显存/VF及风扇子步骤；仍核对原父操作、准确子ID/字段集/命令目标、完整当前状态、同父已确认模式、原session/设备/epoch/归属。GPU原生StepId按真实子命令匹配，不将前置CPU和已完成GPU字段误算为当前未决字段。

风扇前置GPU记录须与已经确认的完整GPU目标一致：原生记录身份、适配器和核心/显存/127点均匹配；随后已有新鲜状态检查仍逐域执行。不能仅凭存在一份GPU记录就认为步骤完成。恢复只处理原子步骤，再独立退出；不重放CPU或整个预设。同服务End增加已证明的风扇未决恢复入口，已完成步骤清PendingStep。

## 证据

5新方法覆盖：

- 模式先确认、CPU已生效，GPU核心/显存/VF分别中断：按原父/子记录恢复，后续灯光未执行，最终CPU/Windows/模式回启动值，GPU按官方零偏移/零VF退出。
- GPU恢复已写完但确认丢失：原父操作保留，换runtime续跑不重复原生恢复写入。
- 同父CPU和完整GPU先完成，固定风扇写入后中断：原EC/固件记录恢复，同服务及新服务退出均回准确CPU/Windows、官方GPU、EC自动及原固件标志。
- 风扇恢复失败：原父操作保留，换runtime重试完成。
- 字段集/命令目标或已完成GPU检查点矛盾：原日志可正常解析，派发GPU/Fan恢复前拒绝，零写且父操作保留。GPU检查点使用合法但与已确认目标不符的VF点，避免仅证明反序列化失败。

旧回归5方法：复合CPU保留灯光/停止后续页、模式后CO精确前态、手动GPU三种操作、手动风扇三种操作、风扇外部/未知拒绝。最终10/10退出码0。

测试初稿VF payload与Settings不一致已修正；之后有效红日志复现恢复拒绝。GPU fake最初未启用RecoverOnRequest，已按原手动GPU测试契约修正；不把该fake拒绝归为产品故障。风扇EC/固件WAL由fixture在fake实际写前记录，native恢复使用原有fake完成器；不是实机或新的真实EC总线证明。

## 附件与边界

附件目录`C:/Users/Administrator/AppData/Local/Temp/CpuProtocolAudit/`：`compound-gpu-fan-red.log`（fixture错误）、`compound-gpu-fan-red-valid.log`、`compound-gpu-fan-targeted.log`、`compound-gpu-fan-targeted2.log`、`compound-gpu-fan-final.log`、**`compound-gpu-fan-complete.log`**（最终10方法，新增零Fan派发断言）、`compound-gpu-fan-build.json`、`compound-gpu-fan-source-state.csv`、`compound-gpu-fan-boundaries.json`。4 DLL及840源码指纹构建后登记，源码未变可复用；ControlCenter未构建/运行。保留当前必要产物及小型证据供后续集成，fixture自清，没有本机试前数值需恢复。

22:30核对10原配置/原GPU日志哈希不变，无真实会话/候选/host，109 Stopped/Disabled。只读边界不代替实机调节恢复验收。

剩余：灯光正在写的子步骤、自动化归属/多父、未知OEM/原生CPU批NativeMode混合、完成空隙、worker/客户端交接。此次没有打开这些分支；未证明的情况保留待办，阶段3未完成。
