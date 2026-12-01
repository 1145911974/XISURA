# 渐变外部改动保护

源码修复、10方法及正常渐变实际退出通过；外部硬件写入冲突仅隔离验证，没有人为制造实机争用。

- `ReadLightingLocked`新鲜读取模式/等级/RGB/Logo，只有固件Fixed、等级和最后已确认帧RGB完全相同才保留软件Gradient元数据。失配暴露新鲜实机值，未知保留未知；不把Logo空意图当实机空值。
- 每次变化帧写前核对，保留原写后RGB校验。失配/未知停止timer；预览原快照继续保留，过期/Dispose均不能覆盖外部状态。竞争控制台、三次帧写失败和rollbackFailed统一进入丢失所有权状态；其后Preview拒绝NoMutation，只有成功显式提交可完成旧预览并清状态。
- `C:/Users/Administrator/AppData/Local/Temp/XisuraGradientOwnership-20261020/`：3红测复现缓存问题；初绿8/10因fake缺Logo能力，补真实能力后10/10；Luna复核发现三条终末路径绕过，预览红测再复现并修复，最终`gradient-ownership-final-reviewed.trx` 10/10。覆盖外部模式/等级/RGB/未知、Logo未知、预览过期/Dispose/后续preview拒绝、三终末分支、submittedUnverified退出及暂停无读写。无生产Readable能力提升。
- 当前15源码/8产物绑定后，GUI4316、原目录会话14fef0d8-6046-4304-9868-66a2b2f8eb6b：实际Gradient1.5，独立CIM RGB变化，等级3/Logo开；12:28:01.350检测结束即正式退出，12:28:04.938准确恢复Fixed #FFA500/等级3/Logo开。Completed、5步Verified、字段/未决0，host正常exit0。
- 12:28:21独立全量后验零差异、十配置原哈希一致；全部控制进程停止。当前CO八核−50、GPU核心/显存0/VF127零及其他状态均保持；FanEC未知。不重新校准/重跑已过数值点。
- 两次每100ms帧读取增加若干OEM读操作；只做本功能实际变化/恢复检查，未跑性能轨迹或负载，未宣称负载成本已测。外部写入不能与读写原子化，已覆盖检查前存在的变化与未知，不能宣称绝对阻止检查后发生的硬件竞态。

附件：build.json/sources.csv、全部红绿TRX、GradientExit真实请求/独立before帧及restored、三原案快照、host-exit、完整after-result；审查保留原review及final-review。无安装、发布、游戏、跑分、显示切换或睡眠。
