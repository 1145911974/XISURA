# Fan：实际模块策略与失败即时回滚

阶段仍4/7，Fan实际调速未通过。此次未访问硬件、启动候选或后台，也未安装／发布。

## 新增结论

- 对前轮真实使用的17172字节LpcIO模块作静态解码：SHA256 `3DCF8B2BC80FF642D97C4608511A818642B5BF315FF53DF3DF393D043E71D101`，AMX偏移516、64位cell。固定官方PawnPP `8caadf22f4296a545d0c40346914616e252ffe4f` 的opcode定义与Git blob匹配。slot1设基址4E，4F直接通过端口检查；outb不按value过滤，native0为io_out_byte。输出长度检查在该函数中被编译短路，生产包装仍严格要求0返回字节。
- 对本机磁盘PawnIO.sys原件静态核验：136504字节、SHA256 `FCA6E7D58B0CF38DBB913A2B9E532F48629145D395F454B16A9F58E97B8D3940`。名称表将io_out_byte关联到RVA B5E0；该wrapper验证参数数量／VM地址后调用2710，实际8字节 `48 8B C2 0F B7 D1 EE C3` 执行 `OUT DX,AL`。该成功分支没有value过滤。root与独立Sol均直接核原字节，未将固定源码冒充实际SYS。
- 因此已排除实际AMX及该native成功分支对4F／80的值过滤；未证明现场执行到该分支、已加载镜像身份、物理EC接受写入，亦未解释1060.bit7为何写80后读0。固定源码、V35 DSL与另一个IT5570平台均未提供1060确认语义；不据此加延时、解锁、重试或弱化确认。
- 历史本机芯片55/70/02及手册边界已见[10月21日报告](2026-10-21-fan-v39-mapping-evidence.md)，不重新采样。新Luna报告最初依据目录摘要谈规格书，已明确撤回该依据；保留最终来源局限。该报告的“未确认芯片”仅指本次来源研究，不推翻历史实测，也不冒充fresh V35结果。

## 实际故障的软件修复

前轮映射开启未确认，transport已重新观察原bit7并落盘Unchanged。provider的普通Release随后仍调用ReadControlState，在已关闭映射下抛BaselineMappingUnavailable，误将即时回滚报告为RecoveryRequired；正式End后来才成功。

仅改 `WindowsHomeHardwareProvider.Fan.cs`：Clear后，已完成映射租约与finalize路径一样，不再观察不可用的目标RAM。Clear、归属检查和最终checkpoint仍先执行；LeaseCompleted要求Restored且checkpointSettled，失败仍抛出。未完成租约仍检查目标，End仍独立观察映射。没有把null当零目标，也未更改映射／目标写法或开放未知控件。

新隔离回归先RED 1/1，异常准确位于Release→ReadControlState；最终10/10、零跳过，共10不同方法。新方法覆盖映射写被忽略、丢ACK，以及最终WAL在落盘前／后报错：立即回滚、保留外部目标、原强冷标志恢复、重复Finish安全；未确认checkpoint继续失败，随后可恢复。其余9方法复用关键transport／provider／runtime生命周期回归。每轮786输入前后稳定；首轮静态解码器错误断言亦保留，不混作产品失败。

## 剩余与下一步

1. 先核既有IT5570材料对I2EC访问权限的明确读取属性及适用范围；只在合同成立后考虑一次最小权限只读，不能直接写权限／解锁位，也不重复芯片身份采样或映射写。
2. 无新增协议事实时转同阶段SPL保存值／CMEN与自动化准入，Fan待验保持；不重做已过PPT／MP1／GPU／灯光单点。
3. 本轮生产输入已变。旧789集成清单及前轮host不能用于下一实机执行；先按受影响范围重建并冻结新候选／执行清单，再做实际准入。

最新准确17原件边界仍为 `XisuraFanLiveAdmission-20261023/boundary.json`。本轮仅离线核对原件SHA，未改journal；禁止回填历史journal。

缓存 `C:/Users/Administrator/AppData/Local/Temp/XisuraFanMappingModule-20261023` 保留固定来源、静态SYS输入／有界反汇编、可复现脚本、前后源码／DLL、RED／GREEN／final记录及索引，供审计和回退；均是必要证据。未创建D:产物，无新GUI截图；此前被拒绝的目录清理不重试。完整目标active，总验收前不安装发布。
