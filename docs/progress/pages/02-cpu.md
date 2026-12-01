# 性能与CPU：逐功能进度

2026-10-25：回滚归属修复已集成新正式候选，零写实窗/两次只读IPC/正常TrayExit通过；PPT本轮鲜读120W保持，未回写旧65W。明确Balanced方案六索引、CO八核−50、GPU0、橙色灯光保持；新权威边界见[集成报告](../../verification/2026-10-25-native-rollback-integrated-gui.md)。阶段4仍1/6，H08c仍10/18流程观察，跨native/Fan/OEM及实体效果待验；本轮不新增调节效果通过。

2026-10-25：[六个Balanced槽2同值Use](../../verification/2026-10-25-home-baseline-slot2-same-value.md)均已观察，第三单元70/70控制匹配、正常TrayExit。Office偏好槽记忆3→2在退出后恢复原SHA，晚于单点；H08c暂记6/18流程观察，不代表其余12项、模式效果或完整恢复。阶段4为1/6，仅LIFE4-03完成；−30绑定及Fan/OEM仍待。

2026-10-25：[V35本机−30退出配置暂存](../../verification/2026-10-25-v35-staged-exit-defaults.md)生产loader及外机拒绝已证；配置仍未激活，当前键实际绑定/退出链待验。旧session `e7ddb8e4-516a-4f48-8178-d5c5c665624f`真实worker Completed/5Verified、Host exit0；最新GUI另有正常TrayExit/Completed/全部Verified/Host exit0及退出后CPU tuning对象一致证据，未执行新CPU数值测试。旧GUI精确终止不是正常退出。

2026-10-24：[CPU08-S4控件保存与跨进程重开](../../verification/2026-10-24-curve-preset-gui-roundtrip.md)当前候选离线fixture通过；实际保存文件无CO命令，17原件/备份精确恢复，复用824输入/895GUI核SHA、无构建/新测试/硬件写。fixture遥测非实机读值；最终候选回归、主队列H08b3/c及总验收仍待，不安装发布。

2026-10-24：[CPU08-S0～S3预设BIOS意图](../../verification/2026-10-24-curve-preset-bios-intent.md)已修复/最终10/10/普通离线实窗退出，824输入/895GUI核SHA、17原件保持、控制写0；S4控件保存重开仍待。旧候选不冒充本修复最新产物；本单元候选依赖保留供回退/在线准入。主队列H08b3/c未通过，不调参、不安装发布。

2026-10-24：[A部分本机基准](../../verification/2026-10-24-partial-scheduling-baseline.md)：部分基准coverage、未知显示、显式编辑/保存重试及高级source/target分离已贯通；最终10/10、普通无fixture离线CPU未知行已验。写范围及恢复门不放宽，在线捕获/应用仍待。

下方带日期记录保留历史，不覆盖本增量。

2026-10-24：[基准异常处理与合同审查](../../verification/2026-10-24-scheduling-baseline-invalid-file.md)：部分基准不能只放宽SPL/SPPT：45/65参考draft可能污染未知显示/保存；先贯通coverage设计。原schema1门保持。

2026-10-24新增：[92／I2EC实机只读](../../verification/2026-10-24-v35-i2ec-mutex.md)：诊断ISA mutex修正后仍不一致，旧结果原因未定；手册未给翻译合同。参数写0/17边界保持，不新增本页功能通过，不试替代地址、80/1060/93。

2026-10-24新增：[92／I2EC实机只读](../../verification/2026-10-24-v35-dual-read.md)：同数值84xx在E4/F0/RGB不一致，不承认地址等价；参数写0/17边界保持，不新增本页功能通过，不重跑80/1060或试写93。

2026-10-24新增：[扩展状态机／PMC1邮箱](../../verification/2026-10-24-v35-extended-state.md)：92读／93任意字节写的局部合同已静态核；外部端口配置与准确逆操作未通过。下一仅92/I2EC独立只读对照，不重跑80/1060、不开放93。

2026-10-24新增：[标准EC对照及E4保存态](../../verification/2026-10-24-v35-read-crosscheck.md)：80首读超时/未进入92，独立状态0、参数写0、边界保持；E4整字节枚举/内部清除仅静态通过，F4/F6准确恢复仍待，不新增本入口实机通过。

2026-10-24新增：[V35精确EC样本](../../verification/2026-10-24-v35-local-package.md)来源已闭合；标准EC→84xx仅有静态链，运行时绑定/准确恢复仍未证。Fan1060及OEM副作用不新增通过，不重复实机点。

2026-10-24最新：[新来源/上游驱动窄审](../../verification/2026-10-24-v35-new-source-contracts.md)已冻结；Linux fn23仅声明，fn22读实温，模式重放不等于OEM关联值准确恢复；不同平台IT5570不可移用1060。未新增适用逆操作/映射事实，CPU01不借CPU16结案，Fan/AUTO门槛保持。无生产/构建/硬件操作，811输入/17边界保持；已过数值点不重复。

2026-10-24最新：[逐核CO数值实机](../../verification/2026-10-24-co-percore-gui-lifecycle.md)两点通过：八核−50中仅核心1−49→立即−50；新会话−49→立即正式退出→八核−50，独立完整后验/14配置保持，Completed/5Verified/归属清。当前CO/EDC/TDC入口不重复，最终候选/用户总验收仍待。下一GPU02支持范围显示只读准入；SPL/Fan/AUTO保留协议门，无据不调用/重写。阶段4/7，不安装发布。

2026-10-24最新：[EDC实机GUI及退出恢复](../../verification/2026-10-24-edc-gui-lifecycle.md)两点通过：160000→159999→立即160000；另会话159999→正式退出→160000，独立PM及完整后验/14配置保持，Completed/6Verified/owner清。复用候选未重建，EDC/TDC不重复。下一SPL准确活动值/保存状态/逆操作，仅沿新增明确入口；Fan/AUTO/SET04/逐核及最终总验收仍待，阶段4/7、不安装发布。

2026-10-24最新：[EDC独立标量](../../verification/2026-10-24-edc-direct-scalar.md)固定来源/原始160000mA、独立3D无fallback合同及10/10软件通过；新候选EDC160A可编辑、VRM只读，正式退出/独立完整后验/14配置保持。尚未数值实写，下一逐点立即恢复与非原值退出；TDC已过不重复，SPL/Fan/AUTO等保留，阶段4/7、不安装发布。

2026-10-23最新：[TDC实机GUI及退出恢复](../../verification/2026-10-23-tdc-gui-lifecycle.md)两点通过：108000→107999→立即108000；新会话107999→正式退出→108000，独立PM和完整后验/14配置保持，Completed/6Verified/owner清。无重建；不重复本入口。下一EDC原始PM整数mA一致性准入，仍只读；SPL/Fan/AUTO等保留，阶段4/7、最终总验收待，不安装发布。

2026-10-23最新：[TDC独立标量](../../verification/2026-10-23-tdc-direct-scalar.md)软件合同已实现，最终10/10；初RED误跑11方法偏差保留。新GUI/host实际只读查看TDC108A可编辑，VRM/EDC只读；正式退出及完整后验保持，未实写TDC。下一同一新候选TDC数值点及立即准确恢复准入，不能记实写通过。SPL/Fan/AUTO等未缩减，阶段4/7、不安装发布。

2026-10-23最新：[CO编辑方式实窗](../../verification/2026-10-23-co-editor-mode-gui.md)两点选择及逐点立即恢复全核通过；八核CO−50保持、无硬件归属/batch，正式退出及完整后验保持。只证编辑方式，不是逐核数值修改或恢复BIOS。CPU-01基本OEM温度墙不与CPU-16 MP1合并。下一TDC/EDC精确协议/单位/逆值合同；6B查证无新增可靠语义，不再循环。SPL/Fan/AUTO及总验收保持待，阶段4/7、不安装发布。

2026-10-23最新：[V35恢复合同](../../verification/2026-10-23-v35-recovery-contract-followup.md)新增STSM开关非对称和ALIB返回分支确证。现有快照已含STSM，不重复加字段；SPL活动值/逆操作和Fan1060写后语义未闭合，AUTO保持关闭。PBO/PPT/MP1当前GUI与正常退出已过，不重做；旧下一仅历史。

2026-10-23最新：[PPT/MP1可写GUI与退出](../../verification/2026-10-23-ppt-mp1-gui-lifecycle.md)两项均通过，连同PBO补齐三项当前GUI/归属/非原值正常退出。仅目标字段/NativeMode=null，完整后验保持，14配置不变/3journal正常前进、候选0。首轮观察脚本失败保留且准确恢复；以下旧待办已由本段及70ID清单覆盖。

2026-10-23最新：[PBO可写GUI与退出](../../verification/2026-10-23-pbo-gui-lifecycle.md)两点通过；批仅PBO/NativeMode=null，1→2→立即1与2→正式退出→1独立核验，Completed/6Verified/owner清、14配置及其他控制保持。CPU-20当前入口闭合；该历史轮尚未验CPU-12，其GUI/非零退出现已由上方PPT报告闭合，旧PPT漂移不归因。下一以CURRENT-TASK为准，以下旧下一仅历史。

2026-10-23增量：[SMU跨进程互斥](../../verification/2026-10-23-smu-pci-mutex.md)确证缺陷已修，最终9/9；新后台CPU页实际只读/正式退出及四次PPT65、PBO1已核，39读取、17原件/候选0。未调参数，旧120→65归属及PBO可写/退出仍待；下一按页首CURRENT-TASK。

2026-10-23当前：[PBO可见只读行](../../verification/2026-10-23-pbo-visible-readonly-runtime.md)已实际滚到/截图，ValueBox1×与独立PBO一致，禁写是strictreadonly设计；不证明可调节/归属/退出。额外PPT120→65、后轮65保持未归属，不盲恢复历史120；41请求全只读/17原件保持/候选0。下一PPT数据来源/时序及fresh准入，只读不写；旧下一不覆盖当前任务。

2026-10-23唯一当前：当前状态以[70ID清单](../CURRENT-ACCEPTANCE.csv)为准。CPU-04/05选择器快输入已修且离线真实红绿；CPU-08全核GUI/IPC、方式保持及本机−30退出/立即恢复−50已实机通过；仅沿用BIOS/方式切换未证语义保留。MP1/PPT仅有效寄存器/立即恢复已过，可写GUI/非零退出仍待；PBO已有历史协议，当前可见UI/owner/退出待。CPU-07现存方案只读准入已完成：仅一个平衡方案/无往返目标，未创建/切换；实际往返仍待。下一按CURRENT-TASK，不重做已过CPU单点。

## 历史增量（旧下一已由当前清单覆盖）

2026-10-23：[最新只读集成](../../verification/2026-10-23-auto-thermal-readonly-integration.md)已实际运行当前Service与相同GUI：CPU读CO−50／AC4.7GHz／温限99°C、未知OEM保持；自动化页只读／未运行，未启用、未保存或切模式。429读取、正式TrayExit、17原件不变、后台／IPC0。复用本次窗口证据，实际调度／恢复继续待验。

2026-10-23最新：[PPT实机单点](../../verification/2026-10-23-v35-ppt-roundtrip.md)通过：新鲜Balanced／PPT120W，独立120→119→检测完立即120→正式End后120；其他PM限制／模式不变，独立11组控制及14配置保持。同会话Completed／5Verified／GpuReady／未决0／后台0；783输入／13产物／10源码冻结／813执行项root核验。无新构建或测试方法，不重做此单点。下一准确17原件边界必须用XisuraV35PptRoundtrip-20261023-completion/boundary.json；旧retry4边界仅历史，不能回退journal。下一SPL三路有效限制／保存值／CMEN恢复合同→Fan→自动化。仅有效寄存器往返及立即恢复通过，可写GUI／非零PPT退出恢复仍待；唯一阶段4、70ID和用户总验收未过，不安装发布。

2026-10-23最新：[PPT独立准入与范围](../../verification/2026-10-23-v35-ppt-admission.md)软件单元完成：仅已验证V35／PM540105开放单PPT45–120W／0.001W，准确恢复域独立；PPT升功耗及批前缀温度保护、父摘要反馈与页面刻度已接通，aggregate／OEM仍只读。最终10不同方法通过，783输入／13产物／22旧冻结／10新源码／17原件核验；最新候选CPU高级页已看图，439请求全只读、正式TrayExit成功、独立11组控制及14配置不变，后台0。本次Balanced／PPT120是新鲜实测，不写回历史65。下一PPT单点及立即准确恢复→SPL→Fan→自动化；实机PPT写入／可写GUI仍待。唯一阶段4、70ID及用户总验收未过，不安装发布。

2026-10-22最新：[MP1实机单点](../../verification/2026-10-22-v35-mp1-roundtrip.md)通过：当前Balanced／PPT65W，独立MP1 99→98→检测后立即99→正式End后99；其他限制及模式不变，同会话Completed／5Verified／无归属未决／后台0，独立10控制组及14配置保持。root核783输入／13产物／22冻结／811执行项／17原件一致，无新构建或测试方法。retry3因fresh模式已变化在Begin前安全拒绝，保留失败；retry4按当前模式执行，未切回历史Turbo。

下一准确边界必须用XisuraV35Mp1Roundtrip-20261022-retry4-completion/boundary.json；顺序PPT范围依据／SPL附加状态→Fan→自动化。仅证明温限有效寄存器往返与立即准确恢复，不证明负载稳定性、可写GUI或非零温限退出恢复；CPU-01..03、完整70ID及唯一阶段4仍未整体通过，不安装发布。

2026-10-22最新：[MP1能力反馈修复](../../verification/2026-10-22-v35-mp1-capability.md)已闭合：父SMU保留独立MP1权限，aggregate／PPT／OEM仍只读；最终Service5＋UI6＝11方法通过（筛选误计超10上限，偏差及原失败保留）。最新host重建与实际CPU高级／Fan窗口、正式TrayExit完成，162请求全读取，783输入／13产物／22冻结／17原件root核验一致，GUI／host／IPC0。本轮无性能控制写；两次独立EDC均160001mA，相对历史160000的差异保留，未回写。

两次MP1实机尝试均未真正写98：retry1因宿主依赖冲突未发请求；retry2被父SMU错误降级拒绝／NoMutation。各自独立后验Completed／5Verified／14配置不变／后台0；原失败不覆盖。下一使用retry2-completion/boundary.json当前17边界、新783输入与新产物重建预执行清单，fresh准确试前值及恢复准入后仅MP1 99→98→立即恢复99／独立确认，再PPT范围／SPL→Fan。唯一阶段4、完整70ID及用户总验收未通过，不安装发布。

2026-10-22最新：[Completed跨BIOS交接](../../verification/2026-10-22-completed-firmware-transition.md)修复并通过10关键方法及最新后台只读实采；783输入／13产物／21冻结／17原件核验一致。温限99→98实机流程在Begin前误拒，未写98；修复用旧完整归档SHA绑定新fresh基线，不重放旧V39数值。CPU-01..03及非零温限效果／即时和退出恢复仍待，下一以新产物重新准备单点流程；其他已证点不重复。

2026-10-22 MP1附件已闭合E-3199–3356（158项），root独立核SHA／长度、20冻结及782集成输入一致；10关键方法和最新只读集成有效。本机温限99°C／PPT120W未改，下一仅单独实机温限准入与立即恢复；CPU-01..03未整体验收通过。

2026-10-22当前：[MP1独立准入](../../verification/2026-10-22-v35-mp1-admission.md)10关键方法及最新host只读集成通过；779服务／782集成输入稳定、17原件不变、host0。仅本机已证V35／PM540105 MP1 raw可写，原值99°C；PPT120W及OEM／aggregate仍只读。派发强制fresh、生命周期撤权、批次前缀升限热保护、取消传播及NoMutation拒绝已验证。CPU-01..03实机调节／立即恢复未验，下一按CURRENT-TASK单独温限单元→PPT范围依据／SPL；不重复旧页面或已过GPU灯光验收，不安装发布。

2026-10-22当前：[逐字段页面接入](../../verification/2026-10-22-v35-scalar-ui.md)完成10/10；最新候选高级区域实际显示PPT120 W／MP1 99°C，未知保留、只读禁用及正常退出通过，443请求纯读／17原件不变。CPU-01..03：页面／隔离分项通过，实机调参与立即恢复未通过，不能整体结案。下一direct范围／准入（120 W高于现45–75编辑范围，不直接降75作小步测试）→SPL；不重复当前有效测试／实窗，生产guard未开。

2026-10-22本单元附件已登记E-2984–3130：147附件、28纠正冻结项、716输入及17原件root独立核验一致。最终10/10与最新host只读有效；下一页面逐字段接入与实机恢复准入。冻结路径脚本初错、补齐及失败测试记录保留，不重复构建／已过测试；CPU-01..03实机验收状态不变。

2026-10-22当前：[独立PPT／MP1温限事务](../../verification/2026-10-22-v35-direct-limits.md)后台已接，Hardware2＋Service8＝10/10、716输入稳定；首次baseline、Official中断／退出／pending恢复与别名归属已隔离验证。最新host实读PPT120W／温限99°C，scalar step0.001／1且只读，17原件不变。CPU-01..03实机效果／准确恢复未通过；下一页面逐字段能力／候选集成准入→SPL，不整体解锁Advanced、不重复已过点。

2026-10-22下一：已证V35 FPPT／温限命令为MP1 3E／3F。优先评估直接有效限制路径，复用WAL／会话恢复而不写OEM保存字节；尚未实现／实机调参。SPL附加状态单列，原guard及CPU-01..03待验不变。

2026-10-22最新：[540105有效字段读取](../../verification/2026-10-22-v35-pm-prefix.md)已接生产及只读实采，PPT120W／TDC108A／EDC160A／温限99°C；SPL／FPPT等未知不填充。BOOL＋完整回包校验已修，最终9/9、713输入无变、17原件未变、host退出；OEM／高级写仍锁。CPU-01..03尚未通过调参／恢复验收；下一成熟PPT getter归属／精度→WAL／双层恢复→SPL，既有读取证据复用。下方未修复状态为历史。

2026-10-22实采增量：[PM单次原始快照](../../verification/2026-10-22-v35-pm-prefix.md)完整256字节及64槽位型已独立核对，17原件未变，无性能setter。当前未认证有效限制布局，尤其62读到47不能直接套旧EDC映射；短回包成功判定缺口已定位、未修复。原配置留档／有效getter／逐操作WAL／双层恢复分别记账，不将原始快照算CPU-01..03通过。

2026-10-22最新：[OEM启动原配置留档](../../verification/2026-10-22-oem-session-capture.md)已接入新会话及原子session存储；Preparing／Active不重采，未知不填零，7字段完整性与时间受校验。最终10/10／713稳定，只读实采成功。有效限制getter、逐操作WAL、93恢复及OEM实机验收仍待；guard未开放，不将本项误记为CPU整页通过。

2026-10-22增量：[严格PM元数据](../../verification/2026-10-22-v35-pm-metadata.md)确认实际540105，现有540108限定导致拒绝；查询及地址完整成功。原配置92读取已接入，下一有效getter→事务／WAL→FPPT／CTCL双层恢复；SPL附加状态后续。未改生产或写性能值，未将槽位猜测记作通过。E-2798–2808。

2026-10-22 V35接续：[正式原配置读取器](../../verification/2026-10-22-v35-resume-unit.md)已接显式诊断并实机成功，CMEN关闭、保存SPL/FPPT/CTCL=0，ITSM1/STSM0；零不当有效限制显示。两个分组读取测试及相关联合9/9、兼容1/1通过；CO−50及Windows读回未改变。原OEM配置getter缺口已取得具体进展，下一CPU事务原配置捕获/WAL及FPPT/CTCL双层恢复；SPL额外状态仍待。BIOS差异不单独拒绝，原硬件调参边界保持。下方V39专属限制为历史，不重复同仓检索或此轮探针。

2026-10-22新增协议来源：[6仓固定文本审计](../../verification/2026-10-22-new-protocol-sources.md)登记E-2660..2689；18份留存文本Git blob核对一致。V35/V38等平台证据不能解除本机V39/IT5570rev02原值/副作用/精确恢复门槛；V38扩展读0x92仅新候选，未执行。711输入不变，本轮无硬件/构建/测试，auto关闭、候选0。已完成软件单元继续复用，未知不写；唯一阶段4及70ID/用户总验收未过，不安装发布。

2026-10-22：[页级模式跟随单元](../../verification/2026-10-22-page-mode-follow-unit.md)完成CPU／Fan外部模式producer及共享并发／退出守卫；最终10/10、710输入无变。当前候选CPU高级／Fan／GPU只读实窗与正式退出已核，104只读请求、17原件不变、候选／host0。CPU／Fan实际跟随和协议／精确恢复仍待，GPU既有实际单点证据复用；不解锁未知控制。当前下一以CURRENT-TASK为准；下方旧游戏暂停／未实现说明属历史。

2026-10-21 23:51：[CPU／Fan外部跟随审计](../../verification/2026-10-21-cpu-fan-external-follow-audit.md)确认CPU-22另有软件producer缺口；不能把未完成项只归硬件。主页主动切模式已接本页选择，键盘／外部监听尚无本页分支。[修复计划](../../superpowers/plans/2026-10-21-cpu-fan-external-follow.md)未实现验证；游戏期间仅离线，原CPU协议／实机范围不变。

17:30共享跟随入口新增ModeFollow，不补写／确认整机模式、不误关自动化；8方法与当前GPU集成见[本单元](../../verification/2026-10-21-mode-follow-no-mode-write-unit.md)。CPU跟随实际应用／退出未验，ECF2原配置及SPL复合恢复缺口保持；ECRD(String路径)仅规范候选，无可信可达一致快照合同，不据此开放写控件。

17:01 CPU-P02增量：[6.1 Sol新getter报告](../../verification/2026-10-21-cpu-safe-getter-next.md)。DragonRange MP1 0x23为查询候选，只含功率／温限位段，未证本机生效值，不含ECAV及CTCL／FPPT原镜像；60/61名称冲突，fused DA/DC不能恢复原值。九份固定来源blob核验、七份DSL定点审计未新增可靠原配置返回入口；非完整平台不存在getter的证明。原门禁及各ID缺口不变，无硬件／新构建；后续需明确受信任原配置合同，不重复PM／IsaBridge观察。

2026-10-21 16:47只读呈现修复：保留硬件读值并独立限制写权限；真实RED2／GREEN4、普通无参窗口99／45／65／4.7GHz／CO−50，数值／计划／曲线模式禁用。正式退出、17原件不变；fixture60／120及旧轮读数不作当前恢复值。见[本轮](../../verification/2026-10-21-readonly-client-unit.md)与[修复](../../verification/2026-10-21-cpu-readonly-presentation.md)。LHM IsaBridge发现含配置写／wrapper假零，未作为可靠原配置getter；CPU可写／镜像及SPL复合恢复缺口继续由6.1 Sol补证，不扩大CPU各ID通过。

2026-10-21 14:13 CPU-P01调用缺口已修：真实controller单字段/native batch在Capture阶段零硬件调用拒绝，不再无故Windows恢复/RollbackFailed；被拒OEM捕获不能清除既有Windows快照，暂停/续跑与准确AC/DC恢复仍通过，3方法零skip。最新后端只读实际运行；没有OEM写入或支持开放。见[调用集成](../../verification/2026-10-21-cpu-fan-callsite-integration.md)。Fractional更新fixture只编译未另验，CPU原镜像/SPL恢复仍待；下一本轮依赖下客户端相关入口集成。

2026-10-21 13:52 CPU-P01增量：prepare/字段写/事务恢复三入口在未证完整固件恢复前零MI写拒绝；CPU3/3针对性通过，原2红测保留。未把PM原值当CTCL/FPPT配置；ECAV为AML对象，现有可信SMU模块不能直接读取完整ECF2合同。最新后端只读仍可读CO/Windows/PBO，未调参；旧protocol/lifecycle fixture仅编译待下一集成。见[实现及getter缺口](../../verification/2026-10-21-cpu-mode-independent-write.md)、[本轮清单](../../verification/2026-10-21-protocol-implementation-unit.md)。CPU-P01实际可写未完成，原CPU各ID不扩大通过。

2026-10-21协议新进展：root＋6.1 Sol从本机V39 DSDT/SSDT补全get23/set23及ALIB→MP1链；custom开启确实切原生模式，但单字段子项3/4本身无此前置，当前软件强制Enable是最小替代候选。OEM SPL实际复合4F/5F/60，缺60对应状态/getter及恢复，不能单STAPM替代。第三方PR偏移/命令/温度倍率不直接采用。见[CPU协议报告](../../verification/2026-10-21-sol-cpu-protocol.md)及[整合决定](../../verification/2026-10-21-github-protocol-research.md)。本轮无生产改动/调参；现门禁保持，不重复既有往返；下一CPU-P01/P02。

2026-10-21 00:42：PBO高级区真实展开/读取/收起完成，UIA Scalar1与独立硬件PboScalar1相符；控件Offscreen=true，非屏幕可视/调节效果证明。未切曲线方式或写参数，正常退出/独立后验0差异，67输入一致。见[只读核对](../../verification/2026-10-21-pbo-advanced-readonly.md)。PBO实际数值/控制归属及逐核编辑未因此结案，不重复本轮只读点。

2026-10-21：当前候选真实后台CPU页只读检查及独立后验零差异通过；UI显示温度99、持续60/短时120（控件禁用）、频率4.7、CO−50，与独立后验八核−50相符，无参数写入。见[本轮七页证据](../../verification/2026-10-21-current-candidate-live-lifecycle.md)。下一PBO高级区/逐核编辑器当前只读呈现与剩余实际归属入口；未知写入不开放，不重复旧数值测试，不能将页面打开当全功能通过。

12:50：CPU-04/05选择器跨动画输入丢失已修（仅两行去全局异步抑制）；实际离线30ms红/37ms绿、60ms往返保持，边界/十配置/原日志不变，见 ../../verification/2026-10-20-selector-and-follow-software.md。原AC/DC/Boost/停泊/CO实际点保持有效，未知高级协议及负载效果仍待，不重跑。

2026-10-20 17:22：已知模式/CO/Windows连续成功后末次未决的真实producer恢复新增1方法，连同原known-mode拒绝、automatic归属及冻结共4/4通过；服务公开恢复准确回到启动前值。见[报告](../../verification/2026-10-20-repeated-known-request-recovery.md)。仅fake测试，不重做实机点，未知OEM/SPL仍待；PBO已有传输/历史往返，当前UI及退出范围另列。

04:48最新：CPU-21实际第一核−50→−49→立即−50通过，其余七核独立SMU读数保持−50；只在生产Confirmed后独立鲜读。原全核编辑方式已恢复，同会话Completed/5步Verified、host停止、全量后验零差异/十配置一致。见 ../verification/2026-10-20-cpu-per-core-live-edit.md。四轮前置观察脚本失败均未写数值、已准确退出留证，无新构建。当前全部候选/host退出；下一修静态非1速度退出误冲突，再跟随停止；未知/禁测项保留，阶段4整体未通过。

04:34最新：CPU-06/18/19实际UI三点一次通过：Boost2/2→0/0→立即2/2、AC停泊100→99→立即100、DC17→18→立即17。每点独立powercfg同时核对其余Windows字段；同会话Completed/5步Verified、host停止、全量后验零差异/十配置一致。见 ../verification/2026-10-20-cpu-boost-parking-live-edit.md。当前全部候选/host退出，无新构建；下一逐核CO单点鲜读/准确恢复，随后处理已定位的退出阻断及跟随停止；未知风扇/禁测项不计通过，阶段4整体未通过。

04:29：CPU-05新增DC单侧实际UI/独立powercfg及立即恢复证据，AC保持，正常退出和完整后验已闭合，见 [报告](../../verification/2026-10-20-cpu-dc-live-edit.md)。选择器180ms过渡时快输入被忽略另列交互待核，不以配置测点通过覆盖；CPU-06/18/19/21仍按各自范围待验。

2026-10-20 03:03：CPU-04/08的独立实时编辑/立即恢复证据闭合，未知SPL不阻挡、最终9方法及最新实窗CO方式保持通过；CPU-05仅保持未改DC、CPU-21仅稀疏隔离，均不扩记通过。报告 ../../verification/2026-10-20-cpu-partial-live-edit.md。转阶段4下一GPU退出点，不重跑本轮CPU往返。

2026-10-20 02:54：CPU-04/08的实际GUI单项提交/立即准确恢复已通过，CPU-05仅证未改DC，不算DC编辑通过；CPU-21稀疏逐核仅隔离覆盖。未知SPL不再拦独立编辑，9方法及完整后验零差异。当前补CO方式显示保持，再实窗检查；见 ../../verification/2026-10-20-cpu-partial-live-edit.md。

2026-10-20 02:07：[实际CO两点](../../verification/2026-10-20-live-co-roundtrip-and-exit-default.md)设定值/恢复通过：−50→−49→准确−50；本机绑定退出−30后准确恢复−50及原文件缺省。完整独立后验零差异，不证明负载稳定性。当前新软件阻断为未知SPL误拦CO/频率实时编辑；待按字段Keep/Set修复，不能把硬件IPC点记作UI编辑已过。

2026-10-20增量：[温度/电流契约、文案及9方法](../../verification/2026-10-20-stage5-cpu-ranges.md)通过；功耗读数/恢复及频率宽契约保留，不把UI当固件上限。[正式两轮无调参生命周期](../../verification/2026-10-20-live-start-exit-handoff.md)后CO8核−50及Windows已读值保持；本机−30退出绑定及数值实效/恢复仍未验。

22:30关联CPU-04/05/08/18/19/21：[复合GPU/风扇恢复](../../verification/2026-10-17-compound-gpu-fan-recovery.md)10方法隔离通过，前置CPU/同父已确认模式、完成GPU检查点、失败续跑及同/新服务风扇退出有证据；不代表实机或整页通过，灯光/自动化/多父和worker仍待。

阶段5纯软件进行中：CPU-08/21的CO预设/草稿/命令校验已统一−50..0，10方法及实际离线窗口刻度/禁用态通过；[证据与限度](../../verification/2026-10-19-stage5-co-and-startup.md)。其余软件范围待核；实机效果/恢复集中后验，本机CO−30退出绑定仍未激活。

22:17关联CPU-04/05/06/07/08/18/19/21：[复合CPU步骤恢复](../../verification/2026-10-17-compound-cpu-recovery.md)10方法通过；同父已确认模式后精确CO前态、部分恢复续跑、同服务退出和停止后续页。当前仅有证明的CPU步骤；复合GPU/Fan/灯光、未知OEM及实机待验。

21:57关联CPU-04/05/06/07/18/19：[确认归档中断接续](../../verification/2026-10-17-windows-rollback-restart.md)10方法通过；原字段前态与Prior哈希派发前绑定，归档后scope回退前/后均接续，退出失败留新父操作；缺前态/外改/活客户端不接手。仅Windows-only，混合/复合及实机待验。

21:03关联CPU-04/05/06/07/18/19：[Windows RolledBack确认/旧归属衔接](../../verification/2026-10-17-windows-rollback-ownership.md)10方法通过；准确回到写前值后退旧Writes，退出可回首基线；实值/读回/scope异常保留原父操作。正常返回范围，确认归档中断消费及混合CPU核验仍待。

20:50关联CPU-04/05/06/07/18/19：[原生Windows-only跨方案事务回滚](../../verification/2026-10-17-windows-scheme-rollback.md)10方法通过；生产三层＋fake API，各方案准确原值比较恢复，外改/忽略写/暂停有失败证据及续跑。上层RolledBack分方案Writes衔接下一项，不替代实机验收。

20:38关联CPU-04/05/06/07/18/19：[跨方案CPU未决10方法隔离通过](../../verification/2026-10-17-cpu-scheme-pending.md)，逐方案原索引Before/Targets与原控制日志绑定，三个中断前缀/部分恢复续跑和坏记录零写。仅RecoveryRequired单父操作；底层跨方案异常回滚及RolledBack归属清理下一项，不等于实机已验。

20:25关联CPU-04/05：[单侧频率10方法隔离通过](../../verification/2026-10-17-single-axis-frequency.md)，真实Controller/WindowsTransport注入fake电源，未指定侧保留当前值，批内fake切换方案后鲜读，失败恢复准确原频率对。只编译底层/测试；最新完整候选实机往返仍待，不新增实机权限。

20:19阶段3更新：[同方案CPU批中间态](../../verification/2026-10-17-cpu-batch-intermediate.md)，9服务＋1底层fake方法通过，关联CPU-04/05/06/08/18/19/21。原批计划派发前落盘，中断CO/Boost/双侧频率/停泊恢复、再次失败保留父操作及坏证据拒绝已验；重复字段结果汇总已修。跨方案批写、单侧配对及NativeMode混合另待；不替代实机效果。

19:54阶段3更新：[End内CPU部分恢复10方法通过](../../verification/2026-10-17-prior-exit-cpu.md)，关联CPU-06/08/21；逐核同/新服务与重复失败续接、Boost只补DC。fake普通CO/Boost语义已修，上一单元5方法新增实际混合值断言重验。批中间态及实机效果仍待，不增加数值写入授权。

2026-10-17 19:42阶段3恢复依赖：[独立CPU未决10方法隔离通过](../../verification/2026-10-17-prior-pending-cpu.md)。关联CPU-04/05/06/08/21：精确派发前标记、逐核/ACDC部分写入、恢复中断续跑与Windows结案前变化拒绝；CPU-18/19复用同一索引实现但本轮没有专门故障测试。这里只更新恢复依赖，不替代各功能实机验收；End内部分恢复及批中间态另待。

公共依赖：[当前恢复任务](../CURRENT-TASK.md)、[主计划](../../superpowers/plans/2026-10-17-product-completion-master.md)、[只读七页](../../verification/2026-10-17-candidate-page-inspection.md)、[两项展示修复](../../verification/2026-10-17-stage2-closure.md)。

每项状态：历史证据已登记；最新完整候选未结案。保留原文时点；旧“最终安装版待”须遵守先验收、再安装的总门槛。

## CPU-01 CPU：温度墙

- 范围：基本OEM `temperatureLimitC`入口。`Advanced.Mp1TemperatureC`属于CPU-16；MP1单点、GUI与非零退出证据不结案本入口。
- 已有：getter可以返回有效MP1温限，OEM保存快照含F0/F6/F7/F8/E4/F4；Prepare/Write仍被`cpuPowerModeIndependentProtocolUnverified`拒写。已有隔离拒写/双owner守卫证据复用，无需重跑。
- 未完成：OEM活动原值/保存字节与CMEN/ITSM/STSM准确逆操作；保存字段齐全不等于恢复已证。基本OEM实际写入、GUI与准确退出恢复均未通过。
- 下一：只沿新增可信来源补恢复合同，不做本入口99/98 GUI点、不借CPU16证据开放写入；不跑负载温控/稳定性。
- 附件：[范围纠正](../../verification/2026-10-24-gpu-preset-display-roundtrip.md)、[V35恢复合同](../../verification/2026-10-23-v35-recovery-contract-followup.md)。旧MP1报告保留在历史记录，按CPU-16范围引用。

## CPU-02 CPU：持续功耗 SPL

- 接口／范围：`splWatts`保持只读；旧45W为历史模式记录，不冒充当前有效SPL。
- 已证：V35 selector2写F6后调用MSPL，ALIB05／07／13最终送MP1 4F／5F／60；限幅及×1000载荷已核，不等于三码硬件单位相同。
- 未完成：三路准确有效原值／逆操作、F6保存字节及CMEN关联恢复；不能写回保存0或用PPT代替。
- 下一：缺三路活动值／单位／逆操作及保存字节／CMEN恢复，不重复建立不可用baseline；Capture／Prepare／写／恢复继续拒绝。先推进最新候选与自动化准入，禁止负载验证，SPL写入／恢复未通过。
- 附件：[本轮SPL／温控](../../verification/2026-10-23-spl-auto-thermal-unit.md)、[V35精确合同](../../verification/2026-10-23-v35-spl-fan-contract.md)及[evidence.csv](../evidence.csv)。

## CPU-03 CPU：短时功耗 SPPT

- 接口/范围：`spptWatts`，同上只读
- 已到步骤与原验收：55W 模式值可读；任意写入/恢复待。
- 当前步骤：阶段5排队；历史实物/只读/隔离证据的范围以上述原记录为准。
- 未完成/下一步：阶段5核对实际值与范围显示，再按有效授权补本行往返/恢复；禁跑负载和稳定性测试。具体待项以上述原验收中“待/未/只读/不支持”限定为准；没有证据的部分不标通过。
- 对应附件：原验收内链接及[evidence.csv](../evidence.csv)按本页或报告名查找。

## CPU-04 CPU：AC 频率上限

- 接口/范围：`acMaxFrequencyMhz` 可写
- 已到步骤与原验收：109历史往返/归属问题见原报告。2026-10-16候选由用户4700→4600→4700MHz，powercfg独立捕获中间及最终值，DC保持4700，无关CPU配置保持，进程Execution.Fields清空；用户称看不到对应具体值，显示待核。harness无持久日志，安装版跨重启及实际负载效果仍待。见[候选往返](../../verification/2026-10-16-candidate-cpu-frequency.md)。
- 当前步骤：阶段4实际UI AC4700→4600→4700/DC保持、独立后验已过；阶段5最终页面未结案。
- 未完成/下一步：保留已有配置证据；范围与选择器过渡快输入问题、最终总验收仍待；不跑负载。
- 对应附件：../../verification/2026-10-20-cpu-partial-live-edit.md；原验收链接及[evidence.csv](../evidence.csv)保留。

## CPU-05 CPU：DC 频率上限

- 接口/范围：`dcMaxFrequencyMhz` 可写
- 已到步骤与原验收：3200MHz 初值与 `powercfg` 一致；电池现场往返待。
- 当前步骤：阶段4实际UI DC4700→4600→4700/AC保持、完整独立后验已过。
- 未完成/下一步：AC/DC切换动画期间快输入可能被忽略待收尾；电池实际运行/最终验收未证明，不重跑已过配置点。
- 对应附件：../../verification/2026-10-20-cpu-dc-live-edit.md；原验收链接及[evidence.csv](../evidence.csv)保留。

## CPU-06 CPU：Boost

- 接口/范围：`boostEnabled` 可写
- 已到步骤与原验收：109 服务 AC/DC 模式 2/2→0/0→2/2，Windows 独立读回与偏好恢复；109 手动归属残留。候选仅在原始双模式精确恢复时清除归属，回归通过，安装实机及受控负载效果待。见 `cpu-boost-roundtrip.md`。
- 当前步骤：阶段4实际UI小步往返/立即准确恢复、独立powercfg及完整后验通过；04:34当前8产物。
- 未完成/下一步：负载/续航/电池供电效果没有新证据；沿用有效配置测点，不重复构建或越过禁测；最终页面验收仍待。
- 对应附件：../../verification/2026-10-20-cpu-boost-parking-live-edit.md；原验收链接及[evidence.csv](../evidence.csv)保留。

## CPU-07 CPU：Windows 电源计划

- 接口/范围：`windowsPowerSchemeId` 可写
- 已到步骤与原验收：当前 Balanced 可读；切换及恢复待。2026-10-13 交流最大频率已由早前 4700 变为 3200 MHz，来源未知，未擅自恢复。
- 当前步骤：阶段5排队；历史实物/只读/隔离证据的范围以上述原记录为准。
- 未完成/下一步：阶段5核对实际值与范围显示，再按有效授权补本行往返/恢复；禁跑负载和稳定性测试。具体待项以上述原验收中“待/未/只读/不支持”限定为准；没有证据的部分不标通过。
- 对应附件：原验收内链接及[evidence.csv](../evidence.csv)按本页或报告名查找。

## CPU-08 CPU：曲线优化沿用 BIOS/全核/逐核

- 接口/范围：CO 字段能力与模式约束
- 已到步骤与原验收：历史8核-30不是当前值。2026-10-16只读D5诊断8核均0xFFFFFFCE=-50；修复旧±30误拒后，新候选正常接口hardwareReadback8核-50、实窗显示-50。负向输入/校验/恢复扩至-50..0，5项离线回归通过，未改实机CO。实机逐核写入/恢复、长期稳定性仍待。沿用BIOS不等于撤销旧写入。见[当前值及范围](../../verification/2026-10-16-curve-optimizer-range.md)。
- 当前步骤：阶段5本项软件范围校验已修，最终10方法及实际离线刻度/禁用态通过；逐核实机效果/恢复仍待集中验收。
- 未完成/下一步：阶段5核对实际值与范围显示，再按有效授权补本行往返/恢复；禁跑负载和稳定性测试。具体待项以上述原验收中“待/未/只读/不支持”限定为准；没有证据的部分不标通过。
- 对应附件：原验收内链接及[evidence.csv](../evidence.csv)按本页或报告名查找。

## CPU-09 高级 CPU：STAPM

- 接口/范围：`advancedCpuTuning`，`advancedProtocolUnsupported`
- 已到步骤与原验收：只读；协议和完整快照/恢复待。
- 当前步骤：阶段5排队；历史实物/只读/隔离证据的范围以上述原记录为准。
- 未完成/下一步：阶段5核对实际值与范围显示，再按有效授权补本行往返/恢复；禁跑负载和稳定性测试。具体待项以上述原验收中“待/未/只读/不支持”限定为准；没有证据的部分不标通过。
- 对应附件：原验收内链接及[evidence.csv](../evidence.csv)按本页或报告名查找。

## CPU-10 高级 CPU：Fast PPT

- 接口/范围：同上
- 已到步骤与原验收：只读；当前与 PPT 共用 PM 表索引 2，独立读回及恢复待。
- 当前步骤：阶段5排队；历史实物/只读/隔离证据的范围以上述原记录为准。
- 未完成/下一步：阶段5核对实际值与范围显示，再按有效授权补本行往返/恢复；禁跑负载和稳定性测试。具体待项以上述原验收中“待/未/只读/不支持”限定为准；没有证据的部分不标通过。
- 对应附件：原验收内链接及[evidence.csv](../evidence.csv)按本页或报告名查找。

## CPU-11 高级 CPU：Slow PPT

- 接口/范围：同上
- 已到步骤与原验收：只读；协议和恢复待。
- 当前步骤：阶段5排队；历史实物/只读/隔离证据的范围以上述原记录为准。
- 未完成/下一步：阶段5核对实际值与范围显示，再按有效授权补本行往返/恢复；禁跑负载和稳定性测试。具体待项以上述原验收中“待/未/只读/不支持”限定为准；没有证据的部分不标通过。
- 对应附件：原验收内链接及[evidence.csv](../evidence.csv)按本页或报告名查找。

## CPU-12 高级 CPU：PPT

- 接口/范围：V35/PM540105可靠独立字段，旧寄存器往返证据保留；不扩大至未知OEM或RSMU。
- 当前步骤：实际可写GUI 120→119→立即120W、独立确认/仅本字段owner通过；非原值119→正式TrayExit→120W独立通过，同session Completed/6Verified/owner清，完整控制/Windows及14配置保持。
- 未完成/下一步：本轮GUI/归属/正常退出闭合，不重复；最终候选/用户总验收待，负载/稳定性禁测。旧PPT漂移不归因本轮。
- 对应附件：[本轮完整报告](../../verification/2026-10-23-ppt-mp1-gui-lifecycle.md)、缓存index.csv及[evidence.csv](../evidence.csv)。

## CPU-13 高级 CPU：VRM

- 接口/范围：同上
- 已到步骤与原验收：只读；当前与 TDC 共用 PM 表索引 8，独立读回及恢复待。
- 当前步骤：阶段5排队；历史实物/只读/隔离证据的范围以上述原记录为准。
- 未完成/下一步：阶段5核对实际值与范围显示，再按有效授权补本行往返/恢复；禁跑负载和稳定性测试。具体待项以上述原验收中“待/未/只读/不支持”限定为准；没有证据的部分不标通过。
- 对应附件：原验收内链接及[evidence.csv](../evidence.csv)按本页或报告名查找。

## CPU-14 高级 CPU：TDC

- 接口/范围：同上
- 已到步骤与原验收：只读；当前与 VRM 共用 PM 表索引 8，独立读回及恢复待。
- 当前步骤：阶段5排队；历史实物/只读/隔离证据的范围以上述原记录为准。
- 未完成/下一步：阶段5核对实际值与范围显示，再按有效授权补本行往返/恢复；禁跑负载和稳定性测试。具体待项以上述原验收中“待/未/只读/不支持”限定为准；没有证据的部分不标通过。
- 对应附件：原验收内链接及[evidence.csv](../evidence.csv)按本页或报告名查找。

## CPU-15 高级 CPU：EDC

- 接口/范围：同上
- 已到步骤与原验收：只读；协议和恢复待。
- 当前步骤：阶段5排队；历史实物/只读/隔离证据的范围以上述原记录为准。
- 未完成/下一步：阶段5核对实际值与范围显示，再按有效授权补本行往返/恢复；禁跑负载和稳定性测试。具体待项以上述原验收中“待/未/只读/不支持”限定为准；没有证据的部分不标通过。
- 对应附件：原验收内链接及[evidence.csv](../evidence.csv)按本页或报告名查找。

## CPU-16 高级 CPU：MP1 温限

- 接口/范围：V35/PM540105可靠独立字段，旧寄存器往返证据保留；不扩大至未知OEM或RSMU。
- 当前步骤：实际可写GUI 99→98→立即99°C、独立确认/仅本字段owner通过；非原值98→正式TrayExit→99°C独立通过，同session Completed/6Verified/owner清，完整控制/Windows及14配置保持。
- 未完成/下一步：本轮GUI/归属/正常退出闭合，不重复；最终候选/用户总验收待，负载/稳定性禁测。旧PPT漂移不归因本轮。
- 对应附件：[本轮完整报告](../../verification/2026-10-23-ppt-mp1-gui-lifecycle.md)、缓存index.csv及[evidence.csv](../evidence.csv)。

## CPU-17 高级 CPU：RSMU 温限

- 接口/范围：同上
- 已到步骤与原验收：只读；当前与 MP1 温限共用 PM 表索引 10，独立读回及恢复待。
- 当前步骤：阶段5排队；历史实物/只读/隔离证据的范围以上述原记录为准。
- 未完成/下一步：阶段5核对实际值与范围显示，再按有效授权补本行往返/恢复；禁跑负载和稳定性测试。具体待项以上述原验收中“待/未/只读/不支持”限定为准；没有证据的部分不标通过。
- 对应附件：原验收内链接及[evidence.csv](../evidence.csv)按本页或报告名查找。

## CPU-18 高级 CPU：AC 核心停泊

- 接口/范围：Windows parking 可写
- 已到步骤与原验收：109 服务 100→99→100%，`powercfg` 独立读回与偏好恢复；两个停泊字段的 `manualLive` 归属仍留存。候选仅在原值确认读回时清除归属，119 项回归通过，安装实机待验。见 `cpu-parking-ac-roundtrip.md`。
- 当前步骤：阶段4实际UI小步往返/立即准确恢复、独立powercfg及完整后验通过；04:34当前8产物。
- 未完成/下一步：负载/续航/电池供电效果没有新证据；沿用有效配置测点，不重复构建或越过禁测；最终页面验收仍待。
- 对应附件：../../verification/2026-10-20-cpu-boost-parking-live-edit.md；原验收链接及[evidence.csv](../evidence.csv)保留。

## CPU-19 高级 CPU：DC 核心停泊

- 接口/范围：Windows parking 可写
- 已到步骤与原验收：初值 17% 经 `powercfg` 读回；电池现场往返待。
- 当前步骤：阶段4实际UI小步往返/立即准确恢复、独立powercfg及完整后验通过；04:34当前8产物。
- 未完成/下一步：负载/续航/电池供电效果没有新证据；沿用有效配置测点，不重复构建或越过禁测；最终页面验收仍待。
- 对应附件：../../verification/2026-10-20-cpu-boost-parking-live-edit.md；原验收链接及[evidence.csv](../evidence.csv)保留。

## CPU-20 高级 CPU：PBO Scalar

- 接口/范围：`pboScalar` 1..10独立能力；负载/稳定性禁测。
- 当前步骤：9/9既有方法、真实当前GUI1→2→立即1、独立读核与归属通过；批仅PBO/NativeMode=null。非零2→正式托盘退出→1独立通过，同session Completed/6Verified/owner清；14配置/其他设定保持，候选/IPC0。
- 未完成/下一步：本轮GUI/归属/正常退出闭合，不重复；最终候选/用户总验收待。不把历史PPT120→65或本轮fresh120归因PBO/互斥修复。
- 对应附件：[完整报告](../../verification/2026-10-23-pbo-gui-lifecycle.md)、缓存index.csv及[evidence.csv](../evidence.csv)。

## CPU-21 高级 CPU：逐核 CO 编辑

- 接口/范围：`perCoreCurveOptimizer` 条件可用
- 已到步骤与原验收：候选编辑器逻辑有回归；逐核实体效果/恢复待。
- 当前步骤：阶段4第一核实际UI−50→−49→立即−50及独立八核确认通过，其余七核保留；正常退出/完整后验闭合。
- 未完成/下一步：不重复本稀疏配置点；逐核校准/长期负载稳定性未证明且禁测，最终页面与用户验收仍待。
- 对应附件：[实际稀疏往返](../../verification/2026-10-20-cpu-per-core-live-edit.md)及原验收/evidence.csv。

## CPU-22 性能页预设：保存/使用/跟随

2026-10-22：[页级模式跟随单元](../../verification/2026-10-22-page-mode-follow-unit.md)完成CPU／Fan外部模式producer及共享并发／退出守卫；最终10/10、710输入无变。当前候选CPU高级／Fan／GPU只读实窗与正式退出已核，104只读请求、17原件不变、候选／host0。CPU／Fan实际跟随和协议／精确恢复仍待，GPU既有实际单点证据复用；不解锁未知控制。当前下一以CURRENT-TASK为准；下方旧游戏暂停／未实现说明属历史。

2026-10-20 17:38：共享目录入口失败预写记忆档位已修，原生产红1→绿色5方法；发布/执行拒绝保留原slot/follow及偏好字节，成功才提交。见[报告](../../verification/2026-10-20-preset-slot-commit.md)。实际Fan离线页只读/正式退出已过；本行硬件/拒绝实窗/完整恢复待项仍按各自范围保留。

- 接口/范围：性能预设和执行归属
- 已到步骤与原验收：保存/草稿/接管回归有；18 槽逐项硬件效果、恢复待。
- 当前步骤：阶段5排队；历史实物/只读/隔离证据的范围以上述原记录为准。
- 未完成/下一步：阶段5核对实际值与范围显示，再按有效授权补本行往返/恢复；禁跑负载和稳定性测试。具体待项以上述原验收中“待/未/只读/不支持”限定为准；没有证据的部分不标通过。
- 对应附件：原验收内链接及[evidence.csv](../evidence.csv)按本页或报告名查找。

19:08共享恢复更新：[直接模式未决跨服务接续](../../verification/2026-10-17-prior-pending-mode.md)10项隔离通过，关联参数须仍匹配原归属；未知CPU/Windows副作用不猜测、不写入。本页实机验收状态不变。

19:20共享恢复更新：[模式写后CPU与Verified模式+GPU混合续跑](../../verification/2026-10-17-prior-mode-effects.md)10项隔离通过；缺数值后态继续拒绝，不新增主页模式读取。本页实机验收状态不变。

2026-10-19 19:11管理员只读：8核CO均−50、PBO1；此前普通token缺读已定位为权限。无调参、−30绑定未激活；[证据](../../verification/2026-10-19-stage4-permission-and-device-state.md)。

