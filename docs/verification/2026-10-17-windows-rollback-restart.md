# Windows确认回滚中断接续

2026-10-17 21:57，阶段3进行中。3新＋7旧共10方法通过；仅fake provider，未启动真实候选、未写本机参数、未安装发布。

## 修复与范围

原归档仅保存Attempt/Prior，没有失败请求前的字段Owner，不能在中断后猜原归属。现在将准确PriorFields及PriorScopeHash加入派发前WindowsPendingWrite，随原控制日志WindowsWriteProofHash绑定；可空新属性在空值时不序列化，保留旧证明格式。前态由原跟踪调用显式传入，不引入全局可重放授权。

重启接续先校验原capture、设备/进程/启动及电源连续性、原父操作、命令字段集合和完整hash。Windows文件必须精确等于原Attempt或按原Prior回退后的版本；两轮新鲜核对每方案本次索引Before及原选中方案，再核对其余字段/未启用方案。受限内部恢复只回退元数据和原字段归属、结清失败父操作，然后按原启动基线执行独立退出计划；不重放失败调参。归档不覆盖、不删除，部分失败保留原恢复路径。

仅消费Windows-only单父操作的可靠确认归档。旧记录缺PriorFields、未知/损坏前态仍拒绝；CO/OEM/NativeMode混合、复合/多父操作及worker调用不在本次通过范围。

## 验证

- 新方法1：有/无原归属，归档后scope回退前/后两个真实持久化边界；由实际派发时原控制日志重建中断状态，最终两方案回精确首基线，断言不重放原OperationId。
- 新方法2：接续后退出DC恢复失败，原失败请求先结清，新退出父操作保留；换runtime继续退出，不丢恢复计划。
- 新方法3：缺前态、归属篡改、Prior篡改、未启用方案外改、客户端仍运行时零硬件写入；原父操作保留。
- 旧回归：Windows正常返回确认3方法＋跨方案CPU未决4方法。合计10/10，退出码0。

首轮红日志：前两方法复现不能接续；负例方法因旧格式缺owner前态在测试修改点出现NullReference，不能将该失败宣称为产品拒绝故障。后续实际加入绑定前态并完成全部正/反例。

## 附件与边界

`C:/Users/Administrator/AppData/Local/Temp/CpuProtocolAudit/`：`windows-rollback-restart-red.log`、`windows-rollback-restart-targeted.log`、**`windows-rollback-restart-final.log`**、`windows-rollback-restart-build.json`、`windows-rollback-restart-source-state.csv`、`windows-rollback-restart-boundaries.json`。构建元数据含准确命令、3 DLL和构建后836源码指纹；当前输出保留供后续集成，未重复清理被拒路径。fixture自清临时目录，无真实数值测试，因此没有本机试前值恢复动作。

21:57只读边界：10原配置及原GPU日志哈希保持，无真实会话文件、候选/host为0，109 Stopped/Disabled。Service/Tests按源码变更重建，ControlCenter未构建或运行；不等于完整实机生命周期通过。

下一批集中处理NativeMode/OEM与CPU副作用混合及复合未决，再完成旧计划/新Active、完成空隙、worker/客户端交接。Luna仅按[独立执行书](../progress/delegation/luna-max-execution.md)整理证据和待验清单，不改主线源码或主账本。
