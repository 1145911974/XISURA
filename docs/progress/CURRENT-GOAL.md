# 当前进行中的完整目标

2026-10-26用户最新决定：先按DeepSeek推荐收敛范围，交付可使用的正式构建，再补齐高级功能和深入优化。当前目标以[首版目标](USABLE-RELEASE-GOAL.md)为准，唯一当前状态见[STATE](STATE.md)，新对话读取[交接文案](../handoffs/2026-10-26-usable-release-handoff.md)。当前R0为0/3；下方旧阶段4/全71项门槛为历史，不再作为首版全部前置。本轮仅编写交接，未构建或实机操作。


2026-10-26游戏等待审计：同一ZenlessZoneZero PID42416/出生时间连续3个目标轮仍活跃；本轮对真实进程等待30秒未退出。前轮诊断脚本已准备，本轮验收台账复核未发现新的独立可修缺陷；余项需实机/用户实物/协议新证据。当前无候选/管道，正式服务Stopped。目标工具已返回blocked，等待游戏结束；完整目标未完成、未取消。阶段4仍 **1/6**（03完成；01/02/04/05/06部分完成）。恢复后先核新鲜基线，再只读CPU采样诊断；不安装发布。

2026-10-26离线增量DIAG-CPU-USAGE-01：已派生Test-ReadOnlySensors.v1，移除AUTO/映射/UI切换及配置写回，仅getDeviceState和提供器类别Debug日志，保留原会话TrayExit/HostExit/13组/17边界核对；游戏检查覆盖准入和观察。Parser0、DryRun、最终AST及236冻结输入零差异；尚未Execute，不算实机通过。ZenlessZoneZero仍在运行，仅离线。阶段4仍 **1/6**；最新准确恢复边界自然run3，原待项保持，完整目标active，不安装发布。 [证据](../verification/2026-10-26-readonly-sensor-preparation.md)。

2026-10-26当前使用状态：只读确认ZenlessZoneZero PID42416约51% GPU引擎占用；停止候选/后台/硬件验收，仅继续离线。候选/getter0、管道无、正式服务Stopped；自然run3已准确恢复PPT65W/CO−50和13组/17边界。CPU采样缺失源码复核未发现确定缺陷，待游戏结束后类别Debug日志零控制写取证；不得降低低负载门或绕过生命周期保护。阶段4仍 **1/6**，完整目标active；其余待项及不安装发布规则保持。 [证据](../verification/2026-10-26-auto-game-defer.md)。

2026-10-26 AUTO自然上下文run2在启动前因PPT120→65W准入停止，未写入；管理员两次只读确认当前13组稳定后run3采用65W。run3未获合格低负载样本，AUTO未启用/generation0，入口CPU占用缺失、GPU45%，不外推失败瞬间数值；正常TrayExit5/5、GPUready、HostExit0，13组准确原值/五配置原字节/17原件与副本SHA通过，FullGpuSnapshotEqual=false。最新权威XisuraAutoApplicationContext-20261026/candidate-admission/auto-toggle/run3/completed-boundary.json；无候选/管道、正式服务Stopped。新增监护离线1方法通过；v5补门限失败逐样本取证，未执行，不放宽检查。阶段4仍 **1/6**（03完成；01/02/04/05/06部分完成）。下一先查CPU样本缺失，满足新鲜低负载才重试；SET-06实机保留退出/重开、Fan/OEM/Turbo/其余AUTO/总验收待验，不安装发布。 [证据](../verification/2026-10-26-auto-application-context.md)。

2026-10-26 AUTO-11自然上下文run1未通过，监护合并断言拒绝，具体分支缺失败瞬间证据；未放宽检查。同会话真实TrayExit17/17、GPUready、HostExit0，13组通过；五配置准确恢复、17原件/副本SHA一致，FullGpuSnapshotEqual=false。最新恢复权威XisuraAutoApplicationContext-20261026/candidate-admission/auto-toggle/run1/completed-boundary.json。SET-06默认关闭的退出保留功能软件/9方法/实窗已通过，源码1326及产物1008复核零差异；连后台保留退出/重开仍待集中验收。阶段4仍 **1/6**，原待项保持，不安装发布。下一先补监护失败取证及合法在途身份判据，不直接放宽未知记录。 [证据](../verification/2026-10-26-auto-application-context.md)。

2026-10-26 AUTO-11非默认保存链通过：前台限定/Office/不要求活动，真实GUI草稿不落盘→保存→重开→删除保存；完整偏好/服务精确一致，AUTO与四Follow全程关、generation0。run1旧记录补默认字段的监护误判已正常退出恢复，原失败保留。run2真TrayExit5/5/GPUready/HostExit0，13组保持、五配置原字节及17文件/副本SHA一致，无候选/IPC、正式服务Stopped；FullGpuSnapshotEqual=false。最新恢复权威XisuraApplicationOptionsSave-20261026/candidate-admission/auto-toggle/run2/completed-boundary.json。阶段4仍 **1/6**（03完成；01/02/04/05/06部分完成）。下一自然应用上下文单点；SET-06实机保留退出/重开及Fan/OEM/Turbo/其他AUTO和总验收仍待。不安装发布。 [证据](../verification/2026-10-26-auto-application-options-save.md)。

2026-10-26 AUTO-11选项增量：范围/目标/活动开关及非默认草稿重开通过，未保存、未启后台、偏好不变；原失败留证。阶段4仍 **1/6**（03完成；01/02/04/05/06部分完成）。下一AUTO关闭下保存非默认规则→删除→立即准确恢复；自然应用触发与原待项保持。见[本轮证据](../verification/2026-10-26-auto-application-options.md)。SET-06硬件保留退出/重开仍待，不安装发布。

2026-10-26用户新增产品规则：设置页“退出后保留配置修改”默认关闭。关闭完全退出沿原恢复规则；开启正常完全退出停止全部跟随/自动调度，保留已经应用的设置，可靠结束服务会话，重开从当前值重新捕获。未决失败不得伪装已收尾；未持久化保留决定的异常退出继续原恢复策略。测试每点立即恢复准确试前值的规范不受此开关豁免。本条作为下方“退出一律恢复”的可选例外。SET-06已完成代码、9方法隔离验证和最终实际设置页开关/保存/托盘退出检查，实机保留退出待验。当前阶段4仍 **1/6**；原待项保持，下一回AUTO-11。后续候选改用XisuraKeepExit-20261026配套产物及清单。[证据](../verification/2026-10-26-keep-changes-on-exit.md)；不安装发布。

2026-10-26最新：阶段4 **1/6**（03完成；01/02/04/05/06部分完成）。本轮已证AUTO-05～09关闭状态五映射入口、真实idle300+低负载AC→Office:1/Quiet、AUTO-11默认选项下规则新增/草稿/保存/删除。各点立即准确恢复；应用规则范围/目标下拉定位尚待，未算通过。DC游戏历史首退失败/重试HostExit未知保留；最新应用规则run2正常TrayExit5/5、GPUready、HostExit0，13组保持、五配置原字节及17文件/快照SHA一致，无候选、正式服务Stopped。最新权威XisuraDisabledApplicationRule-20261026/candidate-admission/auto-toggle/run2/completed-boundary.json。零产品源码/构建变更。下一定位应用规则组合框真实UIA树/选择模式，再补选项及自然应用上下文单点；不重做已过映射/idle/基础规则链。负载/温控/DC/Follow、Fan/OEM、Turbo子档及实物/用户总验收仍待，不安装发布。 详见[本轮应用规则](../verification/2026-10-26-auto-application-rule-editor.md)、[真实闲置](../verification/2026-10-26-auto-real-idle-retry.md)、[五目标映射](../verification/2026-10-26-auto-disabled-mappings.md)。本条覆盖下方历史接续。

2026-10-26 11:15：AUTO-01启停及退出恢复已通过；阶段4仍 **1/6**，H08c18/18仍Partial。最新恢复权威为XisuraAutoBaselineValidation-20261026/candidate-admission/auto-toggle/run2，原值13/13、17对SHA、HostExit0，无候选。idle/负载/温控/应用及Follow、Fan/OEM/Turbo子档仍待。 详见[本轮证据](../verification/2026-10-26-auto-baseline-validation.md)。以下为历史记录，由本条覆盖接续位置。

2026-10-26 01:06权威接续：阶段4 **1/6**（03完成；01/02/04/05/06部分完成）。H08c **18/18 Partial流程观察**，新增8槽均逐点真实退出、独立13/13准确原值及HostExit0；Office:3原监护失败和显式Set补审保留，不升格硬件实效。末槽后同候选只读重开60597016通过：原Completed自然归档/新generation0及pending-owner-batch-proof空、在线13/13保持，真实TrayExit Completed5/5/GPUready、HostExit0、最终13/13及17对SHA通过。最新恢复边界：C:/Users/Administrator/AppData/Local/Temp/XisuraLightingCheckpoint-20261026/candidate-admission/final-reopen/run2/completed-boundary.json；旧Custom3-3边界转历史，无候选运行。下一AUTO-01真实GUI启用→关闭→立即退出恢复；四Follow=false经Compiler过滤，不能因目录含未Follow页面人为阻断，也不将配置重编译算idle。Fan/OEM、Turbo两子档、实体/总验收仍待，不重测已过点、不安装发布。详见[逐槽观察](../verification/2026-10-26-native-slots-observation.md)及[最终重开](../verification/2026-10-26-native-slots-final-reopen.md)。

2026-10-26权威增量：本机V35，用户确认灯光仅运行期关闭、完全退出仍按原规则恢复，并授权休息期间按推荐自主推进。原90c51ea1完成恢复后修正版真实重开be2fca79；旧Completed自然归档/新pending为空/在线身份绑定/13组保持已核。Office:1首次监护因合法AUTO revision变化误报，已立即正常TrayExit并独立核验13/13恢复、Completed12/12、HostExit0、preferences原SHA一致；未计槽通过。最新17边界为XisuraLightingCheckpoint-20261026/candidate-admission/final-boundary.json，当前无候选。下一修正过期监护期待，按factory-v7 Keep CO/频率逐点观察/立即恢复，不重建、不重测已过点。阶段4仍1/6，仅03完成；完整目标及全部限制继续，见[本轮报告](../verification/2026-10-26-lighting-checkpoint-lifecycle.md)。本段覆盖下方旧Active、旧V39及待用户操作的临时描述。

2026-10-25 23:20最新：用户明确背板灯/A面标志关闭是主动设置，要求不要恢复灯光。独立读回logo=false及quickSettings.lidLogo=false；性能仍Balanced/PPT120W/八核CO−50/AC-DC4700等原值。恢复检查在TrayExit前拒绝，未发退出或灯光恢复；仅停止独立收尾监护40588，原Service40608/GUI10204及session90c51ea1-96d4-4587-84f0-e072fc095b55仍Active，原journal/epoch未覆盖。Office:1未应用、watcher未启动；阶段4仍1/6、H08c10/18。下一先只读核清原Active灯光pending归属及保留用户关闭状态的退出路径，不运行旧on快照恢复或另启候选。见[Office:1准入及用户灯光决定](../verification/2026-10-25-office1-admission.md)。本条覆盖下方无候选/无操作接续记录。

2026-10-25模式退出缺陷实机闭合：真实ack及显式高级baseline鲜读修复后，用户主页办公→独立PM55W/80000/120000及3字段归属匹配→真托盘退出原sessiona9fb515b Completed17/17、HostExit0，最终13组准确回原。相同产物只读重开sessionae41c603无旧batch/待办重放，13组保持，再正常退出5/5、HostExit0，无候选运行。阶段4仍1/6，仅03整项完成；H08c仍10/18流程观察，本轮主按钮不算Office:1槽。下一回原计划Office:1单槽，无需重复本缺陷/灯光已过测试；性能写入由用户操作。详见[模式生命周期实机证据](../verification/2026-10-25-mode-ack-freshness-lifecycle.md)。

2026-10-25修正版实机仍退出失败：真实provider只回InterfaceAcknowledged而新增helper强制VerifiedPerformanceMode，导致仍未记录副作用；另发现1秒SMU缓存需显式鲜读。已优先将本次原session007738be-eed3-4d05-bfb8-0232f959790b准确恢复并真托盘重试收尾：Completed17/17、HostExit0，最终13组原值一致，无候选运行。该次首次退出不计通过；先闭合真实ack+缓存回归再启动候选，禁止按下方过期Active重复操作。阶段4仍1/6，H08c10/18流程观察。见[二次失败及恢复报告](../verification/2026-10-25-mode-entry-real-ack-failure.md)。

2026-10-25修正版已真实启动并检查主页：Service31636/GUI36948，新session007738be-eed3-4d05-bfb8-0232f959790b、epoch639285339634685776，Active；在线绑定及启动后13组原值比较通过。仅等待用户办公主按钮→托盘退出的本缺陷复验；无新性能写入测试。当前恢复权威是此Active会话，不得按下方旧Completed另启候选。阶段4仍1/6；详见[修正版候选记录](../verification/2026-10-25-mode-entry-fixed-candidate.md)。

2026-10-25模式退出失败已定位并收尾：主页游戏→办公后，原生PPT/TDC/EDC副作用未记录，被退出邻接检查误判Conflict。已按原会话严格核验并恢复Balanced/PPT120W/TDC108000/EDC160001/CO八核−50/橙色亮度3；真实托盘重试后原session Completed、17/17、HostExit0，退出后13组独立对照通过；首次正常退出仍失败。修正版已记录模式入场稳定副作用，独立回归10/10；当前先完成修正版同路径实机复验，再Office:1。阶段4仍1/6，H08c仍10/18流程观察；本轮未操作预设槽。详见[退出冲突修复报告](../verification/2026-10-25-mode-entry-exit-conflict.md)。本条覆盖下方旧接续位置；不安装发布。

2026-10-25用户已明确选择成熟项目固件接管标准：取消隐藏固件状态逐字节恢复门，保留已知CPU/Windows数值及GPU/灯光既定恢复、立即恢复和独立后验。此前同一隐藏逆合同阻断已被新决定解除；目标工具此前blocked为历史状态，完整目标继续执行。阶段4仍 **1/6**，仅03完成，01/02/04/05/06部分完成；H08c仍10/18流程观察，余8槽未验。三路已确认普通native链现有代码可复用，不接通无关OEM写stub、不重复构建。新增两固定源码与无写入鲜读：Balanced/PPT120W/八核CO−50/橙色亮度3；17恢复文件保持。下一先Office:1单槽及准确立即恢复，再其余7槽；风扇实际通道失败和OEM编辑保持主模式仍独立处理。见[用户确认方案](designs/2026-10-25-firmware-takeover-recovery.md)和[执行计划](../superpowers/plans/2026-10-25-mature-firmware-takeover.md)。本条覆盖下方旧阻断要求；不安装发布。

2026-10-25第3轮阻断审计：目标工具已返回 **blocked**；阶段4 **1/6**，仅LIFE4-03完成，01/02/04/05/06部分完成。同一native/Fan/OEM准确恢复合同缺口连续3轮无新增推进。1319输入、17恢复边界文件及70ID验收清单无变化；候选/测试/dotnet进程0，全部子代理已完成，无live任务可等待。SensorShutdown权威边界保持，完整目标未完成；不重复构建或已过测试，不写硬件，不安装发布。恢复条件：新增适用协议/准确逆操作依据、可独立实施的具体软件缺陷，或允许剩余验收推进的外部条件变化。证据：`C:/Users/Administrator/AppData/Local/Temp/XisuraNativeRecoveryReassessment-20261025/no-progress-audit-3.json`（E-10431）。本条覆盖下方历史active接续。

2026-10-25第2轮无推进复核：目标active，阶段4 **1/6**；01/02/04/05/06部分完成、03完成。当前1319构建输入/17恢复边界文件逐一SHA及长度核对零差异；候选/测试0，5个dotnet均为MSBuild保留节点，子代理全部完成，无live任务可等待。native/Fan/OEM准确逆合同仍缺，无新独立安全点；连续无新增推进2轮。保持SensorShutdown权威边界，不重建/重测/写硬件；完整范围及验收前不安装发布不变。证据：`C:/Users/Administrator/AppData/Local/Temp/XisuraNativeRecoveryReassessment-20261025/no-progress-audit-2.json`；下一需新适用协议事实、具体软件缺陷或外部验收条件变化。本条覆盖下方旧接续。

2026-10-25恢复合同复审：完整目标active，阶段4 **1/6**；仅LIFE4-03完成。三路复核无新恢复协议/具体缺陷/独立安全项，本轮无新增推进计数1；未改生产代码、未运行候选或写硬件。权威边界仍为SensorShutdown；V35用户包来源已闭合，不重复索包。全部六项及下一条件见[复审报告](../verification/2026-10-25-native-recovery-reassessment.md)。全部范围、即时准确恢复及验收前不安装发布不变；覆盖下方旧接续。

2026-10-25最新接续：完整目标active，阶段4 **1/6**，仅LIFE4-03完成；其余五项部分完成。正常stop的sensor清理修复10/10并进入正式后台，精确权限不解除真实暂停/未知状态保护。冻结GUI复用完成真实生命周期，1次sensor清理完成、0 warning/failure/invalidFrame/deferred、Host exit0，39/39控制保持。最新权威边界`XisuraSensorShutdown-20261025/readonly-current-baseline/latest-gui-admission/completed-boundary.json`，旧EOF边界转历史。下一native/Fan/OEM准确恢复合同及余8跨native槽；不新增整项通过，不重做旧硬件点，立即恢复及禁测/发布门继续有效。见[报告](../verification/2026-10-25-sensor-normal-shutdown.md)，覆盖下方旧接续。

2026-10-25最新接续：完整目标active，阶段4 **1/6**，仅LIFE4-03完成；其余五项部分完成。EOF正常断线分类修复已通过10/10隔离测试并进入正式Service，冻结GUI复用，真实启动/两次只读IPC/正常TrayExit通过；0 invalidFrame、1 sensor延迟关闭。39/39控制保持、Host exit0、候选/pipe0，不新增整项通过。最新权威边界为`XisuraFrameEof-20261025/readonly-current-baseline/latest-gui-admission/completed-boundary.json`，旧边界转历史。下一单独设计终止清理权限，保留真实暂停/未知驱动保护；native/Fan/OEM及余8跨native槽待验。产品范围、立即恢复、禁测及总验收前不安装发布继续有效。见[报告](../verification/2026-10-25-ipc-normal-disconnect.md)，本条覆盖下方旧接续。

2026-10-25最新候选集成：目标active；阶段4仍1/6，仅LIFE4-03完成。回滚归属修复已进入新正式候选，Service/GUI构建均0警告0错误；真实无参数启动、两次独立只读IPC及正常TrayExit通过，session a843e899-7375-4e95-a370-b24abe84588e，Host exit0、候选/pipe0。39/39后续控制检查含明确Balanced索引保持；17边界14保持/3合法推进，AUTO44不变。首次前检发现PPT120W异于旧65W，未启动候选即拒绝；保留当前鲜读120W完成只读检查，未回写旧65W，原因未归属。新权威边界为XisuraNativeRollbackIntegration-20261025/readonly-current-baseline/latest-gui-admission/completed-boundary.json，旧QuickReverse边界转历史。保留4条invalidFrame、传感器延迟关闭、PowerShell时间哨兵/空对象序列化限制。下一先隔离确认正常帧边界EOF误报，不吞截断/坏帧；native/Fan/OEM准确逆操作及余8跨native槽仍待。见[集成实窗报告](../verification/2026-10-25-native-rollback-integrated-gui.md)。

2026-10-25最新软件增量：目标active；阶段4仍1/6，仅LIFE4-03完成。原生模式即时失败回滚的Windows归属缺陷已复现并修复：native/getter快照仅核对，已知显式写恢复紧邻前值，重复部分写先拒绝未知漂移；native-only及外部方案/索引变化不覆盖，失败保留待办。10关键方法通过，Sol独立复核无阻断；无实机写入/GUI启动/安装发布。6文件源码已变，旧正式候选未替换，历史实机证据仅对应旧候选。下一在集成门重建受影响产物及零写启动/只读重连，native/Fan/OEM准确逆操作缺口仍待；不重做已过硬件点。见[失败回滚归属修复](../verification/2026-10-25-native-windows-rollback-ownership.md)。本条覆盖下方较早blocked/源码未变状态。

2026-10-25最新状态：目标active，阶段4仍1/6，仅LIFE4-03完成。用户确认D:/下载/R7_MRID6_23_V35.exe为实际刷写包；当前EXE与10/24已分析包同SHA，内层归档/BIOS/EC样本链已独立核验。此前遗漏原包报告而要求补包的判断已纠正，撤销待用户提供同一文件条件。OS报告V35/EC0.35，不外推运行镜像一致；仍缺native/Fan/OEM准确恢复合同。本轮补来源关联与纠错，不新增硬件通过、不重做同样本静态窗口/已过测试。见[用户确认V35包](../verification/2026-10-25-user-confirmed-v35-package.md)。

2026-10-25最新状态：目标工具已返回 **blocked**；阶段4仍 **1/6**，仅LIFE4-03完成。相同native/Fan/OEM准确读取与恢复合同缺口连续3个无进展目标轮；4相关源码未变，候选进程0，70ID范围未缩减。其余独立点已过、属实物/最终验收或禁测，无可等待的live任务。本条覆盖下方历史active/进行中快照。恢复条件：新增适用的协议/准确逆操作依据、可独立实施的具体软件缺陷，或允许剩余验收推进的外部条件变化。不重复构建/已过测试，不安装发布。详见[当前执行位置](CURRENT-TASK.md)及`XisuraUpstreamDelta-20261025/root/no-progress-audit-3.json`。

当前完整目标仍 active；当前阶段4 active，1/6（仅LIFE4-03完成）；H08c为10/18流程观察。HOME-06/07反向GUI现已通过：4次操作含前置0→1及真实反向1→0立即恢复，Fn恢复89ms、确认后0.489秒启动；触控板恢复82ms、确认后0.450秒启动，无独立写兜底，另一byte保持0，已核实际恢复截图。正式session Completed/5Verified/GPU ready、Host exit0，候选/pipe0。8帧7组controls保持；WindowsSchemes为空、OEM为null，均未采集，不能证明该域保持。见[范围纠正](../verification/2026-10-25-snapshot-evidence-scope-correction.md)。GPU可编程项与标量保持；跨帧409项基频差异−30…+30，不称全快照零差。17边界14不变/3合法变化，AUTO revision44。 最新权威边界：`C:\Users\Administrator\AppData\Local\Temp\XisuraQuickReverseGui-20261025\latest-gui-admission\completed-boundary.json`；post-CO边界现为历史。HOME-06/07仍待实体效果与最终用户验收。 HOME-06/07余实体效果与最终用户验收。阶段仍1/6；HOME-06/07 GUI部分缺口关闭不等于整项/总目标完成。剩余跨native写入支线仍先核native完整隐藏写集合、Fan保存/生效关系、STSM逆入口及CMEN/FNQS原配置恢复保证；研究不计硬件通过。CO、四槽、只读重开不重复；CO Host ExitCode仍未知。见[反向GUI报告](../verification/2026-10-25-quick-reverse-gui.md)与[合同核查](../verification/2026-10-25-remaining-native-recovery-contract.md)。

2026-10-25较早状态增量（历史）：旧会话恢复和前轮GUI TrayExit记录保留；当前状态以本页顶部及当前接续为准。

当前接续（唯一有效）：当前阶段4 active，1/6（仅LIFE4-03完成）；H08c为10/18流程观察。HOME-06/07反向GUI现已通过：4次操作含前置0→1及真实反向1→0立即恢复，Fn恢复89ms、确认后0.489秒启动；触控板恢复82ms、确认后0.450秒启动，无独立写兜底，另一byte保持0，已核实际恢复截图。正式session Completed/5Verified/GPU ready、Host exit0，候选/pipe0。8帧7组controls保持；WindowsSchemes为空、OEM为null，均未采集，不能证明该域保持。见[范围纠正](../verification/2026-10-25-snapshot-evidence-scope-correction.md)。GPU可编程项与标量保持；跨帧409项基频差异−30…+30，不称全快照零差。17边界14不变/3合法变化，AUTO revision44。 最新权威边界：`C:\Users\Administrator\AppData\Local\Temp\XisuraQuickReverseGui-20261025\latest-gui-admission\completed-boundary.json`；post-CO边界现为历史。HOME-06/07仍待实体效果与最终用户验收。 HOME-06/07余实体效果及最终用户验收；跨native写入前核恢复合同事实。已通过CO、四槽、只读重开不重复；研究不算硬件通过，CO ExitCode未知。见[反向GUI报告](../verification/2026-10-25-quick-reverse-gui.md)。

汇报口径：固定显示“当前阶段：已完成数量/全部数量”（例如12/56）。分子仅计本阶段已验收完成项，分母为本阶段全部项，不是未完成数。阶段4沿用LIFE4-01～06，当前1/6，仅LIFE4-03完成；部分完成不计整项完成，逐项列出本阶段全部任务的状态、已证范围、剩余及当前项。不混入其他阶段或全项目数量；旧70功能和混合21步骤均不作分母。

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

[PPT/MP1可写GUI与非零退出恢复](../verification/2026-10-23-ppt-mp1-gui-lifecycle.md)。

[PBO可写GUI/归属及非零退出恢复](../verification/2026-10-23-pbo-gui-lifecycle.md)。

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

本单元已收口：E-4671–4756共86行（84项索引＋索引本身＋root复核），789输入／18前后冻结／17原件SHA及历史账本前缀均已核验。Finalize-Unit.py已执行，不重跑；必要失败／回退证据保留。下一实际集成准入见紧随段；不得重跑本单元或把fake温控扩记实机通过。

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

2026-10-22最新：[Completed跨BIOS交接](../verification/2026-10-22-completed-firmware-transition.md)源码修复及10关键方法、最新后台只读实采完成；783输入／13产物／21冻结／17原件root核验通过。旧V39已全恢复记录可经完整归档摘要绑定交接至fresh V35会话；未完成／损坏／归属保护保持。首次MP1流程Begin拒绝且未调98；实机新会话／温限调节及准确恢复仍待。新产物MP1 retry默认dry及808预执行清单已准备（无连接／硬件），下一按CURRENT-TASK真实单点／立即恢复→PPT范围／SPL→Fan；完整目标active、唯一阶段4及总验收未通过，不安装发布。

2026-10-22 MP1证据收口：E-3199–3356共158附件、20冻结、782集成输入及17原件root独立核验通过，服务9＋沿用Hardware1，共10不同方法；最新只读采集退出0、后台0。下一单独实机温限准入／立即恢复→PPT范围与SPL→Fan；未写性能值、完整阶段4／70ID／用户总验收未通过，不安装发布。

2026-10-22最新：[MP1温限准入](../verification/2026-10-22-v35-mp1-admission.md)源码／10关键方法／最新host只读实采完成：仅已证V35／PM540105温限独立能力开放，PPT／OEM／aggregate不放行；fresh生命周期检查、升限前缀热保护及取消／零写分类有效。779服务输入／782集成输入／13产物／20冻结／17原件root核验通过，host0，无性能值写入。下一按CURRENT-TASK新鲜准确试前值与立即恢复条件进入单独MP1实机单元，再PPT范围依据／SPL→Fan；下方“生产全部写guard关闭”为历史，本次能力开放不代表实机调参／恢复已验。完整目标、唯一阶段4、70ID和用户总验收保持，不安装发布。

2026-10-22增量：[CPU逐字段页面／真实只读窗口](../verification/2026-10-22-v35-scalar-ui.md)完成，最终10/10、778输入稳定，17原件不变；正式托盘退出及443次纯读已证。direct独立门控、无别名夹带，不整体解锁Advanced；实机调节／准确恢复未验、生产guard关闭。下一direct范围及实机准入→SPL→Fan，完整70ID、唯一阶段4及用户总验收保持；不安装发布。

2026-10-22直接事务证据闭合：E-2984–3130，147附件SHA／长度、28纠正冻结项、716输入、17原件均经root独立核验；冻结路径初次脚本错误及补齐记录保留。最终10/10及最新host只读实采有效，下一页面／候选集成准入→SPL→Fan；完整目标active、唯一阶段4未通过，不安装发布。

2026-10-22增量：[V35直接功耗／温限事务接线](../verification/2026-10-22-v35-direct-limits.md)后台完成，最终10/10、716输入稳定，最新后台已实际只读运行，17原件未变。PPT／温限独立标记、首次原值、Official及正常／pending恢复已隔离证明；真实写guard关闭，实机调参／恢复及UI逐字段接入未通过。下一页面／候选集成准入→SPL→Fan；唯一阶段4、完整70ID及用户总验收不变，不安装发布。

2026-10-22证据收口：V35读取单元E-2898–2983（85附件＋索引）已登记；root独立复核86行／713输入／17原件无差，16源码／产物冻结。下一直接SMU有效限制接线见CURRENT-TASK；完整目标active、唯一阶段4及用户总验收待完，不安装发布。

2026-10-22最新：[V35有效字段读取](../verification/2026-10-22-v35-pm-prefix.md)生产适配／完整回包校验完成，最终9/9、713输入无变；host实读PPT120W／TDC108A／EDC160A／温限99°C，未知SPL／FPPT保留null，17原件未变、候选0。成熟getter追链与V35 AML窄审结束：温限／FPPT可走MP1 3F／3E，仅改有效限制，取消这两项raw93及OEM双层回写。下一按CURRENT-TASK四处最小接线，复用WAL／字段归属／退出expected-live恢复，模式／COMM覆盖须重新读回处理归属；方案尚未实施／实机调参，现有guard保持。SPL／Fan及完整70ID、唯一阶段4、禁测／立即恢复／用户总验收全部继承，不安装发布。

2026-10-22用户补充：V35优先复用成熟协议／组件，已写入EXECUTION-RULES；已有原配置92读取继续沿用，不重复已证点。启动留档附件E-2809–2891已由root独立复核83登记／26冻结／713当前输入／11旧归档／17原件全部一致；成熟来源窄审及WAL接入合同E-2892–2897仅静态证据。完整目标、唯一阶段4及原恢复／禁测／用户总验收边界不变，不安装发布。

2026-10-22增量：[OEM启动原配置留档](../verification/2026-10-22-oem-session-capture.md)已进入实际会话捕获源码及原子存储，最终联合10/10，最新只读host实际运行成功。17原件与CPU／模式／灯光／GPU偏移保持；仅隔离测试证明会话保存，未实机创建会话或验收OEM调参与退出恢复。下一有效限制getter→逐操作WAL及双层恢复→SPL／Fan，完整目标和唯一阶段4保持；不安装发布。

2026-10-22执行增量：[V35 PM元数据](../verification/2026-10-22-v35-pm-metadata.md)已严格确认实际表`0x540105`，查询成功／完整16字节，现有540108限定是当前拒绝点。优先复用固定来源的成熟V35实现，已接入92原配置读取，不盲目扩白名单；先可靠有效getter，再CPU事务／WAL与保存字节双层恢复，随后SPL／Fan。17原件不变，本单元未写性能值或改生产；前单元E-2690–2797冻结、本单元E-2798–2808。完整目标仍为阶段4及原70ID／退出恢复／用户总验收，其他约束不变；不安装发布。

2026-10-22 12:10：V35原配置读取已从探针升级为正式只读组件及显式诊断入口，实际采集成功；最终服务9/9＋兼容1/1，713输入稳定，17原件及CPU／灯光／GPU控制读回不变。下一CPU事务捕获／WAL及FPPT/CTCL双层恢复；下方“下一接入读取器”已完成。读取保存配置不等于CPU写入及恢复验收通过，完整阶段4/70ID和总验收保持。

2026-10-22 V35执行增量：[风扇读回修复及成熟EC读取](../verification/2026-10-22-v35-resume-unit.md)已取得8个关键方法及当前候选只读CPU/Fan实窗证据。已直接复用V35扩展92路径读到原配置，RGB独立见证一致；未启用配置0不冒充有效限制。下一独立配置快照及FPPT/CTCL双层恢复，随后SPL/Fan，不回到仅因BIOS不同拒绝或重复旧搜索。完整目标仍未完成，阶段4/70ID/用户总验收不变；未实机调参、不安装发布。

2026-10-22 最新用户决定及执行状态：BIOS已由用户刷为MRID6_23_P_V35，EC0.35；已明确授权继续构建，以V35为实现基础并兼容其他BIOS。下方V39限定、blocked与刷写暂停为历史，当前恢复推进唯一阶段4，完整70ID及用户总验收未完成。按[V35接续计划](../superpowers/plans/2026-10-22-v35-resume.md)先新鲜只读基线／固件，再解决实际协议与恢复缺口、隔离验证及必要候选集成；不得仅因版本不同暂停。不同BIOS不等于缺失能力，当前ManifestResolver已按实际接口和主板解析，保留读失败与归属保护。旧V39原值和日志不自动重放；所有其他产品决定、数值测试立即准确恢复、硬件写入授权边界及不安装发布约束继续有效。

2026-10-22 02:40当前状态：完整目标受阻（blocked），唯一阶段4未通过。见[连续三轮阻断审计](2026-10-22-blocked-audit.md)。前两轮已完成AUTO真实worker1/1及新增六仓协议审计；当前711输入／9产物／30最新证据SHA无变，候选／host0，无任务可等待。缺可信本机V39原配置／模式副作用／精确恢复合同，独立物理项目仍需末验；不重复旧搜索／构建／测试，不以软件通过冒称硬件完成。恢复条件为新增可靠协议／读取恢复依据或满足边界的实际验收条件。全部约束、成果与未完成项保留；不安装发布。以下为历史。

2026-10-22新增协议来源：[6仓固定文本审计](../verification/2026-10-22-new-protocol-sources.md)登记E-2660..2689；18份留存文本Git blob核对一致。V35/V38等平台证据不能解除本机V39/IT5570rev02原值/副作用/精确恢复门槛；V38扩展读0x92仅新候选，未执行。711输入不变，本轮无硬件/构建/测试，auto关闭、候选0。已完成软件单元继续复用，未知不写；唯一阶段4及70ID/用户总验收未过，不安装发布。

2026-10-22 AUTO worker生命周期隔离单元：[报告](../verification/2026-10-22-auto-worker-lifecycle-unit.md)，最终1/1、711输入零变。真实idle Tick触发Quiet目标、Adaptive归属/WAL、Disable停写、重启用配置但Frozen零TelemetryReads/WriteCount、正式End恢复CPU/Windows两方案/模式/灯光及官方GPU归零；会话Completed、必要步骤Verified、未决归属0，后续Tick无读写。原VF index60=75000，不声称GPU恢复原VF。仅隔离服务测试；auto仍关闭、Recovery=null，无IPC/GUI/实机启用。首次失败为fake fixture默认Diagnosing，补Ready夹具后通过；生产未改。真实非游戏事件准入仍待模式副作用/准确恢复合同审查，未知不写，下一见CURRENT-TASK。
历史接续记录（隔离worker生命周期已由上方10/22单元闭合）；真实启用准入仍待CURRENT-TASK：2026-10-22当前接续：[页级跟随单元](../verification/2026-10-22-page-mode-follow-unit.md)登记E-2546..2619；[AUTO当前会话审计](../verification/2026-10-22-automation-current-session-audit.md)已分离旧852E与新worker链，当前磁盘auto关闭／Recovery=null。下一仅一条真实worker空闲触发→停止→退出恢复隔离路径，不直接启用实机auto。CPU／Fan未知协议／硬件、完整70ID及用户总验收仍待；唯一阶段4，原禁测及立即精确恢复规则不变。

2026-10-22增量：[CPU／Fan外部模式跟随单元](../verification/2026-10-22-page-mode-follow-unit.md)最终10/10，710输入零变；仅ControlCenter与ControlCenter.Tests DLL变化。普通strict只读host已启动当前候选并打开CPU高级/Fan/GPU页，Fan/GPU截图已复核；正常TrayExit成功，17原件SHA零差，GUI/host均退出。未触发开关或调参，不证明CPU/Fan实际跟随。唯一阶段4、完整目标active；实窗跟随/硬件、恢复与用户验收仍待。后续执行顺序见CURRENT-TASK。
历史状态，已由上方最终单元记录覆盖：2026-10-22增量：[CPU／Fan外部跟随最终10/10](../verification/2026-10-22-cpu-fan-follow-test-draft.md)710输入零变，仅两项测试DLL变化；最终测试10/10。普通strict只读host/页检查/TrayExit通过，17原件SHA零差，GUI/host0；未点开关或调参，不证明实机跟随。

历史状态（已由10-22单元覆盖）：2026-10-22 00:02：[CPU／Fan外部跟随软件缺口](../verification/2026-10-21-cpu-fan-external-follow-audit.md)及[最小修复计划](../superpowers/plans/2026-10-21-cpu-fan-external-follow.md)已登记E-2525..2538；仅离线审计，不代表修复／测试通过。两页主页主动应用已接，键盘／外部producer尚缺；完整退出停止全部跟随决定保持。唯一阶段4、游戏期间仅轻量离线、总验收前不安装发布不变，下一以CURRENT-TASK为准。

历史游戏暂停状态（已由10-22单元覆盖）：2026-10-21 23:47：[SET-03实际托盘样式](../verification/2026-10-21-tray-visible-identity-unit.md)已补当前Gaming可视效果及准确恢复，E-2415..2524；原观察失败不改判、全功能／阶段4未过。用户最新要求不影响正在玩的游戏：暂停候选、GUI、硬件读写、构建及高负载测试，只推进轻量离线验收；不自动恢复实机。完整目标保持active，不安装发布。

历史GPU memory单点记录；已证点不重做：2026-10-21 23:12增量：[GPU实时目标单元](../verification/2026-10-21-gpu-bound-target-unit.md)确认Gaming:1／revision2的唯一显存−1MHz生效与准确恢复；完整受控字段、14配置及709输入／9产物／516冻结证据不变，候选0。父退出观察脚本失败及38节点基础频率±15MHz差异保留，未据单点升级完整跟随／70ID通过。不重做该点；当前下一以CURRENT-TASK为准，唯一阶段4 active，不安装发布。

2026-10-21 22:32最新：[跟随启用等待守卫](../verification/2026-10-21-follow-enable-guard-unit.md)已收口，E-2237..2317（2报告／1设计／1索引／77附件）SHA零错。每页开关代次、同snapshot目标／连接／自动化持续守卫、Stop入口失效及GPU等待抑制已修；有效真实模式变化等待结束后仍经两freshpoll跟随，unknown／expired／重连重建基线不重放。最终只认ui-verified：10/10，709输入零漂移；普通GPU实窗／正式退出，148请求均只读，17原件及435旧注册附件不变，候选0。两空stderr精确清理；必要源码／RED／回退证据留存。主对话实现／验证、Sol安全窄审、Luna准备脚本及自动化页记录；本轮未实机调参、未安装发布。

当前下一：详见CURRENT-TASK。CPU/Fan软件外部模式跟随最终10/10；当前候选strict只读host/页检查与正常TrayExit通过，17原件SHA零差，GUI/host0。未点开关或调参，实机跟随效果仍未验证。唯一阶段4，完整70ID、生命周期恢复及用户验收未通过。

2026-10-21 21:44最新：[实际GPU单点与恢复](../verification/2026-10-21-gpu-follow-single-point-unit.md)已登记E-2117..2236（3报告／1索引／116附件），SHA零错。计划memory−1MHz目标失败：root把旧journal Office误作新session实时目标，实际一次ModeFollow应用Gaming2保存基准的57点VF＋75MHz；不是已证producer重复触发。follow仍开时正式Exit，独立GPU全值及Active新鲜基线全部恢复、5步Verified／gpuReady／同会话Completed，14配置原SHA恢复，候选0。18:23旧基线与21:30写前CPU／GPU基础频率已不同，原失败比较保留；未回写旧CPU值。708输入及315旧注册附件未变，没有新构建、安装或发布。完整阶段4／70ID未过。

直接下一：先离线补旧journal≠实时目标的准入回归，并补跟随启用跨await目标／连接／开关代次守卫；本次目标选择错误与该静态竞态分开归因。未闭合前停止继续数值测试；不重复已证GPU恢复／旧只读窗口。按用户最新决定由root酌情选Sol／Luna：Luna文档与重复流程，Sol核心和恢复复核；不为并发数制造任务。

本轮已登记E-2057..2116：5报告／1设计／1索引／53附件，SHA零错；索引在C:/Users/Administrator/AppData/Local/Temp/XisuraGpuFollowLive-20261021/attachment-index.csv。最终10/10与普通GPU实窗／193只读请求／正式退出有证；708输入、17原件、255旧注册证据零变，仅2产物变化，保留必要失败／源码／回退证据；清理本次生成的空stderr。三路6.1 Sol任务均已交付，无待等后台代理；完整阶段4／70ID／用户总验收仍未完成，不安装发布。

2026-10-21 18:18 root实窗补证：[本单元交付](../verification/2026-10-21-gpu-external-mode-follow-unit.md)：普通GPU页面／正式托盘退出完成；193请求全部只读，708输入／17原件／255旧注册附件零变，候选0。10/10为软件证据，实际GPU跟随／数值恢复仍待。下一步转设置页可靠观察切片，唯一阶段4 active。

2026-10-21 18:14增量：GPU外部模式真实poll producer已完成，含连接代次基线、稳定新鲜证据去重、失败手动目标清理及退出排空。`XisuraGpuFollowLive-20261021/tests/ui-confirmation`最终10/10、零失败／未执行，708输入运行期间不变，覆盖旧8项软件状态；实际GUI／GPU单页应用与正式退出恢复待root核验回填，未据软件通过升级硬件通过。完整目标active、唯一阶段4／70ID及总验收未过；当前模式显存单点仍按准确前值／独立恢复准入，不切整机模式，CPU／Fan及GPU私有语义门槛保持。见CURRENT-TASK顶部；本增量无E号，不安装发布。

2026-10-21 17:30增量：root＋三路6.1 Sol补来源／ACPI／准入后，修复跟随开关内部模式补写及误关自动化；ModeFollow仅应用当前模式页，不符零写拒绝。5新RED后最终8方法、普通GPU只读窗口／正式退出通过，17原件不变、零性能值写；E-1961..2056。实际跟随／恢复及原协议门槛保留，完整目标active、唯一阶段4／70ID未通过。下一见CURRENT-TASK及[本单元](../verification/2026-10-21-mode-follow-no-mode-write-unit.md)，不安装发布。

2026-10-21 17:01增量：用户要求多6.1 Sol已落实为CPU／Fan／GPU三路并行，均完成独占报告，root同时完成客户端单元登记／计划与来源复核。29新来源及705输入／17原件核验零变；三路没有解除原配置getter／rev02映射／GPU语义恢复门槛，不开放未知写控件、不重复搜索同源wrapper或既过构建。具体交付及下一证据条件见[本轮](../verification/2026-10-21-parallel-protocol-next-unit.md)及CURRENT-TASK。当前无待完成后台代理；完整目标active，唯一阶段4／70ID／总验收仍未通过，不安装发布。

2026-10-21 16:47增量：CPU只读真实读值呈现已修，4项回归及当前普通CPU／Fan实窗／正式退出通过；705输入、17原件核验无变，零性能值写。首轮预览入口观察错误已纠正，EC5570 revision02新证据不等于映射／风扇控制通过。唯一阶段4、70ID及完整目标保持active；三路6.1 Sol已实际并行补CPU安全getter／风扇rev02协议／GPU锁表语义，root收口集成及证据，不重复已过点。见[本单元](../verification/2026-10-21-readonly-client-unit.md)，不安装发布。

2026-10-21 14:13增量：root＋三路6.1 Sol完成PawnIO LPC端口及Blding事务适配、CPU零写误回滚预检修复；10关键方法通过，最新后端和端口Open已实际只读运行，映射关闭时拒绝且零值写。完整目标/唯一阶段4/70ID未整体通过，不把适配器或拒绝当风扇控制完成。下一当前客户端受影响只读集成，再补原配置/协议与恢复证据。见[本轮记录](../verification/2026-10-21-pawnio-adapter-unit.md)，不安装发布。

2026-10-21 13:52执行增量：root＋多路6.1 Sol完成第二单元，CPU未证OEM通路/恢复旁路拒写、FAN-P01无效映射保护已实现并通过针对性回归；GPU锁表getter本机只读成功，最新后端仅诊断启动退出0。10关键方法、702输入及原17配置/权威核验见[交付记录](../verification/2026-10-21-protocol-implementation-unit.md)。完整目标不变、唯一阶段4/70ID未整体通过；拒写保护不算功能完成。下一先本次受影响调用集成，再可信PawnIO只读适配；CPU原镜像与GPU语义/写入恢复继续待证，不安装发布。

2026-10-21最新执行：用户指定GitHub第三方协议研究，并要求多个6.1 Sol同步推进。root＋三名6.1 Sol/high已完成首轮分工：现有可信PawnIO只读通路通过，本机V39 DSDT/6份SSDT补齐WMI→ALIB→MP1链，另证第三方偏移/B20/GPU结构差异；研究不算功能实机通过。目标工具最新实读active，旧E-1556阻断审计不沿用。完整阶段4/70ID及后续阶段不缩减、尚未完成，不安装发布。当前顺序：已完成固件/第三方对照→CPU-P01模式副作用最小替代评估→FAN-P01/P02可信基线/分阶段恢复与端口适配；GPU只读诊断可独立并行。之后必要软件回归及有效授权范围内集中实机，每点立即准确恢复；未知字段拒写。分工/证据见CURRENT-TASK及[协议研究](../verification/2026-10-21-github-protocol-research.md)。

2026-10-21本轮收束：诊断留存/精确清理及FanEC当前实际缺依赖证据已登记E-1480..1554；两路检索/root复核无新可安全独立实施的软件/GUI项，下一推进条件与完整缺口见CURRENT-TASK及../verification/2026-10-21-remaining-safe-scope.md。67输入＋3原权威共70文件未变，候选/后台均停止，本轮未写硬件值/构建/安装。缺协议/组件不当提权问题反复启动，也不重复已过矩阵；未知及最终实物保留。完整目标仍active、唯一阶段4未整体通过。

2026-10-21：最新执行授权为自主处理后续PowerShell及可靠验收，不再要求用户复制命令；禁止项、测试后立即准确恢复、未知协议拒写及总验收前不安装发布保持。诊断留存69附件已登记；FanEC实际缺固定DLL/SYS/服务注册，已补证，不是权限问题。当前按CURRENT-TASK推进安全GUI缺口及官方来源，未知硬件/最终验收保留，完整目标active、唯一阶段4未整体通过。

2026-10-21 00:52：服务诊断ZIP独立留存/精确清理已实际闭合；首轮观察器失败保留，原两包经独立校验及服务API清理，未重新导出。三份原权威及67输入不变、后验0差异，后台/请求进程结束。下一FanEC依赖/协议只读证据；不安装旧驱动或放宽未知控制。见CURRENT-TASK顶部及../verification/2026-10-21-service-diagnostic-retention.md。完整目标active、唯一阶段4及最终全功能验收未通过。

2026-10-21 00:42：PBO高级区只读展开/读取/收起已补，Scalar1与独立硬件值相符，原退出/后验0差异及67输入不变；未写性能值，未将Offscreen UIA树当物理效果。当前下一SET-05服务诊断ZIP请求进程退出后的独立留存与精确清理，属当前后台生命周期剩余证据，不重复旧GUI导出/七页矩阵。见CURRENT-TASK顶部及../verification/2026-10-21-pbo-advanced-readonly.md；目标active、唯一阶段4及完整产品未整体通过。

2026-10-21 00:35最新：原灯光Closing已正常解除，root自主标准提权已打通；当前候选四页及七页只读/正式退出/独立后验两轮零差异通过，67输入一致，所有本轮后台/GUI结束。完整目标仍active、唯一阶段4继续，未据此宣称全功能完成；下一只补剩余PBO高级区/逐核编辑器当前呈现及真实入口，不重复本轮矩阵。用户休息期间PowerShell由AI执行；禁测、性能写入、最终用户验收及不安装发布边界仍保持。证据见../verification/2026-10-21-current-candidate-live-lifecycle.md及CURRENT-TASK顶部；覆盖下方blocked/待用户复制命令的旧状态。

2026-10-21用户确认期间关闭第三方控制台，当前目标已恢复active，覆盖下方blocked。原灯光冲突保留，安全恢复入口及验证已完成，待另一个管理员PowerShell执行仅RGB恢复本会话原色#FF3F00；不改原会话/日志/性能值。随后原客户端正常退出、原后台正常停止与独立后验，外部变化造成的较早快照差异如实保留。执行位置见CURRENT-TASK顶部及../verification/2026-10-21-external-lighting-recovery-entry.md；完整目标/阶段4/最终验收门槛不变。

2026-10-21 00:12:25最新状态：同一灯光恢复Conflict连续三轮未解除，当前目标blocked，覆盖下方active旧描述；完整产品目标和验收门槛保留。原后台/客户端仍活、原Closing/退出未决保持，服务读#00FF4C；待用户确认本轮是否手动/外部改灯，再决定原会话恢复。不能用更换会话/改写记录/重跑入口解除冲突。详见CURRENT-TASK.md顶部审计。

2026-10-21实际进展：管理员后台已Ready，普通客户端四页只读导航已执行；退出在原会话74e57494-038c-4f9c-a03c-22f101189f42中遇灯光Conflict，后台PID13356/客户端PID32728保持运行，未强杀或新建替代恢复。先处理该Closing会话，待用户确认期间是否改过颜色；原色#FF3F00与当前#00FF4C不同，不放宽保护或篡改捕获。4步骤Verified不等于独立恢复通过，后验未执行。完整目标和阶段4不变，当前保持active；以CURRENT-TASK及../verification/2026-10-21-elevated-host-ui-exit-conflict.md为最新执行位置，覆盖下方要求重跑入口的旧记录。

2026-10-20 21:54重跑遇到探针输出不可覆盖契约，后台仍未启动；已将临时入口及退出后读回改为独立GUID快照并按会话路径/哈希绑定，失败显示终端。3项回归红→绿、6脚本语法及70哈希核对通过，原21:33快照完整保留。下一仍需用户同一管理员终端重跑，之后核对实际候选Ready并做允许的只读集成；完整范围、阶段4与最终验收门槛不变。详见../verification/2026-10-20-capture-output-uniqueness.md；不把脚本测试算产品实机通过，不重试原被拒动作。

2026-10-20管理员入口已有新进展：21:33硬件独立读取成功，当前原色为蓝色#0026FF；旧橙色守卫阻止后台启动。临时验收脚本已改为本轮原值绑定及管理员退出后读回，10项隔离检查/6脚本语法/70哈希核对通过。下一用户重跑同一管理员入口，再验证实际候选只读跨页和正式退出；不恢复旧橙色或旧性能数值。当前候选仍未启动，工具仍blocked，阶段4与完整目标全部验收门槛保留。详见../verification/2026-10-20-manual-backend-fresh-baseline.md；本轮生成测试副本清理被自动审批拒绝，保留未删。

2026-10-20替代方案准备：仅候选硬件后台由用户在Windows管理员终端手动启动，Codex及界面不要求永久管理员。入口及静态核对见../verification/2026-10-20-manual-backend-entry.md；尚未执行，不宣称权限/审批阻断解除或实际验收通过。完整目标、阶段4和全部恢复门槛不变，下一核对新鲜基线后才进行允许的只读集成。

2026-10-20 21:20：同一阻断在本次恢复后持续3目标轮，工具已实际返回blocked，覆盖下方active快照。现有6项运行器隔离成果和PawnIO错误5直接证据保留；真实Service集成与全部物理/协议/恢复/用户验收仍待。70哈希不变，无候选、构建、硬件写、安装或发布；原启动/清理拒绝不绕过。E-1281及CURRENT-TASK记录现状与恢复条件，完整范围不缩减。

2026-10-20 21:16：工具实读active，覆盖历史blocked快照；完整目标不变。root以普通令牌、生产同参数只打开PawnIO句柄，得到错误5拒绝访问（驱动已运行），未加载模块或发送硬件命令。具体权限受限步骤已证，但实际Service集成、退出恢复及全功能验收未通过；不要求GPT永久管理员，不推定原审批原因。E-1278/1279、CURRENT-TASK及../verification/2026-10-20-pawnio-access-boundary.md保留证据。无产品构建/候选/调参/策略修改，不绕过原启动或清理拒绝，不安装发布。

2026-10-20 20:50：恢复后同一集成执行阻断已确认3目标轮，主目标工具已实际返回blocked，覆盖下方历史active/paused快照；非完成。70哈希仍一致，当前候选/测试/pipe无，109停禁用。运行器6项隔离成果保留，真实Service集成及全部实机/协议/恢复/用户验收缺口仍待。原提权启动及清理审批拒绝不绕过；无新构建/硬件写/安装发布。仅在允许集成的执行条件改变或出现新具体独立任务/可靠证据后恢复，完整目标不缩减。见CURRENT-TASK及E-1276。

2026-10-20 20:44：目标工具当前active，覆盖下方历史paused/blocked快照。完整范围不变，唯一阶段4仍未通过；root完成gui-smoke验证脚本失败收尾/真实Ready门槛修正，原版两项红、最终6项隔离通过，不替代真实Service集成。70哈希不变，无产品构建/候选/硬件写；原提权审批不绕过。本轮生成文件清理另被审批拒绝，暂留C:并登记。详见CURRENT-TASK及../verification/2026-10-20-gui-smoke-stage-recovery.md；全部实机/协议/恢复及用户验收门槛保留，不安装发布。

2026-10-20 19:49：管理员启动后诊断：用户未见UAC，新桌面/代理/终端实际均普通权限（TokenElevation=0/Type3）；启动路径失效原因仍未定。主对话继续负责，不分派Luna。目标工具当前实读paused，覆盖旧blocked快照；不新建目标替换。完整范围、阶段4待验、禁止安装发布及每点立即恢复规则保留。正规下一步为用户完全退出Codex后从开始菜单管理员启动，再核实际令牌；原审批拒绝不绕过、不推定已解除。见../verification/2026-10-20-admin-inheritance.md，E-1259/1260。本轮无候选/硬件探针/数值变更。

2026-10-20 19:30：用户要求主对话直接解决，停止Luna分派。root已查原始拒绝事件：外层两个RunAs在CreateProcess前被blocked by policy，未给更细原因；当前Windows管理员令牌实测false，Codex文件配置完整访问。二者分别记录，不推定因果，不改审批/系统策略、不换启动通道绕过。OpenAI官方正规管理员环境配置为用户管理员启动桌面应用；即便令牌改变，也要重新审查执行允许范围，不能保证原审批放行。14配置/原三日志仍一致，无候选/构建/测试/pipe、109停禁用。下一由主对话在新环境先验令牌/独占/当前文件及新鲜基线，再在策略允许下接实际集成；本轮仅诊断，未调参/构建/安装发布。见2026-10-20-root-permission-diagnosis.md。主目标工具仍blocked，完整范围保留。

2026-10-20 18:46：第三轮同一阻断审计完成，满足blocked登记条件，完整目标未完成。45相关源码＋8产物＋14真实配置＋原三日志70哈希仍匹配；候选/构建/测试进程及管道0，三路Luna全部已结束，无可等待的live任务。候选提权后台/实窗集成原自动审批拒绝未解决，未执行不绕过；本轮无新增确证、可独立实施的软件任务，不再重复构建/审计。OEM/FanEC/电压与历史恢复依据、PBO当前UI/owner/退出原值及最终物理项仍保留。恢复执行条件：允许启动候选后台的执行条件改变，或出现可独立推进的具体缺陷/可靠协议证据；实机恢复前仍须新鲜基线和逐点立即准确恢复。保持完整70ID，不安装发布。证据XisuraLegacyAdmission-20261020/blocking-audit-3.json（E-1257）。

2026-10-20 18:43：三路Luna剩余软件/官方来源/冻结门槛复核完成，root补AMD手册检索及历史journal结构核对。现无已确证、可安全独立实施的软件缺陷；STAGE5-SOFTWARE已移除过期尺寸/导出/逐核待办。剩余是真实候选Service集成、当前PBO UI/owner/退出原值、未证明触发/交互和物理项，以及OEM/FanEC/电压与历史恢复依据；完整70ID保留，禁测不转待测。公开通用下载页/AMD用户手册不能替代同机协议；没有据搜索空缺宣称资料不存在。原14配置及三日志本轮鲜核不变，无候选/pipe、109停禁用，无构建/硬件写。提权集成自动审批blocked by policy仍未执行，未重试绕过；不以继续造组件测试代替该门槛，阶段4及完整产品未通过、不安装发布。

2026-10-20 18:30：遗留自动化Recovery入场缺口已修：新会话捕获/managed手动写入前拒绝，晚到prepare保留原override与原案；原生产红→最终6/6、0跳过（中间两次fixture/旧预期失败保留）。当前XisuraLegacyAdmission-20261020/gui-smoke/build.json（8产物，仅Service/Service.Tests DLL变化）、sources.csv（45源码）、after-boundary.json；14配置/原三日志不变，原25c6会话Completed/5Verified/字段未决0，无候选/pipe，109停禁用。未实机写；新Service提权后台及实窗集成被自动审批blocked by policy拒绝，整条命令未执行、未绕过，不能沿用17:36离线Fan窗冒充本轮集成。见2026-10-20-legacy-adaptive-admission.md。旧producer缺设备/会话/boot/电源归属，不猜恢复；PBO已有协议/历史往返，不再笼统归为未知OEM。下一调用边界复核、当前候选集成及集中物理待验；唯一阶段4未通过，不安装发布。

13:24更新：SET-02已修候选启动固定缩放覆盖尺寸记忆；实际1477×923保存/同DPI重开通过，10方法及原关闭/0/0尺寸配置、十配置/原日志准确恢复。见 ../verification/2026-10-20-window-size-reopen.md。前置脚本/菜单时序失败均保留且已正常退出恢复。当前全部候选/host停止，8产物/24相关源码XisuraWindowSizeReopen-20261020/。下一只补原契约允许的自动归属/已知NativeMode混合批恢复正向证据；多父/独立自动快照语义及未知协议不放宽。全部跟随/真实自动化条件和总验收仍待，唯一阶段4未通过，不安装发布。

12:50更新：CPU选择器动画丢输入已以两行最小改动修复，实际离线红/绿（37ms输入、60ms往返）及原日志/十配置不变通过；AUTO计时/退出freeze3项、GPU槽位/无MUX模式写入等客户端3项通过。渐变保护10方法及实际退出已闭合。报告 ../verification/2026-10-20-selector-and-follow-software.md。所有候选/host退出，最新8产物/19源码XisuraCpuSelectorAnimation-20261020/。下一核对剩余跟随生命周期、设置尺寸重开及未证明恢复分支；未知/禁测项保留，唯一阶段4整体未通过，不安装发布。

2026-10-20 03:03进度：唯一阶段4进行；CPU部分读回实时入口及CO/AC实际往返/恢复已闭合，当前GPU非零偏移正式退出复位，详见CURRENT-TASK.md。用户休息期间已授权AI可靠验收，覆盖下方历史“用户写入”限制；未知/禁测项保留，阶段及完整产品未通过、不安装发布。

交付 XISURA/蛟龙控制中心：在 MRID6-23 / V39 / Ryzen 7 7745HX / RTX 4070 Laptop 上，约定范围内全部承诺和可见功能实际可用，交互完整，实际效果和安全恢复取得验收证据。全部达标并经用户明确验收后，才更新本机安装版并发布 `1145911974/XISURA`。构建、隔离测试、接口成功不能代替实机和用户验收；1.0.109及1.0.110候选不得称为全功能完成版。

## 执行顺序（2026-10-19用户调整）

用户明确选择“先做纯软件收尾，之后集中实机验收”；随后关闭第三方控制台，委托AI自主可靠验收，无法确认者留最后。2026-10-20已确认软件缺陷收尾后回到阶段4集中生命周期；未调参实际启动/托盘/退出/重开已验证。数值测试仍须新鲜前值、小步、立即准确恢复和独立确认；禁止项及安装发布门槛不变，未验不计通过。

1. 同服务启动→调节→退出→恢复→重开的隔离集成：已通过，实机效果另验。
2. 真实候选七页、托盘、只读重连：已通过，调节/恢复不在此通过范围。
3. 服务重启后原会话有限恢复、未决处理、worker/新客户端交接：2026-10-19[阶段门槛通过](../verification/2026-10-19-stage3-gate-audit.md)。联合10方法、当前产物8项拒写及客户端7方法/实际窗口有证据；仅隔离恢复与明确拒绝范围，历史多父/自动化未决、未知混合正向恢复仍缺证明，完整产品范围不缩小。
4. **当前阶段：集中生命周期，整体未通过**，详见[阶段4清单](STAGE4-LIFECYCLE.md)。正式host/客户端、托盘保持、无调参退出、同原目录重开及七页实际窗口已验证；CO单点/临时本机−30退出及准确恢复已验，常驻配置不激活；CPU独立编辑/AC往返、GPU核心/显存正式退出已验；VF及灯光亮度正式退出已验；剩余渐变退出、其他数值、全部跟随退出及未知风扇。AI按最新授权完成可靠项目。
5. 已确认的软件缺陷已收尾；按主页/快捷→CPU与范围→GPU→风扇→灯光→自动化/预设→设置/诊断保留70ID硬件/软件未证明项。复用CPU范围9、自动化7、SET-04实际UI/4方法等证据；集中生命周期后闭合剩余页面。
6. 冻结候选、跨页回归和实际窗口检查，汇总完整结果供用户验收。
7. 用户验收全部达标后才安装、发布；版本、源码和产物校验值可追溯。

状态及详细门槛以[主计划](../superpowers/plans/2026-10-17-product-completion-master.md)为准；当前只有阶段4集中生命周期进行中。当前动作以[当前执行位置](CURRENT-TASK.md)为准；各页面与附件均在[进度入口](README.md)登记。

## 全部约束继续有效

2026-10-19最新安排：用户已关闭第三方控制台，休息期间可可靠完成的验收交由AI；无法独立确认的留最终用户验收。仍先完成纯软件，实机集中核对；接管前鲜读，不猜值、不绕过未知协议，所有数值逐点立即恢复。此新授权覆盖历史“用户亲自操作全部硬件验收”的安排，禁止项及总验收前不安装发布保持。

- 每个数值测试检测完立即恢复准确试前原值，并独立读回确认后才进入下一测试；失败/取消也立即恢复，恢复异常停止后续测试并优先处理。不得等整轮结束或软件退出，不得用默认值替代试前值。详见[执行规则](EXECUTION-RULES.md)；不新增实机写入授权。
- 工作树 `.worktrees/release108`，分支 `codex/read-only-field-clarity-110`；保留已有改动，不重置，不擅自提交/推送。使用 `andrej-karpathy-skills:karpathy-guidelines`，改动紧扣当前阶段。
- 不擅改本机性能数值，不启动109旧服务；不启动游戏、跑分、性能轨迹或卡顿复现，不切换显示器/MUX，不睡眠测试，不自行重启。只读/模拟验证自主完成，当前目标不新增实机写入授权。
- 灯光只保留常亮、渐变；循环已取消，不再研究或列为待修功能。主页不增加用户禁止的读回/验证提示文字。
- 隐藏窗口留托盘继续会话；完全退出停止全部跟随和自动化，包括灯光，并按约定恢复CPU、Windows、GPU、风扇、灯光。此前“退出后灯光继续跟随”已被后续决定替代。
- CO −30只适用于本机设备绑定配置，其他电脑用其自身可靠默认；目前本机绑定配置仍待落地，不能称已配置。GPU官方复位；其他CPU/Windows/灯光用本次启动前可靠捕获值；风扇交回EC并恢复原固件标志。未知值拒绝猜测。
- 原始capture、日志、设备身份及归属不得被新空日志或新epoch替代。外改、损坏、证据不足、部分失败保留待办，不能误报已恢复。
- 本轮每个工作单元最多10个关键测试方法；源码、临时文件、截图、缓存、构建只在C:。保留必要验收/回退证据；被自动审批拒绝的清理不绕过重试。
- GUI改动须实际开窗核对；后端改动先关键测试，到集成门槛再开候选。明确候选是否运行，避免重复无意义构建。

全部历史约束、用户验收及未完成项继续继承[原交接文档](../handoffs/2026-10-16-current-goal-handoff.md)；冲突以用户最新要求为准。用户已解除执行顺序阻断，当前推进阶段5纯软件；阶段3隔离门槛通过、阶段4仍未通过。完整目标未完成。


阶段3并行白名单保留历史；阶段5已分派主页/设置/自动化独立源码核对和补丁提案，实际交付见[软件清单](STAGE5-SOFTWARE.md)。主对话保留关键调用边界复核、生产修改与最终集成。

阶段4历史20:31新快照补齐GPU/模式/CO/灯光，风扇EC仍未知；后续不得据旧快照改值。本机−30设备绑定仍未激活。阶段5当前CO校验/候选自启保护已修，10方法及实际离线窗口有证据；这不替代任何硬件验收。




