# HOME-06/07：反向GUI入口及立即恢复

2026-10-25。阶段4仍 **1/6**，仅LIFE4-03完成；H08c仍10/18流程观察。本轮补齐HOME-06触控板、HOME-07 Fn的反向GUI入口，不宣称实体效果或最终用户验收完成。

## 实际结果

复用当前正式候选，无参数启动真实GUI；未改产品源码、未重建。正式会话 `577a178b-efd6-412a-84d9-9ade1af900da`，服务实例 `bb716d88-52a6-4cc1-b2c6-42169e332eb9`，Host16440、GUI22232的路径/出生时间与Active绑定已核。

两个点串行执行，各自鲜读method11/12原byte均0。GUI 0→1仅作为反向入口前置；GUI 1→0即本点恢复路径。每次点击独立日志游标、唯一新OperationId，`Applied/Changed`、无错误；独立CIM确认目标及另一开关不变。没有使用独立写回兜底冒充GUI反向通过。

| 点 | 前置GUI操作 | 反向GUI操作 | 反向服务耗时 | 前置目标确认后至恢复游标 |
|---|---|---|---|---|
| Fn / method11 | c68cafbe-f529-4f4d-8188-d0cf6c1a5fe0 | 4345d611-3b4b-4b6d-97da-8d93872bc7fe | 89ms | 488.7287ms |
| 触控板 / method12 | 552a83e4-08dc-4494-8df1-63e2efbed084 | 54a2ab4f-7656-4d1d-a644-c566ba912d2c | 82ms | 450.4838ms |

表尾时间从前置目标独立确认到反向日志游标，不是硬件整体切换延迟。反向后分别独立确认两byte为0，再做下一点。主代理已查看两份恢复后实际窗口截图，UI均恢复；未发送实体按键或触控输入。

正常TrayExit后同会话Completed，5步Verified、GPU ready；后台由原supervisor正常停止，记录exit0，候选/管道0。最终独立状态为Balanced、PPT65W、八核CO−50、常亮橙色#FF7F00/亮度3/速度1/Logo开；AUTO与四Follow仍关，revision44。未安装、未发布。

## 独立复核及GPU差异

主代理独立审计8帧：7组controls逐组相同；WindowsSchemes为空、OEMConfiguration/OEMConfigurationError为null，均未采集，不能证明Windows每方案或OEM实际状态保持，见[证据范围纠正](2026-10-25-snapshot-evidence-scope-correction.md)。GPU除观察时间/基础频率外所有标量相同，127节点电压与可编程offset逐索引相同。基础频率共409条跨帧差异（同节点可在不同帧重复计数），差值−30/−15/+15/+30MHz；完整差异保留，不称整个GPU快照零差异，不写GPU补偿，变化原因未证。

生产`NvapiVfInterop.ReadCurve`与`ReadDeltas`分别读取BaseMhz和可编程偏移。此边界沿用[历史GPU差异记录](2026-10-21-gpu-bound-target-unit.md)，没有设置频率容差，也没有放松可编程字段比较。首次只发现6节点±15，后续帧差异数量及幅度增加，均如实保留。

1319输入/967产物SHA及长度全部不变。旧执行清单11项按冻结原脚本映射核对、v2清单3项和v3清单5项均匹配。17文件边界仅3个合法会话/journal推进、其余14原SHA保持；旧Completed归档及绑定验证通过。

最新准入边界：`C:/Users/Administrator/AppData/Local/Temp/XisuraQuickReverseGui-20261025/latest-gui-admission/completed-boundary.json`。后续不得继续使用post-CO旧边界作为当前会话文件hash。

## 前检失败保留

1. 首次Fn前检把CIM布尔`ReturnValue=true`按数值非0误拒，尚无日志游标/GUI点击。保存原执行脚本与结果，修正为严格布尔成功判定；保存响应可复现，false/null/数值/字符串均拒绝。
2. 同会话resume的完整GPU节点比较发现基础频率差异；退出前检也因此拒绝，尚未点击开关或退出。保留原失败及完整快照，核清字段来源后，仅本轮验收脚本改为精确比较可控字段并单列基础频率差异。未改生产代码、原记录、session或epoch，未重启候选。
3. 一次只读审计命令因PowerShell的`r`别名指向Invoke-History失败，未执行硬件操作；改为明确函数名的独立审计脚本后通过。

## 留存与剩余

证据根 `C:/Users/Administrator/AppData/Local/Temp/XisuraQuickReverseGui-20261025`，最终独立审计 `independent-root-audit.json`。必要原始帧、请求/回包、日志增量、失败版本、恢复截图及回退边界保留；仅删除本轮自生成且确认0字节的host.stderr.log，无构建缓存生成。

HOME-06/07反向GUI入口缺口已关闭，不再重测同点。实体触控/Fn组合键效果及最终候选/用户总验收仍待；Fan/OEM精确逆合同、跨模式8槽、Turbo子档与全部跟随生命周期未因此通过。
