# CPU 部分读回下的实时编辑

阶段4入口修复；整个阶段及产品未通过。用户休息期间授权AI可靠验收，禁测/禁止安装发布及每点立即恢复规则继续适用。

## 已取得证据

- 未知 SPL 不再整体拦截独立编辑。基础字段显式 Keep/Set，高级页仅投影编辑行/核心；AC/DC频率和停泊保留完整配对，要求可恢复前值。未知UI不填推荐值，完整预设仍严格校验。
- 六组新方法先红6/6，修复后绿6/6；联合原Bios/全核/18槽位共9方法通过。覆盖稀疏逐核、Keep不派发、缺配对/原值拒绝、0不限、越界及别名冲突。只改客户端，不改服务/协议范围。
- 正式host/GUI会话 `56efc2f1-2945-41d2-b947-552d794b1ed5`，实际CPU页CO八核 −50→−49→立即−50，生产批命令仅CO；独立Pawn只读getter确认目标及恢复。
- 同GUI的AC频率4700→4600→立即4700，独立Windows `powercfg /qh` 确认；DC始终4700、电源方案不变，批命令仅频率对。仅证明设定值，不是实际负载频率/性能。
- 正常托盘退出：Completed、5步Verified；独立八核−50。host正常停止exit0；完整只读后验零差异、十配置原哈希一致、未决0/字段0，FanEC仍未知。未启用本机−30常驻配置。

## 原失败保留

首轮连续独立SMU读取遇到 `curveOptimizerSmuStatus:D5`；生产−49已Applied，首次−50恢复遭06后RolledBack，finally经原GUI恢复−50并独立确认，未开始其他点。故障证据不计通过。结合时序推断测试侧并发邮箱读取造成争用，未据此更改生产驱动；改为生产事务结束后单次独立读取，确认轮目标/恢复均通过且未决0。原异常、回滚日志、finally恢复及后续鲜读保留。

## 本轮后续显示修复

实窗发现单改频率会把CO编辑方式重置为“沿用BIOS”。只在本次确有CO请求时更新方式；频率/SMU等独立编辑保持现选方式。补入原方法的保持断言，真实红测后最终同9方法通过。最新候选实际窗口：保持焦点将频率草稿4.6→4.7后提交，形成无改动计划；CO仍“全核统一”、原权威日志哈希未变，实窗截图已检查。无新数值写入，不重复已通过往返。

最终源码/8产物为本目录 `sources-current.csv`、`build-current.json`；方式保持证据在后续单元 `C:/Users/Administrator/AppData/Local/Temp/XisuraGpuUiExit-20261020/` 的 `cpu-mode-keep-result.json`、`cpu-mode-keep-ui.json`、`cpu-ui-restored.png`。该单元沿用同一原恢复权威、新正常会话，继续GPU集中生命周期；不能把CPU原会话已停止说成后续host也已停止。

## 附件

`C:/Users/Administrator/AppData/Local/Temp/XisuraCpuPartialLive-20261020/`：

| 文件 | 范围 |
|---|---|
| build.json / sources.csv | 实际数值点使用的8产物/源码冻结；后续方式显示修复将另记最终产物 |
| red.trx / final.trx / mode-red-2.trx / mode-final.trx | 首红、9方法联合绿、显示方式真实红测及最终9方法；mode-red.trx为补断言前未检出，不当作红证据 |
| ui-co-confirm-* / ui-frequency-* | 实际UI目标、独立恢复、会话/时间与原日志 |
| ui-co-failure.txt / ui-co-finally-restored.json / co-fresh-after-interruption.json / actual-ui-command-log.txt | 首轮异常和恢复；不伪报该轮通过 |
| cpu-ui-restored.png/json | 已实际检查窗口；此图仍显示待修的CO方式重置 |
| exit-*.json / exit-result.json / host-exit.json | 原会话正常退出/5步Verified、host正常停止 |
| baseline-before.json / baseline-after-1.json / after-result-1.json | 独立完整前后零差异；不证明未知风扇或负载稳定性 |
| before.json / original-configs / probe-inputs.csv | 准确原配置、同原恢复权威和只读探针输入；原配置未变，无需覆写 |

稀疏逐核仅隔离覆盖，尚无实际非对称逐核UI证据；DC/Boost/电源方案/停泊/PBO及其他数值点仍待。禁止用本轮两点覆盖整页/阶段验收。
