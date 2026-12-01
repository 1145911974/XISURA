# 阶段4：同一候选实机生命周期

2026-10-25 23:20最新：用户明确背板灯/A面标志关闭是主动设置，要求不要恢复灯光。独立读回logo=false及quickSettings.lidLogo=false；性能仍Balanced/PPT120W/八核CO−50/AC-DC4700等原值。恢复检查在TrayExit前拒绝，未发退出或灯光恢复；仅停止独立收尾监护40588，原Service40608/GUI10204及session90c51ea1-96d4-4587-84f0-e072fc095b55仍Active，原journal/epoch未覆盖。Office:1未应用、watcher未启动；阶段4仍1/6、H08c10/18。下一先只读核清原Active灯光pending归属及保留用户关闭状态的退出路径，不运行旧on快照恢复或另启候选。见[Office:1准入及用户灯光决定](../verification/2026-10-25-office1-admission.md)。本条覆盖下方无候选/无操作接续记录。

2026-10-25模式退出缺陷实机闭合：真实ack及显式高级baseline鲜读修复后，用户主页办公→独立PM55W/80000/120000及3字段归属匹配→真托盘退出原sessiona9fb515b Completed17/17、HostExit0，最终13组准确回原。相同产物只读重开sessionae41c603无旧batch/待办重放，13组保持，再正常退出5/5、HostExit0，无候选运行。阶段4仍1/6，仅03整项完成；H08c仍10/18流程观察，本轮主按钮不算Office:1槽。下一回原计划Office:1单槽，无需重复本缺陷/灯光已过测试；性能写入由用户操作。详见[模式生命周期实机证据](../verification/2026-10-25-mode-ack-freshness-lifecycle.md)。

2026-10-25修正版实机仍退出失败：真实provider只回InterfaceAcknowledged而新增helper强制VerifiedPerformanceMode，导致仍未记录副作用；另发现1秒SMU缓存需显式鲜读。已优先将本次原session007738be-eed3-4d05-bfb8-0232f959790b准确恢复并真托盘重试收尾：Completed17/17、HostExit0，最终13组原值一致，无候选运行。该次首次退出不计通过；先闭合真实ack+缓存回归再启动候选，禁止按下方过期Active重复操作。阶段4仍1/6，H08c10/18流程观察。见[二次失败及恢复报告](../verification/2026-10-25-mode-entry-real-ack-failure.md)。

2026-10-25修正版已真实启动并检查主页：Service31636/GUI36948，新session007738be-eed3-4d05-bfb8-0232f959790b、epoch639285339634685776，Active；在线绑定及启动后13组原值比较通过。仅等待用户办公主按钮→托盘退出的本缺陷复验；无新性能写入测试。当前恢复权威是此Active会话，不得按下方旧Completed另启候选。阶段4仍1/6；详见[修正版候选记录](../verification/2026-10-25-mode-entry-fixed-candidate.md)。

2026-10-25模式退出失败已定位并收尾：主页游戏→办公后，原生PPT/TDC/EDC副作用未记录，被退出邻接检查误判Conflict。已按原会话严格核验并恢复Balanced/PPT120W/TDC108000/EDC160001/CO八核−50/橙色亮度3；真实托盘重试后原session Completed、17/17、HostExit0，退出后13组独立对照通过；首次正常退出仍失败。修正版已记录模式入场稳定副作用，独立回归10/10；当前先完成修正版同路径实机复验，再Office:1。阶段4仍1/6，H08c仍10/18流程观察；本轮未操作预设槽。详见[退出冲突修复报告](../verification/2026-10-25-mode-entry-exit-conflict.md)。本条覆盖下方旧接续位置；不安装发布。

2026-10-25用户已明确选择成熟项目固件接管标准：取消隐藏固件状态逐字节恢复门，保留已知CPU/Windows数值及GPU/灯光既定恢复、立即恢复和独立后验。此前同一隐藏逆合同阻断已被新决定解除；目标工具此前blocked为历史状态，完整目标继续执行。阶段4仍 **1/6**，仅03完成，01/02/04/05/06部分完成；H08c仍10/18流程观察，余8槽未验。三路已确认普通native链现有代码可复用，不接通无关OEM写stub、不重复构建。新增两固定源码与无写入鲜读：Balanced/PPT120W/八核CO−50/橙色亮度3；17恢复文件保持。下一先Office:1单槽及准确立即恢复，再其余7槽；风扇实际通道失败和OEM编辑保持主模式仍独立处理。见[用户确认方案](designs/2026-10-25-firmware-takeover-recovery.md)和[执行计划](../superpowers/plans/2026-10-25-mature-firmware-takeover.md)。本条覆盖下方旧阻断要求；不安装发布。

2026-10-25最新：阶段4 **1/6**，仅LIFE4-03完成，其余部分完成。正常stop的sensor清理通过10/10及正式后台/原GUI真实生命周期；1次清理完成、0 warning/failure/invalidFrame/deferred，Host exit0、候选及pipe0；39/39控制保持、17边界14保持/3合法推进。最新边界`XisuraSensorShutdown-20261025/readonly-current-baseline/latest-gui-admission/completed-boundary.json`，EOF边界转历史。LIFE4-05只新增sensor正常清理已证，全部跟随/Fan/OEM仍待；下一接回native/Fan/OEM合同及余8槽。见[报告与六项状态](../verification/2026-10-25-sensor-normal-shutdown.md)，覆盖下方旧接续。

2026-10-25最新：阶段4 **1/6**，仅LIFE4-03完成，其余部分完成。正常帧边界EOF修复10/10后已接入正式Service，GUI复用；真实启动/两只读连接/正常TrayExit通过。session 4ddc045c-281d-4607-ac68-2fdc081d38cf，Host exit0/候选及pipe0；39/39控制保持、17边界14保持/3合法推进。0 invalidFrame、1 sensor延迟关闭，未认定完整teardown通过。最新权威边界`XisuraFrameEof-20261025/readonly-current-baseline/latest-gui-admission/completed-boundary.json`，旧边界转历史。下一sensor终止清理权限；native/Fan/OEM及余8跨native槽继续待验。见[完整证据与六项状态](../verification/2026-10-25-ipc-normal-disconnect.md)。本条覆盖下方旧接续。

2026-10-25最新候选集成：目标active；阶段4仍1/6，仅LIFE4-03完成。回滚归属修复已进入新正式候选，Service/GUI构建均0警告0错误；真实无参数启动、两次独立只读IPC及正常TrayExit通过，session a843e899-7375-4e95-a370-b24abe84588e，Host exit0、候选/pipe0。39/39后续控制检查含明确Balanced索引保持；17边界14保持/3合法推进，AUTO44不变。首次前检发现PPT120W异于旧65W，未启动候选即拒绝；保留当前鲜读120W完成只读检查，未回写旧65W，原因未归属。新权威边界为XisuraNativeRollbackIntegration-20261025/readonly-current-baseline/latest-gui-admission/completed-boundary.json，旧QuickReverse边界转历史。保留4条invalidFrame、传感器延迟关闭、PowerShell时间哨兵/空对象序列化限制。下一先隔离确认正常帧边界EOF误报，不吞截断/坏帧；native/Fan/OEM准确逆操作及余8跨native槽仍待。见[集成实窗报告](../verification/2026-10-25-native-rollback-integrated-gui.md)。

2026-10-25最新软件增量：目标active；阶段4仍1/6，仅LIFE4-03完成。原生模式即时失败回滚的Windows归属缺陷已复现并修复：native/getter快照仅核对，已知显式写恢复紧邻前值，重复部分写先拒绝未知漂移；native-only及外部方案/索引变化不覆盖，失败保留待办。10关键方法通过，Sol独立复核无阻断；无实机写入/GUI启动/安装发布。6文件源码已变，旧正式候选未替换，历史实机证据仅对应旧候选。下一在集成门重建受影响产物及零写启动/只读重连，native/Fan/OEM准确逆操作缺口仍待；不重做已过硬件点。见[失败回滚归属修复](../verification/2026-10-25-native-windows-rollback-ownership.md)。本条覆盖下方较早blocked/源码未变状态。

2026-10-25最新状态：目标active，阶段4仍1/6，仅LIFE4-03完成。用户确认D:/下载/R7_MRID6_23_V35.exe为实际刷写包；当前EXE与10/24已分析包同SHA，内层归档/BIOS/EC样本链已独立核验。此前遗漏原包报告而要求补包的判断已纠正，撤销待用户提供同一文件条件。OS报告V35/EC0.35，不外推运行镜像一致；仍缺native/Fan/OEM准确恢复合同。本轮补来源关联与纠错，不新增硬件通过、不重做同样本静态窗口/已过测试。见[用户确认V35包](../verification/2026-10-25-user-confirmed-v35-package.md)。

2026-10-25最新状态：目标工具已返回 **blocked**；阶段4仍 **1/6**，仅LIFE4-03完成。相同native/Fan/OEM准确读取与恢复合同缺口连续3个无进展目标轮；4相关源码未变，候选进程0，70ID范围未缩减。其余独立点已过、属实物/最终验收或禁测，无可等待的live任务。本条覆盖下方历史active/进行中快照。恢复条件：新增适用的协议/准确逆操作依据、可独立实施的具体软件缺陷，或允许剩余验收推进的外部条件变化。不重复构建/已过测试，不安装发布。详见[当前执行位置](CURRENT-TASK.md)及`XisuraUpstreamDelta-20261025/root/no-progress-audit-3.json`。

当前 active 阶段：当前阶段4 active，1/6（仅LIFE4-03完成）；H08c为10/18流程观察。HOME-06/07反向GUI现已通过：4次操作含前置0→1及真实反向1→0立即恢复，Fn恢复89ms、确认后0.489秒启动；触控板恢复82ms、确认后0.450秒启动，无独立写兜底，另一byte保持0，已核实际恢复截图。正式session Completed/5Verified/GPU ready、Host exit0，候选/pipe0。8帧7组controls保持；WindowsSchemes为空、OEM为null，均未采集，不能证明该域保持。见[范围纠正](../verification/2026-10-25-snapshot-evidence-scope-correction.md)。GPU可编程项与标量保持；跨帧409项基频差异−30…+30，不称全快照零差。17边界14不变/3合法变化，AUTO revision44。 最新权威边界：`C:\Users\Administrator\AppData\Local\Temp\XisuraQuickReverseGui-20261025\latest-gui-admission\completed-boundary.json`；post-CO边界现为历史。HOME-06/07仍待实体效果与最终用户验收。 HOME-06/07余实体效果与最终用户验收；阶段仍1/6，仅LIFE4-03完成。见[反向GUI报告](../verification/2026-10-25-quick-reverse-gui.md)。

历史增量（当时阶段4计0/6，后由本轮结果更新）：[最新正式GUI生命周期](../verification/2026-10-25-latest-gui-lifecycle.md)已真实启动Host27932/GUI10872（无参数/preview），Observe/TrayExit Verified，GUI Exited、session `a2f5e2de-4a44-47bb-87ad-f1f781efa59c` Completed/全部Verified，Host exit0；fresh-after 10组控制与fresh-before一致，含CO−50/PPT65W/灯光`#FF7F00`/GPU0/VF127零，14配置不变。17边界的current capture/recovery plan/journal三项为新会话合法变化，root最终边界审查待登记。UIA主页游戏选中、无禁止提示；Follow/AUTO关。首轮Observe helper历史Fan complete guard误拒，未触硬件；依生产合同调整helper后成功，失败记录保留。RM351后的旧GUI精确终止不等同TrayExit；该GUI另有独立正常退出证据。

当前接续（唯一有效）：当前阶段4 active，1/6（仅LIFE4-03完成）；H08c为10/18流程观察。HOME-06/07反向GUI现已通过：4次操作含前置0→1及真实反向1→0立即恢复，Fn恢复89ms、确认后0.489秒启动；触控板恢复82ms、确认后0.450秒启动，无独立写兜底，另一byte保持0，已核实际恢复截图。正式session Completed/5Verified/GPU ready、Host exit0，候选/pipe0。8帧7组controls保持；WindowsSchemes为空、OEM为null，均未采集，不能证明该域保持。见[范围纠正](../verification/2026-10-25-snapshot-evidence-scope-correction.md)。GPU可编程项与标量保持；跨帧409项基频差异−30…+30，不称全快照零差。17边界14不变/3合法变化，AUTO revision44。 最新权威边界：`C:\Users\Administrator\AppData\Local\Temp\XisuraQuickReverseGui-20261025\latest-gui-admission\completed-boundary.json`；post-CO边界现为历史。HOME-06/07仍待实体效果与最终用户验收。 HOME-06/07余实体效果及最终用户验收；跨native写入前先核恢复合同事实。CO、四槽、只读重开不重复；合同研究不计硬件通过，CO Host ExitCode未知。

2026-10-23：[SET-01主动自启往返](../verification/2026-10-23-startup-registration-roundtrip.md)已实际通过：正常RunAs候选设置UI开→独立任务XML路径／SID／HighestAvailable核验→立即关，task／Run／Approved恢复原null；正式TrayExit、822执行项／17原件保持、候选／IPC0。未执行任务／登录／重启，生产未改，不需重建；Release安装及真实登录仍待。首轮账户名规范化校验失败已准确恢复并留证，脚本修正后通过。HOME-04／05只读依赖已核而不切换；下一归并70ID剩余验收清单；SPL／Fan／AUTO实机和总验收保持待。目标active、阶段4/7，不安装发布。

2026-10-23：[原生模式与Windows漂移归属](../verification/2026-10-23-mode-windows-drift-containment.md)已核：模式生产仅MI WMI写入，无OS索引写入归属证据；撤回将fake相邻频率变化视为可认领模式副作用的推论，保留Conflict。新增2/2隔离方法证未归属漂移不覆盖、准确对齐后同父续跑、已验模式不重放；790输入稳定、既有818执行项及17原件不变。生产未改，无需重建／重开候选。最初错误归属假设2失败及一次编译错误留证，不能称产品RED→GREEN。Windows疑点已收口；下一SET-01主动自启开关：鲜读任务／Run原态→正常RunAs候选开启→独立XML→立即关闭复核，不运行任务／登录／重启，SPL／Fan实际效果仍待，不重复已过单元。目标active、阶段4/7，不安装发布。

2026-10-23：[最新候选实际只读集成](../verification/2026-10-23-auto-thermal-readonly-integration.md)完成：host重建792输入／11产物，GUI319相关输入／8产物SHA未变而复用；19产物／818执行项核验。CPU及自动化页实际查看并正式TrayExit，429请求全getDeviceState，17原件无差、候选／IPC0。未运行真实自动调度，不把读取／退出扩大为实机切档恢复；下一核模式变更的Windows副作用归属／恢复，随后按70ID未验入口推进。SPL三路及Fan实机待验保持，不重复本轮或无据映射写；目标active、阶段4/7、不安装发布。

2026-10-23：[SPL合同与自动化温控](../verification/2026-10-23-spl-auto-thermal-unit.md)已完成本软件单元：SPL三路活动值／保存字节／CMEN恢复仍缺合同，不重复建快照、不开放OEM；修复单项CPU前置拒绝Mutation.Unknown误分类。真实RED1→最终Automation4＋Hardware2＋Service4＝10/10，789输入稳定，18前后冻结／17原件SHA保持。温控worker已证Release拒绝不推进、成功先Release后Office、过滤Fan页、Disable／End准确恢复，仅fake硬件。下一重建受影响host／GUI并冻结清单→实际只读集成→非游戏自动化真实触发准入；无准确关联状态恢复依据则不启用，转剩余未验入口，不重复SPL/Fan无据写。生产已变，旧host不可复用；目标active、阶段4/7、不安装发布。

2026-10-23最新：[Fan目标写入阶段与映射恢复顺序](../verification/2026-10-23-fan-target-write-stage.md)：日志合同Final2 10/10、零跳过；RED 3/7及晋级复核RED 1/9均留证。必填粘性TargetWritesStarted在首次目标/控制写前持久化；恢复映射前清目标Pending，写过则逐项释放/确认目标与控制归零，未写则保持首次基线。781项测试构建输入、6源码/8 DLL、17原件/70ID经核验；旧transport仍在端口调用前拒绝新metadata，集成门保留。未运行GUI/后台或硬件，Fan未通过，阶段4为4/7。下一步：transport获取/准确恢复与runtime独立退出观察→重建最新host/GUI及准入清单→实机准入；完整捕获后再次获取映射的生命周期仍待定义。边界仍PptRoundtrip-20261023-completion；3个生产源码已变，旧813实机清单不复用。

2026-10-23最新：[PPT实机单点](../verification/2026-10-23-v35-ppt-roundtrip.md)通过：新鲜Balanced／PPT120W，独立120→119→检测完立即120→正式End后120；其他PM限制／模式不变，独立11组控制及14配置保持。同会话Completed／5Verified／GpuReady／未决0／后台0；783输入／13产物／10源码冻结／813执行项root核验。无新构建或测试方法，不重做此单点。下一准确17原件边界必须用XisuraV35PptRoundtrip-20261023-completion/boundary.json；旧retry4边界仅历史，不能回退journal。下一SPL三路有效限制／保存值／CMEN恢复合同→Fan→自动化。仅有效寄存器往返及立即恢复通过，可写GUI／非零PPT退出恢复仍待；唯一阶段4、70ID和用户总验收未过，不安装发布。

2026-10-23最新：[PPT独立准入与范围](../verification/2026-10-23-v35-ppt-admission.md)软件单元完成：仅已验证V35／PM540105开放单PPT45–120W／0.001W，准确恢复域独立；PPT升功耗及批前缀温度保护、父摘要反馈与页面刻度已接通，aggregate／OEM仍只读。最终10不同方法通过，783输入／13产物／22旧冻结／10新源码／17原件核验；最新候选CPU高级页已看图，439请求全只读、正式TrayExit成功、独立11组控制及14配置不变，后台0。本次Balanced／PPT120是新鲜实测，不写回历史65。下一PPT单点及立即准确恢复→SPL→Fan→自动化；实机PPT写入／可写GUI仍待。唯一阶段4、70ID及用户总验收未过，不安装发布。

2026-10-22最新：[MP1实机单点](../verification/2026-10-22-v35-mp1-roundtrip.md)通过：当前Balanced／PPT65W，独立MP1 99→98→检测后立即99→正式End后99；其他限制及模式不变，同会话Completed／5Verified／无归属未决／后台0，独立10控制组及14配置保持。root核783输入／13产物／22冻结／811执行项／17原件一致，无新构建或测试方法。retry3因fresh模式已变化在Begin前安全拒绝，保留失败；retry4按当前模式执行，未切回历史Turbo。

下一准确边界必须用XisuraV35Mp1Roundtrip-20261022-retry4-completion/boundary.json；顺序PPT范围依据／SPL附加状态→Fan→自动化。仅证明温限有效寄存器往返与立即准确恢复，不证明负载稳定性、可写GUI或非零温限退出恢复；CPU-01..03、完整70ID及唯一阶段4仍未整体通过，不安装发布。

2026-10-22最新：[MP1能力反馈修复](../verification/2026-10-22-v35-mp1-capability.md)已闭合：父SMU保留独立MP1权限，aggregate／PPT／OEM仍只读；最终Service5＋UI6＝11方法通过（筛选误计超10上限，偏差及原失败保留）。最新host重建与实际CPU高级／Fan窗口、正式TrayExit完成，162请求全读取，783输入／13产物／22冻结／17原件root核验一致，GUI／host／IPC0。本轮无性能控制写；两次独立EDC均160001mA，相对历史160000的差异保留，未回写。

两次MP1实机尝试均未真正写98：retry1因宿主依赖冲突未发请求；retry2被父SMU错误降级拒绝／NoMutation。各自独立后验Completed／5Verified／14配置不变／后台0；原失败不覆盖。下一使用retry2-completion/boundary.json当前17边界、新783输入与新产物重建预执行清单，fresh准确试前值及恢复准入后仅MP1 99→98→立即恢复99／独立确认，再PPT范围／SPL→Fan。唯一阶段4、完整70ID及用户总验收未通过，不安装发布。

2026-10-22最新：[Completed跨BIOS交接](../verification/2026-10-22-completed-firmware-transition.md)隔离10方法／最新后台只读集成完成；783输入／13产物／21冻结、17原件及14控制组保持。仅严格归档且全恢复的旧Completed可用摘要交接fresh新身份；未完成／损坏／旧schema身份门不放宽。首次MP1实机Begin拒绝，未发98；新产物实机创建会话／温限立即恢复仍未验。完整阶段4保持未通过，下一CURRENT-TASK。

2026-10-22新增协议来源：[6仓固定文本审计](../verification/2026-10-22-new-protocol-sources.md)登记E-2660..2689；18份留存文本Git blob核对一致。V35/V38等平台证据不能解除本机V39/IT5570rev02原值/副作用/精确恢复门槛；V38扩展读0x92仅新候选，未执行。711输入不变，本轮无硬件/构建/测试，auto关闭、候选0。已完成软件单元继续复用，未知不写；唯一阶段4及70ID/用户总验收未过，不安装发布。

2026-10-22 AUTO worker生命周期隔离单元：[报告](../verification/2026-10-22-auto-worker-lifecycle-unit.md)，最终1/1、711输入零变。真实idle Tick触发Quiet目标、Adaptive归属/WAL、Disable停写、重启用配置但Frozen零TelemetryReads/WriteCount、正式End恢复CPU/Windows两方案/模式/灯光及官方GPU归零；会话Completed、必要步骤Verified、未决归属0，后续Tick无读写。原VF index60=75000，不声称GPU恢复原VF。仅隔离服务测试；auto仍关闭、Recovery=null，无IPC/GUI/实机启用。首次失败为fake fixture默认Diagnosing，补Ready夹具后通过；生产未改。真实非游戏事件准入仍待模式副作用/准确恢复合同审查，未知不写，下一见CURRENT-TASK。
2026-10-22当前增量：[CPU／Fan外部模式跟随单元](../verification/2026-10-22-page-mode-follow-unit.md)最终10/10，710输入零变，仅ControlCenter及ControlCenter.Tests DLL变化；当前候选strict只读host打开CPU高级/Fan/GPU页并复核Fan/GPU截图，正常TrayExit成功，17原件SHA零差，GUI/host0。未点开关/调参，故不证明CPU/Fan实际跟随。下方00:02游戏暂停与软件接线缺口为历史，已被本轮软件/只读单元覆盖；完整阶段4仍未通过。
历史状态（已由10-22单元覆盖）：2026-10-22 00:02：当前生命周期范围新增[CPU／Fan键盘／外部模式软件接线缺口](../verification/2026-10-21-cpu-fan-external-follow-audit.md)，不再只归硬件待验。单页跟随服务契约已有，客户端无两页producer；[修复计划](../superpowers/plans/2026-10-21-cpu-fan-external-follow.md)未实现验证。E-2525..2538；游戏期间仅轻量离线，无新实机／构建，完全退出停止全部跟随决定保持，阶段4继续未通过。

历史游戏暂停状态（已由10-22单元覆盖）：2026-10-21 23:47：[SET-03托盘实际样式](../verification/2026-10-21-tray-visible-identity-unit.md)当前Gaming探索→经典→探索看图确认，原偏好字节／14配置恢复；同session Completed／5Verified／gpuReady、归属0，host正常停止。首次恢复截图面板收起失败保留，补拍不重切；6基础频率差异单列。E-2415..2524，不升级整阶段。用户正在玩游戏，暂停后续实机／GUI／构建，仅轻量离线收尾。

历史GPU memory单点记录；该点不重复：2026-10-21 23:12：[GPU实时目标准入单元](../verification/2026-10-21-gpu-bound-target-unit.md)：仅memory−1000kHz的ModeFollow实际生效，原会话Completed／5Verified／gpuReady／未决0、独立GPU全字段及其它受控状态准确恢复、14配置一致。父观察脚本非零原因未知，正式退出成功另有Inspector／应用日志证据；38个VF基础频率读数±15MHz变化保留，不称全snapshot相同。候选0，无重建；LIFE4当前模式页应用与恢复新增证据，跨模式／键盘／全调度及协议缺口未升级通过。

2026-10-21 22:32最新：[跟随启用等待守卫](../verification/2026-10-21-follow-enable-guard-unit.md)已收口，E-2237..2317（2报告／1设计／1索引／77附件）SHA零错。每页开关代次、同snapshot目标／连接／自动化持续守卫、Stop入口失效及GPU等待抑制已修；有效真实模式变化等待结束后仍经两freshpoll跟随，unknown／expired／重连重建基线不重放。最终只认ui-verified：10/10，709输入零漂移；普通GPU实窗／正式退出，148请求均只读，17原件及435旧注册附件不变，候选0。两空stderr精确清理；必要源码／RED／回退证据留存。主对话实现／验证、Sol安全窄审、Luna准备脚本及自动化页记录；本轮未实机调参、未安装发布。

当前下一：详见CURRENT-TASK；root按模式副作用及准确恢复合同决定真实非游戏事件准入，未知不写。AUTO worker生命周期隔离1/1、CPU/Fan跟随软件10/10均不证明实机启用/跟随；唯一阶段4，完整硬件生命周期及用户验收未通过。

2026-10-21 21:44最新：[实际GPU单点与恢复](../verification/2026-10-21-gpu-follow-single-point-unit.md)已登记E-2117..2236（3报告／1索引／116附件），SHA零错。计划memory−1MHz目标失败：root把旧journal Office误作新session实时目标，实际一次ModeFollow应用Gaming2保存基准的57点VF＋75MHz；不是已证producer重复触发。follow仍开时正式Exit，独立GPU全值及Active新鲜基线全部恢复、5步Verified／gpuReady／同会话Completed，14配置原SHA恢复，候选0。18:23旧基线与21:30写前CPU／GPU基础频率已不同，原失败比较保留；未回写旧CPU值。708输入及315旧注册附件未变，没有新构建、安装或发布。完整阶段4／70ID未过。

直接下一：先离线补旧journal≠实时目标的准入回归，并补跟随启用跨await目标／连接／开关代次守卫；本次目标选择错误与该静态竞态分开归因。未闭合前停止继续数值测试；不重复已证GPU恢复／旧只读窗口。按用户最新决定由root酌情选Sol／Luna：Luna文档与重复流程，Sol核心和恢复复核；不为并发数制造任务。

本轮已登记E-2057..2116：5报告／1设计／1索引／53附件，SHA零错；索引在C:/Users/Administrator/AppData/Local/Temp/XisuraGpuFollowLive-20261021/attachment-index.csv。最终10/10与普通GPU实窗／193只读请求／正式退出有证；708输入、17原件、255旧注册证据零变，仅2产物变化，保留必要失败／源码／回退证据；清理本次生成的空stderr。三路6.1 Sol任务均已交付，无待等后台代理；完整阶段4／70ID／用户总验收仍未完成，不安装发布。

2026-10-21 18:18 root实窗补证：[本单元交付](../verification/2026-10-21-gpu-external-mode-follow-unit.md)：普通GPU页面／正式托盘退出完成；193请求全部只读，708输入／17原件／255旧注册附件零变，候选0。10/10为软件证据，实际GPU跟随／数值恢复仍待。下一步转设置页可靠观察切片，唯一阶段4 active。

2026-10-21本轮增量：GPU外部模式producer已新增，复用当前会话稳定轮询与仅GPU的ModeFollow；手动操作/退出取消旧目标，退出先停止跟随再进入原恢复链。本轮隔离测试10/10通过，当前候选实际UI、GPU单页应用及完整退出准确恢复尚待root验证，LIFE4-04/05不升级通过。见[设计](../superpowers/specs/2026-10-21-gpu-external-mode-follow.md)、[修前producer审计](../verification/2026-10-21-gpu-follow-producer-audit.md)、[恢复准入](../verification/2026-10-21-gpu-follow-restore-admission.md)、[独立getter与原权威复用](../verification/2026-10-21-gpu-independent-reuse-map.md)。原实机验收及E号保留；不切模式/MUX或试未知CPU/Fan，试前值或准确恢复不明即停。

2026-10-21 17:30：共享跟随开关模式补写已软件修复，ModeFollow不写／确认整机模式、不误关自动化，证据不符拒绝；最终8方法及普通GPU只读窗口／退出通过，17原件不变。[本单元](../verification/2026-10-21-mode-follow-no-mode-write-unit.md)。LIFE4-04/05实际跟随应用／活动停止／恢复未闭合，不以只读或fake升级通过。下一按有效授权及准确独立恢复门槛补真实页应用，未知CPU／Fan仍拒写。

2026-10-21当前增量：PBO高级区只读展开/收起、Scalar1与独立读回相符；SET-05原两诊断ZIP在请求及原后台进程退出后独立验证、API精确删除并保留原未知包；两轮后验0差异、67输入及原三权威不变。见[诊断留存](../verification/2026-10-21-service-diagnostic-retention.md)、[PBO只读](../verification/2026-10-21-pbo-advanced-readonly.md)。FanEC实际诊断已证缺固定DLL/SYS/服务注册，非权限失败，见[实际依赖](../verification/2026-10-21-fan-dependency-current.md)。未调参、未安装驱动、未放宽未知控制。当前授权自主处理后续命令/可靠验收，不再等用户手工命令；未知协议、实际归属/触发和物理范围仍待，阶段4未整体通过。

2026-10-21 00:35：管理员后台现已由root标准RunAs自主启动，当前候选四页及七页只读→正式退出→正常停止后台→独立后验分别零差异通过。原外部灯光冲突同会话准确恢复/Completed，较早快照差异如实保留。14配置/45源码/8产物67哈希一致，无重建/安装发布。见[当前实际生命周期](../verification/2026-10-21-current-candidate-live-lifecycle.md)。LIFE4当前正常启动/只读/退出范围新增证据；PBO实际控制归属/其他触发、FanEC未知、协议与物理项仍保留，阶段4未整体通过。旧“当前启动被工具拒绝”及等用户复制命令不再是当前阻断。

2026-10-20 18:46：第三轮同一阻断审计完成，满足blocked登记条件，完整目标未完成。45相关源码＋8产物＋14真实配置＋原三日志70哈希仍匹配；候选/构建/测试进程及管道0，三路Luna全部已结束，无可等待的live任务。候选提权后台/实窗集成原自动审批拒绝未解决，未执行不绕过；本轮无新增确证、可独立实施的软件任务，不再重复构建/审计。OEM/FanEC/电压与历史恢复依据、PBO当前UI/owner/退出原值及最终物理项仍保留。恢复执行条件：允许启动候选后台的执行条件改变，或出现可独立推进的具体缺陷/可靠协议证据；实机恢复前仍须新鲜基线和逐点立即准确恢复。保持完整70ID，不安装发布。证据XisuraLegacyAdmission-20261020/blocking-audit-3.json（E-1257）。

2026-10-20 18:43：三路Luna剩余软件/官方来源/冻结门槛复核完成，root补AMD手册检索及历史journal结构核对。现无已确证、可安全独立实施的软件缺陷；STAGE5-SOFTWARE已移除过期尺寸/导出/逐核待办。剩余是真实候选Service集成、当前PBO UI/owner/退出原值、未证明触发/交互和物理项，以及OEM/FanEC/电压与历史恢复依据；完整70ID保留，禁测不转待测。公开通用下载页/AMD用户手册不能替代同机协议；没有据搜索空缺宣称资料不存在。原14配置及三日志本轮鲜核不变，无候选/pipe、109停禁用，无构建/硬件写。提权集成自动审批blocked by policy仍未执行，未重试绕过；不以继续造组件测试代替该门槛，阶段4及完整产品未通过、不安装发布。

2026-10-20 18:30：遗留自动化Recovery入场缺口已修：新会话捕获/managed手动写入前拒绝，晚到prepare保留原override与原案；原生产红→最终6/6、0跳过（中间两次fixture/旧预期失败保留）。当前XisuraLegacyAdmission-20261020/gui-smoke/build.json（8产物，仅Service/Service.Tests DLL变化）、sources.csv（45源码）、after-boundary.json；14配置/原三日志不变，原25c6会话Completed/5Verified/字段未决0，无候选/pipe，109停禁用。未实机写；新Service提权后台及实窗集成被自动审批blocked by policy拒绝，整条命令未执行、未绕过，不能沿用17:36离线Fan窗冒充本轮集成。见2026-10-20-legacy-adaptive-admission.md。旧producer缺设备/会话/boot/电源归属，不猜恢复；PBO已有协议/历史往返，不再笼统归为未知OEM。下一调用边界复核、当前候选集成及集中物理待验；唯一阶段4未通过，不安装发布。

2026-10-20 15:02：灯光“随模式应用”实际开→正式全退出通过：仅灯光归属、独立亮度2→原橙色3、退出后同host再观察3.2秒；session0b451f14-b520-4ada-b260-6a1cf1452b84 Completed/5Verified/字段未决0。正常host停止、全量独立后验零差异；十份AppData＋自动化主文件/三轮换备份共14配置准确恢复。8产物复用、38相关源码，XisuraLightingFollowExit-20261020/build.json、sources.csv、checkpoint.json。见 ../verification/2026-10-20-lighting-follow-full-exit.md。历史852E自动化原件未找到，单列证据缺口，不猜恢复。下一继续独立自动快照语义/剩余AI安全GUI收口；物理键盘效果、未知协议和禁测保留，唯一阶段4整体未通过，不安装发布。

04:34最新：CPU-06/18/19实际UI三点一次通过：Boost2/2→0/0→立即2/2、AC停泊100→99→立即100、DC17→18→立即17。每点独立powercfg同时核对其余Windows字段；同会话Completed/5步Verified、host停止、全量后验零差异/十配置一致。见 ../verification/2026-10-20-cpu-boost-parking-live-edit.md。当前全部候选/host退出，无新构建；下一逐核CO单点鲜读/准确恢复，随后处理已定位的退出阻断及跟随停止；未知风扇/禁测项不计通过，阶段4整体未通过。

04:29最新：CPU-05实际UI DC4700→4600→立即4700通过，AC保持4700，独立powercfg及完整后验零差异/十配置一致；Completed/5步Verified、host正常停止。见 ../verification/2026-10-20-cpu-dc-live-edit.md。三轮观察失败均未改变最终数值、正常退出并留证，不算通过；最终仅修导航/等待脚本，无重建。当前所有候选/host已退出，下一Boost精确2/2往返。AC/DC切换动画期间输入可能被忽略及常亮继承非1速度退出误冲突另排队，未声称修复；阶段4整体未通过。

04:18最新：灯光亮度实际UI3→2→正常完全退出恢复3通过，独立签名协议CIM读数确认，Completed/5步Verified、host正常停止、完整后验零差异/十配置原哈希一致。Static/Fixed及等级2百分比66/67误冲突已修，8方法通过；首轮退出超时及延迟恢复原记录保留、不算通过。见 ../verification/2026-10-20-lighting-ui-exit.md。当前所有候选/host退出，最新8产物见 XisuraLightingExit-20261020/confirmation/build.json。下一DC频率单点往返/立即恢复；全部跟随停止、渐变退出、其他数值及未知风扇仍待，阶段4整体未通过。

03:42增量：GPU核心/显存/VF非零正式退出及手动默认按钮均补实际UI/独立恢复证据，原会话全部正常Completed/host停止/完整后验零差异，见 ../verification/2026-10-20-gpu-vf-ui-exit.md。下一灯光亮度退出；全部跟随退出、其他数值及未知风扇仍待。

03:26增量：GPU核心/显存分别单点非零正常退出复位已实机通过，准确恢复和完整后验均闭合；见 ../verification/2026-10-20-gpu-memory-ui-exit.md。当前VF/灯光退出入口核对；其他数值/跟随及未知风扇仍待，整体未通过。

03:22增量：GPU核心非零正式退出复位已确认，实际UI/独立目标及恢复、原权威正常Completed和完整后验零差异通过，原失败记录保留；见 ../verification/2026-10-20-gpu-ui-exit.md。下一显存非零退出；未知风扇/其他跟随等仍待，阶段整体未通过。

03:03增量：CPU部分读回入口已修，实际CO/AC往返、准确恢复、完整后验及CO方式显示保持已闭合；见 ../verification/2026-10-20-cpu-partial-live-edit.md。当前GPU非零偏移正式退出复位准备中，新host/GUI已启动、未写GPU；未知风扇及其他点仍待，整体未通过。

02:54增量：CPU实际入口CO/AC频率往返已通过，Completed/5步Verified、完整后验零差异/十配置一致、未决0。当前补单改频率后CO方式显示保持；仅该显示缺陷待收尾，数值点不重复。其他数值/全部跟随退出及FanEC未知仍待；见 ../verification/2026-10-20-cpu-partial-live-edit.md。

02:07增量：[CO单点与本机退出目标](../verification/2026-10-20-live-co-roundtrip-and-exit-default.md)实机设定值/准确恢复通过，临时−30绑定及GUI退出确证，最终CO−50/文件原缺省、十配置及完整后验一致。LIFE4-02流程已验但不常驻激活；LIFE4-04 CO点已验，LIFE4-05/06增加CO非零目标/恢复证明。当前CPU UI独立编辑被未知SPL误拦，是阶段4入口阻断，先修后继续；其他点与FanEC未知不因此通过。

状态：2026-10-20集中生命周期进行中，阶段5已确认软件缺陷先收尾。正式host/客户端、托盘保持、完整退出/重开交接及七页导航已实际执行，[4方法/实际两轮/独立鲜读](../verification/2026-10-20-live-start-exit-handoff.md)。仅未调参分支通过；CO−30本机绑定、数值实际调节/恢复及未知风扇未通过。用户已关闭第三方控制台并授权AI可靠验收，覆盖下方历史“用户操作”安排；每点立即准确恢复，禁止项不变。

当前产物XisuraLifecycle-20261020/build.json。第一轮正式host停止误将原强冷当归属，留下唯一ReleaseFan未决；已修门槛，并以原证据和新鲜零差异读回通过公开NoMutation单条纠正；原失败文件保留，不换日志/epoch。第二轮同原目录归档旧Completed并建立新会话、退出/stop后未决0，全部进程已正常退出。下一步LIFE4-02/04；风扇EC未知不阻断可可靠恢复的非风扇项。下方旧快照/“当前”按历史日期理解。

候选：正常停止入口新4＋原入口安全6共10方法通过，当前产物绑定CpuProtocolAudit/candidate-stop-build.json，只读预检通过；[范围](../verification/2026-10-19-candidate-normal-stop.md)。存储发布原10方法及此前产物保留历史证据。用户继续使用现有控制台，不启动争用硬件的后台；完整实机生命周期仍待。

| ID | 动作与必要证据 | 当前状态 |
|---|---|---|
| LIFE4-01 | 新鲜只读捕获身份/设备键、模式、逐核CO、CPU/Windows每方案AC/DC、GPU核心/显存/完整VF、风扇EC/固件、灯光及全部跟随配置；未知保留未知。原配置/日志留原位。 | 部分完成：10组当前控制相对原 capture 一致，65 W/`#FF7F00` 已独立恢复读回；仍缺Fan/OEM及全部跟随配置完整证据。 |
| LIFE4-02 | 准确设备键绑定本机退出CO −30，其他设备不使用此值；配置写入前核对现有文件，原配置可回退；GPU官方复位、风扇EC自动/原固件、其他CPU/Windows/灯光启动快照。 | 部分完成：本机当前epoch绑定−30正常TrayExit后，1.7569秒内立即独立正式恢复并复核八核−50；临时live配置回原不存在。10组控制stop前/后/最终相同，10配置+4AUTO SHA不变、revision44→44，17项边界3合法变化/14不变。Host退出、ExitCode未观测。CO后同候选只读重开40/40通过：新会话Completed/5Verified、正常TrayExit、Host exit 0、batch自然null、无重放/候选；该Host exit 0不回填CO ExitCode。Fan/OEM和其他恢复目标仍待；不升整项。 |
| LIFE4-03 | 正式候选启动/配置会话只读捕获，不下发历史草稿、默认、模式或跟随；记录源码、产物、会话/PID/设备键/时间。 | 完成：同候选启动、正常TrayExit、Completed/Verified、退出后重开及service/session/epoch绑定与在线解析准入均有报告；Custom槽Use不计入本项。 |
| LIFE4-04 | 按最新授权由AI或用户操作单个已可靠读取且可准确恢复的测试点，独立核对；检测完立即恢复该点试前原值，再独立确认。每点均记录试前/试验/恢复/无关参数；失败/取消立即恢复，不积累多个点。 | 部分完成：十个Balanced同值流程已观察；本轮Gaming:1/3、Custom2:1/3均独立会话Partial11/2、70/70、10份配置保持、TrayExit完成；H08c 10/18。native mode效果未确认；余8跨native槽/Turbo子档、Fan/OEM及完整恢复未验。第三单元Office偏好记忆改动在退出后才恢复原SHA，未通过单点即时恢复门。 |
| LIFE4-05 | 隐藏到托盘会话继续；恢复窗口不重放；最终完全退出停止全部跟随/自动化包括灯光，恢复约定目标，并独立核对。 | 部分完成：本机CO点真实TrayExit后独立恢复−50、cleanup Completed/GPU ready；HostExited=true但ExitCode未观测。CO后同候选只读重开40/40通过，batch自然null、无恢复重放；该重开Host exit 0不回填CO ExitCode（未观测）。仍缺CPU/Fan跟随、全部跟随停止和归属Fan实证。 |
| LIFE4-06 | 退出效果确认后，按授权恢复用户试前实际使用状态，再重开同一候选捕获新基线；核对没有原待办被新会话覆盖。 | 部分完成：Balanced四点与CO单点的已完成边界均冻结，CO临时配置恢复原不存在。CO后同候选只读重开已完成：40/40一致，17项边界3项合法会话变化/14项不变、revision44；新会话Completed/5Verified、正常TrayExit、Host exit 0、batch自然null、无重放/候选。CO ExitCode仍未观测。当前下一项：汇总余8跨native槽/Turbo子档副作用与准确恢复合同（含Fan/OEM）；待办保护及后续再次重开仍待。 |

不得自行切显示/MUX、睡眠/重启、游戏/跑分/轨迹、启动109服务；不主动制造真实硬件中断。异常退出/服务重启仅在隔离测试证明且实际操作有有效授权后安排。没有恢复证据不进下一个数值点。无授权或未知项标待验，不能直接判阶段4通过。

遗留跟踪：历史多父/自动化未决、未知OEM/PBO/原生CPU批模式混合仅保留拒绝，不算正向支持。它们仍属于原完整产品范围，阶段5按功能ID定位，必要时修复或由用户明确调整范围。Logo、Win键、颜色入口及其他未受改动影响的用户历史验收不重测；阶段4只验共享生命周期。最终总验收前不安装发布。

19:06：GPU VF127点中57非零，普通测试须精确恢复原VF，不能用出厂全零替代；默认TEMP曾指D:的本次误建启动目录已清理，后续固定显式C:路径。

2026-10-19 19:16：[管理员只读采集](../verification/2026-10-19-stage4-permission-and-device-state.md)补齐模式/逐核CO/PBO/灯光/固件。用户确认期间手动变更GPU/驱动，设备键改变，GPU当前未知；不合并前后快照、不激活旧键−30配置。风扇依赖仅审阅，不执行安装脚本。LIFE4-01/02仍未结案。






