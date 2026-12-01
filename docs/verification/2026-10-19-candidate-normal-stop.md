# 阶段4：候选后台正常停止入口

已完成软件单元，未完成实机生命周期。用户继续使用现有控制台，未启动真实候选后台、未改硬件数值、未安装发布。沿用Karpathy最小改动、TDD及完成前验证规范。

入口：`--control-journal-root <已有C盘原日志目录> [--candidate-stop-file <尚不存在的C盘文件>]`。停止文件必须位于原恢复目录之外，父目录已存在且无重解析；拒绝独立stop参数、额外参数、其他盘、ADS、尾点/尾空格、已有文件/目录。解析不创建文件、不更换恢复权威。候选脚本未来创建标记前仍须核对进程身份；此入口不是SCM停止或硬件恢复授权。

`CandidateStopWorker`每250ms只读检查标记，发现后调用`IHostApplicationLifetime.StopApplication()`，走既有host/worker关闭路径。仅显式候选参数注册，原安装入口不注册；不新增硬件命令、后台进程强杀或Windows服务注册。正常host停止取消监听，标记留作证据。

证据位于`C:/Users/Administrator/AppData/Local/Temp/CpuProtocolAudit/`：

| 附件 | 结果/范围 |
|---|---|
| candidate-stop-red.log | 新4方法：1通过、3预期失败，分别复现参数缺失/独立stop未拒绝/标记不触发停止；编译成功 |
| candidate-stop-final.log | 新4＋原解析4＋重解析安全2，共10/10通过；实际GenericHost＋假hosted service，不连接硬件 |
| candidate-stop-build.json、candidate-stop-inputs.csv | 当前6产物/相关6源码快照；Service/Tests必要重建，其余复用；源码清单在测试后采集，不冒充运行前后指纹核对 |
| candidate-stop-boundaries.json | 十配置及原日志哈希未变、无真实client-control-session、fixture残留0、109服务Stopped/Disabled |
| candidate-stop-preflight.json/log | 真实6产物/原配置日志只读预检通过；HardwareWriteAuthorized=false，无相关候选进程 |

调用边界复核：Program在构建host前完成两参数组解析，仍将同一原journal注入生产runtime/provider；原worker注册及`host.Run()`保留。测试只证明新增停止入口及参数边界，不证明ServiceWorker实机关闭无写入、硬件效果或退出恢复通过。既有恢复/发布单元沿用历史有效证据，不重跑无关矩阵。

只读配置及正常客户端退出入口已补录至[配置状态](../progress/parallel/luna-max-stage4/startup-config-state.md)、[退出入口](../progress/parallel/luna-max-stage4/client-exit-entry.md)。下一步仍是独占条件下的新鲜基线及完整生命周期；未获得条件前不启动会争用硬件的后台，不激活−30覆盖、不修改用户现有控制台。

实现依据：[Microsoft Worker Services](https://learn.microsoft.com/en-us/dotnet/core/extensions/workers#signal-completion)中hosted service与StopApplication正常停止模式。文件标记是候选测试控制入口，不提供任意外部命令执行。
