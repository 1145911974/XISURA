# XISURA 全功能交付主计划

2026-10-24：[CPU08-S4控件保存与跨进程重开](../../verification/2026-10-24-curve-preset-gui-roundtrip.md)当前候选离线fixture通过；实际保存文件无CO命令，17原件/备份精确恢复，复用824输入/895GUI核SHA、无构建/新测试/硬件写。fixture遥测非实机读值；最终候选回归、主队列H08b3/c及总验收仍待，不安装发布。

2026-10-24：[CPU08-S0～S3预设BIOS意图](../../verification/2026-10-24-curve-preset-bios-intent.md)已修复/最终10/10/普通离线实窗退出，824输入/895GUI核SHA、17原件保持、控制写0；S4控件保存重开仍待。旧候选不冒充本修复最新产物；本单元候选依赖保留供回退/在线准入。主队列H08b3/c未通过，不调参、不安装发布。

2026-10-24：[H08b0～2新鲜V35只读采集及生产捕获](../../verification/2026-10-24-v35-partial-capture.md)：getter退出0，Windows部分值可读，mode未知/独立WMI查询0x80041003；生产allowPartial:true返回null、三slot2保留拒绝，17原件/备份与原基准保持。无host服务器/提权/session/控制命令、无构建或产品修改；下一b3合法mode/在线入口，c实机及H09最终仍待，不安装发布。

2026-10-24：[H08a在线联调前检](../../verification/2026-10-24-home-online-admission.md)：原会话Completed/5Verified、未决/字段0、17原件/备份保持，基准盘仅schema1/V39；当前无候选/IPC、agent token非管理员。无硬件访问/构建/host启动或拒绝重试；H08b在线fresh V35基准与c实际应用仍待，H07最终4/4沿用，不安装发布。

2026-10-24：[混合Fan恢复后失确认](../../verification/2026-10-24-compound-fan-confirmation.md)：H07a旧证据、b批次准入、c～e新混合窗口已核；最终4/4，产品代码未改。823输入/342测试产物、GUI895/host77复用核SHA，17原件/备份保持、实机写0、候选0。下一H08合法在线入口/只读原会话状态，逐槽/子档实机及H09最终仍待；不重试被拒host，不安装发布。

2026-10-24：[正式Turbo会话跨服务恢复](../../verification/2026-10-24-turbo-session-restart.md)：仅新测试最终2/2，原scope退出恢复/失败续跑隔离已证；fake风扇检查点非provider写前WAL证据。阶段4小任务细分已记docs/progress/STAGE4-SUBTASKS.md；H07混合合同下一，H08在线/实机和H09最终仍待。822输入/342测试产物、GUI895/host77复用核SHA，17原件/备份保持、实机写0、候选0；不启动host、不绕过旧审批、不安装发布。

2026-10-24：[显式预设页确认](../../verification/2026-10-24-preset-page-commit.md)：阶段4继续：HOME-03所选页成功后才记忆的原合同已修，最终5/5及普通实窗通过；下一复杂CPU恢复明细/正式跨服务准入，在线/实机及总验收仍待。

2026-10-24：[A部分本机基准](../../verification/2026-10-24-partial-scheduling-baseline.md)：阶段4继续：批准A的部分基准软件链最终10/10，Home已接入、普通离线主页/CPU实窗已验。下一合法在线联调、HOME槽位/精确恢复及一般Partial/Unverified；实机/总验收未过，不重复已过软件单元。

下方带日期记录保留历史，不覆盖本增量。

2026-10-24：[基准异常处理与合同审查](../../verification/2026-10-24-scheduling-baseline-invalid-file.md)：阶段4继续：基准坏文件修复2/2及新GUI离线实窗完成；最新GUI-host联调与partial coverage贯通设计待，不新增硬件通过。

2026-10-22新增协议来源：[6仓固定文本审计](../../verification/2026-10-22-new-protocol-sources.md)登记E-2660..2689；18份留存文本Git blob核对一致。V35/V38等平台证据不能解除本机V39/IT5570rev02原值/副作用/精确恢复门槛；V38扩展读0x92仅新候选，未执行。711输入不变，本轮无硬件/构建/测试，auto关闭、候选0。已完成软件单元继续复用，未知不写；唯一阶段4及70ID/用户总验收未过，不安装发布。

2026-10-22 AUTO worker生命周期隔离单元：[报告](../../verification/2026-10-22-auto-worker-lifecycle-unit.md)，最终1/1、711输入零变。真实idle Tick触发Quiet目标、Adaptive归属/WAL、Disable停写、重启用配置但Frozen零TelemetryReads/WriteCount、正式End恢复CPU/Windows两方案/模式/灯光及官方GPU归零；会话Completed、必要步骤Verified、未决归属0，后续Tick无读写。原VF index60=75000，不声称GPU恢复原VF。仅隔离服务测试；auto仍关闭、Recovery=null，无IPC/GUI/实机启用。首次失败为fake fixture默认Diagnosing，补Ready夹具后通过；生产未改。真实非游戏事件准入仍待模式副作用/准确恢复合同审查，未知不写，下一见CURRENT-TASK。
2026-10-22当前增量：[CPU／Fan外部模式跟随单元](../../verification/2026-10-22-page-mode-follow-unit.md)最终10/10、710输入零变，仅ControlCenter及ControlCenter.Tests DLL变化。当前候选strict只读host实际启动并打开CPU高级/Fan/GPU页，Fan/GPU截图复核，正常TrayExit成功、17原件SHA零差、GUI/host0；未点开关或调参，不表示实际CPU/Fan跟随通过。旧游戏暂停及GPU memory下一步均已被后续单元覆盖。当前唯一阶段4；后续具体顺序见CURRENT-TASK；已证点不重复。完整硬件/用户门槛保留。
历史游戏暂停状态，已由2026-10-22 CPU/Fan单元覆盖：2026-10-21 23:47：[SET-03实际托盘样式](../../verification/2026-10-21-tray-visible-identity-unit.md)闭合当前Gaming的真实可视缺口及准确恢复，E-2415..2524；软件未改、无重建、候选／后台0，阶段4继续。用户正在玩游戏，按最新执行规则暂停GUI／硬件／构建及高负载测试，只做轻量离线验收，不自动恢复实机；完整70ID／总验收／安装发布门槛保持。

历史GPU memory单点状态；该点已证，不重复：2026-10-21 23:12增量：[GPU实时绑定单元](../../verification/2026-10-21-gpu-bound-target-unit.md)补证Gaming:1唯一显存−1MHz的实际ModeFollow与独立准确恢复，同session Completed／5Verified，14配置／709输入／9产物／516冻结证据不变、候选0。父观察脚本非零及基础频率差异如实保留，不重做同点。唯一阶段4 active；下一见CURRENT-TASK，完整跟随、CPU／Fan协议与70ID／用户总验收未过，不安装发布。下表旧阶段5“进行中”属历史，不改变当前唯一阶段4。

2026-10-21 22:32最新：[跟随启用等待守卫](../../verification/2026-10-21-follow-enable-guard-unit.md)已收口，E-2237..2317（2报告／1设计／1索引／77附件）SHA零错。每页开关代次、同snapshot目标／连接／自动化持续守卫、Stop入口失效及GPU等待抑制已修；有效真实模式变化等待结束后仍经两freshpoll跟随，unknown／expired／重连重建基线不重放。最终只认ui-verified：10/10，709输入零漂移；普通GPU实窗／正式退出，148请求均只读，17原件及435旧注册附件不变，候选0。两空stderr精确清理；必要源码／RED／回退证据留存。主对话实现／验证、Sol安全窄审、Luna准备脚本及自动化页记录；本轮未实机调参、未安装发布。

当前下一：详见CURRENT-TASK。AUTO worker隔离生命周期1/1；真实auto仍关闭/Recovery=null，未做IPC/GUI/实机启用。模式副作用与准确恢复合同审查前不启用，未知不写；阶段4仍唯一且未整体通过。

2026-10-21 21:44最新：[实际GPU单点与恢复](../../verification/2026-10-21-gpu-follow-single-point-unit.md)已登记E-2117..2236（3报告／1索引／116附件），SHA零错。计划memory−1MHz目标失败：root把旧journal Office误作新session实时目标，实际一次ModeFollow应用Gaming2保存基准的57点VF＋75MHz；不是已证producer重复触发。follow仍开时正式Exit，独立GPU全值及Active新鲜基线全部恢复、5步Verified／gpuReady／同会话Completed，14配置原SHA恢复，候选0。18:23旧基线与21:30写前CPU／GPU基础频率已不同，原失败比较保留；未回写旧CPU值。708输入及315旧注册附件未变，没有新构建、安装或发布。完整阶段4／70ID未过。

直接下一：先离线补旧journal≠实时目标的准入回归，并补跟随启用跨await目标／连接／开关代次守卫；本次目标选择错误与该静态竞态分开归因。未闭合前停止继续数值测试；不重复已证GPU恢复／旧只读窗口。按用户最新决定由root酌情选Sol／Luna：Luna文档与重复流程，Sol核心和恢复复核；不为并发数制造任务。

本轮已登记E-2057..2116：5报告／1设计／1索引／53附件，SHA零错；索引在C:/Users/Administrator/AppData/Local/Temp/XisuraGpuFollowLive-20261021/attachment-index.csv。最终10/10与普通GPU实窗／193只读请求／正式退出有证；708输入、17原件、255旧注册证据零变，仅2产物变化，保留必要失败／源码／回退证据；清理本次生成的空stderr。三路6.1 Sol任务均已交付，无待等后台代理；完整阶段4／70ID／用户总验收仍未完成，不安装发布。

2026-10-21 18:18 root实窗补证：[本单元交付](../../verification/2026-10-21-gpu-external-mode-follow-unit.md)：普通GPU页面／正式托盘退出完成；193请求全部只读，708输入／17原件／255旧注册附件零变，候选0。10/10为软件证据，实际GPU跟随／数值恢复仍待。下一步转设置页可靠观察切片，唯一阶段4 active。

2026-10-21 18:14最新：唯一阶段4 active。GPU外部模式producer已由每轮poll真实接线，新增稳定观测／连接代次门控、手动去重和退出排空；最终确认`XisuraGpuFollowLive-20261021/tests/ui-confirmation`为10/10、零失败／未执行，708输入运行期间零漂移，不沿用旧8项为最终。下一root独占实窗及当前模式GPU显存小步单点／正式退出恢复，实际结果尚待回填，不切整机模式；遵守[准入](../../verification/2026-10-21-gpu-follow-restore-admission.md)，软件事件通过不等于硬件效果通过。完整70ID／总验收及CPU／Fan／GPU私有语义缺口保留，本增量未登记E号，不安装发布。

2026-10-21 17:30最新：唯一阶段4继续。root＋三路6.1 Sol完成V39来源／ACPI／跟随准入，实际修复ModeFollow模式补写及错误人工驻留；最终8方法通过，普通GPU实窗／托盘退出296只读请求、17原件不变、候选0。705输入／9产物新清单、E-1961..2056；[交付](../../verification/2026-10-21-mode-follow-no-mode-write-unit.md)。下一真实跟随应用／停止／精确恢复；CPU／Fan原配置及GPU私有语义仍缺，完整70ID／总验收未过，不安装发布。

2026-10-21 17:01最新：多6.1 Sol的CPU／风扇／GPU独立增量均已收口；root并行完成旧单元登记与关键来源复核。29新来源、705输入、17原件及前单元112行核验零差异，E-1914..1960已登记。CPU查询候选不补原配置、他机IT5570-02不补V39映射、GPU性能级min/max不补locked getter，三个硬件门槛保持。下一仅在取得可改变实施决定的具体协议／原配置证据时继续，不重复同源搜索、构建或已过GUI。唯一阶段4继续，70ID／完整功能／最终总验收未通过，不安装发布。[三路交付](../../verification/2026-10-21-parallel-protocol-next-unit.md)。

2026-10-21 16:47最新：唯一阶段4继续。当前依赖CPU／Fan只读客户端集成已过，CPU只读丢值修复经RED2→GREEN4和普通无参实窗验证，463只读请求、17原件不变、705输入零漂移、正常退出及候选0。首轮accept-page预览误用已纠正。IT5570 revision02身份读取通过，映射／B20／CPU可靠getter／GPU锁表语义未证，不开放写门禁。三路6.1 Sol独立补上述协议，root收口；不重跑已过客户端点，不把本轮计为完整生命周期／70ID通过。[本轮证据](../../verification/2026-10-21-readonly-client-unit.md)，不安装发布。

2026-10-21 14:13最新：唯一阶段4继续，第三并行单元完成PawnIO/Blding端口适配和CPU capture前拒绝集成；CPU3/Fan7共10关键方法通过、705输入/9产物新清单，原17配置/权威不变。当前Service诊断与新端口Open已真实只读运行；映射关闭时正确拒绝，零EC数据值写，控制factory/gate仍未开放。下一当前依赖的CPU/风扇只读客户端入口及退出连续性，再补协议/原配置/恢复。完整范围未达标，不安装发布；[证据及限制](../../verification/2026-10-21-pawnio-adapter-unit.md)。

2026-10-21 13:52最新：唯一阶段4继续。root＋多路6.1 Sol完成CPU未证OEM通路拒写、FAN-P01映射保护、GPU V2本机只读getter；CPU3/Fan5/GPU离线2共10关键方法通过，最新后端仅诊断启动退出0。702当前输入＋9产物及原17配置/权威已登记；旧输入因合法源码变化不再整体复用。下一本次受影响调用集成→可信PawnIO只读适配；完整70ID/CPU可写/风扇控制/GPU语义与写入恢复/用户总验收仍待，不安装发布。见[本轮记录](../../verification/2026-10-21-protocol-implementation-unit.md)，覆盖下方历史阻断/零源码变动快照。

2026-10-20 18:46：第三轮同一阻断审计完成，满足blocked登记条件，完整目标未完成。45相关源码＋8产物＋14真实配置＋原三日志70哈希仍匹配；候选/构建/测试进程及管道0，三路Luna全部已结束，无可等待的live任务。候选提权后台/实窗集成原自动审批拒绝未解决，未执行不绕过；本轮无新增确证、可独立实施的软件任务，不再重复构建/审计。OEM/FanEC/电压与历史恢复依据、PBO当前UI/owner/退出原值及最终物理项仍保留。恢复执行条件：允许启动候选后台的执行条件改变，或出现可独立推进的具体缺陷/可靠协议证据；实机恢复前仍须新鲜基线和逐点立即准确恢复。保持完整70ID，不安装发布。证据XisuraLegacyAdmission-20261020/blocking-audit-3.json（E-1257）。

2026-10-20 18:30：遗留自动化Recovery入场缺口已修：新会话捕获/managed手动写入前拒绝，晚到prepare保留原override与原案；原生产红→最终6/6、0跳过（中间两次fixture/旧预期失败保留）。当前XisuraLegacyAdmission-20261020/gui-smoke/build.json（8产物，仅Service/Service.Tests DLL变化）、sources.csv（45源码）、after-boundary.json；14配置/原三日志不变，原25c6会话Completed/5Verified/字段未决0，无候选/pipe，109停禁用。未实机写；新Service提权后台及实窗集成被自动审批blocked by policy拒绝，整条命令未执行、未绕过，不能沿用17:36离线Fan窗冒充本轮集成。见2026-10-20-legacy-adaptive-admission.md。旧producer缺设备/会话/boot/电源归属，不猜恢复；PBO已有协议/历史往返，不再笼统归为未知OEM。下一调用边界复核、当前候选集成及集中物理待验；唯一阶段4未通过，不安装发布。

2026-10-20 12:50覆盖下方旧当前快照：唯一阶段4进行；已过CPU AC/DC/Boost/双侧停泊/逐核小步往返、GPU三类偏移与VF手动复位、灯光亮度/Gradient退出及Static继承速度恢复。Gradient外部改动保护10方法与最新实际退出、CPU选择器实际离线红绿、AUTO前台grace/退出冻结3项及GPU槽位等客户端3项已闭合。各范围及失败留存见CURRENT-TASK和最新报告。当前剩余全部跟随/自动化条件、未知高级协议/风扇及设置尺寸重开等；不把拒绝或fake当功能支持，不安装发布。

项目持久进度：[入口](../../progress/README.md) / [完整目标](../../progress/CURRENT-GOAL.md) / [当前执行位置](../../progress/CURRENT-TASK.md) / [逐页功能](../../progress/pages/README.md) / [附件规则](../../progress/ARTIFACTS.md)。2026-10-19用户决定阶段5纯软件先行、阶段4/5实机集中后验；2026-10-20已确认软件缺陷收尾后，当前只有阶段4集中生命周期进行中；正式无调参两轮/退出交接已验，CO单点/临时−30退出与准确恢复、CPU独立实时编辑/AC往返、GPU核心/显存非零正式退出复位已验；VF及灯光亮度退出已验；渐变退出、其他数值/全部跟随停止/未知风扇仍待。CO三层校验/候选自启保护已修，当前10方法及离线窗口/退出有证据；[软件清单](../../progress/STAGE5-SOFTWARE.md)。历史多父/自动化未决及未知混合仍缺正向证明，不缩小范围，不把实机判通过。下方带日期段落保留历史，不能覆盖本表当前阶段。

> 执行方式：在当前会话按 executing-plans 逐项执行；本文件确定顺序，退出恢复子计划提供实现背景。用户最新要求优先；不另开任务、不自行提交或发布。

**Goal:** 交付能真实启动、调节有效、完全退出能按约定恢复的完整候选，再闭合全部页面功能验收；全部达标并经用户验收后，才安装、发布。

**Architecture:** 沿用现有客户端、IPC、服务和原恢复日志。先打通启动→调节→退出→恢复→重开，再补齐逐页功能；组件测试、真实窗口、实机效果分别记账。

**Tech Stack:** C#/.NET、WinUI 3、命名管道、现有 Windows/MI/EC/NVAPI 适配层。

## 当前基线（2026-10-17 21:03）

| 已有成果 | 尚未闭合 |
|---|---|
| 启动会话、正常退出和进程结束保护已有源码及模拟测试 | 最新完整候选的正常/异常退出实机恢复 |
| CPU/Windows/GPU/风扇/灯光恢复组件及原日志归属已补 | 旧服务会话接手、CPU/模式/复合操作未决恢复 |
| 12:14真实只读候选窗口及同客户端跨两后台重连已检查，零控制写入 | 正常可调节候选的完整使用流程；只读启动通用错误弹窗 |
| 模式响应/动画、灯光多个入口已有用户认可 | 此后修改涉及路径的最终候选回归；其余页面缺口 |

21:03最新只读边界：10配置/原GPU日志不变，无真实会话、候选或host，109停禁用。第3项完整EC/固件及仅固件的provider/整机会话恢复已隔离串联，风扇单个手动未决也已隔离通过，多未决/自动化及其他待办、旧已完成计划的新Active接续与真实客户端交接仍待，worker尚未自动调用。第2项已实窗通过。逐项证据见[进度目录](../../progress/README.md)及[历史功能账本](../../verification/2026-10-12-capability-closure/field-acceptance-ledger.md)，缺读不冒充实时值。

## 全局约束

- 数值测试逐点执行“准确试前快照→测试→立即恢复→独立读回确认”；失败/取消仍立即恢复，恢复异常停止后续测试并优先处理。不能留到整轮结束/退出软件，不用默认值替代试前值；详见[执行规则](../../progress/EXECUTION-RULES.md)，不扩大实机调参授权。
- 仅在 `.worktrees/release108` / `codex/read-only-field-clarity-110`；保留全部继承改动。使用 `andrej-karpathy-skills:karpathy-guidelines`，只做当前任务必需的修改。
- 不擅改本机性能数值，不启动109旧服务；本计划本身不构成实机写入授权。只读和隔离验证自主完成；涉及当前参数变化的实机验收按有效授权边界执行，缺授权则保留待验。
- 不启动游戏、跑分、性能轨迹、卡顿复现；不切换显示器/MUX，不睡眠、不自行重启。受这些限制的验收保持待验，不伪造通过，不自行扩大范围。
- 灯光仅常亮、渐变。完全退出停止所有跟随并恢复；留托盘继续会话。
- CO −30仅本机设备绑定配置，其他机器恢复其自身可靠默认；GPU官方复位；其他CPU/Windows/灯光恢复本次启动前可靠值；风扇交还EC并恢复原固件标志。未知值拒绝猜测。
- 原日志/原快照不能被新空记录或新epoch替代；外部更改、证据不足、部分失败必须保留恢复待办。
- 每轮至多10个关键测试方法；本轮目标通过后不反复扩展矩阵。临时文件/构建/证据仅C:，按已有清理边界处理。
- 全部达标且用户验收前，不安装、不发布。构建成功、Applied、模拟测试或同接口读回均不等于实机效果验收。

## 固定执行顺序

只有一项标记“进行中”。当前唯一阶段4集中生命周期，整体未通过；阶段1–3门槛已过，阶段5已完成部分软件单元但整体未达标。CPU/Fan外部跟随最终10/10，当前候选strict只读host页面检查及正常TrayExit通过；未点开关/调参，实际效果与完整恢复/停止仍待。保留完整70ID、用户验收及安装发布门槛。

| 顺序 / 状态 | 执行任务与主要入口 | 进入下一项的门槛 |
|---|---|---|
| 1 / 隔离集成通过 | 同服务启动→跨连接调节→排空/退出→恢复→重开，以及确认进程结束/失败重试已串联。[9项证据](../../verification/2026-10-17-session-lifecycle-integration.md)。真实托盘UI和实机恢复效果仍由第2、4项验。 | 零启动写入、按字段恢复、失败保留、完成后新基线均有真实IPC与落盘证据；未增加生产恢复框架。 |
| 2 / 只读实窗通过 | [7页/托盘](../../verification/2026-10-17-candidate-page-inspection.md)及[两项修复后实窗闭合](../../verification/2026-10-17-stage2-closure.md)完成：启动误报消除、退出文案正确、自动化只读/连接中/重连状态正确，离线编辑可用。 | 4项相关回归及最终构建通过；本轮1970次IPC全读取，10配置/原日志不变。实机调节/退出恢复留给第4项。 |
| 3 / 隔离门槛通过 | 收口服务重启后的旧会话：原capture/deviceKey/进程出生时间、启动及电源连续性、原日志/新鲜值比较→有限内部恢复→客户端新会话交接。处理CPU、模式副作用及复合未决；沿用现有记录，不改原epoch绕过。 | 重启模拟能恢复可证明归属的值；进程仍运行、外改、损坏、身份/电源连续性不明均零误写且保留记录；旧客户端不能自动重放。未证明安全的分支明确拒绝，不无限添加无对应故障的防护。 |
| 4 / 当前进行中，整体未通过 | 在授权范围验最新同一候选的完整实机生命周期：启动不写、主动调节、托盘保持、正常退出、重开；异常退出/服务重启先隔离验证，再按授权做实机。 | 独立读回与实际效果、恢复目标、无关配置/原日志均可核对；无授权部分保持待验。未通过前不扩大硬件调节范围。 |
| 5 / 已完成部分软件单元；整体未达标 | CPU/Fan外部模式跟随软件单元最终10/10；当前候选strict只读host页面检查及TrayExit已核，详见[单元报告](../../verification/2026-10-22-page-mode-follow-unit.md)。未点开关/调参，不证明实机CPU/Fan跟随；未知协议、硬件效果与其余缺口仍待。 | 剩余软件范围与协议审查按CURRENT-TASK继续；待审问号不代表已证生产缺陷。阶段4仍唯一进行中；完整硬件及用户门槛闭合后才进入总验收。 |
| 6 / 待执行 | 冻结同一源码候选，做最终跨页回归、配置保存/恢复、错误路径、实际窗口检查；汇总给用户验收。 | 无未说明的功能缺口、无恢复失败、无误报成功；用户明确确认全部达标。此阶段不安装。 |
| 7 / 待执行 | 满足第6项后再更新本机版本，发布 `1145911974/XISURA`；按同一已验源码构建并保留版本/产物校验值。 | 安装与发布结果可核对；未满足门槛不得提前执行。 |

## 阶段3任务记录（已完成门槛审计）

- [x] 原会话发现缺口已复现并修复：新服务不经Begin也会发现原待办，原PID/出生、启动、设备键、原日志/归属和鲜盘变化检查，10项隔离测试通过。[证据](../../verification/2026-10-17-prior-session-discovery.md)。原同服务退出路径保留；没有恢复写入或会话接手。
- [x] 捕获并比较电源计数：生产Begin及旧会话检查已接，10项关键验证通过，含本机两次只读0/0查询；不做睡眠测试。[证据与限度](../../verification/2026-10-17-power-continuity.md)。启动/计数相同仍不单独授权恢复。
- [x] Active无未决的原字段/Windows分方案/模式新鲜比较：两轮模式/参数、CO/Boost精确详情、127点GPU、灯光和未接管风扇高层状态；全部捕获Windows索引含未启用方案；10项隔离验证通过。[范围与限度](../../verification/2026-10-17-prior-live-state.md)。原生风扇、Closing和未决尚不适用正向匹配；0/0不单独授权恢复。
- [x] Active无未决且无原生风扇归属的有限内部恢复→完成归档→新Begin已串联，保留原服务/epoch/父操作；写前复查、失败留原计划、中断不误报NoMutation，10项验证通过。[范围](../../verification/2026-10-17-prior-session-restore.md)。内部入口尚未接worker，不等于自动/实机恢复完成。
- [x] 无原生GPU待办/风扇归属的Closing原计划续跑已接入，保留原父操作、跳过Verified步骤；同runtime/再次重启、新Begin、坏记录/外改保留共10项验证通过。[范围](../../verification/2026-10-17-prior-session-resume.md)。仍不等于所有中断路径完成。
- [x] 风扇EC恢复重开/释放与原Closing日志绑定已隔离串联，10项关键验证通过；重开零值写、Pending前后值、无关位、外改/存储失败、快照冻结均核对。[证据及限度](../../verification/2026-10-17-fan-native-recovery-open.md)。尚未接provider/整机会话。
- [x] 完整原EC/固件记录下provider恢复、整机首次恢复/归档及失败同父操作续跑已隔离串联，10项最终通过，含取消后重试与确认丢失；[证据及限度](../../verification/2026-10-17-fan-session-recovery.md)。没有实机写入或worker自动调用。
- [x] 原日志无EC记录、原固件1→0记录可靠的仅固件分支已接provider/整机恢复及续跑，10项隔离通过、调用边界复核和附件归档完成；[证据与限度](../../verification/2026-10-17-fan-firmware-only-recovery.md)。本次接续复用原构建，无实机写入。
- [x] Unchanged及仅固件与历史EC终态精确归档衔接10项隔离通过；原自动零目标整机完成，外部非零目标不覆盖，坏归档零写。[范围及限度](../../verification/2026-10-17-fan-terminal-history.md)。
- [x] 单个原手动Fan未决按原OperationId/CommandKind恢复确认后再建退出父操作，10项隔离通过，含三类动作、完成确认丢失及Closing无计划空隙续接。[范围](../../verification/2026-10-17-pending-fan-recovery.md)。不代表多未决/自动化/缺记录已通过。
- [x] 单个原手动GPU未决跨服务恢复10项隔离通过，core/memory/vf保留原scope、先恢复latest-before再进退出复位；失败/丢确认续跑及旧客户端拒写已验。[范围](../../verification/2026-10-17-prior-pending-gpu.md)。未放宽普通epoch匹配。
- [x] End内GPU原生步骤中断跨服务续跑10项隔离通过，原父操作/Verified步骤保留，Verified目标只读核验不回滚。[证据与限度](../../verification/2026-10-17-prior-exit-gpu.md)。不覆盖GPU+NativeModeAttempt混合记录。
- [x] 关联参数匹配原归属的直接模式未决跨服务观察/接续10项隔离通过，保留CPU/Windows/GPU/灯光归属，外部Before模式不接管。[范围](../../verification/2026-10-17-prior-pending-mode.md)。不覆盖数值副作用缺证据的情况。
- [x] 原计划模式写后CPU检查点与Verified模式+GPU混合续跑10项隔离通过，修复原生模式归属漏检，CO/Boost必须精确ExpectedDetails；主页快速路径未增加读取。[范围](../../verification/2026-10-17-prior-mode-effects.md)。缺数值后态或模式未Verified的混合记录仍拒绝。
- [x] 独立CPU单父操作精确派发前标记、逐核/ACDC部分恢复与失败同/新runtime续跑10方法隔离通过，Windows确认后变化保留原父操作。[证据及限度](../../verification/2026-10-17-prior-pending-cpu.md)。未知标量/批中间值及模式复合仍不推断。
- [x] Windows确认归档中断消费已[10方法隔离通过](../../verification/2026-10-17-windows-rollback-restart.md)：原字段前态及Prior哈希绑定、scope回退前后接续；缺证据/外改拒绝。
- [x] 复合CPU、同父已确认模式后CO前值、同服务End及后续页停止[10方法隔离通过](../../verification/2026-10-17-compound-cpu-recovery.md)。
- [x] 复合GPU/风扇及前置CPU/已确认模式[10方法隔离通过](../../verification/2026-10-17-compound-gpu-fan-recovery.md)，坏检查点零派发、失败续跑和同服务Fan退出有证据。
- [x] 手动/复合灯光未决帧[10方法隔离通过](../../verification/2026-10-17-pending-lighting-recovery.md)，准确Before/Target、完整前缀、确认丢失续跑，单元收口。
- [x] Luna A/B：[代码扩展执行书](../../progress/delegation/luna-max-stage3-code.md)处理历史完成计划/最终会话标记空隙及未决后新写入拦截；70项审计复用，9缺件增量整理。源码释放不表示已开工。
- [ ] 自动化归属/历史多父、未知OEM/原生CPU批NativeMode混合仍保留明确拒绝，不猜测；只立即处理阻断当前集成的问题。
- [x] worker接完整内部恢复→新租约及实际BackgroundService循环[10方法隔离通过](../../verification/2026-10-17-worker-session-handoff.md)，失败原计划续跑及冲突零写；没有放松普通旧租约入场。
- [x] 生产客户端传输/生命周期＋真实同端点IPC跨服务交接[10方法通过](../../verification/2026-10-17-pipe-client-handoff.md)，只读/旧绑定、新租约退出与失败续跑；完整客户端重建/3项测试通过但未开窗。
- [x] HomeControlSession等待恢复/新租约、不重放启动配置7方法及[实际窗口](../../verification/2026-10-19-managed-pending-start.md)通过；非实机恢复证据。
- [x] Luna A/B主对话独立复核与[联合10方法](../../verification/2026-10-19-stage3-joint-review.md)通过，归档/最终收尾/gate内拦截＋真实IPC/worker；848源码固定，旧客户端不重放。
- [x] [阶段3门槛审计](../../verification/2026-10-19-stage3-gate-audit.md)通过，联合正向恢复＋当前产物8项拒写通过；历史多父/自动化/未知混合仍缺正向支持，不作全功能通过。
- [ ] 关键集成/拒绝/失败重试通过，必要客户端改动实际开窗复验；全部门槛过后进入第4项授权实机生命周期，不提前安装发布。

## 进度记录规则

- 阶段状态与顺序只更新本表；具体执行位置、各页每个功能和附件更新在[专用进度目录](../../progress/README.md)。历史报告保留证据，不再追加零散“接续优先”改变顺序。
- 每次报告：当前第几项、完成了什么可见交付、哪个门槛未过、下一个具体动作。测试数量和新增代码量不作为总体进度。
- GUI/交互修改必须实际启动候选检查；后端修改先做必要测试，到本表规定的集成门槛启动。候选暂未运行时明确说明，不将构建等同运行。
- 新要求确实改变依赖时，先改本表并说明原因；用户已授权在本会话自主推进，不反复询问是否继续。

阶段3新增闭合：[End内CPU部分恢复](../../verification/2026-10-17-prior-exit-cpu.md)，4新＋6旧共10方法；修正fake后重验上一单元CO/Boost混合值，不覆盖批中间态、复合父操作或worker集成。

阶段3新增闭合：[同方案CPU批中间态](../../verification/2026-10-17-cpu-batch-intermediate.md)，9服务＋1底层fake方法通过；保留原计划前缀证明，重复字段按末目标汇总，损坏逐核前值拒绝。跨方案/NativeMode混合、复合待办及worker未通过，阶段3不变。

阶段3前置缺口已修：[单侧频率保留另一侧](../../verification/2026-10-17-single-axis-frequency.md)，3新＋7旧方法通过；原预记录与真实底层执行配对规则已统一，不等于跨方案中断恢复完成。此次仅底层/测试构建，Service副本未更新，集成时须按依赖变更重建。

阶段3新增闭合：[跨方案CPU未决](../../verification/2026-10-17-cpu-scheme-pending.md)，4新＋6旧共10方法，原各索引Before/Targets与控制日志绑定、部分恢复保留父操作续跑。只证明RecoveryRequired单父操作，不代替底层跨方案异常回滚；下一项核对原生事务及RolledBack清理。阶段3仍进行中，worker/客户端交接未完成。

阶段3底层新增闭合：[原生Windows-only跨方案回滚](../../verification/2026-10-17-windows-scheme-rollback.md)，生产三层＋fake API，4新＋6旧共10方法；原方案索引精确比较恢复及独立确认、外改/忽略写/暂停留原快照。上层RolledBack归属衔接、NativeMode/OEM混合与worker/客户端仍未完成，阶段3不变。

阶段3正常返回新增闭合：[Windows RolledBack确认/旧归属衔接](../../verification/2026-10-17-windows-rollback-ownership.md)，3新＋7旧方法通过；确认后先保留Attempt/Prior，再回退旧Writes，坏确认留原待办。确认归档中断消费、混合CPU/NativeMode/OEM、worker/客户端仍未完成，阶段3不变。

21:57阶段3新增：[Windows确认归档中断接续](../../verification/2026-10-17-windows-rollback-restart.md)3新＋7旧10方法，836源码及产物已归档。混合/复合、完成空隙、worker/客户端仍待；[Luna并行执行书](../../progress/delegation/luna-max-execution.md)仅安排只读查账和独立输出，不改变阶段顺序。

22:17阶段3新增：[复合CPU步骤](../../verification/2026-10-17-compound-cpu-recovery.md)5新＋5旧10方法，4 DLL及838源码已登记。其余复合/自动化、多父、完成空隙和worker/客户端仍待，阶段3不变。

22:30阶段3新增：[复合GPU/风扇步骤](../../verification/2026-10-17-compound-gpu-fan-recovery.md)5新＋5旧10方法，4 DLL及840源码已归档。灯光/自动化/多父、完成空隙、worker/客户端仍待，阶段3不变。

22:53阶段3增量：灯光单元收口；主对话当前worker/客户端交接，Luna接两批实际代码，保持一个阶段进行中。双方构建持同一mutex，源码就绪后联合验证。

23:01阶段3增量：worker从只检查改为内部有限恢复，4新＋6旧10方法通过，843源码及4 DLL；下一项真实IPC/客户端交接，阶段3尚未通过。

23:13阶段3增量：生产客户端与真实IPC交接10方法、同一845源码/6 DLL；下一项完整界面会话首次启动遇旧恢复未完成的接续及Luna联合集成。完整客户端已重建但未启动，阶段3继续。

2026-10-19 18:40：客户端等待恢复7方法及实际窗口收口，886客户端输入未变；Luna并行期间整树变化，联合验收待，阶段3不变。

2026-10-19：Luna交付经独立复核，联合10方法通过；阶段3门槛审计尚待，不据绿色局部测试直接升阶段。

## 阶段4历史准备（用户已改为集中后验）

2026-10-19：阶段3按原隔离恢复/拒写/交接门槛通过，阶段4为唯一进行中。执行[阶段4生命周期清单](../../progress/STAGE4-LIFECYCLE.md)，先新鲜基线/准确设备键/本机CO退出绑定/正式候选host，再用户授权内逐点实机；当前不启动可写host或调参。阶段3历史未勾项保留其原时点，具体遗留见门槛报告，不更改完整目标。


