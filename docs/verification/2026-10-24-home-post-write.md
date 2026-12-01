# HOME-02：恢复写入后的读值丢失

真实RED：Quiet将fake SPL65→45；首次release预读45正常，实际恢复65后仅getter失效。原代码将SPL记为R1/SubmittedUnverified，却仍恢复Balanced并完成原B。

修复保留原B lease与本次R1完整未验证证据（baseline65、before45、target65）。窄门槛只捕获原B Confirmed字段在本次release下成为SubmittedUnverified，不以其他OEM页面的既有Unverified笼统拦截。缺读时不恢复native、不completed，不把R1伪装回旧B/Confirmed/45。

后续显式release遵原owner/context及连续generation、双新鲜native读门槛；仅对同一R1归属、简单Set基线=恢复目标、无复杂CPU明细的准确读回作只读确认。缺值、外部52或native读缺失均保留完整R1未决记录且零写。准确读回65后，只移除已确认的R1字段，再恢复原Balanced；不重发SPL写入。复杂CPU明细、Unknown写、其他归属和服务重启不据此宣称已动态支持。

最终9/9、零跳过；最初RED与中间green9/9均保留。核心恢复审查与交叉读确认审查无阻断。新增后台host构建0警告/0错误，尚未启动；77产物、816输入、原GUI895文件及17保护文件核验。UI/依赖未改，复用原GUI离线运行证据，无重复启动。相关单元本会话共10个不同方法（9服务＋1迟到reply），不扩测试矩阵。实机参数写0，无候选进程或IPC。

证据：[工作单元](C:/Users/Administrator/AppData/Local/Temp/XisuraTurboPostWrite-20261024/)、[核验](C:/Users/Administrator/AppData/Local/Temp/XisuraTurboPostWrite-20261024/root-verification.json)、[主恢复审查](C:/Users/Administrator/AppData/Local/Temp/XisuraTurboPostWrite-20261024/final-review.md)、[读确认交叉审查](C:/Users/Administrator/AppData/Local/Temp/XisuraTurboPostWrite-20261024/readback-review.md)。保留最新host、源快照、TRX及失败记录；生成物已分类，继承此前自动审批blocked by policy清理拒绝，本单元不重复同类动作。

下一按[重启图](C:/Users/Administrator/AppData/Local/Temp/XisuraTurboRestartMap-20261024/map.md)先核正式入口可达性：新runtime缺原B lease时拒绝release，是否仍会用空Current/RecoveryScope覆盖旧journal。该候选只有静态定位，默认测试入口与正式requireClientSessions路径需区分，不先改产品。原B服务重启持久恢复、一般Partial/Unverified、HOME-03旧连接及实机验收仍待。

70ID阶段4/7 active；OEM/Fan/GPU/AUTO缺口保留，不试80/93/1060/未知6B或猜地址，AUTO关；不安装发布。
