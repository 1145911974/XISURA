# 自动化与预设

2026-10-26游戏等待审计：同一ZenlessZoneZero PID42416/出生时间连续3个目标轮仍活跃；本轮对真实进程等待30秒未退出。前轮诊断脚本已准备，本轮验收台账复核未发现新的独立可修缺陷；余项需实机/用户实物/协议新证据。当前无候选/管道，正式服务Stopped。目标工具已返回blocked，等待游戏结束；完整目标未完成、未取消。阶段4仍 **1/6**（03完成；01/02/04/05/06部分完成）。恢复后先核新鲜基线，再只读CPU采样诊断；不安装发布。

2026-10-26离线增量DIAG-CPU-USAGE-01：已派生Test-ReadOnlySensors.v1，移除AUTO/映射/UI切换及配置写回，仅getDeviceState和提供器类别Debug日志，保留原会话TrayExit/HostExit/13组/17边界核对；游戏检查覆盖准入和观察。Parser0、DryRun、最终AST及236冻结输入零差异；尚未Execute，不算实机通过。ZenlessZoneZero仍在运行，仅离线。阶段4仍 **1/6**；最新准确恢复边界自然run3，原待项保持，完整目标active，不安装发布。 [证据](../../verification/2026-10-26-readonly-sensor-preparation.md)。

2026-10-26当前使用状态：只读确认ZenlessZoneZero PID42416约51% GPU引擎占用；停止候选/后台/硬件验收，仅继续离线。候选/getter0、管道无、正式服务Stopped；自然run3已准确恢复PPT65W/CO−50和13组/17边界。CPU采样缺失源码复核未发现确定缺陷，待游戏结束后类别Debug日志零控制写取证；不得降低低负载门或绕过生命周期保护。阶段4仍 **1/6**，完整目标active；其余待项及不安装发布规则保持。 [证据](../../verification/2026-10-26-auto-game-defer.md)。

2026-10-26 AUTO自然上下文run2在启动前因PPT120→65W准入停止，未写入；管理员两次只读确认当前13组稳定后run3采用65W。run3未获合格低负载样本，AUTO未启用/generation0，入口CPU占用缺失、GPU45%，不外推失败瞬间数值；正常TrayExit5/5、GPUready、HostExit0，13组准确原值/五配置原字节/17原件与副本SHA通过，FullGpuSnapshotEqual=false。最新权威XisuraAutoApplicationContext-20261026/candidate-admission/auto-toggle/run3/completed-boundary.json；无候选/管道、正式服务Stopped。新增监护离线1方法通过；v5补门限失败逐样本取证，未执行，不放宽检查。阶段4仍 **1/6**（03完成；01/02/04/05/06部分完成）。下一先查CPU样本缺失，满足新鲜低负载才重试；SET-06实机保留退出/重开、Fan/OEM/Turbo/其余AUTO/总验收待验，不安装发布。 [证据](../../verification/2026-10-26-auto-application-context.md)。

2026-10-26 AUTO-11自然上下文run1未通过，监护合并断言拒绝，具体分支缺失败瞬间证据；未放宽检查。同会话真实TrayExit17/17、GPUready、HostExit0，13组通过；五配置准确恢复、17原件/副本SHA一致，FullGpuSnapshotEqual=false。最新恢复权威XisuraAutoApplicationContext-20261026/candidate-admission/auto-toggle/run1/completed-boundary.json。SET-06默认关闭的退出保留功能软件/9方法/实窗已通过，源码1326及产物1008复核零差异；连后台保留退出/重开仍待集中验收。阶段4仍 **1/6**，原待项保持，不安装发布。下一先补监护失败取证及合法在途身份判据，不直接放宽未知记录。 [证据](../../verification/2026-10-26-auto-application-context.md)。

2026-10-26 AUTO-11非默认保存链通过：前台限定/Office/不要求活动，真实GUI草稿不落盘→保存→重开→删除保存；完整偏好/服务精确一致，AUTO与四Follow全程关、generation0。run1旧记录补默认字段的监护误判已正常退出恢复，原失败保留。run2真TrayExit5/5/GPUready/HostExit0，13组保持、五配置原字节及17文件/副本SHA一致，无候选/IPC、正式服务Stopped；FullGpuSnapshotEqual=false。最新恢复权威XisuraApplicationOptionsSave-20261026/candidate-admission/auto-toggle/run2/completed-boundary.json。阶段4仍 **1/6**（03完成；01/02/04/05/06部分完成）。下一自然应用上下文单点；SET-06实机保留退出/重开及Fan/OEM/Turbo/其他AUTO和总验收仍待。不安装发布。 [证据](../../verification/2026-10-26-auto-application-options-save.md)。

2026-10-26 AUTO-11选项增量：范围/目标/活动开关及非默认草稿重开通过，未保存、未启后台、偏好不变；原失败留证。阶段4仍 **1/6**（03完成；01/02/04/05/06部分完成）。下一AUTO关闭下保存非默认规则→删除→立即准确恢复；自然应用触发与原待项保持。见[本轮证据](../../verification/2026-10-26-auto-application-options.md)。SET-06硬件保留退出/重开仍待，不安装发布。

2026-10-26最新：阶段4 **1/6**（03完成；01/02/04/05/06部分完成）。本轮已证AUTO-05～09关闭状态五映射入口、真实idle300+低负载AC→Office:1/Quiet、AUTO-11默认选项下规则新增/草稿/保存/删除。各点立即准确恢复；应用规则范围/目标下拉定位尚待，未算通过。DC游戏历史首退失败/重试HostExit未知保留；最新应用规则run2正常TrayExit5/5、GPUready、HostExit0，13组保持、五配置原字节及17文件/快照SHA一致，无候选、正式服务Stopped。最新权威XisuraDisabledApplicationRule-20261026/candidate-admission/auto-toggle/run2/completed-boundary.json。零产品源码/构建变更。下一定位应用规则组合框真实UIA树/选择模式，再补选项及自然应用上下文单点；不重做已过映射/idle/基础规则链。负载/温控/DC/Follow、Fan/OEM、Turbo子档及实物/用户总验收仍待，不安装发布。 详见[本轮应用规则](../../verification/2026-10-26-auto-application-rule-editor.md)、[真实闲置](../../verification/2026-10-26-auto-real-idle-retry.md)、[五目标映射](../../verification/2026-10-26-auto-disabled-mappings.md)。本条覆盖下方历史接续。

2026-10-26 11:15：AUTO-01启停及退出恢复已通过；阶段4仍 **1/6**，H08c18/18仍Partial。最新恢复权威为XisuraAutoBaselineValidation-20261026/candidate-admission/auto-toggle/run2，原值13/13、17对SHA、HostExit0，无候选。idle/负载/温控/应用及Follow、Fan/OEM/Turbo子档仍待。 详见[本轮证据](../../verification/2026-10-26-auto-baseline-validation.md)。以下为历史记录，由本条覆盖接续位置。

2026-10-23最新：[V35恢复合同](../../verification/2026-10-23-v35-recovery-contract-followup.md)新增STSM开关非对称和ALIB返回分支确证。现有快照已含STSM，不重复加字段；SPL活动值/逆操作和Fan1060写后语义未闭合，AUTO保持关闭。PBO/PPT/MP1当前GUI与正常退出已过，不重做；旧下一仅历史。

2026-10-23：[原生模式与Windows漂移归属](../../verification/2026-10-23-mode-windows-drift-containment.md)已核：模式生产仅MI WMI写入，无OS索引写入归属证据；撤回将fake相邻频率变化视为可认领模式副作用的推论，保留Conflict。新增2/2隔离方法证未归属漂移不覆盖、准确对齐后同父续跑、已验模式不重放；790输入稳定、既有818执行项及17原件不变。生产未改，无需重建／重开候选。最初错误归属假设2失败及一次编译错误留证，不能称产品RED→GREEN。Windows疑点已收口；下一SET-01主动自启开关：鲜读任务／Run原态→正常RunAs候选开启→独立XML→立即关闭复核，不运行任务／登录／重启，SPL／Fan实际效果仍待，不重复已过单元。目标active、阶段4/7，不安装发布。

2026-10-23：[最新只读集成](../../verification/2026-10-23-auto-thermal-readonly-integration.md)已实际运行当前Service与相同GUI：CPU读CO−50／AC4.7GHz／温限99°C、未知OEM保持；自动化页只读／未运行，未启用、未保存或切模式。429读取、正式TrayExit、17原件不变、后台／IPC0。复用本次窗口证据，实际调度／恢复继续待验。

2026-10-23：[温控软件验收](../../verification/2026-10-23-spl-auto-thermal-unit.md)最终10/10。四规则覆盖逐传感器未知／过期、正常对照、15秒softHeat、3秒emergency、30秒冷却及缓存不累计；真实worker／runtime fake集成已证Release拒绝停住、成功先交还EC后Office、Fan页过滤和Disable／End恢复。CPU前置NoMutation分类修复；没有实机调度／温控／EC效果证据，不扩大AUTO各ID通过。下一最新候选只读集成和非游戏触发准入。

2026-10-22新增协议来源：[6仓固定文本审计](../../verification/2026-10-22-new-protocol-sources.md)登记E-2660..2689；18份留存文本Git blob核对一致。V35/V38等平台证据不能解除本机V39/IT5570rev02原值/副作用/精确恢复门槛；V38扩展读0x92仅新候选，未执行。711输入不变，本轮无硬件/构建/测试，auto关闭、候选0。已完成软件单元继续复用，未知不写；唯一阶段4及70ID/用户总验收未过，不安装发布。

2026-10-22 AUTO worker生命周期隔离单元：[报告](../../verification/2026-10-22-auto-worker-lifecycle-unit.md)，最终1/1、711输入零变。真实idle Tick触发Quiet目标、Adaptive归属/WAL、Disable停写、重启用配置但Frozen零TelemetryReads/WriteCount、正式End恢复CPU/Windows两方案/模式/灯光及官方GPU归零；会话Completed、必要步骤Verified、未决归属0，后续Tick无读写。原VF index60=75000，不声称GPU恢复原VF。仅隔离服务测试；auto仍关闭、Recovery=null，无IPC/GUI/实机启用。首次失败为fake fixture默认Diagnosing，补Ready夹具后通过；生产未改。真实非游戏事件准入仍待模式副作用/准确恢复合同审查，未知不写，下一见CURRENT-TASK。
历史审计快照（已由下方AUTO worker lifecycle单元补充）：2026-10-22：[当前自动会话审计](../../verification/2026-10-22-automation-current-session-audit.md)确认旧852E／独立snapshot缺口不是新会话普遍阻断；当前worker→Adaptive Apply→当前session/WAL→Freeze/End恢复链存在。00:41磁盘revision37、Enabled=false、Recovery=null，读前后SHA相同。Disable仅停止后续调度；Adaptive即使页全Keep仍可能切模式。下一补连贯worker空闲触发／停止／退出恢复隔离证据，不直接开实机auto；历史Recovery非空保守拒绝及协议门槛保持。

2026-10-21 23:12：[GPU实时目标单元](../../verification/2026-10-21-gpu-bound-target-unit.md)仅证明自动化关闭时当前模式GPU页启用−1MHz与准确恢复，不代表AUTO触发或全部调度全退出停止完成。父退出观察脚本原失败保留；当前模式／14配置／原会话均已后验，候选0。键盘／跨模式与历史独立自动快照语义继续按各ID保留。

2026-10-21 follow-enable guard：已登记E-2237..2317（2报告／1设计／1索引／77附件，SHA零错），见[单元报告](../../verification/2026-10-21-follow-enable-guard-unit.md)。最终UI定向测试10/10通过，709项输入执行期间不变。纯软件修复覆盖同页代次、同snapshot logical-native、连接、AUTO持续门禁及Stop；有效GPU等待保留原证据并结束两轮fresh poll至最新值，unknown／expired／reconnect重建不重放。普通GPU候选只读实窗148次getDeviceState、正式退出通过，17原件不变、候选0。此证据不升级AUTO真实调度、完整阶段4或70 ID验收。下次实机前按实时resolver绑定key/slot，旧journal不作实时identity。


本轮已登记E-2057..2116：5报告／1设计／1索引／53附件，SHA零错；索引在C:/Users/Administrator/AppData/Local/Temp/XisuraGpuFollowLive-20261021/attachment-index.csv。最终10/10与普通GPU实窗／193只读请求／正式退出有证；708输入、17原件、255旧注册证据零变，仅2产物变化，保留必要失败／源码／回退证据；清理本次生成的空stderr。三路6.1 Sol任务均已交付，无待等后台代理；完整阶段4／70ID／用户总验收仍未完成，不安装发布。

2026-10-21 18:18 root实窗补证：[本单元交付](../../verification/2026-10-21-gpu-external-mode-follow-unit.md)：普通GPU页面／正式托盘退出完成；193请求全部只读，708输入／17原件／255旧注册附件零变，候选0。10/10为软件证据，实际GPU跟随／数值恢复仍待。下一步转设置页可靠观察切片，唯一阶段4 active。

2026-10-21本轮增量：GPU外部模式producer已补，稳定新鲜读回触发仅GPU的ModeFollow；自动化启用时不发此跟随请求，手动操作/退出取消旧目标。本轮隔离测试10/10通过，尚待root验证当前候选实际UI、GPU应用及正式退出恢复；没有据此认定AUTO启用、真实调度或活动停止通过。见[设计](../../superpowers/specs/2026-10-21-gpu-external-mode-follow.md)、[修前producer审计](../../verification/2026-10-21-gpu-follow-producer-audit.md)、[恢复准入](../../verification/2026-10-21-gpu-follow-restore-admission.md)、[独立getter与原权威复用](../../verification/2026-10-21-gpu-independent-reuse-map.md)。原AUTO待项、验收及E号保留。

2026-10-21 17:30：ModeFollow准备阶段不再误记人工模式／关闭自动化；该分支真实RED后通过，原字段归属／WAL及PresetUse保持。[本单元](../../verification/2026-10-21-mode-follow-no-mode-write-unit.md)。没有实际启用worker；AUTO各ID和活动跟随退出仍待，零写空操作／只读host不能代验。CPU／Fan未知协议不开放。

2026-10-21协议研究：root＋6.1 Sol确认第三方启动清风扇目标、信号退出清零、NVML reset等行为，均不能补造本项目缺失的原始归属/默认记录或证明所有崩溃恢复。旧记录保持原案，不迁新epoch、不借初始化前零值或第三方默认转Released。见[整合决定](../../verification/2026-10-21-github-protocol-research.md)。本轮未启用任何跟随/调度，无新生命周期通过声明。

2026-10-21：当前候选真实后台自动化页只读检查、正式退出、独立后验两轮零差异通过，14配置不变，未启用跟随或调度。遗留Recovery拒绝的软件修复现有实际正常会话集成证据；未向实机注入旧Recovery。见[本轮记录](../../verification/2026-10-21-current-candidate-live-lifecycle.md)。历史独立恢复依据缺口、未证明条件触发与最终验收继续保留，不能把空闲态当全部自动化生效。

2026-10-21：当前候选自动化页只读导航有UIA记录；配置保持关闭且哈希不变，本轮未注入遗留配置、开启自动化或变更跟随。整轮退出因灯光冲突未完成。见[本轮实际证据](../../verification/2026-10-21-elevated-host-ui-exit-conflict.md)。

2026-10-20 18:30：遗留自动化Recovery入场缺口已修：新会话捕获/managed手动写入前拒绝，晚到prepare保留原override与原案；原生产红→最终6/6、0跳过（中间两次fixture/旧预期失败保留）。当前XisuraLegacyAdmission-20261020/gui-smoke/build.json（8产物，仅Service/Service.Tests DLL变化）、sources.csv（45源码）、after-boundary.json；14配置/原三日志不变，原25c6会话Completed/5Verified/字段未决0，无候选/pipe，109停禁用。未实机写；新Service提权后台及实窗集成被自动审批blocked by policy拒绝，整条命令未执行、未绕过，不能沿用17:36离线Fan窗冒充本轮集成。见2026-10-20-legacy-adaptive-admission.md。旧producer缺设备/会话/boot/电源归属，不猜恢复；PBO已有协议/历史往返，不再笼统归为未知OEM。下一调用边界复核、当前候选集成及集中物理待验；唯一阶段4未通过，不安装发布。

2026-10-20 15:44：遗留独立自动化Recovery阻断修复通过：有效Enable拒绝、Disable保留、两个worker及自动提交/重核暂停；3新＋7原共10方法通过，红失败保留。实际新候选四页只读/正式退出通过，sessiona05fd164-7559-410d-978f-45ac2a9d0092 Completed/5Verified/字段未决0，host exit0、全量后验零差异、14配置准确一致。见 ../../verification/2026-10-20-adaptive-legacy-recovery-guard.md。当前XisuraAdaptiveLegacyGuard-20261020/gui-smoke/build.json（8产物）/sources.csv（40源码）；仅Service和Service.Tests DLL变化，无安装发布。下一SET-03托盘图标/SET-05离线客户端安全证据，FAN-07拒绝分支；旧快照自动恢复、未知协议及物理/禁测仍待，唯一阶段4未通过。

增量：真实Adaptive正常/未决producer归属和已知模式/CO/Windows单父批恢复、篡改保留原案及两个freeze门槛4方法已过；仅测试DLL更新，其余七产物一致。第1行工作已有相应范围证据，未知协议、多父与独立自动快照语义继续保留。当前XisuraKnownPriorRecovery-20261020/build.json（8产物）/sources.csv（31相关源码）；下一核对灯光Follow启用的实际入口是否会改整机模式，确认只灯光后才允许单点退出验收。见 ../verification/2026-10-20-prior-real-producer-recovery.md。

12:50：AUTO前台消失/重现grace与完整退出freeze共3隔离方法已通过，见 ../../verification/2026-10-20-selector-and-follow-software.md；有效Enabled/意图旧7方法沿用。真实触发/停止/恢复尚未验，不启用真实自动化或把fake当实机。

2026-10-19纯软件复核关联AUTO-01/05..09：root确认SetConfigurationAsync先按原Enabled校验再套Enable意图，可绕过电池Turbo限制；[定位](../parallel/luna-max-stage5/automation-software-review.md)。尚未修复/运行对应测试，不启真实自动化；纯软件与实机分开收尾。

阶段2只读页面已实际开窗检查；阶段5最终功能闭合尚未开始。只读/断线/重连状态实窗已核对；不代表真实自动调度已通过。各页预设记录分别归对应页。

公共依赖：[当前恢复任务](../CURRENT-TASK.md)、[主计划](../../superpowers/plans/2026-10-17-product-completion-master.md)、[只读七页](../../verification/2026-10-17-candidate-page-inspection.md)、[两项展示修复](../../verification/2026-10-17-stage2-closure.md)。

每项状态：历史证据已登记；最新完整候选未结案。保留原文时点；旧“最终安装版待”须遵守先验收、再安装的总门槛。

## AUTO-01 自动：启用/关闭

2026-10-26最新：正式GUI启用/关闭及准确退出恢复通过；启停1275.2798ms、Completed5/5/GPUready、HostExit0、13/13与17对SHA。触发/Follow未验；旧下列“尚未实机启用”仅历史。权威与失败保留见[基准模式校验修复](../../verification/2026-10-26-auto-baseline-validation.md)。

历史审计快照（已由下方AUTO worker lifecycle单元补充）：2026-10-22：[当前自动会话审计](../../verification/2026-10-22-automation-current-session-audit.md)确认旧852E／独立snapshot缺口不是新会话普遍阻断；当前worker→Adaptive Apply→当前session/WAL→Freeze/End恢复链存在。00:41磁盘revision37、Enabled=false、Recovery=null，读前后SHA相同。Disable仅停止后续调度；Adaptive即使页全Keep仍可能切模式。下一补连贯worker空闲触发／停止／退出恢复隔离证据，不直接开实机auto；历史Recovery非空保守拒绝及协议门槛保持。

- 接口/范围：`adaptiveAutomation` 需连接和恢复完成
- 已到步骤与原验收：worker idle触发→Adaptive/WAL→Disable/Frozen→End恢复的隔离链1/1；自动化当前关闭，Recovery=null。
- 当前步骤：隔离worker生命周期链已通过；尚未做IPC/GUI/实机启用。
- 未完成/下一步：隔离worker链已通过；真实非游戏事件准入、模式副作用与精确恢复合同仍待root审查。未知不写，不启用实机auto；按CURRENT-TASK。
- 对应附件：原验收内链接及[evidence.csv](../evidence.csv)按本页或报告名查找。

## AUTO-02 自动：安静优先策略

- 接口/范围：`QuietFirst`
- 已到步骤与原验收：选择/保存逻辑回归有；实际响应/恢复待。
- 当前步骤：隔离worker idle触发及共享生命周期链1/1通过；真实调度仍待准入。
- 未完成/下一步：真实非游戏事件是否准入，按模式副作用/准确恢复合同评估；unknown不写，按CURRENT-TASK。
- 对应附件：原验收内链接及[evidence.csv](../evidence.csv)按本页或报告名查找。

## AUTO-03 自动：均衡自适应策略

- 接口/范围：`BalancedAdaptive`
- 已到步骤与原验收：同上。
- 当前步骤：隔离worker idle触发及共享生命周期链1/1通过；真实调度仍待准入。
- 未完成/下一步：真实非游戏事件是否准入，按模式副作用/准确恢复合同评估；unknown不写，按CURRENT-TASK。
- 对应附件：原验收内链接及[evidence.csv](../evidence.csv)按本页或报告名查找。

## AUTO-04 自动：响应优先策略

- 接口/范围：`ResponseFirst`
- 已到步骤与原验收：同上。
- 当前步骤：隔离worker idle触发及共享生命周期链1/1通过；真实调度仍待准入。
- 未完成/下一步：真实非游戏事件是否准入，按模式副作用/准确恢复合同评估；unknown不写，按CURRENT-TASK。
- 对应附件：原验收内链接及[evidence.csv](../evidence.csv)按本页或报告名查找。

## AUTO-05 自动：AC 办公目标映射

2026-10-26最新：关闭AUTO真实GUI映射2→1→2编辑/保存/恢复、generation0及13组控制保持已证；五配置原字节恢复。正常TrayExit5/5及HostExit0。 真实触发仍待，本条覆盖下方旧“未做GUI入口”描述。见[逐点记录](../../verification/2026-10-26-auto-disabled-mappings.md)。

- 接口/范围：`AcOffice` 预设键
- 已到步骤与原验收：编辑/保存回归有；自动应用与恢复待。
- 当前步骤：阶段5有效Enabled/意图及修订校验已修；6新＋原handoff1共7方法通过，事务失败保原配置，实机触发/停止/恢复仍待。
- 未完成/下一步：真实非游戏事件是否准入，按模式副作用/准确恢复合同评估；unknown不写，按CURRENT-TASK。
- 对应附件：原验收内链接及[evidence.csv](../evidence.csv)按本页或报告名查找。

## AUTO-06 自动：AC 游戏目标映射

2026-10-26最新：关闭AUTO真实GUI映射2→1→2编辑/保存/恢复、generation0及13组控制保持已证；五配置原字节恢复。正常TrayExit5/5及HostExit0。 真实触发仍待，本条覆盖下方旧“未做GUI入口”描述。见[逐点记录](../../verification/2026-10-26-auto-disabled-mappings.md)。

- 接口/范围：`AcGame` 预设键
- 已到步骤与原验收：同上；游戏测试暂缓。
- 当前步骤：阶段5有效Enabled/意图及修订校验已修；6新＋原handoff1共7方法通过，事务失败保原配置，实机触发/停止/恢复仍待。
- 未完成/下一步：真实非游戏事件是否准入，按模式副作用/准确恢复合同评估；unknown不写，按CURRENT-TASK。
- 对应附件：原验收内链接及[evidence.csv](../evidence.csv)按本页或报告名查找。

## AUTO-07 自动：AC 狂飙目标映射

2026-10-26最新：关闭AUTO真实GUI映射2→1→2编辑/保存/恢复、generation0及13组控制保持已证；五配置原字节恢复。正常TrayExit5/5及HostExit0。 真实触发仍待，本条覆盖下方旧“未做GUI入口”描述。见[逐点记录](../../verification/2026-10-26-auto-disabled-mappings.md)。

- 接口/范围：`AcTurbo` 预设键
- 已到步骤与原验收：配置安全门沿用；温控规则四方法及worker释放／过滤／退出fake集成已通过。实机遥测、触发及EC效果仍待。
- 当前步骤：阶段5有效Enabled/意图及修订校验已修；6新＋原handoff1共7方法通过，事务失败保原配置，实机触发/停止/恢复仍待。
- 未完成/下一步：真实非游戏事件是否准入，按模式副作用/准确恢复合同评估；unknown不写，按CURRENT-TASK。
- 对应附件：原验收内链接及[evidence.csv](../evidence.csv)按本页或报告名查找。

## AUTO-08 自动：DC 办公目标映射

2026-10-26最新：关闭AUTO真实GUI映射1→2→1编辑/保存/恢复、generation0及13组控制保持已证；五配置原字节恢复。正常TrayExit5/5及HostExit0。 真实触发仍待，本条覆盖下方旧“未做GUI入口”描述。见[逐点记录](../../verification/2026-10-26-auto-disabled-mappings.md)。

- 接口/范围：`DcOffice` 预设键
- 已到步骤与原验收：电池现场应用/恢复待。
- 当前步骤：阶段5有效Enabled/意图及修订校验已修；6新＋原handoff1共7方法通过，事务失败保原配置，实机触发/停止/恢复仍待。
- 未完成/下一步：真实非游戏事件是否准入，按模式副作用/准确恢复合同评估；unknown不写，按CURRENT-TASK。
- 对应附件：原验收内链接及[evidence.csv](../evidence.csv)按本页或报告名查找。

## AUTO-09 自动：DC 游戏目标映射

2026-10-26最新：关闭AUTO真实GUI映射2→1→2编辑/保存/恢复、generation0及13组控制保持已证；五配置原字节恢复。首退失败、同会话重试恢复，后台退出码未知。 真实触发仍待，本条覆盖下方旧“未做GUI入口”描述。见[逐点记录](../../verification/2026-10-26-auto-disabled-mappings.md)。

- 接口/范围：`DcGame` 预设键
- 已到步骤与原验收：电池现场应用/恢复待，游戏测试暂缓。
- 当前步骤：阶段5有效Enabled/意图及修订校验已修；6新＋原handoff1共7方法通过，事务失败保原配置，实机触发/停止/恢复仍待。
- 未完成/下一步：真实非游戏事件是否准入，按模式副作用/准确恢复合同评估；unknown不写，按CURRENT-TASK。
- 对应附件：原验收内链接及[evidence.csv](../evidence.csv)按本页或报告名查找。

## AUTO-10 自动：候选条件

- 接口/范围：策略阈值/过滤
- 已到步骤与原验收：源码回归及AUTO-01共享worker idle Tick生命周期隔离1/1；当前实际auto仍关闭，未做IPC/GUI/实机启用。
- 当前步骤：隔离worker idle触发及共享生命周期链1/1通过；真实调度仍待准入。
- 未完成/下一步：真实非游戏事件是否准入，按模式副作用/准确恢复合同评估；unknown不写，按CURRENT-TASK。
- 对应附件：原验收内链接及[evidence.csv](../evidence.csv)按本页或报告名查找。

## AUTO-11 自动：应用规则

2026-10-26最新：关闭状态默认选项规则新增/草稿/保存/删除、13组保持及原配置恢复已证；范围/目标组合框及活动选项、实机应用触发仍待。本条覆盖下方旧未做GUI描述。见[应用规则单点](../../verification/2026-10-26-auto-application-rule-editor.md)。

- 接口/范围：目标程序与前台条件
- 已到步骤与原验收：源码回归及AUTO-01共享worker idle Tick生命周期隔离1/1；当前实际auto仍关闭，未做IPC/GUI/实机启用。
- 当前步骤：隔离worker idle触发及共享生命周期链1/1通过；真实调度仍待准入。
- 未完成/下一步：真实非游戏事件是否准入，按模式副作用/准确恢复合同评估；unknown不写，按CURRENT-TASK。
- 对应附件：原验收内链接及[evidence.csv](../evidence.csv)按本页或报告名查找。

## AUTO-12 自动：空闲计时

历史审计快照（已由下方AUTO worker lifecycle单元补充）：2026-10-22：[当前自动会话审计](../../verification/2026-10-22-automation-current-session-audit.md)确认旧852E／独立snapshot缺口不是新会话普遍阻断；当前worker→Adaptive Apply→当前session/WAL→Freeze/End恢复链存在。00:41磁盘revision37、Enabled=false、Recovery=null，读前后SHA相同。Disable仅停止后续调度；Adaptive即使页全Keep仍可能切模式。下一补连贯worker空闲触发／停止／退出恢复隔离证据，不直接开实机auto；历史Recovery非空保守拒绝及协议门槛保持。

- 接口/范围：`IdleSeconds`
- 已到步骤与原验收：源码回归及AUTO-01共享worker idle Tick生命周期隔离1/1；当前实际auto仍关闭，未做IPC/GUI/实机启用。
- 当前步骤：隔离worker idle触发及共享生命周期链1/1通过；真实调度仍待准入。
- 未完成/下一步：真实非游戏事件是否准入，按模式副作用/准确恢复合同评估；unknown不写，按CURRENT-TASK。
- 对应附件：原验收内链接及[evidence.csv](../evidence.csv)按本页或报告名查找。


