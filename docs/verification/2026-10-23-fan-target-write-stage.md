# Fan 目标写入阶段与映射恢复顺序

结果：日志合同补强，最终final2 **10/10、零跳过**。未启动GUI/后台或访问硬件；不代表Fan控制、退出恢复或阶段4通过。transport仍在任何端口调用前拒绝新metadata。

## 改动与边界

- `ControlExecutionJournal.FanRecovery.cs`：MappingLease增加必填TargetWritesStarted。同值目标写入也须在写前WAL置true，重开后不可退回false；未知/缺字段拒绝。没有整个MappingLease的legacy合同保持。
- 未捕获目标禁止写入阶段；未开始写目标时禁止目标Pending或偏离首次基线、禁止Released；写过目标禁止Unchanged。开始恢复映射前须无目标Pending，写过的目标/control归零，未写的目标保持基线。
- 空目标→完整捕获必须单独持久化，不能在晋级提交中夹带目标写入阶段。
- `ControlExecutionJournal.FanBinding.cs`：恢复首观察保持写入阶段归属；Closing通过禁止阶段变化的既有baseline检查拒绝false→true。原legacy退出规范化顺序保持。
- 本轮只改上述两份生产文件和既有Mapping测试。新字段目前没有生产硬件创建者；未删`bldingFanMappingRecoveryNotIntegrated`门禁。

## 复现与验证

沿用原8个Mapping方法及2个legacy日志/生产工厂方法，共10个不同方法，无新增测试方法。运行均持`Local\Xisura-release108-build`，输入前后SHA保持。

| 运行 | 结果 |
|---|---|
| red | 3失败/7通过；同值写丢阶段、非法阶段和Closing新增目标写真实复现，编译成功。 |
| green | 1失败/9通过；释放夹具未提交首次原值观察，被原归属规则拒绝。补首次观察，未放宽生产校验。 |
| final | 10/10。 |
| promotion-red | 1失败/9通过；root自审发现首次目标捕获可夹带写入阶段，新增断言真实复现。 |
| final2 | 10/10、零跳过；晋级要求TargetWritesStarted=false。 |

缓存：`C:/Users/Administrator/AppData/Local/Temp/XisuraFanTargetWriteStage-20261023`。`verification.json`核781项测试构建输入、6源码/8 DLL冻结、准确17原件及70稳定ID。相对前日志冻结仅本轮两份生产文件和Mapping测试变化；旧报告/冻结保留为历史证据，不代表当前源码。

准确原件边界仍为`XisuraV35PptRoundtrip-20261023-completion/boundary.json`。不能使用旧813实机清单安排本轮源码实机操作；下一集成必须重建当前host/GUI与准入清单。

先前自动审批策略拒绝删除16个生成Debug目录，约97MiB；目录保留，本轮未重试或改用其他删除方式。测试证据/冻结用于复核和回退，保留。

## 下一单元

transport映射获取/写前WAL/分阶段恢复与runtime独立退出观察必须一起接通；map0下不能读目标或伪造0。完整捕获后再次获取映射的生命周期仍须明确，当前合同拒绝该重开WAL，不能把日志合同通过当成重取功能已实现。随后重建当前host/GUI、软件集成，再按fresh原值→小步→finally立即准确恢复→独立确认安排实机点。

SPL三路有效原值和保存字节/CMEN准确恢复仍待；不重复已过PPT/MP1、灯光/GPU有效验收。唯一当前阶段4/7，用户总验收未过，不安装发布。
