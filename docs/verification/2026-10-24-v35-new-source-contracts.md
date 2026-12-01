# V35 新来源与恢复合同窄审

阶段4/7；目标硬件 MRID6_23_P_V35 / EC0.35。未改生产源码、构建、启动候选或操作硬件；不将资料检索记作实际功能通过。

- 两路代理并行，root复核：12次网络/搜索尝试，11个HTTP200原始响应，1次搜索工具失败原样保留。URL、HTTP、UTC、长度及SHA256均冻结；不同平台不移植寄存器。
- washyda 非默认分支 `7f09d226e7458fb85b92ac552e337aee7e8114cf` 对固定 `387e348192d0ac527bd1cf986738ef603448212c` 增1提交/16文件。新增 Linux platform_profile 接线，README引用外部 bitland-mifs-wmi；未提供OEM活动标量或影子状态逆操作。zhaob1n branches仅main且tip仍固定7c6a390，releases空。没有声称这两个仓库默认分支此前均ahead0；已知旧compare属于RyzenAdj/ZenStates。
- 沿新引用找到 [Linux上游固定源码](https://github.com/torvalds/linux/blob/d3666875c75eb1bc8090343fa0d6fc8fb7924356/drivers/platform/x86/bitland-mifs-wmi.c)。同MIFS GUID、GET250/SET251；fn8实现模式读写。CPU_POWER=23仅enum声明，fn22是实际温度监测；没有活动温限/功耗getter或CMEN/ITSM/STSM/F6/F4精确逆操作。297–323行只保存并重放模式枚举；未执行睡眠或该路径。
- 初次上游提交 `dc1ec4fa86b2b8bba2b6122f2b4420217b5bae9e` 的官方文档明确模式变更影响EC管理的PL1/PL2及风扇曲线。不能据模式枚举回到原档就声称全部关联数值准确恢复。当前源码没有本机V35/EC修订适用表，也没有1060语义。
- 新候选 passiveEndeavour/it5570-fan 属 AceMagic W1/Phoenix；README称IT5570 rev02，固件定义寄存器。实际使用ACPI EC0F风扇duty、22/23读RPM及2E/2F只读温度。固定的是Git tree `033b1596753610d6605e6e575a92050cd88afbaf`，未单独捕获commit；两个HTTP200源码响应的Git blob与tree严格匹配。该来源不能桥接本机1060.bit7写80读0。
- root校验11响应、CPU三份patch与compare映射、fan两份Git blob、Linux官方文档patch映射；当前811生产构建输入和最新17配置/journal边界逐项保持。未重复已审setter、调用未知6B、写1060、启AUTO、解锁OEM或安排数值重测。

覆盖边界：未检索washyda release附件；未证明Fedora实装版本；Linux路径历史只取per_page=1首页（Link显示5页），未抓后续官方文档修订。结论仅限已冻结源码，不能推断协议不存在。

证据根 `C:/Users/Administrator/AppData/Local/Temp/XisuraV35NewSources-20261024`，保留用于协议复核/回退来源；没有新build/obj或待删生成物。最新真实硬件边界仍为 `XisuraGpuPresetDisplay-20261024/attempt2/final-boundary.json`，不伪造新会话。下一独立项为HOME07 Fn锁定位实窗往返准入与立即恢复；实体Fn效果留最终人工。OEM/Fan仅随明确新事实推进，完整70ID及总验收保留；不安装发布。
