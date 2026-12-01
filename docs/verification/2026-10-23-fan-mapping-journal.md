# Fan 映射分阶段日志：生产合同与隔离验证

结果：日志合同单元完成，最终10/10、零跳过。不是风扇控制／退出恢复或阶段4通过；新metadata尚未接入transport和runtime退出观察，旧transport在任何端口调用前明确拒绝它，不能借日志扩展开放硬件。

## 改动

- `ControlExecutionJournal.FanRecovery.cs`：新增可选MappingLease。原始映射字节、预期值、写入候选、目标是否已捕获、映射是否恢复均为必填JSON字段；缺失不能默认成0／false。目标未知时三组目标字典必须为空。
- 只有映射已确认开启、无待确认写，才允许空基线晋级成完整四字段。scope／原始映射不可变；禁止丢metadata、回退阶段或替换首次目标基线。旧JSON缺少整个MappingLease仍按原四字段合同处理，不将旧map0洗白。
- `ControlExecutionJournal.FanBinding.cs`：恢复writer分阶段检查；Closing只允许释放，禁止开映射、晋级和写新目标；返回记录深拷贝候选数组。映射恢复、合法终态和全部Pending清空后才判完成。
- 保留旧同会话“非零首基线→释放→重取→Closing”的首基线规范化；新增检查不会提前比较未规范化的legacy基线。
- `BldingFanEcTransport.cs`：新metadata返回`bldingFanMappingRecoveryNotIntegrated`，不进入OpenCore或读写EC；原映射关闭拒读目标的保护继续保留。

## 测试与独立审查

8个新方法在`FanEcRecoveryJournalTests.Mapping.cs`，复用原Fixture／PortBus；连同原日志重开和生产工厂跨Closing两个方法，**共10个不同方法**。覆盖持久化／重开、晋级条件、首次基线／metadata不可丢、缺字段／坏Pending／假完成、准确完成、恢复归属深拷贝、同会话重取、跨Closing禁止晋级、legacy回归及零EC写拒绝。

缓存：`C:/Users/Administrator/AppData/Local/Temp/XisuraFanMappingJournal-20261023`。所有运行持`Local\Xisura-release108-build`，输入清单前后SHA一致。

| 运行 | 结果／说明 |
|---|---|
| red | 8失败／2通过；旧生产代码可编译，新行为失败。 |
| green1 | 1失败／9通过；测试首个恢复提交缺少已知中间值候选，被正确拒绝。修夹具为先观察或保留丢ACK候选，没有放宽归属。 |
| green2 | 10/10。 |
| review-red | 2失败／8通过；补缺字段不能默认为零，以及mapping-only完成后重取晋级。随后加JsonRequired并修first-only重取检查。 |
| final | 10/10。 |
| legacy-red | 1失败／9通过；Sol复核发现Closing检查过早比较legacy重取基线，新增23→0→40→Closing恢复0场景复现。 |
| final2 | **10/10，零跳过**；Closing禁止晋级只针对MappingLease，legacy沿原规范化顺序。 |

Sol独立复核上述Closing条件及规范化顺序后通过。root另核调用边界：当前硬件调用者未创建新metadata；真实transport仍拒绝新metadata，不依赖UI禁用维持门禁。无新硬件调用者，不用旧候选窗口冒充新源码集成；本轮未启动GUI或硬件后台。

## 边界与下一步

root的`verification.json`核最终781项测试构建输入、冻结源码／关键DLL、准确17原件及70ID。该runner与旧集成输入清单范围不同，不按旧783加一推算。旧813预执行清单仅3个生产源码发生预期变化；候选产物保留，但该清单不能直接用于下一实机执行，须重建当前源码host／准入清单。

准确原件边界仍为`XisuraV35PptRoundtrip-20261023-completion/boundary.json`。未修改本机性能值、配置或journal；无游戏、跑分、轨迹、MUX、睡眠、重启、安装或发布。

清理：已逐路径检查16个生成Debug目录（465文件／101456896字节），但执行前被自动审批策略拒绝，实际删除0。原目录保留，不换工具或路径重试；`cleanup-plan.json`和`cleanup.json`留存分类及拒绝结果。6份源码／8份DLL快照保留作核验与回退。

下一最小单元：让transport显式获取映射lease并在每个阶段准确恢复，再接通映射关闭后的独立退出观察；不能合成目标0或把旧ReadControlState失败当成功。完成必要集成后才安排实机小步、立即恢复及独立确认。SPL三路有效原值／保存字节恢复仍待，自动化随后；完整目标仍唯一阶段4，70ID和用户总验收未过。
