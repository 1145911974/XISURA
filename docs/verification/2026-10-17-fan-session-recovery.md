# 阶段3：原生风扇恢复接入整机会话

2026-10-17 17:29。隔离验证通过，不代表原生驱动在本机加载、实机风扇效果或整个阶段3通过。全部端口/MI为注入假设备，没有打开本机原生驱动或调节参数。

## 已打通范围

- provider在原Closing capture、原设备/会话/父操作授权下，使用原EC检查点恢复；先释放EC控制/目标，再恢复启动前固件强冷标志。原scope及baseline保留，不用新epoch改写旧归属。
- 完成EC释放后才允许固件恢复，写前日志及观察结果保留；外改、capture缺失或无原授权在值写入前拒绝。固件实际写入后丢读回时保留Unknown，重试验证现值，不重复已完成EC或固件写入。
- 整机退出步骤接入原生provider恢复，恢复后核对EC、固件及计划；失败沿同一退出父操作续跑。完成后原capture/EC/固件证据归档，新Begin使用新会话。
- `PriorExitTargetsMatch`原要求fan目标为null，但BuildExitPlan生成`Set("Auto")`，首次执行可通过、重试却拒绝原计划。现精确比较Auto目标，原固件标志和计划状态检查继续保留。
- 取消后保留的EC写回调此前绑定旧取消令牌，重试无法继续。补入现有重试方法先红复现；回调改为使用经原身份/父操作校验后的当前重试令牌，原电源生命周期及可撤销授权检查保留。

## 验证

同一既定10方法最终全部通过，Service及依赖编译成功；相关测试名称见[当前执行位置](../progress/CURRENT-TASK.md)。覆盖原固件0/1、EC失败后重试、中途取消后重试、授权/外改拒绝、固件确认丢失、原操作保留及归档、新Begin和原Closing计划续跑。重复红绿未新增方法矩阵。

日志均在 `C:\Users\Administrator\AppData\Local\Temp\CpuProtocolAudit`：

| 附件 | 结论 |
|---|---|
| fan-provider-recovery-green.log | 最初provider四项通过 |
| fan-runtime-recovery-green.log | 历史失败，文件名green不代表通过；原计划Target校验拒绝 |
| fan-session-recovery-final.log | Auto目标修复后10项通过；尚未覆盖取消扩展 |
| fan-provider-cancel-red.log | 中途取消后再试失败，证明旧令牌回调问题 |
| fan-session-recovery-cancel-final.log | 最终10项通过，包含取消扩展 |
| fan-session-recovery-boundaries.json | 17:29十配置/原GPU日志哈希不变，无真实会话、候选、host，109 Stopped/Disabled |
| fan-session-recovery-build.json | 最终命令、结果、源码指纹及当前Service/Tests产物身份 |

`git diff --check`通过。GUID隔离目录由fixture清理；必要C:构建、失败/最终日志保留，供复用和故障对照；未重试此前被拒的递归清理。

## 仍未完成

本轮正向路径要求完整、匹配的原EC记录，原固件为1时还要求原固件恢复记录。仅固件、缺EC、Unchanged及原手动风扇未决操作仍需按实际情况闭合，不能用本报告代替。原生GPU待办、CPU/模式/复合未决、旧已完成计划与新Active衔接、日志先完成但capture未完成的边缘、worker调用及真实客户端交接仍排队阶段3。普通旧租约不获新授权。实机生命周期、逐页最终验收、用户总验收仍待；不安装、不发布。
