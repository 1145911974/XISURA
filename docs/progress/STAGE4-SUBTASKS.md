# 阶段4：小任务推进台账

2026-10-26用户最新决定：先按DeepSeek推荐收敛范围，交付可使用的正式构建，再补齐高级功能和深入优化。当前目标以[首版目标](USABLE-RELEASE-GOAL.md)为准，唯一当前状态见[STATE](STATE.md)，新对话读取[交接文案](../handoffs/2026-10-26-usable-release-handoff.md)。当前R0为0/3；下方旧阶段4/全71项门槛为历史，不再作为首版全部前置。本轮仅编写交接，未构建或实机操作。


2026-10-26游戏等待审计：同一ZenlessZoneZero PID42416/出生时间连续3个目标轮仍活跃；本轮对真实进程等待30秒未退出。前轮诊断脚本已准备，本轮验收台账复核未发现新的独立可修缺陷；余项需实机/用户实物/协议新证据。当前无候选/管道，正式服务Stopped。目标工具已返回blocked，等待游戏结束；完整目标未完成、未取消。阶段4仍 **1/6**（03完成；01/02/04/05/06部分完成）。恢复后先核新鲜基线，再只读CPU采样诊断；不安装发布。

2026-10-26离线增量DIAG-CPU-USAGE-01：已派生Test-ReadOnlySensors.v1，移除AUTO/映射/UI切换及配置写回，仅getDeviceState和提供器类别Debug日志，保留原会话TrayExit/HostExit/13组/17边界核对；游戏检查覆盖准入和观察。Parser0、DryRun、最终AST及236冻结输入零差异；尚未Execute，不算实机通过。ZenlessZoneZero仍在运行，仅离线。阶段4仍 **1/6**；最新准确恢复边界自然run3，原待项保持，完整目标active，不安装发布。 [证据](../verification/2026-10-26-readonly-sensor-preparation.md)。

2026-10-26当前使用状态：只读确认ZenlessZoneZero PID42416约51% GPU引擎占用；停止候选/后台/硬件验收，仅继续离线。候选/getter0、管道无、正式服务Stopped；自然run3已准确恢复PPT65W/CO−50和13组/17边界。CPU采样缺失源码复核未发现确定缺陷，待游戏结束后类别Debug日志零控制写取证；不得降低低负载门或绕过生命周期保护。阶段4仍 **1/6**，完整目标active；其余待项及不安装发布规则保持。 [证据](../verification/2026-10-26-auto-game-defer.md)。

2026-10-26 AUTO自然上下文run2在启动前因PPT120→65W准入停止，未写入；管理员两次只读确认当前13组稳定后run3采用65W。run3未获合格低负载样本，AUTO未启用/generation0，入口CPU占用缺失、GPU45%，不外推失败瞬间数值；正常TrayExit5/5、GPUready、HostExit0，13组准确原值/五配置原字节/17原件与副本SHA通过，FullGpuSnapshotEqual=false。最新权威XisuraAutoApplicationContext-20261026/candidate-admission/auto-toggle/run3/completed-boundary.json；无候选/管道、正式服务Stopped。新增监护离线1方法通过；v5补门限失败逐样本取证，未执行，不放宽检查。阶段4仍 **1/6**（03完成；01/02/04/05/06部分完成）。下一先查CPU样本缺失，满足新鲜低负载才重试；SET-06实机保留退出/重开、Fan/OEM/Turbo/其余AUTO/总验收待验，不安装发布。 [证据](../verification/2026-10-26-auto-application-context.md)。

2026-10-26 AUTO-11自然上下文run1未通过，监护合并断言拒绝，具体分支缺失败瞬间证据；未放宽检查。同会话真实TrayExit17/17、GPUready、HostExit0，13组通过；五配置准确恢复、17原件/副本SHA一致，FullGpuSnapshotEqual=false。最新恢复权威XisuraAutoApplicationContext-20261026/candidate-admission/auto-toggle/run1/completed-boundary.json。SET-06默认关闭的退出保留功能软件/9方法/实窗已通过，源码1326及产物1008复核零差异；连后台保留退出/重开仍待集中验收。阶段4仍 **1/6**，原待项保持，不安装发布。下一先补监护失败取证及合法在途身份判据，不直接放宽未知记录。 [证据](../verification/2026-10-26-auto-application-context.md)。

2026-10-26 AUTO-11非默认保存链通过：前台限定/Office/不要求活动，真实GUI草稿不落盘→保存→重开→删除保存；完整偏好/服务精确一致，AUTO与四Follow全程关、generation0。run1旧记录补默认字段的监护误判已正常退出恢复，原失败保留。run2真TrayExit5/5/GPUready/HostExit0，13组保持、五配置原字节及17文件/副本SHA一致，无候选/IPC、正式服务Stopped；FullGpuSnapshotEqual=false。最新恢复权威XisuraApplicationOptionsSave-20261026/candidate-admission/auto-toggle/run2/completed-boundary.json。阶段4仍 **1/6**（03完成；01/02/04/05/06部分完成）。下一自然应用上下文单点；SET-06实机保留退出/重开及Fan/OEM/Turbo/其他AUTO和总验收仍待。不安装发布。 [证据](../verification/2026-10-26-auto-application-options-save.md)。

2026-10-26 AUTO-11选项增量：范围/目标/活动开关及非默认草稿重开通过，未保存、未启后台、偏好不变；原失败留证。阶段4仍 **1/6**（03完成；01/02/04/05/06部分完成）。下一AUTO关闭下保存非默认规则→删除→立即准确恢复；自然应用触发与原待项保持。见[本轮证据](../verification/2026-10-26-auto-application-options.md)。SET-06硬件保留退出/重开仍待，不安装发布。

2026-10-26 SET-06为用户追加需求：默认关闭的退出保留配置开关，已完成软件/9方法及最终实际设置页保存与正常退出检查，硬件连后台保留/重开仍待。不将其计为LIFE4整项完成；阶段4仍 **1/6**（03完成，01/02/04/05/06部分完成）。最新产物与范围见[报告](../verification/2026-10-26-keep-changes-on-exit.md)；原AUTO-11下拉/上下文等队列保持。

2026-10-26最新：阶段4 **1/6**（03完成；01/02/04/05/06部分完成）。本轮已证AUTO-05～09关闭状态五映射入口、真实idle300+低负载AC→Office:1/Quiet、AUTO-11默认选项下规则新增/草稿/保存/删除。各点立即准确恢复；应用规则范围/目标下拉定位尚待，未算通过。DC游戏历史首退失败/重试HostExit未知保留；最新应用规则run2正常TrayExit5/5、GPUready、HostExit0，13组保持、五配置原字节及17文件/快照SHA一致，无候选、正式服务Stopped。最新权威XisuraDisabledApplicationRule-20261026/candidate-admission/auto-toggle/run2/completed-boundary.json。零产品源码/构建变更。下一定位应用规则组合框真实UIA树/选择模式，再补选项及自然应用上下文单点；不重做已过映射/idle/基础规则链。负载/温控/DC/Follow、Fan/OEM、Turbo子档及实物/用户总验收仍待，不安装发布。 详见[本轮应用规则](../verification/2026-10-26-auto-application-rule-editor.md)、[真实闲置](../verification/2026-10-26-auto-real-idle-retry.md)、[五目标映射](../verification/2026-10-26-auto-disabled-mappings.md)。本条覆盖下方历史接续。

2026-10-26 11:15：AUTO-01启停及退出恢复已通过；阶段4仍 **1/6**，H08c18/18仍Partial。最新恢复权威为XisuraAutoBaselineValidation-20261026/candidate-admission/auto-toggle/run2，原值13/13、17对SHA、HostExit0，无候选。idle/负载/温控/应用及Follow、Fan/OEM/Turbo子档仍待。 详见[本轮证据](../verification/2026-10-26-auto-baseline-validation.md)。以下为历史记录，由本条覆盖接续位置。

2026-10-26 01:06权威接续：阶段4 **1/6**（03完成；01/02/04/05/06部分完成）。H08c **18/18 Partial流程观察**，新增8槽均逐点真实退出、独立13/13准确原值及HostExit0；Office:3原监护失败和显式Set补审保留，不升格硬件实效。末槽后同候选只读重开60597016通过：原Completed自然归档/新generation0及pending-owner-batch-proof空、在线13/13保持，真实TrayExit Completed5/5/GPUready、HostExit0、最终13/13及17对SHA通过。最新恢复边界：C:/Users/Administrator/AppData/Local/Temp/XisuraLightingCheckpoint-20261026/candidate-admission/final-reopen/run2/completed-boundary.json；旧Custom3-3边界转历史，无候选运行。下一AUTO-01真实GUI启用→关闭→立即退出恢复；四Follow=false经Compiler过滤，不能因目录含未Follow页面人为阻断，也不将配置重编译算idle。Fan/OEM、Turbo两子档、实体/总验收仍待，不重测已过点、不安装发布。详见[逐槽观察](../verification/2026-10-26-native-slots-observation.md)及[最终重开](../verification/2026-10-26-native-slots-final-reopen.md)。

2026-10-26最新：阶段4 **1/6**（03完成，01/02/04/05/06部分完成）。灯光pending修复已集成真实Service；旧会话正常恢复、生产归档、新session空pending/13组保持及在线绑定已核。Office:1首监护误报合法AUTO revision推进，立即TrayExit Completed12/12、HostExit0、独立13/13及原preferences SHA恢复；不新增槽通过，H08c仍10/18流程观察。无候选，最新17文件边界为XisuraLightingCheckpoint-20261026/candidate-admission/final-boundary.json。下一按当前factory-v7 Keep CO/频率修正过期监护并单槽立即恢复。见[报告](../verification/2026-10-26-lighting-checkpoint-lifecycle.md)。覆盖下方旧Active/禁止退出临时要求。

2026-10-25 23:20最新：用户明确背板灯/A面标志关闭是主动设置，要求不要恢复灯光。独立读回logo=false及quickSettings.lidLogo=false；性能仍Balanced/PPT120W/八核CO−50/AC-DC4700等原值。恢复检查在TrayExit前拒绝，未发退出或灯光恢复；仅停止独立收尾监护40588，原Service40608/GUI10204及session90c51ea1-96d4-4587-84f0-e072fc095b55仍Active，原journal/epoch未覆盖。Office:1未应用、watcher未启动；阶段4仍1/6、H08c10/18。下一先只读核清原Active灯光pending归属及保留用户关闭状态的退出路径，不运行旧on快照恢复或另启候选。见[Office:1准入及用户灯光决定](../verification/2026-10-25-office1-admission.md)。本条覆盖下方无候选/无操作接续记录。

2026-10-25模式退出缺陷实机闭合：真实ack及显式高级baseline鲜读修复后，用户主页办公→独立PM55W/80000/120000及3字段归属匹配→真托盘退出原sessiona9fb515b Completed17/17、HostExit0，最终13组准确回原。相同产物只读重开sessionae41c603无旧batch/待办重放，13组保持，再正常退出5/5、HostExit0，无候选运行。阶段4仍1/6，仅03整项完成；H08c仍10/18流程观察，本轮主按钮不算Office:1槽。下一回原计划Office:1单槽，无需重复本缺陷/灯光已过测试；性能写入由用户操作。详见[模式生命周期实机证据](../verification/2026-10-25-mode-ack-freshness-lifecycle.md)。

2026-10-25修正版实机仍退出失败：真实provider只回InterfaceAcknowledged而新增helper强制VerifiedPerformanceMode，导致仍未记录副作用；另发现1秒SMU缓存需显式鲜读。已优先将本次原session007738be-eed3-4d05-bfb8-0232f959790b准确恢复并真托盘重试收尾：Completed17/17、HostExit0，最终13组原值一致，无候选运行。该次首次退出不计通过；先闭合真实ack+缓存回归再启动候选，禁止按下方过期Active重复操作。阶段4仍1/6，H08c10/18流程观察。见[二次失败及恢复报告](../verification/2026-10-25-mode-entry-real-ack-failure.md)。

2026-10-25修正版已真实启动并检查主页：Service31636/GUI36948，新session007738be-eed3-4d05-bfb8-0232f959790b、epoch639285339634685776，Active；在线绑定及启动后13组原值比较通过。仅等待用户办公主按钮→托盘退出的本缺陷复验；无新性能写入测试。当前恢复权威是此Active会话，不得按下方旧Completed另启候选。阶段4仍1/6；详见[修正版候选记录](../verification/2026-10-25-mode-entry-fixed-candidate.md)。

2026-10-25模式退出失败已定位并收尾：主页游戏→办公后，原生PPT/TDC/EDC副作用未记录，被退出邻接检查误判Conflict。已按原会话严格核验并恢复Balanced/PPT120W/TDC108000/EDC160001/CO八核−50/橙色亮度3；真实托盘重试后原session Completed、17/17、HostExit0，退出后13组独立对照通过；首次正常退出仍失败。修正版已记录模式入场稳定副作用，独立回归10/10；当前先完成修正版同路径实机复验，再Office:1。阶段4仍1/6，H08c仍10/18流程观察；本轮未操作预设槽。详见[退出冲突修复报告](../verification/2026-10-25-mode-entry-exit-conflict.md)。本条覆盖下方旧接续位置；不安装发布。

2026-10-25用户已明确选择成熟项目固件接管标准：取消隐藏固件状态逐字节恢复门，保留已知CPU/Windows数值及GPU/灯光既定恢复、立即恢复和独立后验。此前同一隐藏逆合同阻断已被新决定解除；目标工具此前blocked为历史状态，完整目标继续执行。阶段4仍 **1/6**，仅03完成，01/02/04/05/06部分完成；H08c仍10/18流程观察，余8槽未验。三路已确认普通native链现有代码可复用，不接通无关OEM写stub、不重复构建。新增两固定源码与无写入鲜读：Balanced/PPT120W/八核CO−50/橙色亮度3；17恢复文件保持。下一先Office:1单槽及准确立即恢复，再其余7槽；风扇实际通道失败和OEM编辑保持主模式仍独立处理。见[用户确认方案](designs/2026-10-25-firmware-takeover-recovery.md)和[执行计划](../superpowers/plans/2026-10-25-mature-firmware-takeover.md)。本条覆盖下方旧阻断要求；不安装发布。

2026-10-25第3轮阻断审计：目标工具已返回 **blocked**；阶段4 **1/6**，仅LIFE4-03完成，01/02/04/05/06部分完成。同一native/Fan/OEM准确恢复合同缺口连续3轮无新增推进。1319输入、17恢复边界文件及70ID验收清单无变化；候选/测试/dotnet进程0，全部子代理已完成，无live任务可等待。SensorShutdown权威边界保持，完整目标未完成；不重复构建或已过测试，不写硬件，不安装发布。恢复条件：新增适用协议/准确逆操作依据、可独立实施的具体软件缺陷，或允许剩余验收推进的外部条件变化。证据：`C:/Users/Administrator/AppData/Local/Temp/XisuraNativeRecoveryReassessment-20261025/no-progress-audit-3.json`（E-10431）。本条覆盖下方历史active接续。

2026-10-25第2轮无推进复核：目标active，阶段4 **1/6**；01/02/04/05/06部分完成、03完成。当前1319构建输入/17恢复边界文件逐一SHA及长度核对零差异；候选/测试0，5个dotnet均为MSBuild保留节点，子代理全部完成，无live任务可等待。native/Fan/OEM准确逆合同仍缺，无新独立安全点；连续无新增推进2轮。保持SensorShutdown权威边界，不重建/重测/写硬件；完整范围及验收前不安装发布不变。证据：`C:/Users/Administrator/AppData/Local/Temp/XisuraNativeRecoveryReassessment-20261025/no-progress-audit-2.json`；下一需新适用协议事实、具体软件缺陷或外部验收条件变化。本条覆盖下方旧接续。

2026-10-25恢复合同复审：**1/6**，01/02/04/05/06部分完成、03完成。三路未找到新逆合同、具体缺陷或独立安全执行点；H08c仍10/18流程观察，余8跨native槽待验。仅文档纠错，无新增实机通过；权威边界保持SensorShutdown。见[逐项状态](../verification/2026-10-25-native-recovery-reassessment.md)，本条覆盖下方旧接续。

2026-10-25最新：阶段4 **1/6**；01/02/04/05/06部分完成，03完成。sensor正常清理已通过10/10并完成正式候选生命周期；0 warning/failure/invalidFrame/deferred、1次清理完成；39/39控制保持、Host exit0/候选及pipe0。最新边界`XisuraSensorShutdown-20261025/readonly-current-baseline/latest-gui-admission/completed-boundary.json`。LIFE4-05新增sensor已证，全部跟随与Fan/OEM恢复仍待；下一native/Fan/OEM准确恢复合同及余8跨native槽。见[六项全部状态](../verification/2026-10-25-sensor-normal-shutdown.md)，覆盖下方旧接续。

2026-10-25最新：阶段4 **1/6**；LIFE4-01/02/04/05/06部分完成，03完成。EOF误报修复已通过10/10并完成增量正式候选集成；39/39控制保持、正常TrayExit、Host exit0/候选及pipe0、0 invalidFrame，仍1 sensor延迟关闭。最新边界`XisuraFrameEof-20261025/readonly-current-baseline/latest-gui-admission/completed-boundary.json`。下一单独解决终止清理合同，不移除暂停/未知状态保护；native/Fan/OEM与余8跨native槽不变。见[六项全部状态与证据](../verification/2026-10-25-ipc-normal-disconnect.md)，本条覆盖下方旧接续。

2026-10-25最新候选集成：目标active；阶段4仍1/6，仅LIFE4-03完成。回滚归属修复已进入新正式候选，Service/GUI构建均0警告0错误；真实无参数启动、两次独立只读IPC及正常TrayExit通过，session a843e899-7375-4e95-a370-b24abe84588e，Host exit0、候选/pipe0。39/39后续控制检查含明确Balanced索引保持；17边界14保持/3合法推进，AUTO44不变。首次前检发现PPT120W异于旧65W，未启动候选即拒绝；保留当前鲜读120W完成只读检查，未回写旧65W，原因未归属。新权威边界为XisuraNativeRollbackIntegration-20261025/readonly-current-baseline/latest-gui-admission/completed-boundary.json，旧QuickReverse边界转历史。保留4条invalidFrame、传感器延迟关闭、PowerShell时间哨兵/空对象序列化限制。下一先隔离确认正常帧边界EOF误报，不吞截断/坏帧；native/Fan/OEM准确逆操作及余8跨native槽仍待。见[集成实窗报告](../verification/2026-10-25-native-rollback-integrated-gui.md)。

2026-10-25最新软件增量：目标active；阶段4仍1/6，仅LIFE4-03完成。原生模式即时失败回滚的Windows归属缺陷已复现并修复：native/getter快照仅核对，已知显式写恢复紧邻前值，重复部分写先拒绝未知漂移；native-only及外部方案/索引变化不覆盖，失败保留待办。10关键方法通过，Sol独立复核无阻断；无实机写入/GUI启动/安装发布。6文件源码已变，旧正式候选未替换，历史实机证据仅对应旧候选。下一在集成门重建受影响产物及零写启动/只读重连，native/Fan/OEM准确逆操作缺口仍待；不重做已过硬件点。见[失败回滚归属修复](../verification/2026-10-25-native-windows-rollback-ownership.md)。本条覆盖下方较早blocked/源码未变状态。

2026-10-25最新状态：目标active，阶段4仍1/6，仅LIFE4-03完成。用户确认D:/下载/R7_MRID6_23_V35.exe为实际刷写包；当前EXE与10/24已分析包同SHA，内层归档/BIOS/EC样本链已独立核验。此前遗漏原包报告而要求补包的判断已纠正，撤销待用户提供同一文件条件。OS报告V35/EC0.35，不外推运行镜像一致；仍缺native/Fan/OEM准确恢复合同。本轮补来源关联与纠错，不新增硬件通过、不重做同样本静态窗口/已过测试。见[用户确认V35包](../verification/2026-10-25-user-confirmed-v35-package.md)。

2026-10-25最新状态：目标工具已返回 **blocked**；阶段4仍 **1/6**，仅LIFE4-03完成。相同native/Fan/OEM准确读取与恢复合同缺口连续3个无进展目标轮；4相关源码未变，候选进程0，70ID范围未缩减。其余独立点已过、属实物/最终验收或禁测，无可等待的live任务。本条覆盖下方历史active/进行中快照。恢复条件：新增适用的协议/准确逆操作依据、可独立实施的具体软件缺陷，或允许剩余验收推进的外部条件变化。不重复构建/已过测试，不安装发布。详见[当前执行位置](CURRENT-TASK.md)及`XisuraUpstreamDelta-20261025/root/no-progress-audit-3.json`。

当前 active 阶段：当前阶段4 active，1/6（仅LIFE4-03完成）；H08c为10/18流程观察。HOME-06/07反向GUI现已通过：4次操作含前置0→1及真实反向1→0立即恢复，Fn恢复89ms、确认后0.489秒启动；触控板恢复82ms、确认后0.450秒启动，无独立写兜底，另一byte保持0，已核实际恢复截图。正式session Completed/5Verified/GPU ready、Host exit0，候选/pipe0。8帧7组controls保持；WindowsSchemes为空、OEM为null，均未采集，不能证明该域保持。见[范围纠正](../verification/2026-10-25-snapshot-evidence-scope-correction.md)。GPU可编程项与标量保持；跨帧409项基频差异−30…+30，不称全快照零差。17边界14不变/3合法变化，AUTO revision44。 最新权威边界：`C:\Users\Administrator\AppData\Local\Temp\XisuraQuickReverseGui-20261025\latest-gui-admission\completed-boundary.json`；post-CO边界现为历史。HOME-06/07仍待实体效果与最终用户验收。 HOME-06/07尚余实体效果及最终用户验收；其他跨native写入前先核恢复合同。阶段仍仅LIFE4-03完成，不把反向GUI单项计作整项。见[反向GUI报告](../verification/2026-10-25-quick-reverse-gui.md)。

2026-10-25增量：[旧会话收尾与原值恢复](../verification/2026-10-25-original-session-restored-completed.md)、[最新GUI生命周期](../verification/2026-10-25-latest-gui-lifecycle.md)、[在线预设准入](../verification/2026-10-25-home-online-presets-admission.md)及[Balanced四点](../verification/2026-10-25-balanced-official-slots.md)已核验；LIFE4-03完成，阶段4仍1/6。H08c累计10/18流程观察；本轮Gaming:1/3与Custom2:1/3均完成独立会话Partial11/2、70/70和10份配置保持。native mode/完整恢复仍待。

汇报口径：固定显示“当前阶段：已完成数量/全部数量”（例如12/56）。分子仅计本阶段已验收完成项，分母为本阶段全部项，不是未完成数。阶段4沿用LIFE4-01～06，当前1/6；仅LIFE4-03完成，部分完成不计整项完成，逐项列出本阶段全部任务的状态、已证范围、剩余及当前项。不混入其他阶段或全项目数量；旧70功能和混合21步骤均不作分母。

当前接续：HOME-06/07反向GUI已过；不重复该流程。剩余为实体效果及最终用户验收。跨native写入支线仍先核完整隐藏写集合、Fan保存/生效关系、STSM逆入口、CMEN/FNQS恢复保证；研究不计硬件通过。CO/四槽/只读重开不重复，CO Host ExitCode未知。见[报告](../verification/2026-10-25-quick-reverse-gui.md)。

| 阶段4任务 | 状态 | 剩余 |
|---|---|---|
| LIFE4-01 完整前检 | 部分完成 | 未知Fan/OEM与跟随配置的完整捕获证据 |
| LIFE4-02 本机退出目标 | 部分完成 | V35精确键−30隔离配置已过生产loader/外机拒绝；本机当前epoch绑定−30正常TrayExit后1.7569秒内立即独立恢复−50已通过；CO后只读重开亦通过。Host ExitCode未观测；Fan/OEM和其他恢复目标待验，历史绑定已撤销 |
| LIFE4-03 正式候选零启动写 | 完成 | 同候选真实重开、在线service/session/epoch绑定及Custom槽解析包络通过；未点Use，数值效果不属于本项 |
| LIFE4-04 逐点测试立即恢复 | 部分完成 | 主页逐槽/子档及未知高级点/跟随 |
| LIFE4-05 托盘/退出全部恢复 | 部分完成 | 本机CO−30真实TrayExit后1.7569秒内独立恢复−50，cleanup Completed/GPU ready；CO后重开无历史batch重放，Host exit 0不回填CO ExitCode（未观测）。实际CPU/Fan跟随、全部跟随停止及归属Fan恢复仍待 |
| LIFE4-06 同候选重开与待办保护 | 部分完成 | CO后同候选重开已完成：40/40、batch自然null、无重放，17项边界14项不变/3项合法变化、revision44；余点验证后完整待办保护与最终重开仍待 |

已完成整项：LIFE4-03。未完成整项：LIFE4-01、02、04～06。验收定义沿用[原六项清单](STAGE4-LIFECYCLE.md)。

2026-10-24。当前阶段4进行中；下列页面入口为全项目参考，不参与本阶段计数。每轮更新小任务、证据、剩余和下一步；不将测试数折算为阶段完成率。

## 全项目页面入口

下列数量是功能ID数，不是完成数。逐项已证范围、剩余、下一动作及门槛以[70项当前验收清单](CURRENT-ACCEPTANCE.csv)为准；附件版本/SHA见[evidence.csv](evidence.csv)。禁测项不转成用户必测任务。

| 页面 / ID数 | 已有进展及详细入口 | 当前剩余与下一步 |
|---|---|---|
| 主页 / 9 | 模式响应已有用户确认；部分基准、槽记忆、恢复缺读保护软件单元已过。[页面](pages/01-home.md) | 本轮跨服务恢复见下表；实际子档/逐槽效果与准确恢复待验，Fan协议门未解除 |
| CPU / 22 | 多项数值往返、退出恢复、只读显示已有证据；逐项范围见清单CPU-01～22 | OEM/SPL等8项仍带protocol门；其余按现有live/window/final门推进，禁测不执行 |
| GPU / 9 | 偏移/复位及显示有既有证据，不能替代所有GPU项目 | 3项protocol门；不切MUX/显示、不重启；按逐项合同补非侵入准入 |
| 风扇 / 7 | 软件隔离恢复、只读来源已记录 | 7项仍有protocol/live/physical/final门；1060映射合同未证，不重试未知写 |
| 灯光 / 6 | 用户已验多项颜色、开关、预设；后来退出规则改为完全退出停止全部跟随 | 常亮/渐变最终候选、剩余physical/window/final按逐项范围确认；不重做已过旧点，循环已取消 |
| 自动化 / 12 | 意图、调度/退出保护软件单元与只读窗口已有证据 | AUTO保持关；先闭合依赖的CPU/OEM/Fan合同，再做允许的非游戏触发及立即恢复；禁睡眠/负载 |
| 设置 / 5 | 主动开关等已有往返证据 | 剩余window/live/final按清单；涉及最终安装后的登录验证留阶段7，不提前安装 |

## 当前主页生命周期子队列

此队列仅拆解当前HOME工作，不是完整阶段4分母。“沿用”表示引用已冻结证据，本轮不重复执行。

| 小任务 | 代码 / 合同 | 隔离验证 | 实际窗口 / 实机 / 恢复 | 证据与下一步 |
|---|---|---|---|---|
| H01 部分本机基准 | schema2覆盖/preset3/未知Keep及Home接入完成 | 沿用10/10 | 普通离线主页/CPU及退出已验；在线实际槽位效果/恢复待 | [基准报告](../verification/2026-10-24-partial-scheduling-baseline.md)；不重复软件链 |
| H02 显式页成功后记槽 | 唯一page/key/revision且Confirmed；旧无明细兼容完成 | 沿用5/5 | 普通离线窗口/退出已验；实机应用效果待 | [槽记忆报告](../verification/2026-10-24-preset-page-commit.md) |
| H03 复杂CPU恢复明细假设 | 正式Official恢复由provider精确确认；未证明需放宽Turbo明细拒绝门，产品代码未改 | 本轮静态调用链审查，不充当混合恢复测试 | 未进行新窗口或实机 | [跨服务报告](../verification/2026-10-24-turbo-session-restart.md)；保留现有拒绝门 |
| H04 重启后旧B句柄/客户端仍运行 | 正式会话准入先拒旧handle；Running不恢复 | 本轮第1方法：Unauthorized/NoMutation、原记录字节和写数保持 | fake provider；无实机，非独立B lease重建 | 同上；该路径隔离已验 |
| H05 客户端退出后原会话恢复 | 原scope/epoch/Closing，恢复会话baseline而非B前值 | 第1方法：CPU/mode/fan恢复、Completed、再运行零写、新session/epoch | fake检查点事后补齐，不证明真实provider写前WAL | 同上；该路径隔离已验 |
| H06 风扇失败后另一服务续跑 | 原计划/原scope不变；必经回调检查；不重复CPU/native写 | 第2方法：RecoveryRequired→仅fan恢复1次、写数保持、Released/Pending0；最终两方法2/2 | 无新实窗/实机；真实EC恢复效果仍待 | 同上；两项断言补强及独立审查已完成 |
| H07 复杂混合/一般Partial剩余合同 | 本轮归并旧证据，保留NativeMode批次拒绝门；未发现该路径需修改产品 | 新增混合Fan恢复后失确认跨服务测试1个，连旧3个最终4/4；详下表 | fake隔离；未知OEM/NativeMode批次及独立B lease重建未证明 | [混合失确认报告](../verification/2026-10-24-compound-fan-confirmation.md)；本轮登记核对完成，下一H08准入 |
| H08 最新合法在线联调/逐槽与子档实际效果 | 在线准入/生产捕获/原会话恢复及18槽流程观察已留证 | 新8槽各13/13准确原值对照、真实TrayExit、HostExit0；原10槽证据沿用 | H08c18/18为Partial流程观察，硬件实效不升格；末槽后最终只读重开已过；Turbo两子档、Fan/OEM、全部跟随仍待 | [逐槽报告](../verification/2026-10-26-native-slots-observation.md) |
| H09 最终整页/跨页与用户验收 | 阶段6统一候选 | 待 | 待用户最终确认全部达标 | 未达标不安装、不发布 |

## H07细分步骤（2026-10-24）

| 步骤 | 当前结果 | 下一步 / 证据 |
|---|---|---|
| H07a 既有混合覆盖归并 | CompoundCpu/CpuBatchIntermediate/ModeWindowsEffects范围核清 | 旧报告沿用，不重跑完整矩阵 |
| H07b 批次NativeMode准入 | 当前GUI/主页编译不携带该值；保留拒绝门，未扩协议 | 直接API含NativeMode的持久恢复仍未证明 |
| H07c Fan写完后丢确认 | 生产可达窗口已核；新增测试首轮1/1通过，无产品缺陷结论 | 原parent、双WAL完成、CPU/GPU混合值均有断言 |
| H07d 跨服务及防回放 | 原scope/parent必达，GPU只准官方零目标；最终完整fake会话恢复 | final新1+旧3方法4/4，零跳过 |
| H07e 附件冻结/保护核验 | 823输入/342测试产物、GUI895/host77复用核SHA，17原件/备份保持 | 本轮无GUI/host启动、实机写0、候选/pipe0；详本轮报告 |

本轮根目录：`C:/Users/Administrator/AppData/Local/Temp/XisuraCompoundFanConfirmation-20261024`。H08a原会话/入口只读检查随后已完成（见H08行）；b在线联调/c实际效果仍待。既有host审批拒绝不重试，数值测试仍必须立即精确恢复，未知恢复值不写。

## H08细分步骤（2026-10-24）

| 步骤 | 当前结果 | 剩余 / 证据 |
|---|---|---|
| H08a 原会话与入口前检 | Completed/5Verified、未决/字段0，17原件保持，无后台/IPC | [前检](../verification/2026-10-24-home-online-admission.md) |
| H08b0 单次getter安全边界 | 仅读取不建立控制lease，不创建pipe/session，退出不触发控制恢复写 | root及独立审查；非替代服务启动 |
| H08b1 历史普通fresh V35采集 | Windows AC/DC4700、Boost2/2、停泊100/17；模式/CO/OEM未知 | [采集报告](../verification/2026-10-24-v35-partial-capture.md)，不猜模式 |
| H08b2 历史普通生产部分捕获/Complete | 真实CPU部分谓词true，但缺mode返回null，三个slot2仍拒绝；基准原文件不变 | 当前不是基准成功捕获；没有伪造身份或数值 |
| H08b3a 合法受限只读 | 标准RunAs单次capture退出0，真实模式Balanced/CO八核−50，17原件/备份保持 | 旧普通WMI失败保留历史；非完整host启动 |
| H08b3b 真实快照生产隔离捕获 | schema2/9字段，新store重载不重捕，三slot2未知SPL/SPPT Keep | 该隔离单元未写AppData；后续正式在线已独立捕获；[报告](../verification/2026-10-24-v35-elevated-snapshot.md) |
| H08b3c 合法在线联调 | 新捕获5/5、End8/8、旧空scope零写10/10沿用；旧session与新session均由真实worker完成；正式GUI真实TrayExit通过；同候选重开及session/service/epoch绑定通过 | Host exit0，独立after与before 10组一致，17边界3项合法新会话变化、14配置不变；Custom槽在线包络已解析，未点Use | 旧GUI RM351后的精确终止不计正常退出；H08c逐槽效果/立即恢复、CO−30绑定、Fan/OEM仍待；[准入报告](../verification/2026-10-25-home-online-presets-admission.md) |
| H08c 逐槽/子档效果及精确恢复 | 18/18 Partial流程观察；非全部硬件效果通过 | 新增8跨native槽各13/13准确原值、HostExit0；Office:3原失败及显式保存意图补审保留。同值与RequestStateUnverified不证明硬件效果；GPU只核127节点偏移/电压及可编程标量，非全快照一致。最新终态只读重开已过；Turbo两子档、Fan/OEM及最终验收待。见[逐槽报告](../verification/2026-10-26-native-slots-observation.md)。 |

本轮附件：`C:/Users/Administrator/AppData/Local/Temp/XisuraV35PartialCapture-20261024`。真实getter/生产程序集核验已留证，无新构建/测试方法、控制命令0、17原件/备份及V39基准不变、候选/pipe0。

## 前单元附件与终态（H04～H06）

`C:/Users/Administrator/AppData/Local/Temp/XisuraTurboSessionRestart-20261024`：初次fixture失败、补齐fixture、两次断言补强的日志/TRX/输入清单分别保留；最终822输入、342测试产物核SHA。GUI沿用491生产输入/895产物，host沿用232相关输入/77产物，均重新核SHA；没有把不同测试输入说成全量一致。

17原文件及备份保持，实机写0、候选进程/pipe0；本轮无GUI/host启动，无同类清理重试。源码/文档快照、索引与登记号见本轮报告及evidence.csv。后续每轮同时更新本表、当前接续、对应页面与证据账本。

## CPU08辅助软件残项（不替代H08主队列）

| 步骤 | 已完成 | 剩余 / 证据 |
|---|---|---|
| CPU08-S0 合同/根因 | 旧验收范围与预设意图丢失静态链已核 | 不称旧GUI运行复现 |
| CPU08-S1 最小修复 | 预设专用BIOS非数值意图；live边界不变；独立复核通过 | [报告](../verification/2026-10-24-curve-preset-bios-intent.md) |
| CPU08-S2 持久化/命令验证 | 旧及partial预设保存、新store重开、禁止CO及不扩写；最终10/10 | RED为新增helper无行为stub，不冒称旧方法RED |
| CPU08-S3 普通离线实窗/正式退出 | 主页/CPU截图、退出及17原件保持；895GUI产物核SHA | 无在线/硬件验收 |
| CPU08-S4 当前候选控件保存重开 | 离线fixture真实UIA全核−12→BIOS→保存→正式退出→新PID重开通过；实际保存文件生产解析无CO命令；17原件/备份精确恢复 | [实窗报告](../verification/2026-10-24-curve-preset-gui-roundtrip.md)；最终冻结候选回归/用户验收待，非在线/实机读值或恢复 |
| CPU08-S5 最终冻结候选回归 | 未执行；对应既有待项，本次仅补显式编号 | 受影响控件/保存/重开与必要跨页回归；用户总验收仍独立保留 |

## FAN共享协议前置细分（2026-10-24；不替代H08主队列）

| 步骤 | 已完成 | 剩余/下一步 |
|---|---|---|
| F01 来源覆盖补审 | releases空、官方文档历史仅初始提交，root核SHA/Git blob | 无新getter/逆操作/翻译合同；同源分支收束 |
| F02 selector窄审 | 高11/低10/数据12及4E/4F流程与已持有A手册相符 | 不证明本机rev02；不据此新增通过 |
| F03 SRAM/运行时映射 | 既有精确固件与MOVX双映射范围已核清 | 差值原因仍未证；仅新适用合同出现后重开 |
| F04 效果及恢复 | 本轮未做硬件调用；17原件/备份核SHA保持 | Fan/OEM/AUTO不通过，不试替代地址或未知写 |

[补审报告](../verification/2026-10-24-v35-mapping-review.md)；主队列H08b3→H08c→H09保持，CPU08-S4最终冻结候选回归待。
