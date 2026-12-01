# V35 PM表版本：严格单次查询

2026-10-22 12:19，实际`MRID6_23_P_V35`／MRID6-23。现有签名PawnIO模块在`Global\Access_PCI`互斥内查询；无驱动安装、限制setter、EC数据写、表刷新或恢复回放。查询仍包含邮箱传输寄存器写入，不代表物理总线零写。

| 查询 | 结果 | 完整性 |
|---|---|---|
| `ioctl_get_code_name` | DragonRange=28 | BOOL成功，8字节 |
| `ioctl_resolve_pm_table` | 版本`0x540105`，地址`0x83DF40000` | BOOL成功，16字节 |

此前`advancedCpuPmTableUnsupported`的当前拒绝原因已定位：`PawnIoCurveOptimizerTransport.ReadLimitSnapshot`仅允许`0x540108`，不是V35接口查询失败或地址缺失。未改生产白名单，未将候选槽位用作有效原值。

签名模块来自既有固定LHM依赖：库SHA256 `984B539048880D37257A5EDEAB36378152C54943069F400D68A34565292D35DA`；RyzenSMU模块SHA256 `0CF0FE1296C5C38F4BEE0F96352B35F14D32AB97CB58FD17600646D98507D8AA`。固定[协议源码blob](https://api.github.com/repos/namazso/PawnIO.Modules/git/blobs/81d5042410d4b305af22ce1ece54aeee5310f259)已下载并验证Git blob哈希；其649–670行规定2个ulong输出及PCI互斥；不宣称已从该blob复现嵌入二进制构建。

独立源审：[ZenStates固定布局](https://github.com/irusanov/ZenStates-Core/blob/869b7e82572337e5a673e92230edc92bddf0e44b/Hardware/PowerTable.cs#L304-L311)列出540105大小6B4／540108大小6BC，后部时钟偏移相同，但Zen4标记unverified，未证明限制槽0/2/4/6/8/10/62。不能仅凭两个版本接近放行恢复写。源审未构建、测试或访问硬件。

边界：17份原配置哈希均不变，候选／host0；本轮未采集新的有效CPU控制全快照，不冒称全部硬件数值独立后验一致。诊断源码已编译；无新增测试方法、生产改动或构建。

独立Sol窄审未发现可执行缺陷：严格完整输出、PCI互斥及句柄释放符合本次范围。仅静态审查，无额外运行或硬件访问。

附件E-2798–2808，索引位于`C:/Users/Administrator/AppData/Local/Temp/XisuraV35Resume-20261022/pm-metadata/evidence-index.csv`；诊断源码、模块及来源保留用于复核，不是待删除构建产物。下一按成熟版本化布局或可独立读取FPPT／CTCL的成熟getter取得有效原值，再接现有事务／WAL与保存配置双层恢复；SPL附加状态另行处理。阶段4及完整验收未完成。
