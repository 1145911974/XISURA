# Fan 映射分阶段日志实施计划

目标：先使生产日志准确表达“映射已开始、目标基线尚未取得”，避免猜测目标0或在开启映射后才补WAL。此单元不开放映射写入，旧transport遇到新阶段须明确拒绝并保留恢复记录。

已授权产品行为不变：启动只读；显式控制才可获取lease；退出交还自动并恢复原映射；每点立即恢复。用户授权自主推进，按既定设计执行，不另设确认步骤。主对话独占源码修改、构建与硬件。

- [x] RED：8个新关键方法＋2个原日志／工厂方法；新字段用JSON构造，使旧生产代码可编译并出现行为失败。
- [x] 模型：可选MappingLease保存原始字节、预期值、写入候选、是否已捕获目标及映射恢复确认。尚未捕获目标时三组目标字典必须为空。
- [x] 存储：原始字节／scope不可变；仅已确认map1且无待确认写，才允许空基线晋级为完整四字段；禁止降级、丢metadata或改首次目标基线。
- [x] 绑定：Closing仅恢复原映射bit，不允许开启映射、晋级或写目标；深拷贝返回记录。完成必须有合法阶段、无Pending和准确映射恢复。
- [x] GREEN：同10方法，无硬件；旧transport对新metadata明确拒绝，不能由新日志合同绕过旧恢复路径。
- [x] 冻结源码／产物并登记验证：781项测试构建输入（与旧783集成范围不同）、6源码／8 DLL冻结、17原件与70ID保持；Final2 10/10（8新＋2旧），RED及复核回归证据见[报告](../../verification/2026-10-23-fan-mapping-journal.md)及Temp/XisuraFanMappingJournal-20261023/verification.json。后续单元接transport实际获取／准确恢复和runtime独立退出观察，再做必要最新host/GUI集成及实机准入；本单元不计Fan功能通过。

- [x] 最终收口登记：E-3959–4017共59行／57项索引独立核对；旧ledger字节前缀、14份冻结、781输入、17原件及70ID保持，见E-4018／root-verification.json。未重跑测试，未开放硬件；阶段4继续。

修改范围：ControlExecutionJournal.FanRecovery.cs／FanBinding.cs（模型、存储、绑定），BldingFanEcTransport.cs（新阶段拒绝），新FanEcRecoveryJournalTests.Mapping.cs。所有缓存C:；构建mutex为Local\Xisura-release108-build。禁游戏／跑分／轨迹／MUX／睡眠／重启／安装发布。
