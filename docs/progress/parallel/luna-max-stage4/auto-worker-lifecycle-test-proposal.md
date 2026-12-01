# AUTO-01／AUTO-12：真实 worker 生命周期隔离测试草稿

2026-10-22。仅方案，未修改C#、构建或运行；无硬件／GUI。建议新增 **1方法** 于 `ClientSessionExitRecoveryTests` partial：`Idle_worker_owns_current_session_disable_stops_and_end_restores_exact_baseline`。不伪造legacy Recovery或旧852E记录。

## 不重复已有证据

- `HomeServiceRuntimeTests.cs:1002-1074` 的 `Adaptive_downshifts_with_curves_strong_cooling_or_missing_client_context`：真实Tick／时钟，但未串起required-client的Disable→Freeze／End。
- `ClientSessionExitRecoveryTests.cs:343-364`：只证明Freeze后worker不探测硬件，Freeze前没有实际Tick触发。
- `.PriorAdaptiveOwner.cs:14-84`：真实自动灯光归属／重启恢复，但直接调用ExecuteAutomaticCommandAsync，未经过Tick／idle判定。

三者不足以替代本次一条完整链；复用fixture及合法producer，不增加重复矩阵。

## 准确的装配边界

`Fixture` 是同partial可访问的private嵌套类（主文件`:1174`）。构造签名为 `Fixture(int curve=OriginalCurve, string? deviceKey=null, Func<CancellationToken,Task<DateTimeOffset?>>? readBootTime=null, Func<CancellationToken,Task<PowerContinuityEvidence?>>? readPowerContinuity=null)`。它已创建Root／Provider／Journal并调用BindGpuJournal、BindModeJournal。Provider初始Turbo、CO−50、AC/DC4700、Fixture.OriginalLight；GPU core／memory为0，但构造`:1287`将VF index60设为75000，其余0，**不是全GPU零**。

使用同一fixture.Provider／Journal重新创建桥接runtime，**不用fixture.Runtime／Begin／End／Write方法**，后者绑定未包桥接的原runtime：

```csharp
using var fixture = new Fixture();
var store = new AdaptiveAutomationStateStore();
// 按 .PriorAdaptiveOwner:20-24 现有隔离写法，只反射测试store基础设施。
const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
typeof(AdaptiveAutomationStateStore).GetField("loaded", flags)!.SetValue(store, true);
typeof(AdaptiveAutomationStateStore).GetField("jsonStore", flags)!.SetValue(store,
    new AtomicJsonStore(fixture.Root, "adaptive-worker-test.json"));
var bridge = new AdaptiveAutomationHardwareProvider(fixture.Provider, store);
var runtime = new HomeServiceRuntime(bridge, journal: fixture.Journal, requireClientSessions: true);
var begun = await runtime.BeginClientControlSessionAsync(Guid.NewGuid(), fixture.Owner, token);
// assert Applied；读取 begun.ClientSession! 后公开配置exit defaults=null。
await runtime.ConfigureClientSessionExitAsync(Guid.NewGuid(),
    new(handle.SessionId, null), fixture.Owner, token);
```

`BindModeJournal(fixture.Journal)`已由构造完成（`:1218-1222`），不要换journal后仍沿用旧委托。设 `fixture.Provider.JournalEveryModeStep=true`，让fake mode真实记录Before／Target／Observed；不要手改execution或注入owner。完整保存初始Provider.Controls、Light、Mode、GPU OriginalOffsets及两个Windows方案，不能用零数组替代真实fake原值。当前End对可读GPU采用官方零目标，会将原index60的75000归零；该行为必须与精确恢复原值区分。若此方法要声明整个会话精确回原值，应在**本方法的fake Arrange、Begin之前**显式建立全零GPU基线并重取完整baseline（可给fake新增仅本测试启用的可选初始offsets，旧默认保持75000）；不改生产恢复目标、不在Begin后篡改capture。若保持现有初始VF，则断言官方零退出，明确不声称全GPU原值恢复。

**唯一fixture能力增量**：Provider现 `ReadTelemetryAsync:1418-1419` 总返回无负载／无AcPowerConnected快照，无法满足3样本暖机。为该fake添加可选 `HardwareSnapshot? TelemetryOverride`，保留 `TelemetryReads++`，返回override或原默认值；其它测试默认行为不变。不要把整个Provider替换为缺恢复方法的新fake。

时钟复用 `.HomeServiceRuntimeTests:1083-1088` 模式：小型TimeProvider持Now，GetUtcNow=Now、GetTimestamp=Now.UtcTicks、TimestampFrequency=TimeSpan.TicksPerSecond。该private类不跨不同测试类直接可见；在本partial定义独立短helper即可，不新增包。每次同时更新clock、TelemetryOverride及store客户端context，不使用真实Sleep。

## 合法配置／目标

三个key：Office2／Gaming2／Turbo2；TargetMap `(office, game, turbo, office, game)`，模式依次Quiet／Balanced／Turbo，CpuWindowsTuning全null。

使用已有验证通过的短时policy（`HomeServiceRuntimeTests:1018-1021`），仅显式开启idle条件：

```csharp
new AdaptiveAutomationPolicy(40,35,1, true,85,90,1,
    20,15,1, 20,30,true, 85,80,1, 1,1,true,30,[])
    { TurboMinimumDwellSeconds = 1 }
```

Office预设携带一个真实Lighting页：schema2、Revision1、Key=office、完整合法payload参照 `.PriorAdaptiveOwner:43-49`，Settings仅 `hex=Set("#0C2238")`，Selection为 `new(ControlPageId.Lighting,true,office,1)`。初始亮度／效果／speed／logo保持OriginalLight。Gaming／Turbo无页，全部CPU／GPU／Fan无目标字段。这样能证明worker实际页归属，避免“只改Enabled／空计划”假成功。

通过 `store.SetConfigurationAsync(config, token, intent: AutomationConfigurationIntent.Enable, ownerSid: fixture.Owner.UserSid)` 初始化有效配置；公开setter完成校验与持久化，不反射塞configuration／owner／Recovery。读取确认 `Recovery=null`、Enabled=true、owner匹配。此处证明store enable语义，**不冒充GUI配置入口通过**。

## 一条顺序测试

1. 构造 `new AdaptiveAutomationWorker(store,runtime,bridge,NullLogger<AdaptiveAutomationWorker>.Instance,clock)`；不要StartAsync启动真实后台循环。反射精确私有 `TickAsync(CancellationToken)`，每轮通过 `bridge.RunAutomationCycleAsync(ct => (Task)tick.Invoke(worker,[ct])!, token)` 调用真实生产周期。
2. 每秒推进1个新样本，连续至少3个样本、相邻≤3秒：Telemetry的CapturedAtUtc及CPU/GPU observedAt均=clock.Now，CPU/GPU使用率3／0、温度60／50、AC=true、Battery95、BatterySaver=false；`await store.SetClientContextAsync(new(clock.Now,null,0,false),token)`。低负载成熟但Idle0时，断言没有Quiet切换／Office目标、灯光仍原值；不靠反射修改worker.configurationChanged／ruleSession跳过条件。
3. 同一连续样本流将context.IdleSeconds改30，下一新鲜Tick触发Office：Provider.Mode=Quiet，Light=#0C2238；store.Status SubmittedTarget=office、LastApplyUtc非空且LastError=null。从store诊断decision取得真正operationId，不手构造ApplyControlRequest。
4. 从 `fixture.Journal.ReadAsync(token)` 断言当前native owner=handle.SessionId；实际lighting字段非空，Origin=Adaptive、ClientSessionId=handle.SessionId，RecoveryScope对应OwnerSid／ServiceSessionId／HardwareEpoch／Identity准确；LastWritten为目标、PendingStep=null、Unresolved为空。不能只看store.Recovery仍null就认为没有恢复归属。
5. 公开 `store.SetConfigurationAsync(config,token,expectedRevision:saved.Revision,intent:AutomationConfigurationIntent.Disable,ownerSid:fixture.Owner.UserSid)`。再推进3轮新鲜Tick：WriteCount不增加，Light／Mode仍目标值，原field owner仍保留，配置Enabled=false、Recovery=null。**Disable不应恢复**，不能把停写误判为恢复。
6. 为避免“只是Disabled挡住”掩盖freeze门，先Freeze原handle成功；用配置setter重新Enable（仅配置，不派发），再Tick一次，断言TelemetryReads／WriteCount均不增加。这个受控配置动作不解除Closing，也不新建会话。
7. 公开 `runtime.EndClientControlSessionAsync(Guid.NewGuid(),handle.SessionId,fixture.Owner,token)`，断言Applied/Error=null；准确回原Turbo、完整CO／Windows两方案／Lighting。GPU按上述明确Arrange后的实际capture与退出合同核对：全零基线时精确恢复；保留index60=75000时则只证明官方零退出，必须保留这项差异，不能宣称整snapshot恢复。原session Completed、恢复sessionId对齐、应有step覆盖含mode/lighting且全Verified、gpuRecoveryReady、字段／原生模式owner／Windows owner／未决全清。再Tick一次仍零额外读写。不要只用steps非空或All(Verified)代替键覆盖。

必要时先确认初始3样本不会因配置重编译当前阶段产生合法同模式提交；如果有，不把它算作idle通过。成功触发必须由Idle0→30的新鲜context推进到Office，并有实际Quiet／灯光差值与Adaptive归属；不得通过修改worker内部判定使测试变绿。

## 限度及交接

只新增这一方法及最小fake telemetry／时钟支持，root先观察实际失败原因再决定是否需要生产修改；已有正确行为的新增覆盖可能直接通过，不能伪称RED。token设有界deadline；同fixture Root内存储，结束由Fixture.Dispose精确清理测试生成目录。不得触真实ProgramData、旧852E／authority或硬件。该单元不证明UI空闲采集、IPC接线、实际机器调度或历史独立snapshot恢复；这些需另按范围验收，不将本测试扩大成完整AUTO通过。
