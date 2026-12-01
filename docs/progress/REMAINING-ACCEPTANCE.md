# 剩余验收与执行顺序

2026-10-25模式退出缺陷实机闭合：真实ack及显式高级baseline鲜读修复后，用户主页办公→独立PM55W/80000/120000及3字段归属匹配→真托盘退出原sessiona9fb515b Completed17/17、HostExit0，最终13组准确回原。相同产物只读重开sessionae41c603无旧batch/待办重放，13组保持，再正常退出5/5、HostExit0，无候选运行。阶段4仍1/6，仅03整项完成；H08c仍10/18流程观察，本轮主按钮不算Office:1槽。下一回原计划Office:1单槽，无需重复本缺陷/灯光已过测试；性能写入由用户操作。详见[模式生命周期实机证据](../verification/2026-10-25-mode-ack-freshness-lifecycle.md)。

2026-10-25修正版实机仍退出失败：真实provider只回InterfaceAcknowledged而新增helper强制VerifiedPerformanceMode，导致仍未记录副作用；另发现1秒SMU缓存需显式鲜读。已优先将本次原session007738be-eed3-4d05-bfb8-0232f959790b准确恢复并真托盘重试收尾：Completed17/17、HostExit0，最终13组原值一致，无候选运行。该次首次退出不计通过；先闭合真实ack+缓存回归再启动候选，禁止按下方过期Active重复操作。阶段4仍1/6，H08c10/18流程观察。见[二次失败及恢复报告](../verification/2026-10-25-mode-entry-real-ack-failure.md)。

2026-10-25修正版已真实启动并检查主页：Service31636/GUI36948，新session007738be-eed3-4d05-bfb8-0232f959790b、epoch639285339634685776，Active；在线绑定及启动后13组原值比较通过。仅等待用户办公主按钮→托盘退出的本缺陷复验；无新性能写入测试。当前恢复权威是此Active会话，不得按下方旧Completed另启候选。阶段4仍1/6；详见[修正版候选记录](../verification/2026-10-25-mode-entry-fixed-candidate.md)。

2026-10-25模式退出失败已定位并收尾：主页游戏→办公后，原生PPT/TDC/EDC副作用未记录，被退出邻接检查误判Conflict。已按原会话严格核验并恢复Balanced/PPT120W/TDC108000/EDC160001/CO八核−50/橙色亮度3；真实托盘重试后原session Completed、17/17、HostExit0，退出后13组独立对照通过；首次正常退出仍失败。修正版已记录模式入场稳定副作用，独立回归10/10；当前先完成修正版同路径实机复验，再Office:1。阶段4仍1/6，H08c仍10/18流程观察；本轮未操作预设槽。详见[退出冲突修复报告](../verification/2026-10-25-mode-entry-exit-conflict.md)。本条覆盖下方旧接续位置；不安装发布。

2026-10-25用户已明确选择成熟项目固件接管标准：取消隐藏固件状态逐字节恢复门，保留已知CPU/Windows数值及GPU/灯光既定恢复、立即恢复和独立后验。此前同一隐藏逆合同阻断已被新决定解除；目标工具此前blocked为历史状态，完整目标继续执行。阶段4仍 **1/6**，仅03完成，01/02/04/05/06部分完成；H08c仍10/18流程观察，余8槽未验。三路已确认普通native链现有代码可复用，不接通无关OEM写stub、不重复构建。新增两固定源码与无写入鲜读：Balanced/PPT120W/八核CO−50/橙色亮度3；17恢复文件保持。下一先Office:1单槽及准确立即恢复，再其余7槽；风扇实际通道失败和OEM编辑保持主模式仍独立处理。见[用户确认方案](designs/2026-10-25-firmware-takeover-recovery.md)和[执行计划](../superpowers/plans/2026-10-25-mature-firmware-takeover.md)。本条覆盖下方旧阻断要求；不安装发布。

2026-10-25最新：阶段4 **1/6**，仅LIFE4-03完成。sensor正常stop清理已修并通过10/10及正式候选生命周期，不再列正常deferred待修；真实暂停/撤权保护保留，重复shutdown安全延迟的限制已记录。下一native完整隐藏写集合、Fan保存/生效态、STSM逆入口、CMEN/FNQS原配置恢复及余8跨native槽；实体效果/最终用户验收继续待。最新边界`XisuraSensorShutdown-20261025/readonly-current-baseline/latest-gui-admission/completed-boundary.json`，旧EOF边界转历史。见[报告](../verification/2026-10-25-sensor-normal-shutdown.md)，覆盖下方旧接续；不重复旧点、不安装发布。

2026-10-25最新接续：阶段4 **1/6**，仅LIFE4-03完成。EOF误报已修并经过10/10与正式候选生命周期；不再把正常断线InvalidFrame列待修。下一是正常stop的sensor终止清理合同，仍1条deferred警告；不能绕过暂停/未知驱动保护。native/Fan/OEM准确捕获与恢复、余8跨native槽、实体效果/最终用户验收继续待；不重复已过硬件点。最新权威边界`XisuraFrameEof-20261025/readonly-current-baseline/latest-gui-admission/completed-boundary.json`，旧边界转历史。见[报告](../verification/2026-10-25-ipc-normal-disconnect.md)，覆盖下方旧接续；不安装发布。

2026-10-25最新候选集成：目标active；阶段4仍1/6，仅LIFE4-03完成。回滚归属修复已进入新正式候选，Service/GUI构建均0警告0错误；真实无参数启动、两次独立只读IPC及正常TrayExit通过，session a843e899-7375-4e95-a370-b24abe84588e，Host exit0、候选/pipe0。39/39后续控制检查含明确Balanced索引保持；17边界14保持/3合法推进，AUTO44不变。首次前检发现PPT120W异于旧65W，未启动候选即拒绝；保留当前鲜读120W完成只读检查，未回写旧65W，原因未归属。新权威边界为XisuraNativeRollbackIntegration-20261025/readonly-current-baseline/latest-gui-admission/completed-boundary.json，旧QuickReverse边界转历史。保留4条invalidFrame、传感器延迟关闭、PowerShell时间哨兵/空对象序列化限制。下一先隔离确认正常帧边界EOF误报，不吞截断/坏帧；native/Fan/OEM准确逆操作及余8跨native槽仍待。见[集成实窗报告](../verification/2026-10-25-native-rollback-integrated-gui.md)。

2026-10-25最新软件增量：目标active；阶段4仍1/6，仅LIFE4-03完成。原生模式即时失败回滚的Windows归属缺陷已复现并修复：native/getter快照仅核对，已知显式写恢复紧邻前值，重复部分写先拒绝未知漂移；native-only及外部方案/索引变化不覆盖，失败保留待办。10关键方法通过，Sol独立复核无阻断；无实机写入/GUI启动/安装发布。6文件源码已变，旧正式候选未替换，历史实机证据仅对应旧候选。下一在集成门重建受影响产物及零写启动/只读重连，native/Fan/OEM准确逆操作缺口仍待；不重做已过硬件点。见[失败回滚归属修复](../verification/2026-10-25-native-windows-rollback-ownership.md)。本条覆盖下方较早blocked/源码未变状态。

2026-10-25最新状态：目标active，阶段4仍1/6，仅LIFE4-03完成。用户确认D:/下载/R7_MRID6_23_V35.exe为实际刷写包；当前EXE与10/24已分析包同SHA，内层归档/BIOS/EC样本链已独立核验。此前遗漏原包报告而要求补包的判断已纠正，撤销待用户提供同一文件条件。OS报告V35/EC0.35，不外推运行镜像一致；仍缺native/Fan/OEM准确恢复合同。本轮补来源关联与纠错，不新增硬件通过、不重做同样本静态窗口/已过测试。见[用户确认V35包](../verification/2026-10-25-user-confirmed-v35-package.md)。

2026-10-25最新状态：目标工具已返回 **blocked**；阶段4仍 **1/6**，仅LIFE4-03完成。相同native/Fan/OEM准确读取与恢复合同缺口连续3个无进展目标轮；4相关源码未变，候选进程0，70ID范围未缩减。其余独立点已过、属实物/最终验收或禁测，无可等待的live任务。本条覆盖下方历史active/进行中快照。恢复条件：新增适用的协议/准确逆操作依据、可独立实施的具体软件缺陷，或允许剩余验收推进的外部条件变化。不重复构建/已过测试，不安装发布。详见[当前执行位置](CURRENT-TASK.md)及`XisuraUpstreamDelta-20261025/root/no-progress-audit-3.json`。

当前接续（唯一有效）：当前阶段4 active，1/6（仅LIFE4-03完成）；H08c为10/18流程观察。HOME-06/07反向GUI现已通过：4次操作含前置0→1及真实反向1→0立即恢复，Fn恢复89ms、确认后0.489秒启动；触控板恢复82ms、确认后0.450秒启动，无独立写兜底，另一byte保持0，已核实际恢复截图。正式session Completed/5Verified/GPU ready、Host exit0，候选/pipe0。8帧7组controls保持；WindowsSchemes为空、OEM为null，均未采集，不能证明该域保持。见[范围纠正](../verification/2026-10-25-snapshot-evidence-scope-correction.md)。GPU可编程项与标量保持；跨帧409项基频差异−30…+30，不称全快照零差。17边界14不变/3合法变化，AUTO revision44。 最新权威边界：`C:\Users\Administrator\AppData\Local\Temp\XisuraQuickReverseGui-20261025\latest-gui-admission\completed-boundary.json`；post-CO边界现为历史。HOME-06/07仍待实体效果与最终用户验收。 HOME-06/07余实体效果及最终用户验收。跨native写入支线先核恢复合同；研究不计硬件通过。CO、四槽、重开不重复。见[反向GUI报告](../verification/2026-10-25-quick-reverse-gui.md)。

汇报口径：仅当前阶段“已完成数量/本阶段全部任务数量”。阶段4沿用LIFE4-01～06，当前1/6；仅LIFE4-03完成，部分完成不计整项完成，随后列本阶段已完成、未完成及当前项。不混入其他阶段；旧70功能和混合21步骤均不作分母。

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

唯一逐项状态：[CURRENT-ACCEPTANCE.csv](CURRENT-ACCEPTANCE.csv)，70个原ID/功能名称完整保留。字段分别记录已证范围、真剩余、下一动作、门槛和证据路径；没有用单一“通过率”混淆软件/实机/实物/最终候选。

| 顺序 | 当前任务 | 门槛 |
|---|---|---|
| 1 | CPU-07现存Windows方案只读准入 | 先列现存方案/fresh活动方案与关联索引、核无native mode写及准确恢复合同；不创建/切换 |
| 2 | 其余可靠可恢复的GUI/实际生命周期缺口 | 仅补清单缺口；fresh原值→小步→finally立即精确恢复→独立确认 |
| 3 | SPL/OEM、Fan映射及相关AUTO实际调度 | 缺协议/逆操作时先补可靠事实；不猜写，不重复已失败同一路径 |
| 4 | 键盘跨模式/事件后全部跟随停止及其他实物项 | 软件不能独立证明的留最终用户；已认可单点不重复 |
| 5 | 冻结候选、必要跨页回归、用户总验收 | 不把历史/只读/fake升级为当前实际效果 |
| 6 | 安装发布 | 全部达标且用户明确总验收后执行 |

Gate含义：software软件缺口；live真实生命周期；protocol协议/准确逆操作；physical独立实物；window实际窗口；prohibited禁测边界（不转普通必测）；final最终候选/用户总验收。多个Gate可并存，不表示项目全未做。

已闭合点见清单ProvenScope；CO全核/本机−30退出、选择器快输入、AC/DC/Boost/停泊、GPU/VF/灯光小步与恢复、SET-01主动开关不再重复排队。详见[归并报告](../verification/2026-10-23-acceptance-reconciliation.md)。

目标active，唯一阶段4/7；全部功能及用户总验收仍未通过，不安装发布。最新用户授权和EXECUTION-RULES优先；下方历史不能覆盖本节或当前清单。

## 历史队列（仅溯源，旧下一/旧阻断不再生效）

# 剩余验收队列

2026-10-21 23:12增量：[GPU实时绑定](../verification/2026-10-21-gpu-bound-target-unit.md)已确认当前模式memory-only目标及独立准确恢复，不再排队重复。父观察脚本失败及基础频率差异保留；键盘／跨模式、全调度退出、CPU可信配置／Fan映射及最终用户实物仍待，唯一阶段4未通过。

2026-10-20 18:46：第三轮同一阻断审计完成，满足blocked登记条件，完整目标未完成。45相关源码＋8产物＋14真实配置＋原三日志70哈希仍匹配；候选/构建/测试进程及管道0，三路Luna全部已结束，无可等待的live任务。候选提权后台/实窗集成原自动审批拒绝未解决，未执行不绕过；本轮无新增确证、可独立实施的软件任务，不再重复构建/审计。OEM/FanEC/电压与历史恢复依据、PBO当前UI/owner/退出原值及最终物理项仍保留。恢复执行条件：允许启动候选后台的执行条件改变，或出现可独立推进的具体缺陷/可靠协议证据；实机恢复前仍须新鲜基线和逐点立即准确恢复。保持完整70ID，不安装发布。证据XisuraLegacyAdmission-20261020/blocking-audit-3.json（E-1257）。

2026-10-20 18:43：三路Luna剩余软件/官方来源/冻结门槛复核完成，root补AMD手册检索及历史journal结构核对。现无已确证、可安全独立实施的软件缺陷；STAGE5-SOFTWARE已移除过期尺寸/导出/逐核待办。剩余是真实候选Service集成、当前PBO UI/owner/退出原值、未证明触发/交互和物理项，以及OEM/FanEC/电压与历史恢复依据；完整70ID保留，禁测不转待测。公开通用下载页/AMD用户手册不能替代同机协议；没有据搜索空缺宣称资料不存在。原14配置及三日志本轮鲜核不变，无候选/pipe、109停禁用，无构建/硬件写。提权集成自动审批blocked by policy仍未执行，未重试绕过；不以继续造组件测试代替该门槛，阶段4及完整产品未通过、不安装发布。

2026-10-20 18:30：遗留自动化Recovery入场缺口已修：新会话捕获/managed手动写入前拒绝，晚到prepare保留原override与原案；原生产红→最终6/6、0跳过（中间两次fixture/旧预期失败保留）。当前XisuraLegacyAdmission-20261020/gui-smoke/build.json（8产物，仅Service/Service.Tests DLL变化）、sources.csv（45源码）、after-boundary.json；14配置/原三日志不变，原25c6会话Completed/5Verified/字段未决0，无候选/pipe，109停禁用。未实机写；新Service提权后台及实窗集成被自动审批blocked by policy拒绝，整条命令未执行、未绕过，不能沿用17:36离线Fan窗冒充本轮集成。见2026-10-20-legacy-adaptive-admission.md。旧producer缺设备/会话/boot/电源归属，不猜恢复；PBO已有协议/历史往返，不再笼统归为未知OEM。下一调用边界复核、当前候选集成及集中物理待验；唯一阶段4未通过，不安装发布。

2026-10-20 14:17 增量：真实Adaptive正常/未决producer归属和已知模式/CO/Windows单父批恢复、篡改保留原案及两个freeze门槛4方法已过；仅测试DLL更新，其余七产物一致。第1行工作已有相应范围证据，未知协议、多父与独立自动快照语义继续保留。当前XisuraKnownPriorRecovery-20261020/build.json（8产物）/sources.csv（31相关源码）；下一核对灯光Follow启用的实际入口是否会改整机模式，确认只灯光后才允许单点退出验收。见 ../verification/2026-10-20-prior-real-producer-recovery.md。

2026-10-20 13:34快照；唯一阶段4进行中。完整范围沿CURRENT-GOAL/70ID页面账本，不因本队列缩小。禁止安装发布。

| 顺序 | 工作与边界 | 完成条件 |
|---|---|---|
| 1 / 已知单父与连续成功后末次未决已过 | 真实automatic归属、已知NativeMode＋CPU/Windows批及多次成功后末次中断均有公开入口恢复证据；当前producer拒绝叠加第二未决 | 准确恢复初始值；owner/target异常及后续请求拒绝、不写、不丢原案。历史多未决另留 |
| 2 / 灯光当前模式退出已过，余事件待 | 剩余跟随完整退出门槛复核；复用已过GPU槽位/AUTO计时/freeze与实机单点，不重跑数值。主页子档/自定义槽等只在原值和副作用可可靠恢复时实际验 | 明确代码/隔离/实机各范围，不以静态阅读结案 |
| 3 / 必要四页已过，设置观察有缺口 | 最新候选必要跨页/设置回归，核对产物、原权威和精确配置；复用有效七页与局部实窗，受影响入口才重验 | 一份冻结候选及完整证据清单，错误/未知保留 |
| 4 / 最后用户实物 | Fn/触控板等真实输入、原生键盘模式跟随与动画的最终候选效果；网络开关不得为自动验收打断连接。灯光颜色/Logo等历史认可项目不重复 | 用户确认无法由软件独立证明的效果；有未知副作用的模式切换先列出恢复边界 |
| 5 / 协议或范围决定 | CPU-01..03、09..17中SPL/OEM副作用及可信独立恢复；CPU-20已有PBO协议/历史往返，当前UI/退出范围单列；FanEC当前未知；GPU无电压协议/设备缺失分支；历史多父/独立自动快照无可靠归属 | 厂商资料/可靠同机能力或用户明确产品范围决定。不能靠人工确认读数填补未知协议 |
| 6 / 保持禁测 | 游戏、跑分、性能轨迹、显示/MUX切换、睡眠、自行重启、109旧服务 | 不执行，不标通过；禁止项不转成用户必须执行的普通验收 |
| 7 / 总验收后 | 用户明确全部达标后，才安装、发布 | 未取得明确总验收则继续保留候选 |

已闭合，不再循环：CPU CO统一/单核、AC/DC频率、Boost及双侧停泊的实际小步/立即准确恢复；GPU核心/显存/VF非零退出复位及VF手动默认；灯光亮度、Gradient退出、Static继承1.5退出范围；Gradient外部字段/预览保护10方法及实际正常退出；CPU选择器实际离线红绿；AUTO前台grace/退出freeze3项、GPU槽位等客户端3项；SET-04保存失败反馈与SET-02同DPI保存重开/准确恢复。

历史13:34边界（已被页首18:30更新覆盖）：原会话14fef0d8-6046-4304-9868-66a2b2f8eb6b及其十配置仅适用当时，不是当前原案。

历史窗口尺寸候选：XisuraWindowSizeReopen-20261020及24源码清单用于该轮证据。当前8产物/45源码见页首XisuraLegacyAdmission清单；不能声称旧清单仍全量匹配。

