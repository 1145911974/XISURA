# Fan映射失败：固定来源复核

实机试验与恢复见[本轮](2026-10-23-fan-live-admission.md)。E-4342–4576已独立逐项核SHA：234索引项/235账本行，历史2112169字节前缀不变。

root与Sol未找到确定的生产selector或Pawn参数错误。固定V35 JL16ProAiFan ce1bfa5、washyda 387e348使用相同4E/4F序列及1060 OR80；成熟实现没有开启后读回确认、等待或重试，不能据成功调用削弱本项目确认。

缓存PawnIO.Modules 24425a5源码允许slot1的4E/4F双向访问，outb无indexed value过滤；该源码与实际17172字节模块的精确构建关系未证，不能据此排除二进制策略差异。实际模块已证与LHM 3d331e3资源SHA相同。3份相关源码SHA仍匹配历史清单。

下一：核实际17172模块对应源码/策略及V35固件1060读回语义；先离线取得新增事实，再决定最小修复和受影响验证。无新依据不重复映射写、不盲加延时/放宽读回。SPL/自动化仍待，完整目标active、阶段4/7。

附件：`C:/Users/Administrator/AppData/Local/Temp/XisuraFanLiveAdmission-20261023/mapping-source-locations.md`。本后续无新构建、测试方法或硬件访问。
