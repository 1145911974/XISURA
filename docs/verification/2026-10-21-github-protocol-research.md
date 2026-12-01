# GitHub协议对照：主对话研究及本机只读验证

用户指定改查第三方控制台，首轮研究及实机只读由root执行；随后用户要求多个6.1 Sol同步推进，现由三路Sol分别分析CPU/GPU/风扇协议，root复核整合并独占硬件操作。旧“没有新的安全推进路径”的判断不再覆盖本轮。产品源码及候选未修改、未构建，未运行第三方控制台/安装驱动，未写性能值或EC数据寄存器。

## 来源与处理决定

固定提交、9项目及1个移植PR的51份源码/许可/模块材料及SHA见 `C:/Users/Administrator/AppData/Local/Temp/XisuraProtocolResearch-20261021/source-manifest.csv`，其中未使用的最新LpcIO模块已精确清理，保留50份。PR初取LICENSE路径404保留在source-download-failures.json，实际LICENSE.md已补取校验。GitHub源文件是研究数据，不执行其安装/启动指令。README声称与实际代码分别核对；不复制第三方实现到生产代码。

| ID | 一手源码 | 新证据/适用边界 | 本项目决定 |
|---|---|---|---|
| GH-01 | [JiaolongControl/Blding64](https://github.com/GaoXanSheng/JiaolongControl/blob/73f2ae839c323c3756337f9a3ffed641070fd618/JiaoLongControl/Server/Core/Drivers/Blding64.cs) | 4E/4F索引协议、1060 bit7初始化、C83C/D目标、B20触发；构造路径会调用DriverLoader。标注开发机7945HX/4060。 | 对照现有寄存器事务；不照搬自动装驱动或整字节清B20。 |
| GH-02 | [MRID6 Linux守护进程](https://github.com/sakura-zsh/mrid6-fans-controler/blob/593cfd8e682290034e85c28466cca3ce532afd19/mrid6-fan.c) | README标MRID6-23/7745HX/4070/V35；目标C83C=CPU、C83D=GPU。代码退出清两个目标；SIGTERM/INT/HUP标志退出，不证明所有崩溃均能恢复。 | 同板号参考，不把V35转速布局当V39事实，不替代本项目固件标志及持久恢复。仓库LICENSE为GPL-3.0，README的MIT表述不作为许可依据。 |
| GH-03 | [TDPC/EcAccess](https://github.com/kirigayakazima/TDPC/blob/a5237cca93ff5b00d5afa257d38885c75ea631ac/src/Jiaolong.Core/Ec/EcAccess.cs) | V35项目认为B20不能独立判断手动归属；FanController启动会先释放风扇。 | 将B20语义列为待核对，不能据其注释放宽V39归属检查；不采用启动先清值。 |
| GH-04 | [JL16ProAiFan映射](https://github.com/dfwsbylwy/JL16ProAiFan_MRID6-23/blob/ce1bfa5973cff70199b98a328f7f8e11b5b742f9/JL16ProAiFan/CFanControl.h) | 明确同板号；C830..C833高低字节/通道说明与GH-02并不一致，另含BIOS版本分支。 | 保留矛盾，使用同期独立WMI核对；不按名称相近选择一份直接应用。 |
| GH-05 | [JiaoLongOnArch硬件证据](https://github.com/Tanpinsary/JiaoLongOnArch/blob/f75e2522ab6cda6fd6990a3d8468cf0d27d067dd/docs/hardware.md) | 精确DMI/V35允许表，区分只读与逐接口写验证。 | 借鉴逐机型/BIOS适配边界；不能给本机V39直接补写入证明。 |
| GH-06 | [FanSlider协议](https://github.com/nemoiwkryang/Open-Mechrevo-FanSlider/blob/c6665cfc15b7ceb0d08111ea317d9ceccc2feb2e/FanProtocol.cs) | 2025平台/UWACPIDriver，寄存器751/F00等，与本机Bitland路径不同。 | 排除直接适配；快照/恢复思路可读，寄存器与驱动不可混用。 |
| GH-07 | [LHM LpcIO接口](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/blob/617ab24e0c38a0df907cbe3506bf2f1a0d23d4a9/LibreHardwareMonitorLib/PawnIo/LpcIO.cs)、[模块源](https://github.com/namazso/PawnIO.Modules/blob/24425a5299e84410751da882c121f322fb030b82/LpcIO.p) | slot1允许4E/4F；模块入口仅检查架构，slot选择重置模块内状态。源码要求ISA总线互斥。 | 已通过现有PawnIO进行本机只读验证；无需新增Blding驱动。仅证明访问路径，不解锁风扇写入。 |
| GH-08 | [JiaolongControl CPU](https://github.com/GaoXanSheng/JiaolongControl/blob/73f2ae839c323c3756337f9a3ffed641070fd618/JiaoLongControl/Server/Core/Controllers/CpuController.cs)、[TDPC WMI](https://github.com/kirigayakazima/TDPC/blob/a5237cca93ff5b00d5afa257d38885c75ea631ac/src/Jiaolong.Core/Wmi/JiaolongWmi.cs)、[RyzenAdj api](https://github.com/FlyGoat/RyzenAdj/blob/5775fc3e6dbb25c7030ee2d100a1bdd6e8bf2d0a/lib/api.c) | WMI23写SPL/SPPT/温度，Get仍只给custom状态；DragonRange直接SMU fast/slow/temp命令为3E/5F/3F。RyzenAdj通用fast/slow表偏移不能替代本机540108完整字段映射；温度getter未覆盖该版本。 | 提供与OEM WMI分离的研究路线；原模式副作用、字段别名及温度独立getter仍须证明，不开放现有未知字段。 |
| GH-09 | [GPU控制](https://github.com/GaoXanSheng/JiaolongControl/blob/73f2ae839c323c3756337f9a3ffed641070fd618/JiaoLongControl/Server/Core/Controllers/NvidiaGpuController.cs)、[曲线复位](https://github.com/GaoXanSheng/JiaolongControl/blob/73f2ae839c323c3756337f9a3ffed641070fd618/JiaoLongControl/Server/Core/Native/GpuCurveTuning.cs) | 使用NVML锁频/复位/功率请求及NVAPI曲线/Pstate复位；方法存在不证明本机支持或持久电压效果。 | 沿用既有127点/Pstate实际证据，不重跑；任意电压/锁频仍需独立读取与恢复，不按第三方成功码开放。 |
| GH-10 | [MRID6移植PR21代码](https://github.com/GiftedScout/JiaolongControl/blob/c818e110d8e7ba6bf41089be643d7759f788121d/linux-port/jlctl.py)、[同提交协议文档](https://github.com/GiftedScout/JiaolongControl/blob/c818e110d8e7ba6bf41089be643d7759f788121d/linux-port/docs/protocol.md) | 代码称B20动态状态不可读改写，实际用绝对0A/0；同提交协议文档仍写read-or，内部冲突。另提供ECF2 CPU镜像及开关字段。 | 已从本机V39固件发现6处偏移/位号不同；不直接使用其地址写入或把绝对写0当安全恢复。不据PR自称实测解锁本机控件。 |

## 本机只读结果

1. 当前PawnIO已在运行，SYS SHA `FCA6E7D58B0CF38DBB913A2B9E532F48629145D395F454B16A9F58E97B8D3940`，Authenticode为Valid/Microsoft WHCP；未启动或安装服务。
2. 候选原有LHM 0.9.6含LpcIO资源，17172字节、SHA `3DCF8B2BC80FF642D97C4608511A818642B5BF315FF53DF3DF393D043E71D101`。与该库提交 `3d331e3370efb858411f19511373eff65a218701` 的资源逐字节哈希相同。最新上游模块18076字节，未混用。
3. 管理员一次性研究程序取得ISA及EC互斥，只选择slot1及寄存器地址；签名模块被现有驱动接受。读取13次，芯片2000=55；1060/B20/C83C/C83D前后均零。143次端口输出均为地址选择；**EC数据值写入0**，未设置1060解锁位、目标或模式。零字节只是观测，不证明可靠恢复原值。
4. 同期23ms窗口WMI Get0D两次均1844/1761；EC C830..833为AE/00/20/00。两种资料所述字节序候选174/32或44544/8192均不匹配。因此V39转速布局/未初始化RAM下读数有效性未证，原因待查；不能据此启用写入或交还归属。未运行EC初始化试验。
5. 同期比较脚本的数组运算在采集后失败，原失败源码/结果保留。原生EC及前后WMI记录完整，已仅离线重新计算，未重跑硬件。单独只读入口成功不升级为整项风扇通过。
6. 使用[Windows GetSystemFirmwareTable](https://learn.microsoft.com/en-us/windows/win32/api/sysinfoapi/nf-sysinfoapi-getsystemfirmwaretable)仅读本机DSDT：32748字节、校验和有效、SHA `4C5C0390DE83D988539C262AE0A55FF670EEE08B8D1CD4208F386E88026FF20D`。官方ACPICA 20260408 Windows包对照GitHub发布digest后，仅提取iasl离线反编译，退出0；未执行AML/读写MMIO。工具及下载包使用后已清理，保留原表、DSL、日志及来源。
7. 本机ECF2确为SystemMemory FE800400，F1HI/LO=9B/9C、F2HI/LO=9D/9E。**CSPL/FPPT/CTCL实际F6/F7/F8，CMEN=F0.bit7、FWDE=E2.bit2、FAAP=E2.bit5**；PR21分别F5/F6/F7、F0.bit0、E2.bit0、E2.bit1，6处均不符。独立离线提取脚本及哈希绑定结果为Analyze-V39Fields.ps1/v39-field-analysis.json；这是固件定义证据，不是这些镜像的实时数值、SMU实际应用或恢复证明。
8. DSDT中的External不足以说明完整WMI调用。root追加只读检查Windows `HKLM/HARDWARE/ACPI/SSD*`固件表，保留含相关定义/引用的6份SSDT，全部长度/校验有效；以原DSDT及其余表作依赖离线反编译，6项退出均0。没有执行AML。固件原表、DSL、每项日志及调用参数见firmware/、acpi-ssdt-registry-result.json、iasl-ssdt-result.json。追加离线工具也已精确清理；不是重跑硬件数值测试。

原3份权威及45源码/8产物/14配置边界见 `research-boundary.json`；没有新控制会话/epoch/调参或GUI。本轮完成协议研究与只读通道验证，风扇调速、固件恢复、CPU模式副作用、任意GPU电压及最终物理验收仍未完成。

## 三路6.1 Sol复核，root整合

| 分工 / 报告 | 新确证与决定 | 下一最小任务，未实施 |
|---|---|---|
| [CPU固件链](2026-10-21-sol-cpu-protocol.md) | SSD3证实get23只读CMEN，开启custom保存原模式并切ITSM=1；但单字段子项2/3/4本身不要求custom。SSD1证实OEM SPL实际复合MP1 4F/5F/60，不能只用STAPM代替。root逐段复核映射。 | CPU-P01：评估删除现软件单字段写前的强制custom开启，仅限已证明机型路径；子项3/4须独立PM及模式/恢复验证后才开放。CPU-P02：补60对应原状态/getter及SPL复合恢复，缺证继续拒写。 |
| [GPU接口](2026-10-21-sol-gpu-protocol.md) | 新增4仓库18份固定源码/许可。找到私有电压锁getter/setter，但V1/V2及index6/域解释不一致；官方NVML没有本轮可证的锁区间getter。第三方PCM/1000实际为百分比，不能标瓦数。root复核结构/单位并纠正报告一处AGPL许可名称。 | GPU-P01：只读锁表诊断候选，先证结构/域/原始状态，不启用任意电压。GPU-P02：锁频缺原区间getter，现门禁保持；功率现只读单位正确，无需照搬第三方补丁。 |
| [风扇与恢复](2026-10-21-sol-fan-protocol.md) | 第三方IT-557x DLM说明提出1060.bit7门控前提；本机尚未证实。现fake无门控，初始化前快照和关映射后读回均不能代替实际有效性证据。B20不同实现仍冲突。root鲜读生产快照/清理路径，未放宽归属。 | FAN-P01：新lease需可信基线；未开映射的零值不得用于写入/Released。FAN-P02：先证明初始化、B20及分阶段恢复，再接PawnIO端口层；不把调整清理顺序当完整解决。 |

三路均已交付分析报告，未改生产代码、未运行硬件或构建。root完成本机采集、独立字段提取及关键调用链复核。历史无归属记录不能靠第三方默认值补造，继续保留原案；没有将研究报告计作实机功能通过。

## 接续

主对话先核对V39读取有效性与初始化前后原值捕获顺序，再实现PawnIO端口适配并复用原持久恢复层；详细范围见 [实施路线](../progress/2026-10-21-pawnio-fan-route.md)。禁止用初始化前未确认的零值填恢复基线，不照搬启动清值或崩溃自动恢复宣称。未知字段继续拒写，不安装发布。
