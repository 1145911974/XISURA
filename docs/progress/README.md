# XISURA 项目进度入口

2026-10-26用户最新决定：先按DeepSeek推荐收敛范围，交付可使用的正式构建，再补齐高级功能和深入优化。当前目标以[首版目标](USABLE-RELEASE-GOAL.md)为准，唯一当前状态见[STATE](STATE.md)，新对话读取[交接文案](../handoffs/2026-10-26-usable-release-handoff.md)。当前R0为0/3；下方旧阶段4/全71项门槛为历史，不再作为首版全部前置。本轮仅编写交接，未构建或实机操作。


2026-10-26游戏等待审计：同一ZenlessZoneZero PID42416/出生时间连续3个目标轮仍活跃；本轮对真实进程等待30秒未退出。前轮诊断脚本已准备，本轮验收台账复核未发现新的独立可修缺陷；余项需实机/用户实物/协议新证据。当前无候选/管道，正式服务Stopped。目标工具已返回blocked，等待游戏结束；完整目标未完成、未取消。阶段4仍 **1/6**（03完成；01/02/04/05/06部分完成）。恢复后先核新鲜基线，再只读CPU采样诊断；不安装发布。

2026-10-26离线增量DIAG-CPU-USAGE-01：已派生Test-ReadOnlySensors.v1，移除AUTO/映射/UI切换及配置写回，仅getDeviceState和提供器类别Debug日志，保留原会话TrayExit/HostExit/13组/17边界核对；游戏检查覆盖准入和观察。Parser0、DryRun、最终AST及236冻结输入零差异；尚未Execute，不算实机通过。ZenlessZoneZero仍在运行，仅离线。阶段4仍 **1/6**；最新准确恢复边界自然run3，原待项保持，完整目标active，不安装发布。 [证据](../verification/2026-10-26-readonly-sensor-preparation.md)。

2026-10-26当前使用状态：只读确认ZenlessZoneZero PID42416约51% GPU引擎占用；停止候选/后台/硬件验收，仅继续离线。候选/getter0、管道无、正式服务Stopped；自然run3已准确恢复PPT65W/CO−50和13组/17边界。CPU采样缺失源码复核未发现确定缺陷，待游戏结束后类别Debug日志零控制写取证；不得降低低负载门或绕过生命周期保护。阶段4仍 **1/6**，完整目标active；其余待项及不安装发布规则保持。 [证据](../verification/2026-10-26-auto-game-defer.md)。

2026-10-26 AUTO自然上下文run2在启动前因PPT120→65W准入停止，未写入；管理员两次只读确认当前13组稳定后run3采用65W。run3未获合格低负载样本，AUTO未启用/generation0，入口CPU占用缺失、GPU45%，不外推失败瞬间数值；正常TrayExit5/5、GPUready、HostExit0，13组准确原值/五配置原字节/17原件与副本SHA通过，FullGpuSnapshotEqual=false。最新权威XisuraAutoApplicationContext-20261026/candidate-admission/auto-toggle/run3/completed-boundary.json；无候选/管道、正式服务Stopped。新增监护离线1方法通过；v5补门限失败逐样本取证，未执行，不放宽检查。阶段4仍 **1/6**（03完成；01/02/04/05/06部分完成）。下一先查CPU样本缺失，满足新鲜低负载才重试；SET-06实机保留退出/重开、Fan/OEM/Turbo/其余AUTO/总验收待验，不安装发布。 [证据](../verification/2026-10-26-auto-application-context.md)。

2026-10-26 AUTO-11自然上下文run1未通过，监护合并断言拒绝，具体分支缺失败瞬间证据；未放宽检查。同会话真实TrayExit17/17、GPUready、HostExit0，13组通过；五配置准确恢复、17原件/副本SHA一致，FullGpuSnapshotEqual=false。最新恢复权威XisuraAutoApplicationContext-20261026/candidate-admission/auto-toggle/run1/completed-boundary.json。SET-06默认关闭的退出保留功能软件/9方法/实窗已通过，源码1326及产物1008复核零差异；连后台保留退出/重开仍待集中验收。阶段4仍 **1/6**，原待项保持，不安装发布。下一先补监护失败取证及合法在途身份判据，不直接放宽未知记录。 [证据](../verification/2026-10-26-auto-application-context.md)。

2026-10-26 AUTO-11非默认保存链通过：前台限定/Office/不要求活动，真实GUI草稿不落盘→保存→重开→删除保存；完整偏好/服务精确一致，AUTO与四Follow全程关、generation0。run1旧记录补默认字段的监护误判已正常退出恢复，原失败保留。run2真TrayExit5/5/GPUready/HostExit0，13组保持、五配置原字节及17文件/副本SHA一致，无候选/IPC、正式服务Stopped；FullGpuSnapshotEqual=false。最新恢复权威XisuraApplicationOptionsSave-20261026/candidate-admission/auto-toggle/run2/completed-boundary.json。阶段4仍 **1/6**（03完成；01/02/04/05/06部分完成）。下一自然应用上下文单点；SET-06实机保留退出/重开及Fan/OEM/Turbo/其他AUTO和总验收仍待。不安装发布。 [证据](../verification/2026-10-26-auto-application-options-save.md)。

2026-10-26 AUTO-11选项增量：范围/目标/活动开关及非默认草稿重开通过，未保存、未启后台、偏好不变；原失败留证。阶段4仍 **1/6**（03完成；01/02/04/05/06部分完成）。下一AUTO关闭下保存非默认规则→删除→立即准确恢复；自然应用触发与原待项保持。见[本轮证据](../verification/2026-10-26-auto-application-options.md)。SET-06硬件保留退出/重开仍待，不安装发布。

2026-10-26 SET-06新需求已完成代码/9方法与最终真实设置页验证：退出保留开关默认关，开启停止跟随/调度并保留设置；原字节偏好已恢复，无实机参数写入。连后台保留退出待集中验收；阶段4仍 **1/6**，原AUTO/Fan/OEM/Turbo等待项不变。下一回AUTO-11，候选用XisuraKeepExit-20261026配套GUI/Service。[本轮报告](../verification/2026-10-26-keep-changes-on-exit.md)。

2026-10-26最新：阶段4 **1/6**（03完成；01/02/04/05/06部分完成）。本轮已证AUTO-05～09关闭状态五映射入口、真实idle300+低负载AC→Office:1/Quiet、AUTO-11默认选项下规则新增/草稿/保存/删除。各点立即准确恢复；应用规则范围/目标下拉定位尚待，未算通过。DC游戏历史首退失败/重试HostExit未知保留；最新应用规则run2正常TrayExit5/5、GPUready、HostExit0，13组保持、五配置原字节及17文件/快照SHA一致，无候选、正式服务Stopped。最新权威XisuraDisabledApplicationRule-20261026/candidate-admission/auto-toggle/run2/completed-boundary.json。零产品源码/构建变更。下一定位应用规则组合框真实UIA树/选择模式，再补选项及自然应用上下文单点；不重做已过映射/idle/基础规则链。负载/温控/DC/Follow、Fan/OEM、Turbo子档及实物/用户总验收仍待，不安装发布。 详见[本轮应用规则](../verification/2026-10-26-auto-application-rule-editor.md)、[真实闲置](../verification/2026-10-26-auto-real-idle-retry.md)、[五目标映射](../verification/2026-10-26-auto-disabled-mappings.md)。本条覆盖下方历史接续。

2026-10-26 11:15：AUTO-01启停及退出恢复已通过；阶段4仍 **1/6**，H08c18/18仍Partial。最新恢复权威为XisuraAutoBaselineValidation-20261026/candidate-admission/auto-toggle/run2，原值13/13、17对SHA、HostExit0，无候选。idle/负载/温控/应用及Follow、Fan/OEM/Turbo子档仍待。 详见[本轮证据](../verification/2026-10-26-auto-baseline-validation.md)。以下为历史记录，由本条覆盖接续位置。

2026-10-26 01:06权威接续：阶段4 **1/6**（03完成；01/02/04/05/06部分完成）。H08c **18/18 Partial流程观察**，新增8槽均逐点真实退出、独立13/13准确原值及HostExit0；Office:3原监护失败和显式Set补审保留，不升格硬件实效。末槽后同候选只读重开60597016通过：原Completed自然归档/新generation0及pending-owner-batch-proof空、在线13/13保持，真实TrayExit Completed5/5/GPUready、HostExit0、最终13/13及17对SHA通过。最新恢复边界：C:/Users/Administrator/AppData/Local/Temp/XisuraLightingCheckpoint-20261026/candidate-admission/final-reopen/run2/completed-boundary.json；旧Custom3-3边界转历史，无候选运行。下一AUTO-01真实GUI启用→关闭→立即退出恢复；四Follow=false经Compiler过滤，不能因目录含未Follow页面人为阻断，也不将配置重编译算idle。Fan/OEM、Turbo两子档、实体/总验收仍待，不重测已过点、不安装发布。详见[逐槽观察](../verification/2026-10-26-native-slots-observation.md)及[最终重开](../verification/2026-10-26-native-slots-final-reopen.md)。

2026-10-26最新：用户确认退出仍按原灯光恢复规则，休息期自主推进。灯光检查点修复已接入正式Service，真实重开归档旧90c51ea1、空pending及在线身份/13组保持已核；首Office:1监护因合法AUTO revision变化误报并立即正常退出。原be2fca79 Completed12/12、HostExit0、独立13/13准确恢复、preferences原SHA一致。最新17边界XisuraLightingCheckpoint-20261026/candidate-admission/final-boundary.json；无候选。下一修正监护按factory-v7 Keep语义逐点测试，不把Partial记全通过；阶段4仍1/6。见[报告](../verification/2026-10-26-lighting-checkpoint-lifecycle.md)，覆盖下方旧Active/暂缓退出记录。

2026-10-25 23:20最新：用户明确背板灯/A面标志关闭是主动设置，要求不要恢复灯光。独立读回logo=false及quickSettings.lidLogo=false；性能仍Balanced/PPT120W/八核CO−50/AC-DC4700等原值。恢复检查在TrayExit前拒绝，未发退出或灯光恢复；仅停止独立收尾监护40588，原Service40608/GUI10204及session90c51ea1-96d4-4587-84f0-e072fc095b55仍Active，原journal/epoch未覆盖。Office:1未应用、watcher未启动；阶段4仍1/6、H08c10/18。下一先只读核清原Active灯光pending归属及保留用户关闭状态的退出路径，不运行旧on快照恢复或另启候选。见[Office:1准入及用户灯光决定](../verification/2026-10-25-office1-admission.md)。本条覆盖下方无候选/无操作接续记录。

2026-10-25模式退出缺陷实机闭合：真实ack及显式高级baseline鲜读修复后，用户主页办公→独立PM55W/80000/120000及3字段归属匹配→真托盘退出原sessiona9fb515b Completed17/17、HostExit0，最终13组准确回原。相同产物只读重开sessionae41c603无旧batch/待办重放，13组保持，再正常退出5/5、HostExit0，无候选运行。阶段4仍1/6，仅03整项完成；H08c仍10/18流程观察，本轮主按钮不算Office:1槽。下一回原计划Office:1单槽，无需重复本缺陷/灯光已过测试；性能写入由用户操作。详见[模式生命周期实机证据](../verification/2026-10-25-mode-ack-freshness-lifecycle.md)。

2026-10-25修正版实机仍退出失败：真实provider只回InterfaceAcknowledged而新增helper强制VerifiedPerformanceMode，导致仍未记录副作用；另发现1秒SMU缓存需显式鲜读。已优先将本次原session007738be-eed3-4d05-bfb8-0232f959790b准确恢复并真托盘重试收尾：Completed17/17、HostExit0，最终13组原值一致，无候选运行。该次首次退出不计通过；先闭合真实ack+缓存回归再启动候选，禁止按下方过期Active重复操作。阶段4仍1/6，H08c10/18流程观察。见[二次失败及恢复报告](../verification/2026-10-25-mode-entry-real-ack-failure.md)。

2026-10-25修正版已真实启动并检查主页：Service31636/GUI36948，新session007738be-eed3-4d05-bfb8-0232f959790b、epoch639285339634685776，Active；在线绑定及启动后13组原值比较通过。仅等待用户办公主按钮→托盘退出的本缺陷复验；无新性能写入测试。当前恢复权威是此Active会话，不得按下方旧Completed另启候选。阶段4仍1/6；详见[修正版候选记录](../verification/2026-10-25-mode-entry-fixed-candidate.md)。

2026-10-25模式退出失败已定位并收尾：主页游戏→办公后，原生PPT/TDC/EDC副作用未记录，被退出邻接检查误判Conflict。已按原会话严格核验并恢复Balanced/PPT120W/TDC108000/EDC160001/CO八核−50/橙色亮度3；真实托盘重试后原session Completed、17/17、HostExit0，退出后13组独立对照通过；首次正常退出仍失败。修正版已记录模式入场稳定副作用，独立回归10/10；当前先完成修正版同路径实机复验，再Office:1。阶段4仍1/6，H08c仍10/18流程观察；本轮未操作预设槽。详见[退出冲突修复报告](../verification/2026-10-25-mode-entry-exit-conflict.md)。本条覆盖下方旧接续位置；不安装发布。

2026-10-25用户已明确选择成熟项目固件接管标准：取消隐藏固件状态逐字节恢复门，保留已知CPU/Windows数值及GPU/灯光既定恢复、立即恢复和独立后验。此前同一隐藏逆合同阻断已被新决定解除；目标工具此前blocked为历史状态，完整目标继续执行。阶段4仍 **1/6**，仅03完成，01/02/04/05/06部分完成；H08c仍10/18流程观察，余8槽未验。三路已确认普通native链现有代码可复用，不接通无关OEM写stub、不重复构建。新增两固定源码与无写入鲜读：Balanced/PPT120W/八核CO−50/橙色亮度3；17恢复文件保持。下一先Office:1单槽及准确立即恢复，再其余7槽；风扇实际通道失败和OEM编辑保持主模式仍独立处理。见[用户确认方案](designs/2026-10-25-firmware-takeover-recovery.md)和[执行计划](../superpowers/plans/2026-10-25-mature-firmware-takeover.md)。本条覆盖下方旧阻断要求；不安装发布。

2026-10-25第3轮阻断审计：目标工具已返回 **blocked**；阶段4 **1/6**，仅LIFE4-03完成，01/02/04/05/06部分完成。同一native/Fan/OEM准确恢复合同缺口连续3轮无新增推进。1319输入、17恢复边界文件及70ID验收清单无变化；候选/测试/dotnet进程0，全部子代理已完成，无live任务可等待。SensorShutdown权威边界保持，完整目标未完成；不重复构建或已过测试，不写硬件，不安装发布。恢复条件：新增适用协议/准确逆操作依据、可独立实施的具体软件缺陷，或允许剩余验收推进的外部条件变化。证据：`C:/Users/Administrator/AppData/Local/Temp/XisuraNativeRecoveryReassessment-20261025/no-progress-audit-3.json`（E-10431）。本条覆盖下方历史active接续。

2026-10-25第2轮无推进复核：目标active，阶段4 **1/6**；01/02/04/05/06部分完成、03完成。当前1319构建输入/17恢复边界文件逐一SHA及长度核对零差异；候选/测试0，5个dotnet均为MSBuild保留节点，子代理全部完成，无live任务可等待。native/Fan/OEM准确逆合同仍缺，无新独立安全点；连续无新增推进2轮。保持SensorShutdown权威边界，不重建/重测/写硬件；完整范围及验收前不安装发布不变。证据：`C:/Users/Administrator/AppData/Local/Temp/XisuraNativeRecoveryReassessment-20261025/no-progress-audit-2.json`；下一需新适用协议事实、具体软件缺陷或外部验收条件变化。本条覆盖下方旧接续。

2026-10-25恢复合同复审：阶段4 **1/6**，仅03完成，其余五项部分完成；目标active。本轮主代理源码核对、Sol协议复核、Luna70ID审计未找到新的可关闭项，未构建/重测/写硬件。旧报告Windows恢复表述已纠正；SensorShutdown权威边界保持，连续无新增推进计数1。见[六项状态、缺口与接续条件](../verification/2026-10-25-native-recovery-reassessment.md)，覆盖下方旧接续。

2026-10-25最新sensor增量（覆盖下方旧接续）：目标active，阶段4 **1/6**，仅LIFE4-03完成。正常停止改用精确版本绑定的sensor清理权限，不解除普通暂停保护；RED2失败→GREEN10/10，Service构建0警告0错误。复用冻结GUI真实启动/两只读IPC/正常TrayExit通过，session a9a26a25-6fb2-4258-a6f0-96e87e689bc5，Host exit0/候选及pipe0。日志明确1次sensor清理完成，0 warning/failure、0 invalidFrame、0 deferred；39/39控制保持，PPT鲜读120W未回写65W，17边界14保持/3合法推进、AUTO44。最新边界`XisuraSensorShutdown-20261025/readonly-current-baseline/latest-gui-admission/completed-boundary.json`；EOF边界转历史。下一接回native/Fan/OEM准确恢复合同及余8跨native槽，不重做已过硬件点。清理66,105,982字节，保留72文件/38,027,549字节Service供续验，GUI复用。见[正常停止清理报告](../verification/2026-10-25-sensor-normal-shutdown.md)。

2026-10-25最新IPC增量（覆盖下方旧接续）：目标active，阶段4 **1/6**，仅LIFE4-03完成。新帧边界EOF误报已修，截断/坏帧仍拒绝；RED2失败→GREEN10/10。Service构建0警告0错误，复用冻结GUI完成真实启动、两次独立只读IPC和正常TrayExit；session 4ddc045c-281d-4607-ac68-2fdc081d38cf，Host exit0，候选/pipe0。39/39控制保持，PPT鲜读120W未回写旧65W；17边界14保持/3合法推进，AUTO44。invalidFrame从4降至0，仍有1条sensor延迟关闭，未称完整teardown通过。最新边界：`XisuraFrameEof-20261025/readonly-current-baseline/latest-gui-admission/completed-boundary.json`；上一边界转历史。下一单独解决终止清理合同，native/Fan/OEM及余8跨native槽仍待；不重做已过硬件点。清理66,062,106字节，保留72文件/38,024,861字节后台供续验；GUI复用不重复。见[IPC修复与集成](../verification/2026-10-25-ipc-normal-disconnect.md)。

2026-10-25最新候选集成：目标active；阶段4仍1/6，仅LIFE4-03完成。回滚归属修复已进入新正式候选，Service/GUI构建均0警告0错误；真实无参数启动、两次独立只读IPC及正常TrayExit通过，session a843e899-7375-4e95-a370-b24abe84588e，Host exit0、候选/pipe0。39/39后续控制检查含明确Balanced索引保持；17边界14保持/3合法推进，AUTO44不变。首次前检发现PPT120W异于旧65W，未启动候选即拒绝；保留当前鲜读120W完成只读检查，未回写旧65W，原因未归属。新权威边界为XisuraNativeRollbackIntegration-20261025/readonly-current-baseline/latest-gui-admission/completed-boundary.json，旧QuickReverse边界转历史。保留4条invalidFrame、传感器延迟关闭、PowerShell时间哨兵/空对象序列化限制。下一先隔离确认正常帧边界EOF误报，不吞截断/坏帧；native/Fan/OEM准确逆操作及余8跨native槽仍待。见[集成实窗报告](../verification/2026-10-25-native-rollback-integrated-gui.md)。

2026-10-25最新软件增量：目标active；阶段4仍1/6，仅LIFE4-03完成。原生模式即时失败回滚的Windows归属缺陷已复现并修复：native/getter快照仅核对，已知显式写恢复紧邻前值，重复部分写先拒绝未知漂移；native-only及外部方案/索引变化不覆盖，失败保留待办。10关键方法通过，Sol独立复核无阻断；无实机写入/GUI启动/安装发布。6文件源码已变，旧正式候选未替换，历史实机证据仅对应旧候选。下一在集成门重建受影响产物及零写启动/只读重连，native/Fan/OEM准确逆操作缺口仍待；不重做已过硬件点。见[失败回滚归属修复](../verification/2026-10-25-native-windows-rollback-ownership.md)。本条覆盖下方较早blocked/源码未变状态。

2026-10-25最新状态：目标active，阶段4仍1/6，仅LIFE4-03完成。用户确认D:/下载/R7_MRID6_23_V35.exe为实际刷写包；当前EXE与10/24已分析包同SHA，内层归档/BIOS/EC样本链已独立核验。此前遗漏原包报告而要求补包的判断已纠正，撤销待用户提供同一文件条件。OS报告V35/EC0.35，不外推运行镜像一致；仍缺native/Fan/OEM准确恢复合同。本轮补来源关联与纠错，不新增硬件通过、不重做同样本静态窗口/已过测试。见[用户确认V35包](../verification/2026-10-25-user-confirmed-v35-package.md)。

2026-10-25最新状态：目标工具已返回 **blocked**；阶段4仍 **1/6**，仅LIFE4-03完成。相同native/Fan/OEM准确读取与恢复合同缺口连续3个无进展目标轮；4相关源码未变，候选进程0，70ID范围未缩减。其余独立点已过、属实物/最终验收或禁测，无可等待的live任务。本条覆盖下方历史active/进行中快照。恢复条件：新增适用的协议/准确逆操作依据、可独立实施的具体软件缺陷，或允许剩余验收推进的外部条件变化。不重复构建/已过测试，不安装发布。详见[当前执行位置](CURRENT-TASK.md)及`XisuraUpstreamDelta-20261025/root/no-progress-audit-3.json`。

当前阶段4 active，1/6（仅LIFE4-03完成）；H08c为10/18流程观察。HOME-06/07反向GUI现已通过：4次操作含前置0→1及真实反向1→0立即恢复，Fn恢复89ms、确认后0.489秒启动；触控板恢复82ms、确认后0.450秒启动，无独立写兜底，另一byte保持0，已核实际恢复截图。正式session Completed/5Verified/GPU ready、Host exit0，候选/pipe0。8帧7组controls保持；WindowsSchemes为空、OEM为null，均未采集，不能证明该域保持。见[范围纠正](../verification/2026-10-25-snapshot-evidence-scope-correction.md)。GPU可编程项与标量保持；跨帧409项基频差异−30…+30，不称全快照零差。17边界14不变/3合法变化，AUTO revision44。 最新权威边界：`C:\Users\Administrator\AppData\Local\Temp\XisuraQuickReverseGui-20261025\latest-gui-admission\completed-boundary.json`；post-CO边界现为历史。HOME-06/07仍待实体效果与最终用户验收。 剩余跨native写入支线仍先核native完整隐藏写集合、Fan保存/生效关系、STSM逆入口及CMEN/FNQS原配置恢复保证；研究不计硬件通过。CO、四槽、只读重开不重复；CO Host ExitCode仍未知。见[HOME-06/07反向GUI报告](../verification/2026-10-25-quick-reverse-gui.md)。

历史增量（2026-10-25旧状态）：[旧会话恢复收尾](../verification/2026-10-25-original-session-restored-completed.md)、[最新GUI生命周期](../verification/2026-10-25-latest-gui-lifecycle.md)与[在线预设准入](../verification/2026-10-25-home-online-presets-admission.md)记录当时同候选重开/session绑定；阶段4仅LIFE4-03完成，未点Use。该增量对CO−30绑定、Fan/OEM的待验描述已由上方当前接续更新。

当前接续（唯一有效）：当前阶段4 active，1/6（仅LIFE4-03完成）；H08c为10/18流程观察。HOME-06/07反向GUI现已通过：4次操作含前置0→1及真实反向1→0立即恢复，Fn恢复89ms、确认后0.489秒启动；触控板恢复82ms、确认后0.450秒启动，无独立写兜底，另一byte保持0，已核实际恢复截图。正式session Completed/5Verified/GPU ready、Host exit0，候选/pipe0。8帧7组controls保持；WindowsSchemes为空、OEM为null，均未采集，不能证明该域保持。见[范围纠正](../verification/2026-10-25-snapshot-evidence-scope-correction.md)。GPU可编程项与标量保持；跨帧409项基频差异−30…+30，不称全快照零差。17边界14不变/3合法变化，AUTO revision44。 最新权威边界：`C:\Users\Administrator\AppData\Local\Temp\XisuraQuickReverseGui-20261025\latest-gui-admission\completed-boundary.json`；post-CO边界现为历史。HOME-06/07仍待实体效果与最终用户验收。 剩余跨native写入支线仍先核native完整隐藏写集合、Fan保存/生效关系、STSM逆入口及CMEN/FNQS原配置恢复保证；研究不计硬件通过。CO、四槽、只读重开不重复；CO Host ExitCode仍未知。

汇报口径：固定显示“当前阶段：已完成数量/全部数量”（例如12/56）。分子仅计本阶段已验收完成项，分母为本阶段全部项，不是未完成数。阶段4沿用LIFE4-01～06，当前1/6；部分完成不计整项完成，逐项列出本阶段全部任务的状态、已证范围、剩余及当前项。不混入其他阶段或全项目数量；旧70功能和混合21步骤均不作分母。

[F01来源/F02 selector补审与F03～04未证范围](../verification/2026-10-24-v35-mapping-review.md)；静态分支收束，不新增功能通过。

[CPU08-S4当前候选控件保存/跨进程重开](../verification/2026-10-24-curve-preset-gui-roundtrip.md)已验；最终候选回归待。

[H08b0～2新鲜V35采集/生产部分基准准入](../verification/2026-10-24-v35-partial-capture.md)。

[H08a在线入口/原会话只读前检](../verification/2026-10-24-home-online-admission.md)。

[阶段4小任务台账](STAGE4-SUBTASKS.md) / [本轮混合失确认续跑](../verification/2026-10-24-compound-fan-confirmation.md)。

[阶段4小任务台账](STAGE4-SUBTASKS.md) / [本轮跨服务恢复](../verification/2026-10-24-turbo-session-restart.md)。

[HOME-03显式页确认后记忆](../verification/2026-10-24-preset-page-commit.md)。

[A部分本机基准：软件链与普通离线窗口](../verification/2026-10-24-partial-scheduling-baseline.md)。后文带日期增量为历史，不覆盖页首。

[基准坏文件修复与部分基准审查](../verification/2026-10-24-scheduling-baseline-invalid-file.md)。

[HOME有效意图与V35基准准入](../verification/2026-10-24-home-effective-presets.md)。

[HOME实际应用前字段合同与V35元数据](../verification/2026-10-24-home-live-contract.md)。

[最新后台实际只读联调与正式重启候选排除](../verification/2026-10-24-home-readonly-integration.md)。

[HOME-02写后读值缺失修复](../verification/2026-10-24-home-post-write.md)。

[HOME-02首次撤销读值缺失修复](../verification/2026-10-24-home-read-loss.md)。

[HOME-02外部变更后的跳过保护](../verification/2026-10-24-home-skipped-retry.md)。

[HOME-02跨页字段失败续跑修复](../verification/2026-10-24-home-field-release.md)。

[HOME-02最终native失败续跑修复](../verification/2026-10-24-home-partial-release.md)。

[HOME槽位成功回复与刷新故障修复](../verification/2026-10-24-home-slot-reply.md)。

[HOME子档完整基线修复](../verification/2026-10-24-home-advanced-baseline.md)。

[V35诊断互斥与手册复核](../verification/2026-10-24-v35-i2ec-mutex.md)。

[V35双通道实机只读结果](../verification/2026-10-24-v35-dual-read.md)。

[V35扩展状态机与邮箱合同](../verification/2026-10-24-v35-extended-state.md)。

[V35只读对照与保存态结果](../verification/2026-10-24-v35-read-crosscheck.md)。

[V35原包、精确EC样本与静态调用链](../verification/2026-10-24-v35-local-package.md)。

[目标域只读结果](../verification/2026-10-24-gpu-targeted-getter.md)；[本地固件/OEM合同](../verification/2026-10-24-local-firmware-oem-admission.md)。

[Kennedy镜像来源准入](../verification/2026-10-24-v35-firmware-source-admission.md)。

[Turbo真实托盘样式往返](../verification/2026-10-24-turbo-logo-style.md)。

[触控板单次GUI应用与独立立即恢复](../verification/2026-10-24-touchpad-gui-roundtrip.md)。

[Fn单次GUI应用与独立立即恢复](../verification/2026-10-24-fn-lock-gui-roundtrip.md)。

[V35新来源与上游恢复合同窄审](../verification/2026-10-24-v35-new-source-contracts.md)。

[GPU预设显示实窗往返与CPU入口范围纠正](../verification/2026-10-24-gpu-preset-display-roundtrip.md)。

[主页物理内存来源实窗修复](../verification/2026-10-24-physical-memory-readout.md)。

[主页触控板/Fn独立只读准入](../verification/2026-10-24-home-quick-readonly.md)。

[GPU支持范围显示实窗修复](../verification/2026-10-24-gpu-clock-range-display.md)。

[CO逐核数值实窗与退出恢复](../verification/2026-10-24-co-percore-gui-lifecycle.md)。

[EDC实际界面调节与退出恢复](../verification/2026-10-24-edc-gui-lifecycle.md)。

[EDC独立标量与实际只读界面](../verification/2026-10-24-edc-direct-scalar.md)。

[TDC实际界面调节与退出恢复](../verification/2026-10-23-tdc-gui-lifecycle.md)。

[TDC独立标量与实际只读界面](../verification/2026-10-23-tdc-direct-scalar.md)。

[CO编辑方式实际窗口](../verification/2026-10-23-co-editor-mode-gui.md)。

[V35恢复合同窄审](../verification/2026-10-23-v35-recovery-contract-followup.md)。

[SMU互斥修复/9项隔离及新后台只读实窗](../verification/2026-10-23-smu-pci-mutex.md)。
[PBO可见入口/PPT未归属观察](../verification/2026-10-23-pbo-visible-readonly-runtime.md)。

历史接续（2026-10-23，已被顶部状态替代）：SET-04系统点击打开编辑器已有截图/UIA，但稳定前台/拖拽准入未闭合，未执行拖拽，留最终用户；原17文件/19产物/822执行项保持、候选/IPC0。下一CPU-20 PBO当前可见编辑入口/归属及退出恢复合同只读审计，不重复旧传输点/Offscreen证据，不写参数。权威CURRENT-ACCEPTANCE.csv；SPL/Fan/AUTO及总验收仍待，目标active、阶段4/7，不安装发布。

[SET-04本轮证据](../verification/2026-10-23-settings-pointer-runtime-admission.md)。

历史接续（2026-10-23，已被顶部状态替代）：70稳定ID归并及CPU-07只读准入完成；仅一个现存平衡方案，六索引已捕获，未创建/切换，实际方案往返仍待。下一SET-04真实指针拖拽排序的只读控件/回退准入，复用已过保存/重启/反馈；不改性能/模式/硬件。权威CURRENT-ACCEPTANCE.csv；SPL/Fan/AUTO及用户总验收仍待，目标active、阶段4/7，不安装发布。

[CPU-07只读结果](../verification/2026-10-23-windows-scheme-readonly-admission.md)。

2026-10-23：70稳定ID已归并至[唯一当前验收清单](CURRENT-ACCEPTANCE.csv)，[范围与下一动作](REMAINING-ACCEPTANCE.md)；旧parallel队列仅历史。CO全核/本机−30退出、选择器快输入、Turbo后验及SET-01主动开关的旧待办已淘汰，未扩写实物/最终候选范围。下一仅CPU-07现存Windows方案只读准入：列方案及fresh活动方案/关联索引，核无native mode写及准确恢复合同；不创建/切换方案。SPL/Fan/AUTO实际效果和最终总验收仍待；目标active、阶段4/7，不安装发布。

## 历史增量（以下旧“下一”不覆盖当前清单）

2026-10-23：[SET-01主动自启往返](../verification/2026-10-23-startup-registration-roundtrip.md)已实际通过：正常RunAs候选设置UI开→独立任务XML路径／SID／HighestAvailable核验→立即关，task／Run／Approved恢复原null；正式TrayExit、822执行项／17原件保持、候选／IPC0。未执行任务／登录／重启，生产未改，不需重建；Release安装及真实登录仍待。首轮账户名规范化校验失败已准确恢复并留证，脚本修正后通过。HOME-04／05只读依赖已核而不切换；下一归并70ID剩余验收清单；SPL／Fan／AUTO实机和总验收保持待。目标active、阶段4/7，不安装发布。

2026-10-23：[原生模式与Windows漂移归属](../verification/2026-10-23-mode-windows-drift-containment.md)已核：模式生产仅MI WMI写入，无OS索引写入归属证据；撤回将fake相邻频率变化视为可认领模式副作用的推论，保留Conflict。新增2/2隔离方法证未归属漂移不覆盖、准确对齐后同父续跑、已验模式不重放；790输入稳定、既有818执行项及17原件不变。生产未改，无需重建／重开候选。最初错误归属假设2失败及一次编译错误留证，不能称产品RED→GREEN。Windows疑点已收口；下一SET-01主动自启开关：鲜读任务／Run原态→正常RunAs候选开启→独立XML→立即关闭复核，不运行任务／登录／重启，SPL／Fan实际效果仍待，不重复已过单元。目标active、阶段4/7，不安装发布。

2026-10-23：[最新候选实际只读集成](../verification/2026-10-23-auto-thermal-readonly-integration.md)完成：host重建792输入／11产物，GUI319相关输入／8产物SHA未变而复用；19产物／818执行项核验。CPU及自动化页实际查看并正式TrayExit，429请求全getDeviceState，17原件无差、候选／IPC0。未运行真实自动调度，不把读取／退出扩大为实机切档恢复；下一核模式变更的Windows副作用归属／恢复，随后按70ID未验入口推进。SPL三路及Fan实机待验保持，不重复本轮或无据映射写；目标active、阶段4/7、不安装发布。

2026-10-23：[SPL合同与自动化温控](../verification/2026-10-23-spl-auto-thermal-unit.md)已完成本软件单元：SPL三路活动值／保存字节／CMEN恢复仍缺合同，不重复建快照、不开放OEM；修复单项CPU前置拒绝Mutation.Unknown误分类。真实RED1→最终Automation4＋Hardware2＋Service4＝10/10，789输入稳定，18前后冻结／17原件SHA保持。温控worker已证Release拒绝不推进、成功先Release后Office、过滤Fan页、Disable／End准确恢复，仅fake硬件。下一重建受影响host／GUI并冻结清单→实际只读集成→非游戏自动化真实触发准入；无准确关联状态恢复依据则不启用，转剩余未验入口，不重复SPL/Fan无据写。生产已变，旧host不可复用；目标active、阶段4/7、不安装发布。

2026-10-23：[I2EC最小权限只读](../verification/2026-10-23-i2ec-permission-readonly.md)完成：200D=C3/C3、低两位3/3，与A手册读写编码一致，不支持整体只读假设；不证明1060可写。固定22 selector输出／2输入、EC值写0；7输入／17原件无差、PID退出／IPC0，普通token首拒绝与正常RunAs成功均留证。Fan待验保持，下一转同阶段SPL三路有效限制／保存值／CMEN恢复合同及自动化；不盲重试映射。生产仍是已验证回滚修复版本，下一实机前须重建集成清单；阶段4/7、目标active，不安装发布。

2026-10-23新增：[实际模块策略与即时回滚](../verification/2026-10-23-fan-module-policy-rollback.md)：真实AMX与磁盘SYS均无4F／80值过滤，root／Sol独立核原字节；不代表物理EC写入成功。修复映射已恢复后普通Release误读不可用目标RAM；RED1→最终10/10，786输入稳定，原17项SHA保持。无硬件／GUI／后台；Fan效果仍未通过、阶段4/7。下一先核既有I2EC权限读取合同；无新增协议事实则推进同阶段SPL／自动化，Fan保留待验；不重做身份采样或映射写。生产已变，下一实机须重建集成清单，旧789不复用。

2026-10-23最新：[Fan首次实机准入](../verification/2026-10-23-fan-live-admission.md)：验收宿主7/7＋独立reader及合同2项，共9方法通过；789输入稳定、885执行项、两版各79冻结。实机2300RPM请求在1060映射确认处失败：写80后读0，targetsCaptured/TargetWritesStarted均false，尚未写目标；普通Release被pending拒绝，正式End成功，独立1060=0→0、Completed、未决0、后台/IPC0。8组控制/Windows/OEM与14配置不变，3日志正常前进；Fan效果未通过、阶段仍4/7。最新准确17项边界改用XisuraFanLiveAdmission-20261023/boundary.json；严禁回填旧journal。下一仅定位成熟V35映射写入/确认语义，不盲加重试或弱化读回，不重测已过项；总验收前不安装发布。

2026-10-23最新：[Fan默认PawnIO准入](../verification/2026-10-23-fan-pawn-admission.md)：默认PawnIO工厂与板级门隔离的软件检查完成；最终10/10、786测试输入，host/GUI输入789、19产品。只读173请求全getDeviceState，17项原件与上次PPT完成边界After一致；其中3项journal已在该历史边界前进，本单元未再改journal。IPC为0并已正式TrayExit。新鲜只读快照确认V35且fanControl/strongCooling可用，fan EC control/mapping未观测；PowerShell反射因System.Management版本冲突失败；独立驱动身份和Fresh .NET候选检查通过，已验证依赖可信。Fan实机未做、未验收，阶段4仍4/7；下一实机前promotion-WAL准入、独立只读1060/RPM及恢复预检，再Fixed小步→立即Release/Finish确认；SPL与自动化仍待。

本单元附件已登记E-4070–4223：153项索引、154账本行；root独立核44冻结（17源码/27产物）、785测试输入/788集成输入、17原件、70ID与Fan CSV/MD一致，历史ledger字节前缀保持。测试保留11轮（含2轮编译失败），共10不同方法；最终10/10、零跳过。

2026-10-23最新：[Fan映射租约集成](../verification/2026-10-23-fan-mapping-transport-integration.md)：transport/provider/runtime已贯通，最终10/10、零跳过；785测试输入、788集成输入稳定。普通Clear保留映射/归属，最终退出准确恢复bit7并独立观察；首次目标WAL失败不触外部目标，已落盘再抛保留Pending。同进程/新进程及完成后续End已测。最新host/GUI重建19产物，实际CPU高级/Fan只读检查、正式TrayExit；205请求全getDeviceState、17原件无差、后台/IPC0。Fan实机仍待，唯一阶段4=4/7。下一可信PawnIO默认factory/准入→新执行清单→Fan实际小步与立即恢复；SPL原值/CMEN仍待，不重测已过PPT/MP1/GPU/灯光。原件边界仍PptRoundtrip-20261023-completion，旧813清单不复用，不安装发布。

2026-10-23最新：[Fan目标写入阶段与映射恢复顺序](../verification/2026-10-23-fan-target-write-stage.md)：日志合同Final2 10/10、零跳过；RED 3/7及晋级复核RED 1/9均留证。必填粘性TargetWritesStarted在首次目标/控制写前持久化；恢复映射前清目标Pending，写过则逐项释放/确认目标与控制归零，未写则保持首次基线。781项测试构建输入、6源码/8 DLL、17原件/70ID经核验；旧transport仍在端口调用前拒绝新metadata，集成门保留。未运行GUI/后台或硬件，Fan未通过，阶段4为4/7。下一步：transport获取/准确恢复与runtime独立退出观察→重建最新host/GUI及准入清单→实机准入；完整捕获后再次获取映射的生命周期仍待定义。边界仍PptRoundtrip-20261023-completion；3个生产源码已变，旧813实机清单不复用。

2026-10-23最新：[PPT实机单点](../verification/2026-10-23-v35-ppt-roundtrip.md)通过：新鲜Balanced／PPT120W，独立120→119→检测完立即120→正式End后120；其他PM限制／模式不变，独立11组控制及14配置保持。同会话Completed／5Verified／GpuReady／未决0／后台0；783输入／13产物／10源码冻结／813执行项root核验。无新构建或测试方法，不重做此单点。下一准确17原件边界必须用XisuraV35PptRoundtrip-20261023-completion/boundary.json；旧retry4边界仅历史，不能回退journal。下一SPL三路有效限制／保存值／CMEN恢复合同→Fan→自动化。仅有效寄存器往返及立即恢复通过，可写GUI／非零PPT退出恢复仍待；唯一阶段4、70ID和用户总验收未过，不安装发布。

2026-10-23最新：[PPT独立准入与范围](../verification/2026-10-23-v35-ppt-admission.md)软件单元完成：仅已验证V35／PM540105开放单PPT45–120W／0.001W，准确恢复域独立；PPT升功耗及批前缀温度保护、父摘要反馈与页面刻度已接通，aggregate／OEM仍只读。最终10不同方法通过，783输入／13产物／22旧冻结／10新源码／17原件核验；最新候选CPU高级页已看图，439请求全只读、正式TrayExit成功、独立11组控制及14配置不变，后台0。本次Balanced／PPT120是新鲜实测，不写回历史65。下一PPT单点及立即准确恢复→SPL→Fan→自动化；实机PPT写入／可写GUI仍待。唯一阶段4、70ID及用户总验收未过，不安装发布。

2026-10-22最新：[MP1实机单点](../verification/2026-10-22-v35-mp1-roundtrip.md)通过：当前Balanced／PPT65W，独立MP1 99→98→检测后立即99→正式End后99；其他限制及模式不变，同会话Completed／5Verified／无归属未决／后台0，独立10控制组及14配置保持。root核783输入／13产物／22冻结／811执行项／17原件一致，无新构建或测试方法。retry3因fresh模式已变化在Begin前安全拒绝，保留失败；retry4按当前模式执行，未切回历史Turbo。

下一准确边界必须用XisuraV35Mp1Roundtrip-20261022-retry4-completion/boundary.json；顺序PPT范围依据／SPL附加状态→Fan→自动化。仅证明温限有效寄存器往返与立即准确恢复，不证明负载稳定性、可写GUI或非零温限退出恢复；CPU-01..03、完整70ID及唯一阶段4仍未整体通过，不安装发布。

2026-10-22最新：[MP1能力反馈修复](../verification/2026-10-22-v35-mp1-capability.md)已闭合：父SMU保留独立MP1权限，aggregate／PPT／OEM仍只读；最终Service5＋UI6＝11方法通过（筛选误计超10上限，偏差及原失败保留）。最新host重建与实际CPU高级／Fan窗口、正式TrayExit完成，162请求全读取，783输入／13产物／22冻结／17原件root核验一致，GUI／host／IPC0。本轮无性能控制写；两次独立EDC均160001mA，相对历史160000的差异保留，未回写。

两次MP1实机尝试均未真正写98：retry1因宿主依赖冲突未发请求；retry2被父SMU错误降级拒绝／NoMutation。各自独立后验Completed／5Verified／14配置不变／后台0；原失败不覆盖。下一使用retry2-completion/boundary.json当前17边界、新783输入与新产物重建预执行清单，fresh准确试前值及恢复准入后仅MP1 99→98→立即恢复99／独立确认，再PPT范围／SPL→Fan。唯一阶段4、完整70ID及用户总验收未通过，不安装发布。

2026-10-22最新：[Completed跨BIOS交接](../verification/2026-10-22-completed-firmware-transition.md)已修，最终10方法通过；783输入／13产物／21冻结／17原件核验通过，最新host实际只读退出0。首次MP1实机准入被旧会话门槛拒且未写98，失败保留；新产物retry默认dry及808预执行清单已准备（无硬件）；下一MP1实机及立即恢复流程。完整阶段4／70ID及用户总验收未过，不安装发布。

2026-10-22 MP1附件E-3199–3356共158项root核SHA／长度通过，20冻结及782输入无差；缓存`XisuraV35Mp1Admission-20261022`保留必要证据／回退文件。完整阶段4及实机温限调节／恢复仍待，不安装发布。

2026-10-22最新：[MP1温限独立准入](../verification/2026-10-22-v35-mp1-admission.md)源码／10方法／最新后台只读实采完成，782集成输入／13产物／20冻结／17原件root核验通过；MP1 raw可写而PPT／OEM／aggregate只读。未实机调参，候选／host0。下一按CURRENT-TASK单独验MP1效果与立即恢复，再PPT范围／SPL→Fan；完整阶段4、70ID及用户总验收未过，不安装发布。

2026-10-22最新：[CPU逐字段页面接入](../verification/2026-10-22-v35-scalar-ui.md)，最终10/10、最新候选CPU高级／Fan实际窗口、正式退出及17原件不变已证。下一direct范围／实机恢复准入→SPL→Fan；生产guard关闭，完整目标阶段4及用户总验收未通过，不安装发布。

2026-10-22直接事务附件登记E-2984–3130收口：147附件／28纠正冻结项／716输入／17原件独立核验一致，见CURRENT-TASK及`XisuraV35DirectLimits-20261022/root-registry-verification.json`。源码、隔离10/10、host只读已证明；UI接入／实机调参和完整阶段4继续待验。

2026-10-22：[V35直接功耗／温限事务](../verification/2026-10-22-v35-direct-limits.md)后台最终10/10，716输入稳定；最新host实际只读集成、17原件不变。下一页面逐字段能力／候选集成／恢复准入→SPL→Fan；真实写guard关闭，唯一阶段4及总验收待完。

2026-10-22最新：[OEM原配置进入启动基线](../verification/2026-10-22-oem-session-capture.md)，最终10/10、713输入稳定，只读实采及17原件不变已证。原子保存／重连不重采完成，逐操作WAL及有效限制／恢复仍待；真实PM版本540105已定位，不扩大未经证实的白名单。唯一阶段4／完整70ID不变。

2026-10-22 12:10：已接入并实读V35正式原配置读取器，最终9＋1方法通过／713输入稳定。下一CPU事务捕获和双层恢复，不重复读取探针。见[报告末节](../verification/2026-10-22-v35-resume-unit.md)，当前阶段4未通过。

2026-10-22 V35新进展：[单元报告](../verification/2026-10-22-v35-resume-unit.md)：风扇无效零读回修复7/7，V35/V39兼容1/1；实际只读候选CPU/Fan检查及正常退出，350只读请求、17原件不变。直接复用V35成熟92协议读取已成功，下一按CURRENT-TASK接入原配置快照和FPPT/CTCL恢复；全阶段4与用户总验收仍待，不安装发布。

2026-10-22 最新：用户完成V35刷写并要求继续；已确认BIOS V35／EC0.35／RTX4070，旧服务停禁用。当前恢复阶段4，[V35接续计划](../superpowers/plans/2026-10-22-v35-resume.md)为下一执行顺序；下方V39限定及blocked均为历史。版本差异不单独阻断，先保存刷写后新基线并解决实际协议／恢复路径，不重放旧日志。完整范围、用户总验收及不安装发布保持。

2026-10-22 02:40当前状态：完整目标受阻（blocked），唯一阶段4未通过。见[连续三轮阻断审计](2026-10-22-blocked-audit.md)。前两轮已完成AUTO真实worker1/1及新增六仓协议审计；当前711输入／9产物／30最新证据SHA无变，候选／host0，无任务可等待。缺可信本机V39原配置／模式副作用／精确恢复合同，独立物理项目仍需末验；不重复旧搜索／构建／测试，不以软件通过冒称硬件完成。恢复条件为新增可靠协议／读取恢复依据或满足边界的实际验收条件。全部约束、成果与未完成项保留；不安装发布。以下为历史。

2026-10-22新增协议来源：[6仓固定文本审计](../verification/2026-10-22-new-protocol-sources.md)登记E-2660..2689；18份留存文本Git blob核对一致。V35/V38等平台证据不能解除本机V39/IT5570rev02原值/副作用/精确恢复门槛；V38扩展读0x92仅新候选，未执行。711输入不变，本轮无硬件/构建/测试，auto关闭、候选0。已完成软件单元继续复用，未知不写；唯一阶段4及70ID/用户总验收未过，不安装发布。

2026-10-22 AUTO worker生命周期隔离单元：[报告](../verification/2026-10-22-auto-worker-lifecycle-unit.md)，最终1/1、711输入零变。真实idle Tick触发Quiet目标、Adaptive归属/WAL、Disable停写、重启用配置但Frozen零TelemetryReads/WriteCount、正式End恢复CPU/Windows两方案/模式/灯光及官方GPU归零；会话Completed、必要步骤Verified、未决归属0，后续Tick无读写。原VF index60=75000，不声称GPU恢复原VF。仅隔离服务测试；auto仍关闭、Recovery=null，无IPC/GUI/实机启用。首次失败为fake fixture默认Diagnosing，补Ready夹具后通过；生产未改。真实非游戏事件准入仍待模式副作用/准确恢复合同审查，未知不写，下一见CURRENT-TASK。
历史接续记录（worker隔离生命周期已由上方单元闭合）；实机准入仍待CURRENT-TASK：2026-10-22当前：页级跟随软件／只读集成登记E-2546..2619；[自动化当前会话审计](../verification/2026-10-22-automation-current-session-audit.md)确认旧852E缺件非新会话通用阻断，下一补真实worker空闲触发至退出恢复的单条隔离链。当前auto关闭／Recovery=null不等于已具实机启用条件。唯一阶段4及全部限制保持，具体下一见[当前任务](CURRENT-TASK.md)。

2026-10-22增量：[CPU／Fan外部模式跟随单元](../verification/2026-10-22-page-mode-follow-unit.md)最终10/10、710输入零变，仅ControlCenter及ControlCenter.Tests DLL变化；当前候选strict只读host与CPU高级/Fan/GPU页检查、正常TrayExit通过，17原件SHA零差，GUI/host0。未点开关/调参，不表示实际跟随通过。游戏暂停历史已被此单元覆盖；后续顺序见CURRENT-TASK。唯一阶段4及完整验收未通过。
历史状态，已由下方10-22单元覆盖：CPU／Fan测试草稿及当时游戏期间暂停状态。

历史状态（已由10-22单元覆盖）：2026-10-22 00:02：离线新增[CPU／Fan外部模式触发缺口](../verification/2026-10-21-cpu-fan-external-follow-audit.md)，[修复计划](../superpowers/plans/2026-10-21-cpu-fan-external-follow.md)尚未实现／构建／测试；E-2525..2538。主计划当前阶段冲突已校准，唯一阶段4；用户游戏限制持续，当前只轻量离线，不重复GPU／托盘已过点。

历史游戏暂停状态（已由10-22单元覆盖）：2026-10-21 23:47：[SET-03真实托盘样式](../verification/2026-10-21-tray-visible-identity-unit.md)已补实际命名按钮截图，Gaming探索／经典／恢复看图确认；原偏好／14配置准确恢复、正常退出，E-2415..2524。观察失败及基础频率差异保留，阶段4未整体通过。用户正在玩游戏，当前只做轻量离线验收，不启动候选／硬件／构建；见[执行规则](EXECUTION-RULES.md)。

历史GPU memory单点记录；该点不重复：2026-10-21 23:12：[GPU真实目标准入／单点恢复](../verification/2026-10-21-gpu-bound-target-unit.md)已后验；Gaming:1唯一显存−1MHz及精确恢复有证，709输入／9产物／14配置／516冻结证据不变，候选0。观察脚本失败及基础频率差异保留。下一不再重复该点，见[当前任务](CURRENT-TASK.md)；完整阶段4与70ID未通过。

2026-10-21 22:32最新：[跟随启用等待守卫](../verification/2026-10-21-follow-enable-guard-unit.md)已收口，E-2237..2317（2报告／1设计／1索引／77附件）SHA零错。每页开关代次、同snapshot目标／连接／自动化持续守卫、Stop入口失效及GPU等待抑制已修；有效真实模式变化等待结束后仍经两freshpoll跟随，unknown／expired／重连重建基线不重放。最终只认ui-verified：10/10，709输入零漂移；普通GPU实窗／正式退出，148请求均只读，17原件及435旧注册附件不变，候选0。两空stderr精确清理；必要源码／RED／回退证据留存。主对话实现／验证、Sol安全窄审、Luna准备脚本及自动化页记录；本轮未实机调参、未安装发布。

当前下一：见CURRENT-TASK。CPU/Fan软件跟随已10/10；只读页检查与TrayExit通过，不代表实机跟随。唯一阶段4，完整70ID及用户验收未通过。

2026-10-21 21:44最新：[实际GPU单点与恢复](../verification/2026-10-21-gpu-follow-single-point-unit.md)已登记E-2117..2236（3报告／1索引／116附件），SHA零错。计划memory−1MHz目标失败：root把旧journal Office误作新session实时目标，实际一次ModeFollow应用Gaming2保存基准的57点VF＋75MHz；不是已证producer重复触发。follow仍开时正式Exit，独立GPU全值及Active新鲜基线全部恢复、5步Verified／gpuReady／同会话Completed，14配置原SHA恢复，候选0。18:23旧基线与21:30写前CPU／GPU基础频率已不同，原失败比较保留；未回写旧CPU值。708输入及315旧注册附件未变，没有新构建、安装或发布。完整阶段4／70ID未过。

直接下一：先离线补旧journal≠实时目标的准入回归，并补跟随启用跨await目标／连接／开关代次守卫；本次目标选择错误与该静态竞态分开归因。未闭合前停止继续数值测试；不重复已证GPU恢复／旧只读窗口。按用户最新决定由root酌情选Sol／Luna：Luna文档与重复流程，Sol核心和恢复复核；不为并发数制造任务。

本轮已登记E-2057..2116：5报告／1设计／1索引／53附件，SHA零错；索引在C:/Users/Administrator/AppData/Local/Temp/XisuraGpuFollowLive-20261021/attachment-index.csv。最终10/10与普通GPU实窗／193只读请求／正式退出有证；708输入、17原件、255旧注册证据零变，仅2产物变化，保留必要失败／源码／回退证据；清理本次生成的空stderr。三路6.1 Sol任务均已交付，无待等后台代理；完整阶段4／70ID／用户总验收仍未完成，不安装发布。

18:18最新：GPU外部模式生产触发链修复，最终10/10＋普通GPU实窗／正式托盘退出完成；193只读请求，17原件不变，无性能写。实际硬件跟随仍待；主对话＋三路6.1 Sol并行完成软件、独立复核及进度去重，详见[当前任务](CURRENT-TASK.md)。

更新：2026-10-21。此目录是后续会话必读的项目进度记录；原报告和附件保留原位，不复制构建输出。

17:30最新：多路6.1 Sol＋root定位并修复跟随内部模式补写／误关自动化，8方法及当前普通GPU只读窗口／退出通过，E-1961..2056。完整阶段4／70ID仍未通过；实际跟随及协议缺口见[当前任务](CURRENT-TASK.md)。下方17:01“三路补证”已由本轮软件交付覆盖。

最新：CPU只读读值修复／4项回归／普通窗口及正式退出已收口；随后CPU／Fan／GPU三路6.1 Sol与root并行补证，均已交付并登记，当前无待等代理。硬件协议／原值恢复门槛仍在，唯一阶段4／70ID未整体通过，无性能值写。下一证据条件及停止重复工作规则见[当前任务](CURRENT-TASK.md)、[三路交付](../verification/2026-10-21-parallel-protocol-next-unit.md)。

| 文件 | 用途 |
|---|---|
| [当前目标](CURRENT-GOAL.md) | 完整目标、不可丢失的约束、阶段门槛 |
| [执行规则](EXECUTION-RULES.md) | 每个数值测试立即恢复试前原值，核验后才进入下一点；恢复异常优先处理 |
| [阶段4生命周期清单](STAGE4-LIFECYCLE.md) | 当前唯一进行阶段；无调参两轮及本轮strict只读页/TrayExit通过；CPU/Fan实机跟随与其他数值/恢复仍待 |
| [阶段5纯软件收尾](STAGE5-SOFTWARE.md) | CPU/Fan外部模式软件单元10/10；其余未决项和顺序见CURRENT-TASK |
| [当前执行位置](CURRENT-TASK.md) | 唯一正在执行的任务、失败现场、直接下一步 |
| [固定顺序主计划](../superpowers/plans/2026-10-17-product-completion-master.md) | 七阶段状态及进入下一阶段的门槛；顺序唯一来源 |
| [逐页总表](pages/README.md) | 七页及每个功能的步骤、历史验收、剩余事项 |
| [70-ID最新证据地图](parallel/luna-max-stage4/current-acceptance-map.md) / [CSV](parallel/luna-max-stage4/current-acceptance-map.csv) | 去重功能范围、已证层级、真正剩余与旧排队勘误；禁测边界不转为待执行任务 |
| [构建与附件使用规则](ARTIFACTS.md) | 已有构建、适用边界、何时需要重建 |
| [证据与附件索引](evidence.csv) | 每份已登记报告/日志/截图/审计的位置、大小、SHA256、用途 |
| [源码指纹](source-state.csv) | 本次登记时源码文件指纹；不是构建通过证明 |
| [Luna Max代码扩展执行书](delegation/luna-max-stage3-code.md) | 历史计划/会话收尾、未决写入拦截两批实际代码；复用首批审计；主对话负责worker/客户端和集成 |
| [变更记录](CHANGELOG.md) | 本目录建立和后续状态变化 |

接续顺序：当前目标→当前执行位置→主计划当前阶段→对应页面/附件。只读需要的证据；历史交接尾部不另定优先级。

每次结束工作前，更新当前执行位置、受影响页面条目、证据索引和主计划当前任务。每个功能必须有稳定ID、证据、剩余动作；未验不填通过。只在源码/依赖/构建设置变化、产物缺失或失败证据要求时重建；相同源码、相同设置且证据有效则复用。实际窗口与硬件效果独立登记，不能用构建替代。

历史验收继承自[功能账本](../verification/2026-10-12-capability-closure/field-acceptance-ledger.md)。本目录逐页条目是后续当前状态入口；历史账本/报告保留原时点，不再持续追加零散优先级。新增功能先入对应页再执行，不能只留在聊天中。缺少证据的附件只登记存在，不推断内容已通过。

