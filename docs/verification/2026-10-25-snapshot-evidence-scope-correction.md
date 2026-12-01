# 普通快照：Windows/OEM证据范围纠正

2026-10-25。阶段4 **1/6**，仅LIFE4-03完成；H08c仍10/18流程观察。本轮仅核既有文件，没有启动候选、发送硬件命令、修改产品或重建。

## 已核事实

独立审计QuickReverse的1份前值及8帧后续快照：9/9均含`windowsSchemes={}`、`oemConfiguration=null`、`oemConfigurationError=null`。占位值相同不证明这些域实际保持；null错误也不表示读取成功。

`tools/Xisura.ReadOnlyHost/Program.cs:30–45`显示：仅`--capture-oem-current-state`读取OEM；仅传第4参数的方案GUID才填充`windowsSchemes`。普通采集不请求这两类数据。`controls.cpuTuning`内已采集的当前方案及索引仍按其实际字段有效，不能外推所有方案或OEM。

`PawnIoOemCpuConfigurationReader.cs:46–96`中的OEM采集会向0x66发送0x92，再向0x62发送0x84及白名单offset，随后读值。Windows协作mutex与两次一致样本不构成固件ECMT锁或原子性证明。既有92成功记录保留；本轮没有新增适用性或恢复合同事实，不为填补表述而重发命令。标准80对照失败及运行时绑定边界见[既有核查](2026-10-24-v35-read-crosscheck.md)。

## 更正与不变范围

更正[反向GUI报告](2026-10-25-quick-reverse-gui.md)及当前进度摘要的“Windows/OEM保持”：只证空结构相同，不证实机域不变。Fn/触控板4次唯一GUI操作、独立CIM目标/旁路byte确认、反向立即恢复、TrayExit及Host exit0证据不变；这些证据不证明未采集域。GPU可编程项与409项基频差异边界不变。实体效果、跨native完整恢复与最终验收仍待，不增加完成项。

旧冻结报告、原始审计及E-10191–E-10316不改；本报告追加解释其证据范围。旧冻结索引仍为125行/66645bytes，SHA256 `CADC1A4CB9A817F496C40B868DDD73ECCFBE0ACA89A22C107FD24FF0825C8640`。

本轮审计脚本、9份输入SHA/长度及结果保留于`C:/Users/Administrator/AppData/Local/Temp/XisuraQuickReverseGui-20261025/evidence-scope-correction/`；不复制整份历史证据，不生成构建缓存。下一仍核native完整隐藏写集合、Fan保存/生效关系、STSM逆入口及CMEN/FNQS恢复保证；无新事实不重复已过测试。
