# CPU-P01：保持原生模式的 OEM 写入与原配置 getter

2026-10-21；应用 Karpathy、token-diet。仅静态源码/固件、固定上游源码及依赖二进制字符串检查；未加载程序集或驱动，未调用硬件、WMI、服务、GUI，未构建、测试、安装、发布或提交。保留原有 dirty。本代理仅更新本报告；测试由 root 统一执行。

## 当前生产状态

- `PrepareOemLimitsAsync` 对非空 OEM 计划、`WriteMiPowerFieldAsync` 对字段写入、`RestoreOemTransactionAsync` 对 OEM 事务恢复，均先经 `EnsureOemLimitSessionRestorable` 抛出 `cpuPowerModeIndependentProtocolUnverified`。prepare/字段写入已不调用开启 custom 的旧入口；恢复旧实现仍在门禁之后，不代表恢复能力已完整。
- 服务温度/SPL/SPPT 的 `oemModeSideEffectUnknown` 门禁保留。此交付是阻断危险路径，不是 CPU 功能支持完成。
- `CaptureTransactionAsync` 仍只捕获 PM 生效值及 MI custom 状态，没有 CTCL/FPPT 原配置 getter；不能直接解除门禁。

## 证据与边界

- 本机 `MRID6-23 / MRID6_23_P_V39` 的 SSD3 WMAA set23 子项 2/3/4 直接执行 MSPL/MFPT/MODP，不检查 CMEN，也不改 ITSM。子项 1 会选原生模式并打开 CMEN；子项 0 会恢复模式。固件位置、哈希及 ALIB→MP1 接线见 [协议核查](2026-10-21-sol-cpu-protocol.md)。这是静态证据，未证明运行时完整往返。
- 门禁后的旧恢复实现会恢复整组 OEM 值（含 SPL）、CMEN，按原 CMEN 再写整组，随后补写六个 SMU 上限；不能重新放行这一整组路径。
- SPL 对应本机 MP1 `4F/5F/60`；当前快照没有命令 60 对应状态的完整原值及恢复合同。温度或 FPPT 操作不能以恢复为由额外发 SPL。

## 运行时设备绑定

现有构造仅收到 `VerifiedWmiBinding`，没有实际主板/BIOS。其 `ManifestId` **不能**作为 V39 运行时证明：`ManifestResolver.ResolveInterfaces` 对 `Jiaolong16Pro2023` 按接口匹配，未要求 BIOS 精确匹配。

可用的实际身份来源在服务 `WindowsHomeHardwareProvider.ReadIdentity`：`Win32_BaseBoard.Product`、`Win32_BIOS.SMBIOSBIOSVersion`。生产构造位于同文件 `EnsureCpuTuning` 路径，尚未向 transport 传递这些值。

可合入实现应同时满足：

1. 生产构造传入实际身份；transport 对主板 `MRID6-23`、BIOS `MRID6_23_P_V39` 和完整 MI provider/method 绑定作精确检查。空值、未知型号、不同 BIOS/实例均不能继承本机结论；不能新增没有生产调用的布尔开关。
2. 仅子项 3/4 成为候选；prepare 与字段写入均不发子项 0/1，SPL 继续拒绝。服务 `oemModeSideEffectUnknown` 门禁保留。
3. 事务记录实际尝试字段（发送前记录，兼顾部分成功后报错），分别捕获 CTCL/FPPT 原配置与独立 PM 生效原值。恢复仅写尝试字段，不触碰 SPL/CMEN/ITSM；若恢复原配置不能恢复原 PM 状态，还需经证实的独立 PM 恢复合同。不能拿 PM 生效值、整数舍入值冒充原配置。保留完整 PM、配置、模式、CMEN 比较以发现旁路变化，不能用镜像或写响应代替生效读回。
4. 生命周期中止仍立即阻断后续调用；只有恢复和独立校验成功后清除原值。已有 Windows/原生模式事务不能被缩减。

## ECF2 与 ECAV 的实际合同

离线根目录：`C:/Users/Administrator/AppData/Local/Temp/XisuraProtocolResearch-20261021`。

| 来源 | 静态证据及含义 |
|---|---|
| `V39-DSDT.dsl:4702–4703,4876–4908` | ECF2 为 SystemMemory，基址 `0xFE800400`、长度 `0xFF`。ITSM=`+E4`、CMEN=`+F0.bit7`、CSPL=`+F6`、FPPT=`+F7`、CTCL=`+F8`；绝对地址分别为 `FE8004E4/FE8004F0/FE8004F6/FE8004F7/FE8004F8`。后三项是原配置。 |
| `V39-DSDT.dsl:4646,4678–4698,4911–4941` | ECAV 是 AML `Name(ECAV, Zero)`，`_REG` 仅在 `Arg0==3` 时赋 `Arg1`。ECRD/ECWT 先取ECMT锁，再检查ECAV；读失败返回零，写失败不写。ECAV不在ECF2镜像中。 |
| `firmware/SSD3-6B9E39582A65.dsl:429–438` | WMAA get23只返回CMEN；不返回三项上限，也不暴露ECAV。ECRD失败的零与真实关闭无法区分。 |
| `V39-DSDT.dsl:5191–5231` | MFPT可按DBFS/CPUT夹紧FPPT，再乘1000发命令；COMM在CMEN=1整组重放。FPPT原配置可能与PM生效值不同。 |

不能调用 `_REG` 探测有效性：它会清CMEN、调用FNQS/COMM。原始MMIO可读、重复读取一致、值范围合理或MI响应成功，均不能单独证明ECAV有效或取得固件互斥保护的快照。

## 现有可信模块可复用到哪一层

`PawnIoCurveOptimizerTransport` 的设备打开、嵌入模块读取、生命周期门禁和DeviceIoControl封装可复用；当前没有ECF2 getter。SMU寄存器地址不是CPU物理地址，不能把 `FE8004F8` 传给 `ioctl_read_smu_register` 冒充MMIO读。

固定上游 `namazso/PawnIO.Modules` tree `24425a5299e84410751da882c121f322fb030b82`，仅阅读源码：

| 模块/固定 blob | 已证能力与阻断 |
|---|---|
| [RyzenSMU.p](https://api.github.com/repos/namazso/PawnIO.Modules/git/blobs/81d5042410d4b305af22ce1ece54aeee5310f259) | `614–638`限定SMU地址范围，拒绝FE8004xx；`649–670`从SMU解析PM地址；`681–682`刷新；`692–748`读取内部 `g_table_base` 映射，不接收地址。无任意物理内存导出；内部 `io_space_map` 不能经现有导出任意调用。 |
| [AMDFamily17.p](https://api.github.com/repos/namazso/PawnIO.Modules/git/blobs/e9e27a3c6d0fde030d8252478ce35d821daa6672) | `193–207` 的 `ioctl_read_smn` 写PCI索引再读PCI数据，另有MSR导出。不是物理内存读取，无ECAV访问。 |
| 本地 `sources/namazso__PawnIO.Modules/LpcIO.p` 及 LibreHardwareMonitor 的 `PawnIo/LpcIO.cs` | 槽位、PIO、SuperIO接口；现有Read-Ec-PawnIo工具含选择端口写入。没有已证V39 ECF2映射合同，不能套用芯片寄存器编号。 |
| [LpcACPIEC.p](https://api.github.com/repos/namazso/PawnIO.Modules/git/blobs/c99ba0bb4b186209a755a929154f1c3beced9262) | `23,34,52`仅允许0x62/0x66端口PIO；端口EC事务不等于ECF2镜像，也不能读取AML ECAV。 |
| [IsaBridgeEC.p](https://api.github.com/repos/namazso/PawnIO.Modules/git/blobs/bcf3dbf97bb0825d51160dd30db70b7cd0bd1338) | `83–176`按SuperIO型号/配置发现窗口；`184/246/331`可发现、映射、按slot/offset读取窗口。是可继续核对的受限MMIO机制，但没有本机窗口包含ECF2、型号适用、初始化无配置副作用的完整证据，生产也未接入；即使窗口匹配仍无ECAV。不能调用桥配置修改以制造可读条件。 |

NuGet `LibreHardwareMonitorLib 0.9.6` 的 `runtimes/win-x64/lib/net8.0/LibreHardwareMonitorLib.dll`（SHA256 `C2274F91322207EE86C344C76E791E7FDF6507ACE95546ADE2C5DF3ABE274246`）静态字符串含上述PM/SMU及SuperIO MMIO函数名。这不证明固定源码与签名二进制逐一一致、模块已加载、窗口匹配或本机可用。

## getter 的最小生产接线

以下为后续实现合同，尚未实现；不新增无生产调用的“verified”布尔值。

1. 由 `WindowsHomeHardwareProvider` 创建transport的同一路径传入真实 `HardwareIdentity` 和MI绑定，按前述主板/BIOS/provider/method/instance精确限制。
2. 接入真实原配置读取器：后端须读取ECF2规定字节，报告传输成功/完整长度、身份、同生命周期有效的ECAV来源及一致快照证据；纯解码输出CSPL/FPPT/CTCL/CMEN/ITSM。失败返回不可用，不能填0或退化到PM。受ECMT保护且验证ECAV的固件/受信任平台读取可满足此类合同；现有WMAA没有该getter，现有PawnIO导出也不访问AML命名对象。仅原始MMIO仍不足。
3. `CaptureTransactionAsync` 同时保存原配置和PM生效原值。现有 `ReadLimitSnapshot` 的resolve→update→read及 `RyzenSmuAdvancedLimits.DecodeSnapshot` 可复用为独立生效读回；表刷新包含SMU命令，不能称无硬件交互。现有Execute仅检查成功且接受短输出，新getter必须验证完整长度。
4. 后端证据齐备后，仅set23子项3/4作为候选；按前述字段尝试记录与精确恢复合同实现。PM原值为分数时不能舍入塞进byte。恢复/独立校验成功前保留原值，生命周期中止立即阻断后续调用；Windows/原生模式既有恢复语义保持。
5. SPL继续拒绝，直到命令60原状态getter及恢复接线补齐。getter实现完成也不自动开放服务门禁；仍需单字段前向写、独立读回、模式副作用及精确恢复往返证据。

## 当前交付状态

生产已阻断危险OEM prepare/字段/事务恢复路径；本报告不宣称已有V39可写实现。剩余阻断：没有生产可调用且带ECAV/一致性合同的原配置getter，没有完整精确恢复证明；SPL另缺命令60原状态。

root统一验证回报：`CpuModeIndependentWriteTests` 3/3通过、零skip，原CPU两项红测转绿；未重验旧protocol/lifecycle fixture。实际当前backend `--print-home-state` Exit0，不等于GUI或写入验收。702项构建输入、17项原配置与权威文件新鲜哈希均无变动。本单元CPU3+Fan5+GPUoffline2共10个测试方法，本代理未增加或执行测试。

本代理未创建下载、构建、测试或其他临时产物，无新增清理项。
