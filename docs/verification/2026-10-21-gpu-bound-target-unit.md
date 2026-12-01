# GPU 实时目标绑定：单点效果与恢复

状态：GPU-09 当前模式启用点的目标与独立恢复有证；父观察脚本失败保留。完整键盘／跨模式跟随、全部调度退出及阶段4未通过。无生产代码修改、无新构建、无安装发布。

缓存：`C:/Users/Administrator/AppData/Local/Temp/XisuraGpuFollowBoundTarget-20261021`。
前置：[实时目标准入审计](2026-10-21-gpu-bound-target-admission.md)、[启用等待守卫](2026-10-21-follow-enable-guard-unit.md)。使用后者已验709输入／9产物；不重复10方法与只读窗口。

## 实际目标与归属

- 当前服务 `6d070768-612e-46f5-842e-9fff115ef135`，GUI session `b20d4ff4-6392-4773-8c25-beb0573c391f`。静态生产resolver读取真实snapshot，四次后重启／GUI／动作前快照均绑定Gaming:1、revision2；不使用旧journal的Office身份。
- 七项Settings仅memory Set −1000kHz，其余六项Keep。自动化关闭；CO八核−50、模式Balanced、本机ExitDefaults未激活。
- `gpu-before.json`：22:55:40–41，显存0；`gpu-target.json`：22:55:47–48，NVAPI及签名OEM均−1000。独立Gpu结构唯一差异是MemoryKhz 0→−1000，core／voltage／127偏移／范围／adapter均一致。
- `authority-after/control-execution.json.1.bak`的current：唯一GPU页Gaming槽1／revision2，唯一字段gpu.memoryOffsetKhz；origin modeFollow、同GUI session、baseline0、lastWritten−1000、confirmed、pendingStep空。保留原生产轮换备份，不回滚恢复权威。

## 退出观察失败与真实恢复分开

原`Test-BoundGpuFollow.ps1`的外层Exit-Gui因子进程非零抛出 `Formal GUI exit did not complete; preserve original recovery`；原退出失败不改判，不生成伪造的point-result.json。

Inspector在22:55:54.705写`ui/formal-exit.json`、Exited=true，已越过WaitForExit成功分支；应用日志有Shutdown／ProcessExit。原脚本finally独立捕获`gpu-finally-restored.json`（22:55:55.313–55.912），Gpu所有字段与试前完全一致，OEM core／memory也一致。`point-cleanup.json`记录Attempted／Restored／Exited均true及原异常。

Sol只用纯PowerShell子进程对照，未复现旧LASTEXITCODE误继承；Application事件未证pwsh崩溃。实际Inspector数值exitcode及stderr当时未留存，来源未知。不能把父错误直接归为产品退出失败，也不能称观察脚本通过；不重做硬件点补绿。

## 完整后验及限制

root离线`Verify-BoundEvidence.py`最终结果：

Sol只读窄审后补入会话全部身份／baseline保持、正式退出PID／路径／birth、五步准确key与显存−1000→0、末态mode／Windows／fan owner为空的离线断言；不新增硬件点。MUX、GPU clock提交态／power及预览／fan ceiling等额外前后字段也相同。

| 范围 | 证据结论 |
|---|---|
| Active试前CPU完整字段／8核CO、模式、灯光、strongCooling、activeFanControlPlan、quickSettings | 与独立后验相同；原未知fan plan仍未知，不代表风扇控制达标 |
| Windows方案稳定设置 | 与本轮只读基线相同；未据旧快照写回CPU |
| 独立Gpu完整结构＋OEM稳定字段 | 试前与finally恢复完全相同，OEM仅时间变化 |
| 同原会话恢复权威 | Completed；5个非空步骤全部Verified；gpuReady；current／recoveryScope字段及unresolved均0；原权威当前字节与after副本相同 |
| 14份配置 | 原字节SHA一致，包括ProgramData自动化主文件及三备份 |
| 当前709输入／9产物、冻结E-1802..2317共516条 | SHA不变 |
| 实际进程边界 | `terminal-boundary.json`：候选／后台0 |

Active gpuVf snapshot有39项差异：观察时间1项、38节点BaseFrequencyMhz相差±15MHz（25项+15、13项−15）。127节点电压／偏移与其余GPU字段一致。源码`NvapiVfInterop.ReadCurve`从驱动曲线响应取得BaseMhz，`ReadDeltas`独立读取可编程偏移；本次未改基础频率。差异原因未证，完整差异保留在`bound-evidence-verification.json`，不宣称全snapshot零差异、不据此写硬件补偿。

首次全历史索引核验把旧源码、旧构建和可变进度引用也纳入，96行与历史SHA不同；不能据此推断本轮变更。原失败保存为`bound-evidence-verification-initial.json`。最终将本轮受控状态与已冻结E-1802起证据分别检查，不回写历史SHA或删除失败记录。

本轮仅精确删除已确认无用的两份零字节host.stderr.log；其余准入、失败、finally恢复、纯PS诊断、原配置及原权威副本为验收／回退依据保留。清理结果见`cleanup-result.json`。登记索引见本cache的attachment-index.csv。

下一：不重复当前模式memory-only点。键盘／跨模式跟随需独立满足模式副作用与准确恢复边界；CPU可信原配置getter、EC55/70/02映射与GPU私有协议仍按原门槛处理。未知协议不开放控制，不以单点效果代替70ID／用户总验收。
