# 风扇协议冲突与恢复证据审查（2026-10-21，Sol）

结论：**现有材料不足以启用本机 V39 EC 风扇写入。** 不应把初始化前零读数登记为可信恢复基线，也不应选择某一仓库的 B20 写法直接替换生产实现。可立即执行的最小修复方向是拒绝不可信基线、保持写入门禁和原有归属保护；恢复状态机扩展须另行实现和验证。

范围：只读固定源码、生产源码和已有离线证据；未调用硬件/WMI/驱动、未启动服务/GUI、未构建或执行数值测试。应用 token-diet、Karpathy 指南。本报告中的第三方“实测”均只是作者主张。

## 来源及固定版本

研究材料根：`C:/Users/Administrator/AppData/Local/Temp/XisuraProtocolResearch-20261021`；其 `source-manifest.csv` 保存来源和文件哈希。下列链接均固定提交。

| 来源 | 固定提交与精确位置 | 能证明的范围 |
|---|---|---|
| JiaolongControl 原版 | `73f2ae839c323c3756337f9a3ffed641070fd618`：[Blding64.cs:71–100](https://github.com/GaoXanSheng/JiaolongControl/blob/73f2ae839c323c3756337f9a3ffed641070fd618/JiaoLongControl/Server/Core/Drivers/Blding64.cs#L71-L100) | 2000=55 后对1060置bit7；目标写入后B20读改写；退出整字节清B20。证明实现，不证明V39语义。 |
| JiaolongControl PR21 | 已合并PR的头 `c818e110d8e7ba6bf41089be643d7759f788121d`：[jlctl.py:90–123](https://github.com/GaoXanSheng/JiaolongControl/blob/c818e110d8e7ba6bf41089be643d7759f788121d/linux-port/jlctl.py#L90-L123)、[253–272](https://github.com/GaoXanSheng/JiaolongControl/blob/c818e110d8e7ba6bf41089be643d7759f788121d/linux-port/jlctl.py#L253-L272)、[534–536](https://github.com/GaoXanSheng/JiaolongControl/blob/c818e110d8e7ba6bf41089be643d7759f788121d/linux-port/jlctl.py#L534-L536) | 端口类仅做读写/2000存活检查，无1060初始化；控制路径绝对写B20=0A/00，注释称动态状态、禁止读改写。 |
| PR21 同提交文档 | [protocol.md:38–51](https://github.com/GaoXanSheng/JiaolongControl/blob/c818e110d8e7ba6bf41089be643d7759f788121d/linux-port/docs/protocol.md#L38-L51) | 仍要求1060初始化，仍把B20描述为手动位并使用读改写。与实际Python路径冲突，不能以“PR已合并”消除矛盾。 |
| TDPC | `a5237cca93ff5b00d5afa257d38885c75ea631ac`：[EcAccess.cs:139–171](https://github.com/kirigayakazima/TDPC/blob/a5237cca93ff5b00d5afa257d38885c75ea631ac/src/Jiaolong.Core/Ec/EcAccess.cs#L139-L171) | 作者称写02读回19、B20为状态镜像；以非零目标判断手动；但实际仍读改写B20，退出清目标/B20。主张与操作存在张力。 |
| MRID6 Linux | `593cfd8e682290034e85c28466cca3ce532afd19`：[mrid6-fan.c:4–16](https://github.com/sakura-zsh/mrid6-fans-controler/blob/593cfd8e682290034e85c28466cca3ce532afd19/mrid6-fan.c#L4-L16)、[84–99](https://github.com/sakura-zsh/mrid6-fans-controler/blob/593cfd8e682290034e85c28466cca3ce532afd19/mrid6-fan.c#L84-L99) | 转速C830=GPU、C832=CPU，小端；退出只清两个目标，不写B20。与其他实现的通道、字节序及释放事务不同。 |
| JL16ProAiFan | `ce1bfa5973cff70199b98a328f7f8e11b5b742f9`：[CFanControl.cpp:53–70](https://github.com/dfwsbylwy/JL16ProAiFan_MRID6-23/blob/ce1bfa5973cff70199b98a328f7f8e11b5b742f9/JL16ProAiFan/CFanControl.cpp#L53-L70)、[CFanControl.h:49–57](https://github.com/dfwsbylwy/JL16ProAiFan_MRID6-23/blob/ce1bfa5973cff70199b98a328f7f8e11b5b742f9/JL16ProAiFan/CFanControl.h#L49-L57) | 注释称IT-557x DLM超过4K时RAM在C000、端口访问须先开1060.bit7；C830/831为CPU高/低，C832/833为GPU高/低。 |

官方资料检索仅检出[ITE IT81202官方手册](https://www.ite.com.tw/upload/2024_01_23/6_20240123162204gq4mc18f22.pdf)等其他型号，未获得与本机完整EC型号对应的1060寄存器定义；未将其他型号外推为IT557x证据。2000=55仅为当前协议签名检查，不能单独证明完整芯片型号、映射状态或V39控制协议。

## 1060：初始化前后不能共享未证明的读数有效性

**已知源码事实：** JL16ProAiFan明确把1060.bit7与通过4E/4F访问扩展DLM RAM联系起来，原版JiaolongControl也执行置位。**未证硬件事实：** 本机是否确属该芯片及该映射机制、bit7关闭时C83x读取实际对应什么、开启/关闭是否只改变访问视图、1060低7位的读改写是否安全。`enable EC RAM`只是第三方注释，不能解释成“开启EC风扇控制”或“所有EC寄存器此前都不可读”。

root已有只读实验：slot1、2000=55；1060/B20/C83C/D前后均0；无EC数据值写入。同期WMI1844/1761，C830..833=AE/00/20/00，两种资料布局均不匹配。该现象既不能证明门控原因，也不能证明零目标为真实自动模式。报告不以EC RAM未初始化作为已确认根因。

可信基线至少要求：完整设备/固件绑定、经过验证的端口序列、已知有效的映射、同一互斥事务内观测、与独立状态来源相符、明确外部控制者处置、首次写入前持久化。重复读得相同值只证明稳定性；不证明读到了目标RAM。软件会话归属也不证明EC归属。

本机离线 `v39-field-analysis.json` 绑定DSDT SHA256 `4C5C0390DE83D988539C262AE0A55FF670EEE08B8D1CD4208F386E88026FF20D`、DSL SHA256 `F675F271275735A32930CA2839C9837A8DA01AC359180CB590F02F0FBA07967F`。其ECF2为SystemMemory FE800400，F1HI/LO=9B/9C、F2HI/LO=9D/9E；root解析FAAP在E2.bit5、FWDE在E2.bit2，而PR21使用bit1/bit0。字段定义提供离线布局依据，**没有证明现场MMIO值、C83x映射、EC释放或风扇响应**。不能为解决C830矛盾直接把PR21所有字段接入生产。

## 生产快照：journal能记录事务，尚不能证明协议

以下行号针对工作树HEAD `aaf9418ed7ed480162526a283e8ffa237d2fad5f` 的读取快照；工作树可能存在未提交更改，以文件哈希为准：

| 文件 | SHA256 |
|---|---|
| `src/Jiaolong.Service/Home/BldingFanEcTransport.cs` | `274FBF06B74C65AD2BA06C40C02199F231A74773E0A3E5AD41C5A21B79CBEEE2` |
| `src/Jiaolong.Service/Home/ControlExecutionJournal.FanRecovery.cs` | `12D7BF61BED90C700E5F132D6408AB7B5968B584572A78A29A4B4625A6CB7461` |
| `src/Jiaolong.Service/Home/ControlExecutionJournal.FanBinding.cs` | `5D12E40CEB2B8C6F75A6C05A2F318187A7384364BF7636D869BFE75EF89D46DD` |

1. `BldingFanEcTransport.cs:279–286,379–394`：先读取四寄存器、建立original/expected和checkpoint，再置1060.bit7。若扩展RAM读数受该位控制，首次快照就可能不可信。初始化后的fresh readback不能追认之前的目标基线。
2. `:310–320`：GPU目标→B20读改写→CPU目标→B20读改写；与PR21绝对写事务不同。不能只改变B20这一行便宣称兼容，因为目标写序和中间态也需要证据。
3. `:352–358`：目标清零→B20清02/08→恢复1060.bit7→重新读四寄存器。若恢复bit7关闭映射，后面的目标读回不能证明刚才确实释放；还可能把不可用的零读数当成成功。
4. `:370–389`：B20只按0A mask比较，并接受实际mask是expected mask的子集，注释称固件清位确认请求。TDPC/PR21的动态状态主张并未证明这种“只清位”的状态机；动态位也可能置位。不能因其可能动态就删除B20归属检查；也不能扩大允许值到所有字节来让核验通过。
5. `:391–394`：首次快照无外部非零目标的拒绝逻辑；`Clear`恢复的是零目标而非original非零目标。现有`Unchanged`可保护未实际写入的外部目标，但不能证明已接管外部目标后清零等于恢复原状。开始接管必须先有可信自动态和归属证据；暂不支持接管第三方手动态。
6. `:465–477`：写前checkpoint与before/attempted候选对中断恢复有价值，须保留。`FanRecovery.cs:24–54`的会话、SID、设备及基线保护也须保留；它们证明应用授权链，不证明寄存器含义。
7. `FanRecovery.cs:68–85`及`FanBinding.cs:35–46`：Released格式和恢复首观测仍依赖四寄存器的mask及零值，未记录“映射有效时已核验目标释放”的独立证据。不能仅调整Clear顺序而保持相同完成判据。

## 最小可执行修复建议（未实施）

### 当前可安全收口

1. 保持本机写资格关闭；读取诊断不得自动调用EC初始化。
2. 新lease先读取1060。bit7未开或映射可信性缺失时，**在任何EC数据值写入前拒绝**，包括拒绝“先置位，再补baseline”。不将此失败写成Released或可信Unchanged。
3. 即使bit7已开，也仅满足一个必要条件；仍须通过独立读数、协议资格和外部控制者检查。未来候选接管只允许可信自动基线；非零目标、未知模式或未完成旧journal均阻止新lease。
4. 仅支持映射已开且由本次lease保持不变的候选流程，可避免新增1060写与撤位后的假核验。当前B20协议未证，故这不是启用写入的授权。
5. 原有baseline.bit7=0或来源不明的journal保持RecoveryRequired及原始证据，不迁移为可信、不重建baseline、不为重试盲目置位。无本应用实际写入的这次研究观测不应产生硬件恢复事务。

### 未来确需恢复1060原位时

必须先补本机芯片/固件证据，并扩展持久状态；以下是必要条件，尚非可直接执行的硬件方案：

- 在映射保持有效、归属仍成立时，按已验证协议释放目标/B20，并用有效映射下的读回及独立风扇观测核验。原始自动策略与“转速看似合理”是不同证明。
- 将该阶段证据持久化，之后才记录1060恢复的before/attempted并写入；最后独立核验1060。需先证明1060在该状态仍可可靠读取以及其修改不会改变控制含义。关闭映射后不要再把C83x读数当完成条件。
- 若最后写成功但完成checkpoint未落盘，重开路径必须依据已持久化的前阶段证明、同一设备/固件/启动状态/授权链和1060候选值恢复；缺失任一条件就保留RecoveryRequired。不得临时重开映射仅为凑四寄存器核验。当前schema无法表达这段证明，不应推断旧记录具有它。
- “先把1060打开”本身也是一次可失败的状态修改；未知目标基线无法用该修改后的快照回填。因此支持初始bit7关闭的完整流程需要单独的初始化恢复阶段，超出本轮最小修复。

## 可落到现有fake的验证位置（本次未运行）

现有`tests/Jiaolong.Service.Tests/BldingLifecycleTests.cs:387–405`无条件从Dictionary读取C83x，不模拟1060门控；`ConsumeFanRequests`又直接实现了清0A位假设。测试通过只能说明代码符合fake，不能验证本机协议。

建议至多六组关键fake验证，不新增硬件调用：

| 现有位置 | 最小增补 |
|---|---|
| `BldingLifecycleTests.cs:167`及`:199` | fake在bit7关闭时令C83x不可用或返回诱惑性的零；新lease必须在任何EC数据写前拒绝，且不标记Released。不要把旧自动重开初始化的断言当硬件事实。 |
| `BldingLifecycleTests.cs:251,286` | 保持写前持久化；可信基线与可用映射检查失败均零数据写；checkpoint失败不改变原始基线。 |
| `BldingLifecycleTests.cs:121,143,222` | 外部目标/B20变化继续阻止写/清除；动态B20的非子集值不得因“可能是固件”自动放行；不删除现有归属保护。 |
| `BldingLifecycleTests.cs:307`及`BldingLifecycleTests.Recovery.cs:8,64` | 若将来实现阶段模型，覆盖目标释放核验后、1060写前/写后、终态checkpoint失败三个断点；门控关闭后禁止借假零读数完成。 |
| `FanEcRecoveryJournalTests.Recovery.cs:22,60`及`FanEcRecoveryJournalTests.cs:35` | 缺失有效映射证据、旧schema、错误scope/firmware/阶段不得转Released；原journal保留。 |
| `MiProviderLifecycleTests.FanRecovery.cs:134,169,198,220` | EC阶段未确认时不得恢复后续固件标志或宣告会话关闭；重试不重复已证明的阶段，也不能迁移未经证明的旧记录。 |

本报告只新增审查文档；未更改生产代码、测试或共享研究manifest。没有生成需清理的构建、截图、驱动或日志产物。
