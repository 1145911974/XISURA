# 跟随启用代次：最小设计复核

2026-10-21；仅当前 `PresetCatalogController` 指定路径与设计静态复核。未改生产、测试或旧缓存，未运行程序／构建／GUI／硬件。root负责实现及隔离RED；本报告不宣布修复或测试通过。

## 结论

设计针对两个独立的现有软件缺口：同页enable等待期间目标变化仍可申请旧页；disable→enable回到同bool后旧enable仍被视为current。按page递增代次、同一snapshot捕获目标、跨await复核及GPU启用期观察抑制足够，无须更改模式映射、恢复合同或协议。

上一实机误目标不能归因于这两个缺口：旧磁盘Office/Balanced不代表新runtime实时logical；generation1与两次发布后的catalogRevision2符合首次enable直接选择Gaming2。保留原失败及恢复证据，不能把本单元软件修复当作那次实机通过。

## 必须守住的边界

| 位置 | 最小规则／原因 |
| --- | --- |
| 方法入口 | 每次同页开／关都递增该page代次，**在第一个await前**捕获；不能只有enabled=true才递增。不同page不共用一个follow开关代次。 |
| 启用目标 | 只读取一次 `session.State`，由这个snapshot同时解析既有logical规则与非空native；记录真实ConnectionGeneration。不能先调用会另读State的 `CurrentLogicalMode()` 再取native。连接／native缺失时不创建硬件Apply，也不以factory native补齐未知。 |
| 当前性 | enabled且仍为本page最新代次、偏好仍true、连接代次相等、当前可用连接／状态和恢复就绪、自动策略仍关闭、最新snapshot解析的logical/native仍匹配，才继续启用申请。每个影响发送的await前后均复核，并把同一谓词传入内部Publish／Apply的 `isCurrent`。 |
| snapshot替换 | 比较目标值，不用ReferenceEquals；正常250ms轮询换对象和时间戳不能撤销同目标启用。当前logical/native也从同一次最新snapshot解析。 |
| 关闭路径 | disable仍需发布 Follow=false，即使State/native未知、模式刚变或自动策略已开。只用当前page代次／偏好false保护其配置发布；不能复用启用的模式／就绪门禁导致“关了UI但服务仍true”。发布只更新目录，不制造Apply、不恢复已有字段。 |
| ABA | 老enable看到偏好再次true也必须失效；老disable看到false亦须核代次。仅比较bool、全局Apply版本或取消一个CTS不足以隔离在Flush／Publish中等待的旧调用。 |
| GPU启用抑制 | 开始enable时使旧poll intent过期；启用Flush／Publish／Apply／回包全程让GPU观察器只seed，不创建poll Apply。抑制应归属本次version或使用in-flight计数；旧finally不得解除新enable的抑制。disable应立即使旧enable/poll intent失效，不能等待旧请求结束才更新代次。 |
| 结束与退出 | 所有return／异常／取消均在finally释放自己的抑制；结束后恢复正常新模式观察，不重放启用期间丢弃的旧目标。退出门和既有旧任务串联drain保持，不引入等待UI dispatcher自身完成的环。 |

已送达服务的请求无法靠客户端取消撤回；设计保证在发送前发现失效就不发送，已经送出的请求仍依赖既有服务native证据／generation／catalog／lifecycle检查。不能把收到旧回包后返回null描述为“硬件从未写入”。

`ModeFollow` 的native确认级别会保持 `SubmittedUnverified`；不要为了使logical比较通过而把它改成Confirmed，或恢复旧journal逻辑身份。启用目标在回包后是否仍被resolver认定相同，仅影响后续current回调；不能据此否认已执行的页或再次申请映射后的另一个槽。自定义逻辑模式若有当前受支持证据，保持现有规则，不在本修复扩张支持范围。

## 建议4组隔离关键路径

1. **同page ABA**：卡住首enable的Flush或Publish；disable已发布false，再enable同一目标。释放旧请求，只有最新enable可Apply；旧finally不能解除新enable抑制。断言关闭目录确为false、旧调用无晚到Apply，不只检查最终bool。
2. **目标／连接变更**：等待期间分别改变native／logical身份／真实握手代次，释放后旧enable零Apply；正常同值新snapshot不应取消有效启用。使用不同槽内容哨兵，抓错logical/key，服务原生模式写不得被用于补救。
3. **GPU enable与poll交错**：enable等待期间交付每轮新证据及候选模式变化，观察器只seed；release成功或取消后，后续真实模式变化两次新鲜观测才发一个GPU单页ModeFollow。纯相同native／仅execution确认级别变化不能制造第二次Apply。
4. **缺模式关闭与失败清理**：无native／只读或自动策略开启时disable仍发布false且零Apply；enable无可用目标不发Apply；Flush／Publish失败和取消后无抑制泄漏、无旧target重放。可并入现有组，避免超过本单元10方法上限。

这些测试只证明事件／配置与过期请求保护。GPU实物、跨模式物理触发、全退出恢复及其它协议门槛继续未升级；本轮硬件保持零操作。

## 修后综合窄复核（22:27）

当前源码已落实每page开／关代次、同一snapshot捕获logical/native、握手代次／连接／恢复就绪检查、跨await的自动策略关闭守卫，以及Stop先封启用入口。disable／Lighting在无需模式的分支发布配置；GPU启用计数在finally释放，旧任务不会提前解除仍存在的启用抑制。此处未发现新增必须修复项。

上文“启用期间只seed”是初版设计，现由更精确的实现替代：入口以捕获的原mode建立基线；计数期间调用 `Observe(..., deferTransitions:true)`，仍共享原有mode／raw／ParsedMode／0–1秒新鲜度／连接代次验证，清候选但不覆盖有效原基线。未知／过期立即Reset；重连先Reset；能力不可用或自动策略启用也Reset。启用因真实mode变化失效后，后续两次新鲜观测可跟随最新mode；经历未知／过期／重连则恢复后首态只seed，不重放旧目标。不会以“再等下一次模式变化”掩盖启用期间漏跟随。

独立读取 `C:/Users/Administrator/AppData/Local/Temp/XisuraFollowEnableGuard-20261021/tests/` 现成结果：`ui-unknown-red/run.json` 为22:25:17–22:25:48、退出1、1方法真实失败，709输入运行期间无变化；修后 `ui-verified/run.json` 为22:26:30–22:27:07、退出0、10/10、失败／未执行0，同709输入运行期间无变化。`ui-complete` 的先前10/10早于unknown修复，不作为最终结果。增强原方法覆盖最新mode补跟随、null／expired重建基线；已有组继续覆盖ABA／取消／Stop、无模式关闭、真实重握及不重复Apply。

本分支仅读源码与root现成结果并更新本报告；未自行运行测试、构建、GUI或硬件。结论限软件状态机／请求准入；上一GPU单点失败与准确恢复证据保留，不升级实际GPU效果、跨模式物理触发、完整阶段4或最终总验收。
