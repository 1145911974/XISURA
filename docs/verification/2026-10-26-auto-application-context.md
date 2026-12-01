# AUTO-11：自然应用上下文首轮未通过

- 使用原已运行 Explorer 后台上下文，不启动目标应用，不修改阈值/计时；复用已冻结候选。
- run1被合并监护断言拒绝：`Unexpected hardware page/field/CPU/Windows/unresolved operation`。`Accepted=false`，未计通过。
- 未保存失败瞬间journal，无法确认具体命中分支。退出后滚动备份存在原生模式在途记录，但不能作为失败瞬间证据或放行依据。
- 立即禁用及真实TrayExit：同会话17/17 Verified、GPUready、HostExit实测0；独立13组控制通过。`FullGpuSnapshotEqual=false`，不宣称GPU完整快照相等。
- 五配置按独占CAS恢复原字节；17当前原件/副本SHA一致。本次仅复核已有证据与清单，未重跑硬件测试。

## 最新恢复边界

`C:/Users/Administrator/AppData/Local/Temp/XisuraAutoApplicationContext-20261026/candidate-admission/auto-toggle/run1/completed-boundary.json`

会话`91f365f3-b23c-4007-b21f-9ff8031fe98b`。本边界替代OptionsSave run2作为后续准入输入；旧失败与原证据保留。

## 接续

新版本监护先保存失败原journal及分支布尔值；再按操作/服务/会话/epoch/owner/目标验证原生在途身份，有界观察，持续未知或失败立即恢复。合法performance/lighting副作用需逐字段证明归属；pages、CPU batch及Windows写入限制不直接放宽。不得通过删除检查解决。

SET-06新增退出保留开关已有8服务+1偏好方法和实际设置页验证；1326源码输入、1008候选产物复核零差异。连后台保留退出/重开及实机风扇保持仍待集中验收，不外推通过。阶段4仍1/6；其他原待项保留，不安装、不发布。

## 追加：run2准入停止、run3低负载门拒绝

- v3保留原拒绝条件，新增失败原journal/会话/遥测/分支布尔值。离线1方法通过：健康日志可通过，旧WAL及6类越界仍拒绝；修正`Where-Object -notlike`参数空格。未修改产品源码、未重建候选。
- run2在候选启动前发现PPT由历史120W变为65W，其余12组相同；GPU99节点基础频率变化单独记录，电压/偏移一致。无Host/GUI、无启用、无写入，未按历史值覆盖当前状态。
- 管理员只读连取两次：当前13组稳定，仅PPT相对旧边界变化；17原件不变。`current-baseline/confirmation.json`准许以当前65W为试前状态。非管理员`current-baseline-confirmation.json`硬件字段不完整，仅作失败观察，不用作准入。
- run3采用当前准确基线，正式候选/后台均实际启动；应用规则及映射仅在AUTO关闭时准备。10秒内未获两份合格低负载样本，未启用AUTO，generation0，未执行模式切换。入口遥测CPU占用缺失/时间戳为默认，GPU占用45%；失败瞬间逐样本未保存，不能断言门限失败期间始终为该数值。
- 立即真实TrayExit：会话`b397069d-521b-4676-b115-34403d45e7d0`，5/5 Verified、GPUready、HostExit实测0；独立13组准确试前值恢复，PPT65W、CO−50保持。五配置独占CAS原字节恢复；17原件/副本SHA一致，仅3个会话journal合法推进。`FullGpuSnapshotEqual=false`。
- 收尾核对：候选/getter进程0、管道不存在、正式服务Stopped，journal无未决/字段/页面归属。本轮无游戏、跑分、性能轨迹、显示切换、睡眠、重启、安装或发布。
- v5仅补低负载拒绝时的逐样本快照，门槛/等待时间不变；Parser0、233冻结输入零差异，尚未执行。不得按脚本已准备或旧快照推断自然应用触发通过。

最新恢复权威为`C:/Users/Administrator/AppData/Local/Temp/XisuraAutoApplicationContext-20261026/candidate-admission/auto-toggle/run3/completed-boundary.json`，下一点配套`run3/fresh-after.json`；run1仍为历史已完成恢复边界，run2没有创建新会话。

下一：先定位CPU样本缺失的必要证据；实际低负载/新鲜CPU样本满足后，才运行v5取证。原生WAL仍未捕获到准确失败瞬间，不放宽未知记录。SET-06连后台保留退出/重开、Fan/OEM、Turbo子档及其余AUTO/实物/总验收保持待验。阶段4仍1/6。
