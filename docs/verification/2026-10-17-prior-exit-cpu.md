# 退出计划内CPU部分恢复接续

2026-10-17 19:54，阶段3局部完成；最终10方法通过。没有真实候选运行、原生驱动打开、硬件写入、安装或发布。

## 根因与修改

原退出计划已有精确ExpectedDetails／TargetDetails，但只接受整组前值或整组目标。CO写到一半形成逐核混合值时，同服务退出重试及新服务两轮检查都拒绝接续。

复用已有`KnownCpuDetails`，仅在CPU CO／Boost步骤为Applying或Failed、原精确检查点完整时，接受每个核心或AC/DC分别属于原前值／目标的部分态。Pending、Verified或未知值不放行。运行时每步重新读回，provider继续按准确当前值比较恢复；不改原目标、不重建原退出父操作、不放宽普通客户端epoch。Verified的其他步骤沿用原结果，最终仍要求全部目标精确匹配。

Windows Boost的原分方案索引恢复原本已支持AC完成、DC失败后只补DC，本轮新增故障注入证明；没有为此新增生产逻辑。原生CPU provider调用边界仍为`RestoreCpuFieldAsync`中的commandGate／gate、准确当前值核对、逐核或双模式恢复及独立写后读回；此次没有打开该provider。

## 修正旧证据限制

首次新增部分态断言发现测试Provider.ApplyCpu未应用普通NegativeCurveOptimizer及BoostEnabled，旧测试可能只恢复到CO退出目标，未真正形成声称的CO／Boost混合值。已补fake指令语义、全核后叠加逐核及准确BoostEnabled显示；上一单元SeedPendingCpu新增CO偶／奇核、Boost AC/DC及频率实际部分值断言。

旧`prior-pending-cpu-final.log`仍保留真实10通过结果，但其CO／Boost部分态证明不足，不再用它单独支撑该结论。本次重跑上一单元5个方法并加入上述断言，全部通过，最新证据为`prior-exit-cpu-final.log`。未改动真实provider写入语义。

## 验证与身份

附件均在`C:/Users/Administrator/AppData/Local/Temp/CpuProtocolAudit/`：

| 附件 | 结论 |
|---|---|
| `prior-exit-cpu-red.log` | 4失败，首先暴露fake并未应用CO／Boost，不能作为生产根因复现 |
| `prior-exit-cpu-red-tests.log` | fake修正后，CO同／新服务与重复中断接续失败；Windows Boost部分恢复已通过；late分支原先未走到第三次读取 |
| `prior-exit-cpu-final.log` | 最终10/10、退出码0；4新方法＋上一单元5方法＋模式写后精确CO回归1方法 |
| `prior-exit-cpu-build.json` | 完整命令、Debug/TFM/RID、2 DLL SHA256及独立源码快照；构建后采指纹，不冒充构建前冻结 |
| `prior-exit-cpu-source-state.csv` | 827文件源码身份，上一单元826文件快照保留 |
| `prior-exit-cpu-boundaries.json` | 19:54十原配置／原GPU日志不变，无真实会话文件、候选／host为0，109 Stopped／Disabled |

4新方法覆盖：CO首次恢复前4核−30／后4核−5后的同／新服务接续；再次失败保留原父操作及其他Verified步骤，第三runtime完成；未知核心−7、缺精确前值、Pending／Verified异常部分态零写，预检查后外改不覆盖；Boost AC恢复2而DC仍0时仅补DC恢复4。全部使用fake，fixture删除自身GUID目录，无实机试前值需恢复。小型日志、源码快照及当前2 DLL保留用于验收追溯，不重试已拒绝清理。

## 剩余范围

批计划中既非整体前值也非最终目标的中间态、跨方案批写、多父操作／自动化、旧完成计划与新Active衔接、日志完成／capture未完成空隙及worker／客户端交接仍待。本机−30设备绑定配置尚未落地；这里的−30均为fake配置，不是本机新鲜读回。
