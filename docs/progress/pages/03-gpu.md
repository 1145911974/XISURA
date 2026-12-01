# GPU：逐功能进度

2026-10-24新增：[定向getter](../../verification/2026-10-24-gpu-targeted-getter.md)的域0/6均返回单条原包，返回与预填相同；不是未锁状态/复位证明。三组测试、815输入/17边界核对通过，无setter/reset、无产品改动。GPU-02/08真实值与写恢复继续待证。

2026-10-24：[GPU预设显示往返](../../verification/2026-10-24-gpu-preset-display-roundtrip.md)真实管理草稿→当前电脑通过，14配置/硬件控制保持；首轮歧义选择安全停止、第二轮精确选择成功。仅视觉分支，不等于锁频写/跨模式跟随或首帧验证；无新构建。

2026-10-24：[GPU-02显示修复](../../verification/2026-10-24-gpu-clock-range-display.md)真实RED/GREEN通过；只读窗口支持210–3105MHz/当前上限未知，示例值隐藏；三UI源码、构建及退出完整后验已核。预设往返/首帧只静态审查；真正锁频协议与精确恢复仍待，不解锁。当前下一见CURRENT-TASK。

2026-10-22：[页级模式跟随单元](../../verification/2026-10-22-page-mode-follow-unit.md)完成CPU／Fan外部模式producer及共享并发／退出守卫；最终10/10、710输入无变。当前候选CPU高级／Fan／GPU只读实窗与正式退出已核，104只读请求、17原件不变、候选／host0。CPU／Fan实际跟随和协议／精确恢复仍待，GPU既有实际单点证据复用；不解锁未知控制。当前下一以CURRENT-TASK为准；下方旧游戏暂停／未实现说明属历史。

2026-10-21 23:12：[GPU实时目标单元](../../verification/2026-10-21-gpu-bound-target-unit.md)：Gaming:1／revision2，仅memory−1000kHz实际生效并独立准确恢复；唯一modeFollow字段与目标相符，同会话Completed／5Verified。父观察脚本非零及38基础频率±15MHz差异保留，键盘／跨模式完整跟随未通过。配置／产物不变，候选0，不重复此点；下方22:32“下一memory点”已由本轮覆盖。

2026-10-21 22:32最新：[跟随启用等待守卫](../../verification/2026-10-21-follow-enable-guard-unit.md)已收口，E-2237..2317（2报告／1设计／1索引／77附件）SHA零错。每页开关代次、同snapshot目标／连接／自动化持续守卫、Stop入口失效及GPU等待抑制已修；有效真实模式变化等待结束后仍经两freshpoll跟随，unknown／expired／重连重建基线不重放。最终只认ui-verified：10/10，709输入零漂移；普通GPU实窗／正式退出，148请求均只读，17原件及435旧注册附件不变，候选0。两空stderr精确清理；必要源码／RED／回退证据留存。主对话实现／验证、Sol安全窄审、Luna准备脚本及自动化页记录；本轮未实机调参、未安装发布。

当前下一：本单元软件与只读集成已闭合，不再重复上述回归／窗口。下一实际memory点必须先读真实GetDeviceState／实时resolver，绑定真正key／slot／revision和完整Settings，再鲜核前值及立即精确恢复路径；旧磁盘journal逻辑身份禁止作实时目标。此前实际单点目标失败仍保留，未被本轮软件通过覆盖。CPU／Fan未知协议及完整跟随／70ID／用户总验收仍待，唯一阶段4 active。以下为历史。

2026-10-21 21:44最新：[实际GPU单点与恢复](../../verification/2026-10-21-gpu-follow-single-point-unit.md)已登记E-2117..2236（3报告／1索引／116附件），SHA零错。计划memory−1MHz目标失败：root把旧journal Office误作新session实时目标，实际一次ModeFollow应用Gaming2保存基准的57点VF＋75MHz；不是已证producer重复触发。follow仍开时正式Exit，独立GPU全值及Active新鲜基线全部恢复、5步Verified／gpuReady／同会话Completed，14配置原SHA恢复，候选0。18:23旧基线与21:30写前CPU／GPU基础频率已不同，原失败比较保留；未回写旧CPU值。708输入及315旧注册附件未变，没有新构建、安装或发布。完整阶段4／70ID未过。

直接下一：先离线补旧journal≠实时目标的准入回归，并补跟随启用跨await目标／连接／开关代次守卫；本次目标选择错误与该静态竞态分开归因。未闭合前停止继续数值测试；不重复已证GPU恢复／旧只读窗口。按用户最新决定由root酌情选Sol／Luna：Luna文档与重复流程，Sol核心和恢复复核；不为并发数制造任务。

本轮已登记E-2057..2116：5报告／1设计／1索引／53附件，SHA零错；索引在C:/Users/Administrator/AppData/Local/Temp/XisuraGpuFollowLive-20261021/attachment-index.csv。最终10/10与普通GPU实窗／193只读请求／正式退出有证；708输入、17原件、255旧注册证据零变，仅2产物变化，保留必要失败／源码／回退证据；清理本次生成的空stderr。三路6.1 Sol任务均已交付，无待等后台代理；完整阶段4／70ID／用户总验收仍未完成，不安装发布。

2026-10-21 18:18 root实窗补证：[本单元交付](../../verification/2026-10-21-gpu-external-mode-follow-unit.md)：普通GPU页面／正式托盘退出完成；193请求全部只读，708输入／17原件／255旧注册附件零变，候选0。10/10为软件证据，实际GPU跟随／数值恢复仍待。下一步转设置页可靠观察切片，唯一阶段4 active。

2026-10-21本轮增量：GPU外部模式 producer 已接入成功轮询观察，首次只建立基线，后续稳定新鲜读回按目标模式槽提交仅GPU的ModeFollow；跟随关闭、自动化启用、手动操作及退出使旧目标失效。本轮隔离测试10/10通过；当前候选实际UI、真实GPU应用及正式退出准确恢复尚待root验证，不升级GPU-09或整页实机状态。见[设计](../../superpowers/specs/2026-10-21-gpu-external-mode-follow.md)、[修前producer审计](../../verification/2026-10-21-gpu-follow-producer-audit.md)、[恢复准入](../../verification/2026-10-21-gpu-follow-restore-admission.md)、[独立getter与原权威复用](../../verification/2026-10-21-gpu-independent-reuse-map.md)。旧验收及E号保留。

2026-10-21 17:30跟随开关已软件修复：ModeFollow只应用GPU页，未知／过期／未来／外改模式零写拒绝，不补写／确认模式、不误关自动化。最终8方法含旧PresetUse回归，普通GPU只读窗口／正式退出296读请求，17原件不变。见[本单元](../../verification/2026-10-21-mode-follow-no-mode-write-unit.md)。GPU真实跟随／停止／恢复及私有门禁仍待；旧fake只证明客户端顶层无模式命令，不能证明服务无副作用。

2026-10-21 17:01 GPU-P01/P02增量：[6.1 Sol语义报告](../../verification/2026-10-21-gpu-lock-semantics-next.md)。pynvraw佐证V2布局但6仍UNDEFINED；私有／公共枚举不能互换。ColorControl两份结构／枚举与原wrapper同SHA，非独立证据。官方GetCurrentClockFreqs只定义性能级min/max，不能补locked区间／未锁状态。新增13与复用4来源SHA均匹配，无硬件／新构建；GPU-02/08及原恢复／效果缺口不扩大通过。下一需本机域语义／完整表恢复合同或可靠锁区间getter，不重跑VF／偏移点。

2026-10-21 13:52 GPU-P01本机只读成功：固定V2 getter返回780字节/count7，单卡PCI/UUID及DLL前后一致，四接口0/正常释放，完整raw及unknown保留。0..6与第三方PublicClockDomain解释存在缺口，不能命名slot6为Graphics或将全0视为实际电压/可靠reset。2离线方法通过；无setter或参数写。见[原始表报告](../../verification/2026-10-21-gpu-locktable-readonly-probe.md)。GPU-02/08及锁频/电压实际效果、精确恢复均继续待证，不重复既有VF/偏移硬件点。

2026-10-21协议新进展：6.1 Sol对照第三方及NVIDIA固定源码，root复核；发现私有电压锁候选，但V1/V2及index6/域语义不同，尚无本机支持/合法范围/原表恢复。NVML锁频缺当前区间独立getter；第三方PCM转W有误，产品现有NVML只读单位保留。见[GPU协议报告](../../verification/2026-10-21-sol-gpu-protocol.md)。GPU-02/08不解锁，GPU-07本轮未新增写入证据；下一GPU-P01只读诊断候选/GPU-P02 getter，不重跑已过VF及偏移。

2026-10-21：当前候选真实后台GPU页只读导航、正常退出及独立后验零差异通过；核心/显存0、VF127偏移全0，未切模式/调值/启动负载。见[本轮七页证据](../../verification/2026-10-21-current-candidate-live-lifecycle.md)。保留既有核心/显存/VF退出证据，跨模式跟随触发及未证明范围不因本轮结案，不重复硬件点。

12:50：GPU跟随请求新增实际编译隔离测试通过，Office槽3/Gaming槽1只发布GPU请求，无MUX/整机模式写入；fake拒绝不代表实机应用。见 ../../verification/2026-10-20-selector-and-follow-software.md。原核心/显存/VF实际退出复位沿用，全部跟随退出仍待。

2026-10-20 03:42：GPU-05/06实际UI 950mV单节点−1MHz、手动恢复默认与另一个非零正式退出点均通过；独立127点表/原厂Pstate邻项核对、完整后验零差异及十配置一致，见 ../../verification/2026-10-20-gpu-vf-ui-exit.md。核心/显存/VF本轮正式退出已闭合；跟随、任意电压/受限项及负载稳定性仍待，不作整页通过。

2026-10-20 03:26：GPU-04实际UI显存−1MHz与正常退出复位一次通过，双路独立目标/恢复、核心/VF保持，完整后验零差异/十配置一致；见 ../../verification/2026-10-20-gpu-memory-ui-exit.md。GPU-03/04均已补当前正式退出，GPU-05/06及跟随等仍待，不作整页通过。

2026-10-20 03:22：GPU-03实际UI核心−1MHz及正式退出复位已通过，双路独立Pstate读数、VF127完整恢复、Completed/5步Verified及完整后验零差异/十配置一致；见 ../../verification/2026-10-20-gpu-ui-exit.md。GPU-05仅核心联动恢复，独立VF编辑退出未验；GPU-04显存非零退出下一点，不扩记整页/跟随/负载通过。

22:30关联GPU-03/04/05/06/09：[复合GPU/风扇恢复](../../verification/2026-10-17-compound-gpu-fan-recovery.md)10方法隔离通过，前置CPU/同父已确认模式、完成GPU检查点、失败续跑及同/新服务风扇退出有证据；不代表实机或整页通过，灯光/自动化/多父和worker仍待。

阶段2只读页面已实际开窗检查；阶段5最终功能闭合尚未开始。核心/显存/VF历史小步往返通过不等于默认复位、最终退出恢复或负载稳定性通过。

公共依赖：[当前恢复任务](../CURRENT-TASK.md)、[主计划](../../superpowers/plans/2026-10-17-product-completion-master.md)、[只读七页](../../verification/2026-10-17-candidate-page-inspection.md)、[两项展示修复](../../verification/2026-10-17-stage2-closure.md)。

每项状态：历史证据已登记；最新完整候选未结案。保留原文时点；旧“最终安装版待”须遵守先验收、再安装的总门槛。

## GPU-01 GPU：混合/独显直连

- 接口/范围：`muxMode`，重启影响确认
- 已到步骤与原验收：Hybrid 可读；切换、重启后的独立显示路由与恢复待。
- 当前步骤：阶段5排队；历史实物/只读/隔离证据的范围以上述原记录为准。
- 未完成/下一步：先等阶段3 GPU未决及阶段4退出恢复闭合，再补本行UI/预设跟随或复位缺口；不切换MUX/显示器。具体待项以上述原验收中“待/未/只读/不支持”限定为准；没有证据的部分不标通过。
- 对应附件：原验收内链接及[evidence.csv](../evidence.csv)按本页或报告名查找。

## GPU-02 GPU：核心频率上限

- 接口：`coreFrequencyLimitMhz`；当前 capability 不可读/不可写，`gpuClockLimitReadbackUnavailable` 保留。
- 已验：驱动支持范围210–3105MHz；真实RED/GREEN消除2280及1800–2685示例，明确当前上限未知，完整只读退出后验通过。
- 未完成：真正锁定值独立getter、安全写入/精确恢复；预设编辑往返已实窗通过，首帧视觉尚未验证，不按支持范围开放写入。
- 附件：[本轮报告](../../verification/2026-10-24-gpu-clock-range-display.md)、原协议报告及 evidence.csv。阶段4/7，总验收前不安装发布。

## GPU-03 GPU：核心频率偏移

- 接口/范围：`coreOffsetKhz` 条件可写
- 已到步骤与原验收：范围/缓存修复见[报告](../../verification/2026-10-16-gpu-pstate-ranges.md)。2026-10-16 21:17候选实机0→1000→0kHz，原厂DLL独立读数一致、显存0；126可编辑VF点各+1000后127点原表完全恢复，内存与隔离磁盘Fields空/Unresolved空。见[往返证据](../../verification/2026-10-16-candidate-gpu-core-roundtrip.md)。实窗编辑/预设跟随、负载稳定性与安装版跨重启仍待。
- 当前步骤：阶段4实际UI/独立读回及完整后验已过：核心−1MHz→正常完全退出准确0/VF127恢复。
- 未完成/下一步：保留本测点证据；跟随停止/跨模式及负载稳定性不在通过范围，最终页面验收仍待；不重跑未受影响点。
- 对应附件：../../verification/2026-10-20-gpu-ui-exit.md；原验收链接及[evidence.csv](../evidence.csv)保留。

## GPU-04 GPU：显存偏移

- 接口/范围：`memoryOffsetKhz` 条件可写
- 已到步骤与原验收：候选范围-1000..3000MHz及假设备宽范围回归见[范围修复](../../verification/2026-10-16-gpu-pstate-ranges.md)。2026-10-16 21:13实机0→1000→0kHz，候选与原厂签名DLL独立读数一致，核心/127点曲线/其他配置保持；内存和隔离磁盘归属清空、Unresolved为空。见[实机往返](../../verification/2026-10-16-candidate-gpu-memory-roundtrip.md)。高偏移/负载稳定性、实窗预设跟随及安装版跨重启仍待。
- 当前步骤：阶段4实际UI/独立读回及完整后验已过：显存−1MHz→正常完全退出准确0/核心与VF保持。
- 未完成/下一步：保留本测点证据；跟随停止/跨模式及负载稳定性不在通过范围，最终页面验收仍待；不重跑未受影响点。
- 对应附件：../../verification/2026-10-20-gpu-memory-ui-exit.md；原验收链接及[evidence.csv](../evidence.csv)保留。

## GPU-05 GPU：127 点 V/F 曲线

- 接口/范围：`vfOffsetsKhz` 条件可写
- 已到步骤与原验收：21:21候选VF各可编辑节点+1000kHz→完整原表，IPC与直接NVAPI三阶段一致、恢复归属空，见[实际往返](../../verification/2026-10-16-candidate-gpu-vf-roundtrip.md)；直接读取共享产品解析实现。21:58三模式数值草稿及越界拒绝[通过](../../verification/2026-10-16-gpu-curve-editor-ui.md)。22:21修复成功反馈误报后，实窗950mV节点75→76→75MHz均应用/独立读回/控件恢复通过，原曲线、相邻字段/10配置保持，见[应用验收](../../verification/2026-10-16-gpu-curve-apply-ui.md)。预设跟随、负载稳定性及安装服务跨重启仍待。
- 当前步骤：阶段4实际UI/独立读回及完整后验已过：950mV/index80单节点−1MHz→正常完全退出整表恢复0。
- 未完成/下一步：保留本测点证据；跟随停止/跨模式及负载稳定性不在通过范围，最终页面验收仍待；不重跑未受影响点。
- 对应附件：../../verification/2026-10-20-gpu-vf-ui-exit.md；原验收链接及[evidence.csv](../evidence.csv)保留。

## GPU-06 GPU：V/F 曲线重置

- 接口/范围：曲线出厂重置能力
- 已到步骤与原验收：按钮逻辑可见；实际重置前后独立曲线与原配置恢复待。
- 当前步骤：阶段4实际UI/独立读回及完整后验已过：单节点非零→实际恢复默认按钮整表0；核心原为0。
- 未完成/下一步：保留本测点证据；跟随停止/跨模式及负载稳定性不在通过范围，最终页面验收仍待；不重跑未受影响点。
- 对应附件：../../verification/2026-10-20-gpu-vf-ui-exit.md；原验收链接及[evidence.csv](../evidence.csv)保留。

## GPU-07 GPU：功率上限显示

- 接口/范围：驱动当前/最高值只读
- 已到步骤与原验收：动态值不是固定恢复基线；任意功率写入未暴露。
- 当前步骤：阶段5排队；历史实物/只读/隔离证据的范围以上述原记录为准。
- 未完成/下一步：先等阶段3 GPU未决及阶段4退出恢复闭合，再补本行UI/预设跟随或复位缺口；不切换MUX/显示器。具体待项以上述原验收中“待/未/只读/不支持”限定为准；没有证据的部分不标通过。
- 对应附件：原验收内链接及[evidence.csv](../evidence.csv)按本页或报告名查找。

## GPU-08 GPU：任意电压控制

- 接口/范围：无安全可写协议
- 已到步骤与原验收：未暴露；仅成功码无持久曲线不能解锁。
- 当前步骤：阶段5排队；历史实物/只读/隔离证据的范围以上述原记录为准。
- 未完成/下一步：先等阶段3 GPU未决及阶段4退出恢复闭合，再补本行UI/预设跟随或复位缺口；不切换MUX/显示器。具体待项以上述原验收中“待/未/只读/不支持”限定为准；没有证据的部分不标通过。
- 对应附件：原验收内链接及[evidence.csv](../evidence.csv)按本页或报告名查找。

## GPU-09 GPU 页预设：保存/使用/跟随

2026-10-22：[页级模式跟随单元](../../verification/2026-10-22-page-mode-follow-unit.md)完成CPU／Fan外部模式producer及共享并发／退出守卫；最终10/10、710输入无变。当前候选CPU高级／Fan／GPU只读实窗与正式退出已核，104只读请求、17原件不变、候选／host0。CPU／Fan实际跟随和协议／精确恢复仍待，GPU既有实际单点证据复用；不解锁未知控制。当前下一以CURRENT-TASK为准；下方旧游戏暂停／未实现说明属历史。

2026-10-20 17:38：共享目录入口失败预写记忆档位已修，原生产红1→绿色5方法；发布/执行拒绝保留原slot/follow及偏好字节，成功才提交。见[报告](../../verification/2026-10-20-preset-slot-commit.md)。实际Fan离线页只读/正式退出已过；本行硬件/拒绝实窗/完整恢复待项仍按各自范围保留。

- 接口/范围：GPU 预设和执行归属
- 已到步骤与原验收：实窗另存当前/管理草稿保存零硬件指令，使用才应用显存1MHz，独立读回/恢复/归属释放[通过](../../verification/2026-10-16-gpu-preset-ui.md)。重复写同模式已[修复](../../verification/2026-10-16-gpu-preset-native-mode.md)，曲线实窗应用/成功误报修复[通过](../../verification/2026-10-16-gpu-curve-apply-ui.md)。22:28开启跟随即时应用显存1MHz、关闭保持及恢复通过；开启连带其他页已最小限制为本页，红绿及四项回归通过，10原文件/归属恢复，见[开关验收](../../verification/2026-10-16-gpu-follow-enable.md)。跨模式/键盘GPU跟随及最终安装版仍待。
- 当前步骤：软件守卫ui-verified10/10及普通实窗已有证。23:12实时绑定Gaming:1／revision2，memory-only −1MHz实际生效与独立准确恢复有证，唯一modeFollow归属相符；原旧journal选错目标失败与本轮退出观察脚本失败均保留，未将脚本改判通过。
- 未完成/下一步：不重复memory-only；键盘／跨模式及全调度退出停止的完整事件仍待，须先明确模式副作用和准确恢复边界。38节点基础频率±15MHz差异单列，非全snapshot零差异；不切MUX或跑负载。
- 对应附件：原验收内链接及[evidence.csv](../evidence.csv)按本页或报告名查找。

18:44共享恢复更新：[单个手动GPU跨服务未决恢复](../../verification/2026-10-17-prior-pending-gpu.md)10项隔离通过，保留原scope及latest-before；End计划内原生步骤中断仍待。不代表本页最新实机效果已验收。

18:56共享恢复更新：[End计划内GPU原生步骤续跑](../../verification/2026-10-17-prior-exit-gpu.md)10项隔离通过，保留原父操作和Verified步骤；GPU+模式混合记录仍待。实机功能状态不变。

19:20共享恢复更新：[模式写后CPU与Verified模式+GPU混合续跑](../../verification/2026-10-17-prior-mode-effects.md)10项隔离通过；缺数值后态继续拒绝，不新增主页模式读取。本页实机验收状态不变。

2026-10-19：用户确认手动改GPU/驱动，RTX从枚举消失；19:04的127点VF为历史快照，当前不可读，设备键变化。禁止合并基线/自行切换或修驱动，实机GPU验收不升级。

