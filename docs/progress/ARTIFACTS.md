# 构建与附件登记

2026-10-25 sensor候选：`C:/Users/Administrator/AppData/Local/Temp/XisuraSensorShutdown-20261025`。Service构建0警告0错误，保留72文件/38,027,549字节；GUI复用NativeRollbackIntegration冻结目录，无重复构建/复制。1319输入较EOF候选仅8文件变化，967运行产物（72新Service+895原GUI），6本轮脚本/72外部依赖均核哈希。10/10及真实生命周期通过，1次sensor清理完成、0 warning/failure/invalidFrame/deferred；阶段4仍1/6。清理obj及7个测试/重复bin目录66,105,982字节；保留100证据文件清单SHA `CB05921D25755EE14C472A7A05813CB49CCBA8F0E47FB49E2CF931CE6E3FBFA9`。最新边界`readonly-current-baseline/latest-gui-admission/completed-boundary.json`，旧候选/边界原件保留。见[报告](../verification/2026-10-25-sensor-normal-shutdown.md)。

2026-10-25 IPC候选：`C:/Users/Administrator/AppData/Local/Temp/XisuraFrameEof-20261025`。Service构建0警告0错误，保留72文件/38,024,861字节；GUI复用NativeRollbackIntegration冻结目录，未重复构建/复制。1319输入较前候选仅3文件变化，967运行产物（72新Service+895原GUI）；6本轮脚本及72外部依赖均核哈希。10/10隔离测试与真实生命周期通过，0 invalidFrame/1 sensor deferred，阶段4仍1/6。清理obj及7个测试/重复bin目录66,062,106字节；保留94证据文件清单SHA `B7C6D824ABA92A38BD496D919A9D7EF02EF4BABFC7B5062BB1B345E7206DD8D9`。最新边界`readonly-current-baseline/latest-gui-admission/completed-boundary.json`；旧边界转历史，旧运行目录未删除。见[报告](../verification/2026-10-25-ipc-normal-disconnect.md)。

2026-10-25最新候选集成：目标active；阶段4仍1/6，仅LIFE4-03完成。回滚归属修复已进入新正式候选，Service/GUI构建均0警告0错误；真实无参数启动、两次独立只读IPC及正常TrayExit通过，session a843e899-7375-4e95-a370-b24abe84588e，Host exit0、候选/pipe0。39/39后续控制检查含明确Balanced索引保持；17边界14保持/3合法推进，AUTO44不变。首次前检发现PPT120W异于旧65W，未启动候选即拒绝；保留当前鲜读120W完成只读检查，未回写旧65W，原因未归属。新权威边界为XisuraNativeRollbackIntegration-20261025/readonly-current-baseline/latest-gui-admission/completed-boundary.json，旧QuickReverse边界转历史。保留4条invalidFrame、传感器延迟关闭、PowerShell时间哨兵/空对象序列化限制。下一先隔离确认正常帧边界EOF误报，不吞截断/坏帧；native/Fan/OEM准确逆操作及余8跨native槽仍待。见[集成实窗报告](../verification/2026-10-25-native-rollback-integrated-gui.md)。

2026-10-25最新软件增量：目标active；阶段4仍1/6，仅LIFE4-03完成。原生模式即时失败回滚的Windows归属缺陷已复现并修复：native/getter快照仅核对，已知显式写恢复紧邻前值，重复部分写先拒绝未知漂移；native-only及外部方案/索引变化不覆盖，失败保留待办。10关键方法通过，Sol独立复核无阻断；无实机写入/GUI启动/安装发布。6文件源码已变，旧正式候选未替换，历史实机证据仅对应旧候选。下一在集成门重建受影响产物及零写启动/只读重连，native/Fan/OEM准确逆操作缺口仍待；不重做已过硬件点。见[失败回滚归属修复](../verification/2026-10-25-native-windows-rollback-ownership.md)。本条覆盖下方较早blocked/源码未变状态。

2026-10-24：[CPU08-S4控件保存与跨进程重开](../verification/2026-10-24-curve-preset-gui-roundtrip.md)当前候选离线fixture通过；实际保存文件无CO命令，17原件/备份精确恢复，复用824输入/895GUI核SHA、无构建/新测试/硬件写。fixture遥测非实机读值；最终候选回归、主队列H08b3/c及总验收仍待，不安装发布。

2026-10-24：[CPU08-S0～S3预设BIOS意图](../verification/2026-10-24-curve-preset-bios-intent.md)已修复/最终10/10/普通离线实窗退出，824输入/895GUI核SHA、17原件保持、控制写0；S4控件保存重开仍待。旧候选不冒充本修复最新产物；本单元候选依赖保留供回退/在线准入。主队列H08b3/c未通过，不调参、不安装发布。

2026-10-24：[H08b0～2新鲜V35只读采集及生产捕获](../verification/2026-10-24-v35-partial-capture.md)：getter退出0，Windows部分值可读，mode未知/独立WMI查询0x80041003；生产allowPartial:true返回null、三slot2保留拒绝，17原件/备份与原基准保持。无host服务器/提权/session/控制命令、无构建或产品修改；下一b3合法mode/在线入口，c实机及H09最终仍待，不安装发布。

2026-10-24：[H08a在线联调前检](../verification/2026-10-24-home-online-admission.md)：原会话Completed/5Verified、未决/字段0、17原件/备份保持，基准盘仅schema1/V39；当前无候选/IPC、agent token非管理员。无硬件访问/构建/host启动或拒绝重试；H08b在线fresh V35基准与c实际应用仍待，H07最终4/4沿用，不安装发布。

2026-10-24：[混合Fan恢复后失确认](../verification/2026-10-24-compound-fan-confirmation.md)：H07a旧证据、b批次准入、c～e新混合窗口已核；最终4/4，产品代码未改。823输入/342测试产物、GUI895/host77复用核SHA，17原件/备份保持、实机写0、候选0。下一H08合法在线入口/只读原会话状态，逐槽/子档实机及H09最终仍待；不重试被拒host，不安装发布。

2026-10-24：[正式Turbo会话跨服务恢复](../verification/2026-10-24-turbo-session-restart.md)：仅新测试最终2/2，原scope退出恢复/失败续跑隔离已证；fake风扇检查点非provider写前WAL证据。阶段4小任务细分已记docs/progress/STAGE4-SUBTASKS.md；H07混合合同下一，H08在线/实机和H09最终仍待。822输入/342测试产物、GUI895/host77复用核SHA，17原件/备份保持、实机写0、候选0；不启动host、不绕过旧审批、不安装发布。

2026-10-24：[显式预设页确认](../verification/2026-10-24-preset-page-commit.md)：821输入/895GUI全SHA，最终5/5，17原件/备份保持、写0、候选0。候选/测试DLL及失败/快照证据保留，index追加账本；host未启动/未尝试同类清理。

2026-10-24：[A部分本机基准](../verification/2026-10-24-partial-scheduling-baseline.md)：820测试/823host输入、895GUI/77host产物独立核SHA；最终10/10，普通离线实窗与17文件保持。新单元index及source/document快照追加账本，历史前缀不改。host未启动、指定清理被审批拒绝，产物保留待联调。

下方带日期记录保留历史，不覆盖本增量。

2026-10-24：[基准异常处理与合同审查](../verification/2026-10-24-scheduling-baseline-invalid-file.md)：1行生产修复、1方法2DataRow、815输入/895GUI/77旧host；离线实窗及17文件保持。管理员host/清理被审批拒绝均未重试，联调及清理待。

2026-10-22：[6份新增协议仓库审计](../verification/2026-10-22-new-protocol-sources.md)登记E-2660..2689（1报告／1索引／28附件），SHA无差。18份固定文本逐Git blob核对；V38扩展读取仅候选，V39原值/恢复门槛未解。711输入不变，无硬件/构建/测试，auto关闭、候选0；清理2中间清单。

2026-10-22：[AUTO真实worker隔离生命周期](../verification/2026-10-22-auto-worker-lifecycle-unit.md)登记E-2635..2659（1报告／1索引／23附件），哈希零错。最终1/1、711输入零变；只2测试源／Service.Tests DLL变，生产未改，17原件不变，auto关闭／Recovery=null，候选0。保留首次fixture失败，GPU官方归零与原VF75000分开；IPC／实机及总验收未通过。

2026-10-22：E-2634登记[单条worker生命周期隔离方案](parallel/luna-max-stage4/auto-worker-lifecycle-test-proposal.md)，只读复核通过，未实现／执行；明确VF75000原值与官方退出归零的差别，测试不冒充IPC／实机。

2026-10-22：[AUTO当前会话审计](../verification/2026-10-22-automation-current-session-audit.md)登记E-2620..2633（1报告／1索引／12附件），哈希零错。9当前源码快照及磁盘revision37／Disabled／Recovery=null观察；纠正旧852E一概阻断，未启用实机auto、未调参、未运行新增测试。下一只补单条worker隔离链。

2026-10-22：[页级模式跟随](../verification/2026-10-22-page-mode-follow-unit.md)登记E-2546..2619（1报告／1索引／72附件）。最终10/10、710输入无变；CPU高级／Fan／GPU只读实窗及正式退出、104只读请求、17原件不变、候选0；744旧冻结行SHA无差。CPU／Fan硬件及完整目标未通过；清理3空日志，保留必要源码／产物／失败／恢复证据。

2026-10-22：[CPU／Fan跟随测试草稿](../verification/2026-10-22-cpu-fan-follow-test-draft.md)登记E-2539..2545（1报告／1索引／5附件），SHA零错。2方法仅源码及Sol静态复核，未编译／运行／RED；原709输入内容未变，新增测试后目标集合710。保留草稿源码副本、依赖／输入清单、状态与复核供后续RED；无构建或冗余生成物。缓存C:/Users/Administrator/AppData/Local/Temp/XisuraCpuFanDraftTests-20261022，游戏限制持续。

2026-10-22 00:02：[CPU／Fan外部模式producer审计](../verification/2026-10-21-cpu-fan-external-follow-audit.md)与[最小修复计划](../superpowers/plans/2026-10-21-cpu-fan-external-follow.md)登记E-2525..2538（1审计／1计划／1索引／11附件）。709输入／9产物／E-1802..2538共737冻结行SHA零错。8份定点源码快照及调用搜索保留用于后续实现复核；无生产改动、构建、程序／GUI／硬件操作。缓存C:/Users/Administrator/AppData/Local/Temp/XisuraCpuFanFollowAudit-20261021，仅必要证据无待清理生成物。用户游戏期间不启动测试或恢复实机。

2026-10-21 23:46：[SET-03真实托盘图标](../verification/2026-10-21-tray-visible-identity-unit.md)及来源去重清单已登记E-2415..2524（1报告／1来源清单／1索引／107附件），SHA零错。当前Gaming探索／经典／恢复已看图确认，原观察失败与基础频率差异保留；14配置准确恢复，无候选／后台。用户游戏期间仅离线登记，不安装发布。索引：C:\Users\Administrator\AppData\Local\Temp\XisuraTrayIdentity-20261021\attachment-index.csv。

2026-10-21 23:15：[GPU目标准入报告](../verification/2026-10-21-gpu-bound-target-admission.md)及[单元报告](../verification/2026-10-21-gpu-bound-target-unit.md)已登记E-2318..2414（2报告／1索引／94附件），97新行及516旧冻结行SHA零错。真实memory-only目标生效与独立准确恢复有证；父退出观察脚本失败、基础频率差异、回退与observer-debug证据保留；完整硬件跟随未验收。两份空stderr已清理，必要验收／回退附件保留。索引：C:\Users\Administrator\AppData\Local\Temp\XisuraGpuFollowBoundTarget-20261021\attachment-index.csv。

2026-10-21 22:32最新：[跟随启用等待守卫](../verification/2026-10-21-follow-enable-guard-unit.md)已收口，E-2237..2317（2报告／1设计／1索引／77附件）SHA零错。每页开关代次、同snapshot目标／连接／自动化持续守卫、Stop入口失效及GPU等待抑制已修；有效真实模式变化等待结束后仍经两freshpoll跟随，unknown／expired／重连重建基线不重放。最终只认ui-verified：10/10，709输入零漂移；普通GPU实窗／正式退出，148请求均只读，17原件及435旧注册附件不变，候选0。两空stderr精确清理；必要源码／RED／回退证据留存。主对话实现／验证、Sol安全窄审、Luna准备脚本及自动化页记录；本轮未实机调参、未安装发布。

当前下一：本单元软件与只读集成已闭合，不再重复上述回归／窗口。下一实际memory点必须先读真实GetDeviceState／实时resolver，绑定真正key／slot／revision和完整Settings，再鲜核前值及立即精确恢复路径；旧磁盘journal逻辑身份禁止作实时目标。此前实际单点目标失败仍保留，未被本轮软件通过覆盖。CPU／Fan未知协议及完整跟随／70ID／用户总验收仍待，唯一阶段4 active。以下为历史。

2026-10-21 21:44最新：[实际GPU单点与恢复](../verification/2026-10-21-gpu-follow-single-point-unit.md)已登记E-2117..2236（3报告／1索引／116附件），SHA零错。计划memory−1MHz目标失败：root把旧journal Office误作新session实时目标，实际一次ModeFollow应用Gaming2保存基准的57点VF＋75MHz；不是已证producer重复触发。follow仍开时正式Exit，独立GPU全值及Active新鲜基线全部恢复、5步Verified／gpuReady／同会话Completed，14配置原SHA恢复，候选0。18:23旧基线与21:30写前CPU／GPU基础频率已不同，原失败比较保留；未回写旧CPU值。708输入及315旧注册附件未变，没有新构建、安装或发布。完整阶段4／70ID未过。

直接下一：先离线补旧journal≠实时目标的准入回归，并补跟随启用跨await目标／连接／开关代次守卫；本次目标选择错误与该静态竞态分开归因。未闭合前停止继续数值测试；不重复已证GPU恢复／旧只读窗口。按用户最新决定由root酌情选Sol／Luna：Luna文档与重复流程，Sol核心和恢复复核；不为并发数制造任务。

本轮已登记E-2057..2116：5报告／1设计／1索引／53附件，SHA零错；索引在C:/Users/Administrator/AppData/Local/Temp/XisuraGpuFollowLive-20261021/attachment-index.csv。最终10/10与普通GPU实窗／193只读请求／正式退出有证；708输入、17原件、255旧注册证据零变，仅2产物变化，保留必要失败／源码／回退证据；清理本次生成的空stderr。三路6.1 Sol任务均已交付，无待等后台代理；完整阶段4／70ID／用户总验收仍未完成，不安装发布。

2026-10-21 17:30：ModeFollow单元E-1961..2056（4报告／1设计／1索引／90附件）核SHA零错；`XisuraModeFollowGuard-20261021/attachment-index.csv`。最终8方法、普通GPU实窗／正式退出及705输入／9产物／17原件新鲜记录留存，旧159注册行不改。相对前单元7源／测试、7产物变化，ReadOnlyHost按新依赖重建0警告错误。另两研究缓存保留必要来源／INF／审计；错版V33六文件清理89914981字节，空host stderr清理。当前候选供后续集成复用，未安装发布。

2026-10-21 17:01：三路6.1 Sol增量E-1914..1960已登记，4报告／1索引／42附件；索引在`XisuraParallelProtocolNext-20261021/attachment-index.csv`。29新固定来源SHA及705输入／17原件／上一单元112注册行零变，候选0；没有新生产修改／构建／硬件。CPU/Fan清理临时7文件94295字节；保留固定来源与审计以避免重复研究。已注册四缓存不再改写。

2026-10-21：当前只读客户端单元E-1802..1913（7报告／1索引／104附件）已核SHA零错。`XisuraCurrentReadonlyClient-20261021`保存host依赖构建、首轮预览边界、固定来源／EC身份；`XisuraReadonlyCpuFix-20261021`保存CPU修复RED2／GREEN4、普通窗口／正式退出、705输入／9产物及17原件核验，内含稳定附件索引。相对前单元仅GUI／GUI.Tests DLL变；当前候选继续用于集成，旧注册内容不改。清理空stderr／无效截屏3文件234987字节；必要源码前态、失败／回退与协议证据保留。构建／只读显示不等于完整实机通过。

2026-10-20 18:30：遗留自动化Recovery入场缺口已修：新会话捕获/managed手动写入前拒绝，晚到prepare保留原override与原案；原生产红→最终6/6、0跳过（中间两次fixture/旧预期失败保留）。当前XisuraLegacyAdmission-20261020/gui-smoke/build.json（8产物，仅Service/Service.Tests DLL变化）、sources.csv（45源码）、after-boundary.json；14配置/原三日志不变，原25c6会话Completed/5Verified/字段未决0，无候选/pipe，109停禁用。未实机写；新Service提权后台及实窗集成被自动审批blocked by policy拒绝，整条命令未执行、未绕过，不能沿用17:36离线Fan窗冒充本轮集成。见2026-10-20-legacy-adaptive-admission.md。旧producer缺设备/会话/boot/电源归属，不猜恢复；PBO已有协议/历史往返，不再笼统归为未知OEM。下一调用边界复核、当前候选集成及集中物理待验；唯一阶段4未通过，不安装发布。

2026-10-20 15:02：灯光“随模式应用”实际开→正式全退出通过：仅灯光归属、独立亮度2→原橙色3、退出后同host再观察3.2秒；session0b451f14-b520-4ada-b260-6a1cf1452b84 Completed/5Verified/字段未决0。正常host停止、全量独立后验零差异；十份AppData＋自动化主文件/三轮换备份共14配置准确恢复。8产物复用、38相关源码，XisuraLightingFollowExit-20261020/build.json、sources.csv、checkpoint.json。见 ../verification/2026-10-20-lighting-follow-full-exit.md。历史852E自动化原件未找到，单列证据缺口，不猜恢复。下一继续独立自动快照语义/剩余AI安全GUI收口；物理键盘效果、未知协议和禁测保留，唯一阶段4整体未通过，不安装发布。

2026-10-20 04:34：Boost及AC/DC停泊实际UI三点往返一次通过，逐点立即恢复及最终全量零差异/十配置一致。XisuraCpuWindowsLive-20261020/记录当前8产物复用、10源码绑定、三个before/target/restored/result与正常退出/原权威连续证据，无新构建；必要产物/回退文件保留，当前进程均停止。

2026-10-20 04:29：CPU DC单侧实际UI/立即准确恢复/独立全量后验通过，当前8产物沿用灯光确认，无新构建。XisuraCpuDcLive-20261020/confirmation-ready/为通过轮，前三轮观察失败/零差异后验保留；源码绑定仍沿用10份。必要候选/失败及回退证据继续保留。

2026-10-20 04:18：GPU VF两点及灯光亮度退出已闭合；灯光修复后服务测试构建，最终8方法通过、实际窗口/完整后验零差异。当前8产物 XisuraLightingExit-20261020/confirmation/build.json，10源码 sources.csv。保留本单元原退出失败/紧急准确恢复、最终通过、十配置备份和回退证据；当前产物继续用于后续验收，不新增打包，不删除继承生成目录。parallel/luna-max-stage5 新增GPU fake-pipe、AUTO前台消失计时提案及风扇拒绝审查；提案未应用/未运行，不计通过，AUTO patch检查失败待集成。

2026-10-20 03:26：GPU核心及显存各单点实际UI/非零正常退出/独立准确恢复完成，当前产物复用CPU build-current.json，无新构建；报告 ../verification/2026-10-20-gpu-ui-exit.md、../verification/2026-10-20-gpu-memory-ui-exit.md。XisuraGpuUiExit-20261020/保留两次失败及最终确认；XisuraGpuMemoryUiExit-20261020/一次通过。全量后验/十配置一致、原权威不迁移；现全部候选/host已退出。当前运行产物及验收/回退资料仍需后续复用；继承x64旧生成目录不凭名称删除。

2026-10-20 03:03：CPU部分读回入口客户端/测试已重建，最终9方法通过、实际CO/AC往返准确恢复、完整后验零差异，追加方式保持实窗无写检查通过；报告 ../verification/2026-10-20-cpu-partial-live-edit.md。XisuraCpuPartialLive-20261020/build.json为数值点产物，build-current.json/sources-current.csv为显示修复后当前8产物/源码；XisuraGpuUiExit-20261020/承接同原权威的最新候选与模式保持证据、继续GPU退出点。必要运行产物/原失败/回退配置保留。

2026-10-20 02:07最新：XisuraCoLifecycle-20261020/ 两个CO实机点、实际GUI退出−30及准确−50恢复通过，[报告](../verification/2026-10-20-live-co-roundtrip-and-exit-default.md)。8产物沿用Lifecycle，无新构建；独立后验零差异、十配置恢复、临时默认文件撤销，原恢复目录连续。保留本轮脚本/进程/目标与恢复getter/原文件变化及恢复证据；当前下一步CPU部分读回UI阻断，不重跑CO两点。

2026-10-20 01:31最新：XisuraLifecycle-20261020/build.json；生命周期4方法、正式两轮host/client/托盘/退出重开、七页与独立后验已执行，[范围及首轮停止缺陷/单条NoMutation纠正](../verification/2026-10-20-live-start-exit-handoff.md)。原故障/原基线/原退出日志保留，恢复权威仍同目录。当前8产物含复用客户端，CO−30/数值/风扇等仍待；必要候选与附件保留用于后续验收，所有进程已退出。

2026-10-20最新：XisuraCpuRanges-20261020/build.json，温度/电流契约9方法及实际离线CPU窗口/正常托盘退出通过；服务/客户端必要同步构建，前后输入稳定，8产物/只读预检、十配置/原日志一致。[范围及保留项](../verification/2026-10-20-stage5-cpu-ranges.md)。保留必要测试/窗口/边界快照，不清理未知继承产物。

2026-10-20当前：C:/Users/Administrator/AppData/Local/Temp/XisuraSet04-20261020/build.json，SET-04实际离线UI红/绿/成功后精确恢复、4方法及8产物只读预检通过；源码快照后采集，Service复用。[范围](../verification/2026-10-20-set04-save-feedback.md)。准确preferences.before备份保留为回退证据，其余临时锁已释放、无新日志进程遗留，禁止清理未知继承文件。

2026-10-19当前：CpuProtocolAudit/stage5-automation-intent-build.json，8产物及当前7方法、指纹稳定、只读预检通过；客户端/CO上一10方法与离线窗口证据复用。[报告](../verification/2026-10-19-stage5-automation-intent.md)。新鲜只读基线after-console-closed未改变机器；原数值与新目标分离。下方“当前”按原日期理解，不覆盖本条。

索引：[evidence.csv](evidence.csv)，UTF-8 CSV，可按页面、阶段、类别过滤。每份附件单独记录路径、大小、SHA256、修改时间、关联报告、证据用途和限制。原文件留原位；缺失不会被静默当已通过。

## 当前可复用范围

| 对象 | 已到步骤 | 复用条件 / 下一步 |
|---|---|---|
| 10月19联合Service/Tests及依赖 | 独立复核Luna A/B＋真实IPC/worker，10方法通过 | stage3-joint-build.json绑定848源码/6产物；4 Service/依赖当次构建、2客户端产物沿用未变输入，非重新GUI构建；[范围](../verification/2026-10-19-stage3-joint-review.md) |
| 10月19客户端等待恢复 | 10月17构建/7方法＋10月19实际窗口 | managed-pending-final-app-inputs.csv绑定886客户端输入，未变；[范围](../verification/2026-10-19-managed-pending-start.md)。host现有Service依赖仅用于拒写视觉探针，不称联合构建；窗口证据保留 |
| 23:13 Service/ControlCenter及两组Tests、Contracts/Hardware | 生产客户端→真实同端点管道重启→worker恢复→新会话退出，7服务＋3客户端方法通过 | CpuProtocolAudit/pipe-handoff-build.json绑定6 DLL与同一845源码，两批构建前后输入相同；[范围](../verification/2026-10-17-pipe-client-handoff.md)。完整客户端已构建/测试、未启动窗口；供联合集成保留 |
| 23:01 Service/Tests及Contracts/Hardware依赖 | worker原范围恢复/新租约/后台循环4新＋6旧10方法通过 | CpuProtocolAudit/worker-handoff-build.json绑定4 DLL及843源码，构建前后输入相同；[范围](../verification/2026-10-17-worker-session-handoff.md)。当前Service/Tests替换22:53输出；ControlCenter未构建/运行 |
| 22:53 Service/Tests及Contracts/Hardware依赖 | 手动/复合灯光中断4新＋6旧10方法通过 | CpuProtocolAudit/pending-lighting-build.json绑定4 DLL及842源码；[范围](../verification/2026-10-17-pending-lighting-recovery.md)。当前Service/Tests替换22:30；ControlCenter未构建/运行 |
| 22:30 Service/Tests及Contracts/Hardware依赖 | 复合GPU/风扇及前置CPU/模式，10方法通过 | `CpuProtocolAudit/compound-gpu-fan-build.json`绑定4 DLL及840源码；[范围](../verification/2026-10-17-compound-gpu-fan-recovery.md)。Service/Tests当前输出替换22:17；ControlCenter未构建/运行 |
| 22:17 Contracts/Service/Tests及Hardware依赖 | 复合CPU/同父已确认模式及同服务End，10方法通过 | `CpuProtocolAudit/compound-cpu-build.json`绑定4 DLL及838源码；[范围](../verification/2026-10-17-compound-cpu-recovery.md)。Contracts变更已依赖重建；ControlCenter未构建/运行，不能沿用旧客户端输出做最终集成 |
| 21:57 Service/Service.Tests及Hardware依赖 | Windows确认归档中断接续10方法通过 | `CpuProtocolAudit/windows-rollback-restart-build.json`绑定3产物和836源码；[范围](../verification/2026-10-17-windows-rollback-restart.md)。当前Service/Tests输出已替换21:03版本；ControlCenter未构建/运行 |
| 21:03 Service/Service.Tests及Hardware依赖 | Windows RolledBack正常返回确认/旧归属衔接10方法通过 | `CpuProtocolAudit/windows-rollback-ownership-build.json`绑定3产物；[范围](../verification/2026-10-17-windows-rollback-ownership.md)。Service Hardware副本含20:50修复；ControlCenter未构建/运行 |
| 20:50 Hardware/Hardware.Tests输出 | 原生Windows-only跨方案回滚10方法通过 | `CpuProtocolAudit/windows-scheme-rollback-build.json`绑定2产物；[范围](../verification/2026-10-17-windows-scheme-rollback.md)。Service副本尚未重建，不能与最新Hardware混称同一候选 |
| 20:38 Contracts/Service/Service.Tests输出及当时Hardware身份 | 跨方案CPU未决原10方法通过，原日志绑定及部分恢复续接 | `CpuProtocolAudit/cpu-scheme-pending-build.json`保留4产物原身份；其中Hardware源输出已被20:50覆盖，Service副本仍20:38。ControlCenter未构建/运行；[范围](../verification/2026-10-17-cpu-scheme-pending.md) |
| 第2阶段真实只读候选 | 七页/托盘/同客户端重连、两项展示修复通过 | 历史客户端SHA256 `BD95D5AC97AF0D339B2310ED31F4C175043AAC43EBD4E77BF00DCF9D8E7EA2DB`，身份见阶段2 `final-processes.json`。只证明当时源码与只读流程，不覆盖当前后台更改或实机恢复 |
| 20:25 Hardware/Hardware.Tests Debug输出 | 单侧频率保留另一侧，原10方法通过 | `CpuProtocolAudit/single-axis-frequency-build.json`保留2产物原身份；[范围](../verification/2026-10-17-single-axis-frequency.md)。后续Service依赖构建可能覆盖Hardware，具体以当前哈希核对，不混称完整候选 |
| 20:19 Contracts/Service/Service.Tests输出 | 同方案CPU批中间态原9服务＋1底层fake证据 | `CpuProtocolAudit/cpu-batch-build.json`保留原5产物哈希；Hardware/Hardware.Tests当前文件已被20:25构建替换。集成前按底层依赖变化重建相应目标 |
| 原实机GPU恢复日志 | 原恢复归属证据，须原位保留 | 不得用新空日志替换；阶段3通过后仍需边界哈希核对 |
| 七页截图/UIA、IPC审计 | 原时点实窗证据 | 同界面源码及对应行为未受影响可复用；新GUI修改必须重新开窗，仅补受影响页 |
| 历史verification报告 | 全部登记为历史证据 | 索引“存在/已登记”不等于报告全部内容通过，也不代表最新候选已验；具体结论看报告和页面条目 |

本次索引覆盖现有verification报告、两次只读实窗证据目录、当前风扇单元日志及源码指纹。其他报告引用但未逐件核验的外部附件仍按报告原路径追踪；使用前登记实际存在/校验值，不能宣称已全面盘点所有历史临时文件。

## 防止重复构建

1. 先看CURRENT-TASK、对应功能ID及已有附件；确认要补的具体缺口。
2. 比较输入源码、依赖、Configuration/TargetFramework/RuntimeIdentifier及生成参数。`source-state.csv`只记录登记时源码，不会自动把旧产物绑定到新源码；不能只凭文件新旧判定等价。
3. 输入一致、产物/哈希存在且对应验证有效时直接复用；输入变更、产物缺失、失败或受影响路径需要验证才构建。记录触发原因和相关功能ID。
4. 构建完成登记完整命令、起止时间、退出码、产物路径/哈希、输入指纹、对应验证结果；失败也保留。实窗/实机分开记，不用“编译成功”标完成功能。
5. 证据保存在C:，清理前检查精确路径与用途；保留正在验收候选及回退必需产物，其余按已授权清理边界处理，不绕过既有拒绝。

2026-10-19 原日志候选入口：stage4-journal-entry-build.json绑定新Service/Tests及复用的4产物，7方法通过；[验证范围](../verification/2026-10-19-stage4-original-journal-entry.md)。旧stage3-joint-build.json为历史源码/产物证据，不能再对当前Service文件宣称哈希一致。Luna安全测试尚待统一集成；未启动可写后台。

2026-10-19 20:35 当前候选：CpuProtocolAudit/stage4-journal-entry-integrated-build.json（9方法）替代此前7方法产物指针；诊断3方法另由stage4-diagnostic-retention-build.json绑定，候选6产物在该构建后仍一致。预检实际/fixture、失败留档及20:31新鲜RTX快照见[并行集成](../verification/2026-10-19-stage4-parallel-integration.md)。存储发布缺口新测试/生产修正尚待，不把现候选称为可写生命周期通过。

2026-10-19 21:20 历史产物CpuProtocolAudit/journal-publication-build.json：3存储＋7归档/恢复/worker/管道共10方法通过，Service/Tests必要重建、其余4产品复用；指纹及原配置/日志边界、真实只读预检均登记。[范围](../verification/2026-10-19-journal-publication.md)。旧9方法文件作为历史证据；未应用CO patch及未来受控启动不在本次通过范围。

2026-10-19 21:50 历史产物CpuProtocolAudit/candidate-stop-build.json：候选正常停止入口新4＋原解析/重解析6方法通过；red/final日志、6源码快照、配置/原日志边界及实际只读预检登记。[范围](../verification/2026-10-19-candidate-normal-stop.md)。源码清单测试后采集；实际硬件host未启动，用户现有控制台不受干预。fixture0，仅保留必要日志/产物/回退证据。

2026-10-19阶段5当前产物CpuProtocolAudit/stage5-software-build.json：7产物/三份Contracts副本一致；CO及相关策略最终10方法、输入稳定、服务必要重建及只读预检通过。[范围](../verification/2026-10-19-stage5-co-and-startup.md)。当前客户端实际离线主页/CPU及正常托盘退出已检查；十配置/原日志/任务/Run不变，无真实后台。窗口证据根XisuraStage5Software-20261019-2234仅保留必要两图/UIA/前后边界；逐字节重复cpu.png已精确删除。Luna另两缺陷为未应用/未测提案。







2026-10-20 18:44：执行条件/官方资料/冻结差额4报告E-1252–1255，70文件哈希及无候选运行边界E-1256；本轮无新构建/硬件写。保留准备的集成helper供后续审查，不将其当执行证据；不重复已过测试或删除恢复材料。
