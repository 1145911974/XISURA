# SPL／CMEN合同与自动化温控单元

阶段4/7，完整目标active。SPL、Fan实机效果及自动化实际触发／恢复仍待；不安装发布。本单元无GUI、后台或硬件操作。

## SPL结论

- 已有92 typed原始快照保存在客户端session；CPU操作WAL已记录计划和逐字段状态。两者尚未组成包含三路活动值、保存字节和CMEN的可恢复操作合同。
- V35 selector2同时影响MP1 4F／5F／60；保存F6=0不是活动SPL=0，不能写回保存0来恢复。缺少三路getter／单位／独立逆操作依据，故本轮不增加无法使用的新baseline，也不开放OEM能力。
- Capture、Prepare、写与恢复的OEM门禁继续拒绝；不是BIOS版本阻断。库存与调用审查：`XisuraSplCmen-20261023/{contract-inventory,wal-gap-review}.md`。

## 确定修复

`WindowsHomeHardwareProvider.ExecuteCpuTuningLocked`首个risk／transport／controller检查，在任何调用前返回Rejected却沿用Mutation.Unknown；批次前置拒绝已经返回NoMutation。单项入口改为NoMutation，避免将已知零写入拒绝误分类为可能改动。

真实RED：`CpuEarlyRefusalTests.Single_and_batch_cpu_preflight_refusals_are_known_no_mutation`首个risk/single断言expected NoMutation／actual Unknown；修复后GREEN1/1。单项分别覆盖三个条件，硬件准入／调用0；batch仅作为早期拒绝对照，fixture没有Writable兼容配置，不能声称隔离证明batch各条件。生产仅改此一行。

## 自动化策略证据

`Jiaolong.Automation.Tests/AdaptiveFilteredSessionThermalTests.cs`直接使用实际策略：

- CPU／GPU分别缺失或过期阻止本来可达的Turbo候选，正常温度对照实际到Turbo。
- 持续软高温14秒不提前降档，第15秒Turbo→Game并要求交还EC。
- 紧急温度2秒不提前动作，第3秒Office／EC意图；冷却未满30秒保持，满30秒解除后重新累计负载候选。
- 缓存热样本不冒充持续紧急高温。

最终Automation4＋Hardware2＋Service4，共10不同方法全部通过、零跳过；各次最终构建789输入一致。Service包含新CPU拒绝测试、新温控worker、原idle生命周期和原前台消失宽限各一项。

新worker用实际runtime／journal和fake硬件：连续fresh emergency满3秒后先交还EC；Release拒绝时不推进Office；允许后确认Release先于Quiet、Fan页不重新套用强冷；Disable停止、End恢复原模式／目标，字段和未决均0。首试fixture误认为warmup第三tick不会重编译原模式，实际出现1个同模式请求；保存精确失败源与TRX后修正前置断言，未改生产／阈值，retry及final均通过。它不证明实物EC接管或负载稳定性。

## 不放宽的确认边界

`unverifiedNativeMode`不能用相符的请求态回显清除：当前Windows模式证据为RequestStateUnverified，不证明有效性能设置。后续若要独立解锁，须与操作／session／epoch关联的有效状态证据；本轮未伪造确认。`automation-callsite.md`保留此限制。

缓存全部位于 `C:/Users/Administrator/AppData/Local/Temp/XisuraSplCmen-20261023`。17原件以FanLiveAdmission边界After为准，不回填旧journal；新Service已变化，下次实机须重建受影响候选及执行清单，不复用旧host。

root最终核验：789源码／构建输入在三个最终套件之间一致；相比上一单元786项仅一个生产源码变化、三个新测试。14份最终源码／DLL加4份RED前冻结均有SHA；17原件保持。必要失败／恢复依据、当前及回退DLL保留；未生成发布包／截图，也未重试此前被拒清理目录。独立审查 `thermal-independent-review.md` 无必须修项；Release失败fixture在BeforeWrite之前拒绝，commands=0只说明无已接纳写回调，不代表未尝试Release。
