# 跟随启用等待竞态：软件与只读集成

2026-10-21；root实现／验证，Sol窄审，Luna准备测试／登记脚本。唯一阶段4 active。本轮无性能数值写入、安装、发布；此前GPU实际点的目标失败与准确恢复证据E-2117..2236不变。

## 改动与范围

`PresetCatalogController`共享启用入口原来跨await先取logical、后取native，且只按开关bool判断有效；模式／握手变化或关→开后旧请求可继续执行。另在Apply自己的Flush／Publish等待期间，自动化开启未持续失效旧请求。

现每page有操作代次；同一snapshot捕获logical／native，所有等待边界核目标值、连接代次、连接／恢复就绪及自动化关闭。正常poll换snapshot对象但目标不变，不因此取消。关闭与灯光仅发布元数据，不要求已知模式、不申请硬件写入。正式停止先封启用和观察入口，旧任务不能等待后复活。

GPU启用计数抑制重复poll请求；入口建立原模式基线。`GpuModeFollowObserver.Observe(...deferTransitions:true)`共享原证据新鲜度／parsed／raw／连接检查：有效等待保留原基线、清候选；未知、过期、能力或自动化失效Reset。等待结束后，真实新模式仍经两个不同时间戳的新鲜读回再应用；遇未知或重连后首态只seed，不重放旧目标。

生产仅两文件：`Services/PresetCatalogController.cs`、`Services/GpuModeFollowObserver.cs`。新增四个分组测试方法，旧GPU启用fixture改为真实Start及临时baseline store。未修改服务、协议、驱动或UI布局。

设计：[目标与代次](../superpowers/specs/2026-10-21-follow-enable-guard.md)。[独立审计](2026-10-21-follow-enable-generation-review.md)包含late-auto／unknown两处窄审发现及修后结论；仅读现成结果，不冒充独立实机运行。

## 测试证据

缓存：`C:\Users\Administrator\AppData\Local\Temp\XisuraFollowEnableGuard-20261021`。root独占`Local\Xisura-release108-build`；所有store和命名管道临时隔离，无真实后台。测试持有原publication信号量模拟发布排队，由生产session真实poll／握手更新状态，未改生产API制造测试入口。

| 目录 | 结果／用途 |
|---|---|
| ui-red | 测试误用不存在的Presets属性，编译失败，不算执行RED |
| ui-red-runtime | 四新方法实际失败；过滤器另匹配两旧方法通过，共6而Expected写4，计数门禁按失败保留；四项RED有效，不能当完整绿验证 |
| ui-green | 6/6，初次修复 |
| ui-final | 9/10；增强关闭测试误用Single，但完整catalog同页多mode选择合法；修测试选择器，未以此误改生产 |
| ui-confirmation | 10/10；早于后续补跟随／未知边界，不作为最终结果 |
| ui-pending-red | 原分组方法扩充后1失败：启用取消后漏掉最新真实模式；修保留原基线 |
| ui-complete | 10/10；早于unknown修复，不作为最终结果 |
| ui-unknown-red | 原分组方法扩充后1失败：等待期间忽略未知证据，恢复后误补旧目标 |
| **ui-verified** | **最终10/10，0skip，Exit0，709输入执行期间零变化；22:26:30–22:27:07** |

本单元仅10个不同关键方法：四新组（native／logical变更、late-auto、关开ABA／取消／Stop／无模式关闭、真实重握、等待poll无重复及最新目标／unknown／expired）；旧灯光发布、旧取代启用、GPU来源组包、真实外部poll producer、手动观察去重、managed End共六方法。增强均在原方法内，不扩矩阵。最终验证后未改生产／测试输入。

## 当前候选实际窗口

Service／Contracts／Hardware输入未改，strict readonly host三依赖与主产物逐一同SHA，直接复用。没有新控制会话、accept-page或pending-session模拟，沿用原已结算journal。

最终host PID15688、普通无参GUI PID30524。初始隐藏时核原PID／路径／出生时间后普通单实例激活同一个GUI；root查看GPU页UIA与自有HWND截图，未触发模式、预设、跟随或数值控件。原托盘菜单正式退出、host正常stop；148请求全allowed `getDeviceState`，其他／拒绝0，候选0。

`window-intermediate/`保存unknown修复前的只读检查：436查询、17原件不变，已正常结束；不拿该旧GUI身份代替最终候选。

## 保存与边界

709最终输入不变；相对前单元4个源码／测试输入改变，仅GUI／GUI.Tests两个产物改变。17当前原配置／恢复权威及E-1802..2236共435旧注册附件SHA不变；最新配置原值按本轮鲜核，不把旧authority哈希强行回写。保留原失败、当前源码快照、输入／产物、截图、日志以支持复核与回退；两份本次生成的0字节stderr经精确检查后清理。

只读窗口及隔离测试不证明实际键盘／跨模式跟随或memory-only点通过。下一步先用真实GetDeviceState／实时resolver绑定实际key／slot／revision／完整Settings，禁止从旧磁盘逻辑模式推断；证明准确新鲜原值与立即精确恢复后才重新准入单点。CPU／风扇未知协议、GPU未知锁表及实物末验仍保留，不重复已有有效回归。完整阶段4、70ID与用户总验收未完成，目标active。
