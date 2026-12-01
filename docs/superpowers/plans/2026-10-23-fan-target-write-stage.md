# Fan 目标写入阶段与恢复顺序

**Goal:** 持久化区分仅开启映射与实际尝试过目标写入；恢复映射前证明目标已按该分支处理。

**Architecture:** 复用现有MappingLease与逐字段WAL，增加必填sticky TargetWritesStarted。首次目标/控制值写前记录true，即使写入同值。未写目标的恢复保持外部原目标；写过目标的恢复先确认归零、清Pending，再恢复1060。旧无MappingLease合同不变，新metadata仍在transport前拒绝。

**Tech Stack:** C#／System.Text.Json／MSTest；沿现有10个测试方法扩展，不新增方法。

授权：用户已要求自主解决中途问题、每点立即准确恢复；本单元落实既定恢复要求，不另设审批。启动/GUI/硬件写入均不在本单元范围。

- [x] RED：缺必填阶段、同值写后丢阶段、未写目标分支夹带目标WAL、未清目标便恢复映射、Closing新起目标写，均由现10方法复现。
- [x] 实现：FanRecovery校验状态与转移；FanBinding禁止Closing升级写阶段，恢复首次观察保持阶段归属。只改这两份生产文件及Mapping测试。
- [x] GREEN：持Local\Xisura-release108-build；相同10方法通过，输入前后不变；独立Sol审查。
- [x] 冻结/登记：E-4019–4067共49附件行（46项索引及索引/前缀/旧验证脚本），root独立核验见E-4068–4069；781输入、6源码/8 DLL、17原件、70ID及Fan CSV/MD一致；五轮为同10方法。旧ledger字节前缀保持，未改已登记报告/附件。门禁保留，完整目标仍阶段4。

后续transport顺序：签名及1060原值→空目标WAL→开启映射写前WAL/确认→前后检查映射的首次目标捕获→目标写入阶段WAL→逐字段目标释放及确认→保留低7位的1060恢复WAL/独立确认。失败不得合成目标0；map0下不得读目标。runtime必须增加独立映射恢复观察，不能直接调用旧ReadControlState；接通并验证前保留拒绝门，再重建当前host/GUI及实机准入。
