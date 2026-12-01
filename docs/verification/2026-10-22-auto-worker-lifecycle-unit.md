# 自动化新会话：真实 worker 隔离生命周期

新增一条连贯关键路径已通过1/1；只改测试及fake，生产未改。AUTO-01／AUTO-12的当前worker生命周期已有隔离证据，不代表IPC、实机空闲调度或完整功能通过。唯一阶段4保持。

## 验证范围

`ClientSessionExitRecoveryTests.IdleWorkerLifecycle.cs` 使用原恢复fixture、同一真实journal、required-client runtime及真实 `AdaptiveAutomationWorker.TickAsync`，经生产 `RunAutomationCycleAsync` 调用。存储明确为fixture的C:临时目录；不使用ProgramData、旧852E或任何真实硬件。

单方法按顺序证明：

1. 公开Begin及配置退出规则，明确当前owner／session；有效配置setter启用三模式目标，只有Office携带Lighting页。
2. 新鲜低负载连续样本、Idle=0保持原灯光且不进入Office；Idle=30的下一新鲜周期实际进入Quiet、灯光 `#0C2238`，并记录真实operation及Lighting页。
3. 模式及非空Lighting字段归属当前session、Adaptive来源、正确owner／service session／epoch，PendingStep为空、未决0。
4. 公开Disable后连续三周期无新增写入，保留模式／灯光目标及原恢复归属；Disable不是恢复操作。
5. Freeze后重新启用配置，再跑真实周期，TelemetryReads与WriteCount均不增加。没有靠Disabled掩盖冻结门。
6. 正式End后，模式／灯光／完整CPU结构及两个Windows方案准确回试前值；GPU核心／显存及127个VF偏移符合官方零目标。会话Completed且sessionId匹配，恢复计划含mode、lighting及三GPU必要step，全部Verified／gpuRecoveryReady；字段、模式owner及未决均清。结束后再次Tick仍无新增遥测读取／写入。

**GPU原VF第60项为75000，其余零，核心／显存零。退出把该VF项归零符合产品规则，不能声称GPU精确回试前值。** 本测试没有修改生产目标或把原75000伪写为零。它只检验fake约定行为，不证明真实原生模式副作用。

## 失败与修正

首次 `tests/first` 编译成功、1方法失败：fake外层HomeHardwareState为Ready，但内部Capabilities.SupportState仍默认Diagnosing，worker按生产门禁暂停。未进入触发／恢复断言，不认作生产缺陷或产品RED。

仅fake增加可选 `CapabilitySupportState`（默认仍Diagnosing），本方法显式设Ready；可选 `TelemetryOverride` 也保留原默认行为。没有修改worker判定、私有规则状态、模式准入或恢复实现。Sol独立复核确认此边界。

`tests/capability-ready`：00:53:50–00:53:58，1/1、0失败／跳过、exit0；711输入前后无增删／SHA漂移。缓存：`C:\Users\Administrator\AppData\Local\Temp\XisuraAutoWorkerLifecycle-20261022`。只有2个测试源码相对上一单元变化；9路径产物仅Service.Tests.dll改变。复用原候选实窗证据，不为未变生产代码重新启动软件。

17份本机配置／恢复权威前后SHA相同，候选／host0；未启用本机自动化、未调参、未安装发布。保留失败、最终TRX、准确输入／源码／产物及原件边界证据，无无用截图／空日志生成。

## 实机准入仍待

同模式＋只灯光也不能保证无模式写：worker发Adaptive，runtime默认 `applyNativeMode=true`；只有专用LightingFollow／ModeFollow关闭模式写。既有确认复用要求同进程、同epoch、已Confirmed且3秒内，磁盘旧记录或硬件当前模式不足。GPU PresetUse的同模式特例不适用于Adaptive灯光。

因此不通过预先写模式播种确认，不以“页全Keep”或“当前模式相同”开启本机auto。未知CPU模式副作用／可信原值及精确恢复仍是实机门槛；历史Recovery非空继续保守拒绝。下一应按现有CPU协议及原值合同推进，已证隔离链不重复扩大矩阵。完整70ID、实际自动触发／计时／退出效果及用户总验收仍待。
