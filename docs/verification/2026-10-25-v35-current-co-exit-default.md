# V35 当前设备 CO 退出默认与立即恢复（2026-10-25）

## 结果

当前epoch重新绑定本机设备键 `A8C85A796DD852B04C695AD542FADAF5F795E6D01DE904B40D102DED17F2A70C`。正式 GUI 会话 `3f4d1d0c-9f6e-47df-9919-b9d91a032dcb` 正常 TrayExit 并 Completed/5Verified、GPU recovery ready；独立 getter 读到八核CO从试前 `−50` 按设备绑定退出目标到 `−30`，1.7569秒后 cleanup 会话 `30c0e1c0-6fcf-4377-a6c0-481cb1db026d` 完成5/5步骤/GPU recovery ready，经正式恢复回到八核 `−50`，再次独立核验一致。临时 live 配置清理后恢复原不存在状态。

root在stop前、stop后和最终独立读回的10组控制均相同。17项边界中3项是本会话正常变化（旧 client session、recovery plan、control journal），其余14项不变；10份配置和4份自动化文件SHA全不变，revision `44→44`。Host已退出、候选进程0、pipe0；Host ExitCode 未观测，不在此报告中写为0。最终只读closure通过。既有历史CPU batch被生产恢复接口按允许合同接受，不是pending owner，也未阻止精确恢复。

首轮严格结果因保留历史 `cpuWriteBatch` 未通过，首个closure又因Host ExitCode字段为null拒绝；两份拒绝/失败记录保留。后续独立Finalize只读收口并通过，没有重发硬件命令。loader准入、CO单点和退出后恢复均已实测；这只闭合本机当前epoch的CO−30绑定退出测试，不代表LIFE4-02整体完成，Fan/OEM及其他启动/退出恢复目标仍待。

## 后续

阶段4仍为1/6，H08c仍为10/18流程观察。随后同候选只读重开已完成：新会话`85bedf6c…`正常TrayExit、Completed/5Verified、Host exit 0，batch自然为null，无重放/候选进程；40/40核验通过。17项边界中3项为合法session/journal变化、14项不变，revision仍44；本轮重开host exit 0不回填本CO host ExitCode未观测。当前下一项是先汇总剩余8个跨native模式槽/Turbo子档的副作用与准确恢复合同，连同Fan/OEM证据核查；不重复CO、本轮四槽或只读重开。第三单元Office preference槽记忆3→2在退出后才恢复原SHA的延迟恢复偏差继续保留。

## CO后只读重开

根目录：`C:\Users\Administrator\AppData\Local\Temp\XisuraPostCoReadonlyReopen-20261025\post-co-reopen-completed-frozen`。最新权威边界为`C:/Users/Administrator/AppData/Local/Temp/XisuraPostCoReadonlyReopen-20261025/latest-gui-admission/completed-boundary.json`；GUI `85bedf6c…` Completed/5Verified、正常TrayExit、Host exit 0、候选/pipe均0、batch自然null。40/40控制比较通过；17项边界3项合法会话变化、14项不变，revision 44；不重放历史恢复。root独立复核CO冻结E-10054–E-10119为65/65、0差。CO自身Host ExitCode仍未观测，不能用本次重开exit 0回填。只读重开冻结E-10120–E-10183，共64项；SHA256-LENGTH索引63行、SHA256 `D546B594F4A49C51B1F6CC2F076E9490B68C2C3C5EEDED3839A85818B08339EE`。

## 原始记录

根目录：`C:\Users\Administrator\AppData\Local\Temp\XisuraCoExitV35Current-20261025\live-point`。关键记录：`independent-exit-target.json`（八核`−30`）、`target-timing.json`、`independent-after-end.json`、`independent-restored.json`、`gui-completed.json`、`cleanup-end.json`、`final-journal.json`、`final-plan.json`、`final-independent.json`、`final-closure-result.json`、`completed-boundary.json`。最终closure `Passed=true`、`HostExited=true`、`HostExitCodeObserved=false`、候选/pipe均0。冻结登记E-10054–E-10119，共66项；冻结SHA256 `2C2BBCB8C5175BCECFE00424EC446B8DE83F234B039F06E8B9A2A085953F623B`，final closure SHA256 `D1A3FF58F207DBEBB2A947C321DC7A1AAEDF506C29457CFCE968594B78387F6F`。
