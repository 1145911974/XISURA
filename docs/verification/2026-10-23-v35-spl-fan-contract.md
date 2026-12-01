# V35 SPL／Fan：协议与恢复合同窄审

结果：SPL 的写入链已明确，准确恢复仍待；Fan 的 V35 映射开启路径可复用，先补分阶段 lease。阶段4／70ID／总验收均未通过。本轮仅源码、固件文本及文件哈希核对，无构建、候选、硬件读写或数值测试；不重做已过 PPT／MP1 往返。

## SPL：已证与未证

本机材料：`C:/Users/Administrator/AppData/Local/Temp/XisuraV35Resume-20261022/`。

| 环节 | 精确合同／证据 |
|---|---|
| WMI23 selector2 | `firmware/SSD2-5473D9F15070.dsl:654–658`：FUN4写CSPL/F6，再调用MSPL；不是独立单寄存器写。 |
| MSPL | `V35-DSDT.dsl:5103–5135`：按DBFS／CPUT条件限幅，整数×1000，调用MODP(05／07／13)。F6=0不会跳过调用。 |
| ALIB | `firmware/SSD1-05AB32559128.dsl:320–325,1911–2010`：ALIB(0C)→A032，05→MP1 4F、07→5F、13→60。不能仅看DSDT的External便称映射未知。 |
| 邮箱 | 同SSD1:1301–1361,1827–1847：A018写参数窗03B109C4起及命令窗03B10530，响应03B1057C；32位参数原样传入。 |
| 单位边界 | 已证的是F6经限幅×1000的载荷，不等于证明三码的接收端单位都为mW。固定RyzenAdj将60称slow-time，不能据固件倍率擅改其单位或将其等同SlowPPT。 |

现有92读取是保存字节，不是三个活动值的getter；PM540105槽2／MP1 3E的PPT不替代SPL。45W旧模式记录不能作当前SPL实读。缺口是4F／5F／60各自准确有效原值、独立逆操作、F6保存字节及CMEN关联状态的准确恢复；不是BIOS版本或命令映射不明。

生产`WindowsCpuTuningTransport`的Capture／OEM写／恢复仍经`EnsureOemLimitSessionRestorable`拒绝，未放宽。不能用WMI selector2写回原保存0，也不能用模式重选代替准确恢复。

## Fan：可复用协议与项目实现缺口

固定V35来源：[washyda/mrid6-control-center 387e348](https://github.com/washyda/mrid6-control-center/tree/387e348192d0ac527bd1cf986738ef603448212c)，缓存`XisuraProtocolNewSources-20261022/sol-washyda/sources/src/backend.rs`。

- 已知路径：检查2000=55，开启1060.bit7；C830..C833读两路转速，C83C／C83D写两路设置。第三方读错降零和Off只停写不直接移植。
- 缺失实现：当前`FanEcRecoveryCheckpoint`强制四字段完整基线，`WriteRegister`写前又要求该基线已持久化；而映射关闭时C83C／C83D基线不可读。直接在Open里加OR80将绕过首次基线WAL，不能如此修补。
- 下一最小单元：分别保存“原映射／开启待确认”与“映射有效后的目标基线”，映射写前落盘；恢复未捕获目标的阶段只处理归属明确的映射，目标未知不得填0。完整基线阶段沿用既有目标WAL、部分失败与外部漂移保护。新结构须完整接通校验、绑定／归档、恢复重开，不能只改transport。
- RED关键路径≤10方法：映射关闭的分段捕获；开启失败／已写但回包丢失；基线捕获中断；同／新进程恢复；部分目标写；外部改动；旧完整记录兼容。先软件验证，恢复合同闭合后才准入本机小步，并立即恢复独立确认。B20及交还自动仍须按现有固定来源核对，不因第三方没有完整恢复而放弃项目实现。

## 当前边界与接续

唯一准确17原件边界仍为`XisuraV35PptRoundtrip-20261023-completion/boundary.json`，本轮不前移journal、不回滚旧Completed。核验见`XisuraV35SplFanContract-20261023/verification.json`，同时补登记两份先前索引后生成的`Verify-Registry.py`，不修改旧冻结索引。

下一：Fan分阶段lease数据合同／关键RED→最小生产实现；SPL活动原值及保存字节恢复继续保留待验，自动化随后。仅同一阶段内推进，不将未闭合协议算通过；全部禁测、每点立即准确恢复、不安装发布约束继续有效。
