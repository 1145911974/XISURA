# V39：Windows ACPI 原配置读取合同静态核验

2026-10-21；范围：微软正式 ACPI 接口、已有 LHM 0.9.6 包装器。结论：**未取得当前应用可实施的受信任原配置快照合同，CPU-P02 继续拒写。** 新增 `ECRD(String字段路径)` 的规范层候选，不能宣称 Windows 无法表达此读取；它仍缺既有设备栈入口、独立失败状态及跨字段一致性。未执行 AML、硬件、WMI 方法、驱动/服务/GUI、模块加载、构建或测试。

## 本机对象边界

依据既有离线 `C:/Users/Administrator/AppData/Local/Temp/XisuraProtocolResearch-20261021/V39-DSDT.dsl`，本轮新鲜 SHA256：`F675F271275735A32930CA2839C9837A8DA01AC359180CB590F02F0FBA07967F`。

| 对象 | 静态事实 | 读取合同含义 |
| --- | --- | --- |
| `\_SB.PCI0.LPC0.H_EC` | DSDT:4641 起；`PNP0C09`；`_CRS` 返回 `0x62/0x66` 端口 | 设备是 EC，不代表每个区域均采用 EC address-space 协议。 |
| `ECF2` | :4702，`SystemMemory,0xFE800400,0xFF`；:4703，`ByteAcc,Lock,Preserve` | 区间 `FE800400..FE8004FE`；不是 `EmbeddedControl` 空间，也不是由地址声明自动证明可用的普通 RAM。 |
| 原配置字段 | :4896–4908，CMEN=`F0.bit7`，CSPL=`F6`，FPPT=`F7`，CTCL=`F8` | 配置镜像，与 PM 生效值分开；本轮未读当前数值。 |
| `ECAV` / `ECMT` | :4646 的 AML Name；:4650 的 AML Mutex；`_REG(Arg0==3)` 更新 ECAV | 不是 ECF2 中可直接附带读取的字节。ECAV 在此固件是 ECRD 的额外门禁；不能猜 SystemMemory 可映射就等价 ECAV 有效。 |
| `ECRD(Arg0)` | :4911–4925，Serialized；Acquire ECMT，成功且 ECAV 非零时 `DerefOf(Arg0)`；失败分支为 `Release(ECMT); Return(Zero)` | ECAV 无效可返回零，零没有独立读取成功位。Acquire 失败后 Release 的解释器结果未实测，不保证所有失败均正常返回零。每次调用释放锁；Serialized 也不把多次调用变成同一快照。 |

`_REG` 还有清 CMEN、FNQS、COMM 路径，不能调用它刷新有效性。已有 IsaBridge 的发现写、窗口和返回长度缺陷沿用[前次报告](2026-10-21-cpu-isabridge-getter-review.md)，本轮未重查 FindSuperIoMMIO 或 Pawn `ryzen_smu` 源码。

## 正式 Windows 接口能补什么

| 接口 | 官方合同 | 本任务仍缺什么 |
| --- | --- | --- |
| `IOCTL_ACPI_EVAL_METHOD[_EX]` | [同步 evaluate](https://learn.microsoft.com/en-us/windows-hardware/drivers/acpi/evaluating-acpi-control-methods-synchronously)：由 KMDF/WDM 设备驱动、Windows 8 起亦由 UMDF 设备驱动向相应设备栈调用；`EX` 支持该设备命名空间中的子方法。 | UMDF 是设备驱动，不是普通进程任意 `DeviceIoControl` 的公共命名空间入口。现有应用未提供受信任 ACPI PDO/设备接口及请求转发合同；不能杜撰 `\\.\ACPI` 入口。 |
| 命名空间路径/枚举 | [EVAL_METHOD_EX](https://learn.microsoft.com/en-us/windows-hardware/drivers/ddi/acpiioct/ni-acpiioct-ioctl_acpi_eval_method_ex) 输入方法路径、参数，返回方法结果和实际字节数。 | 知道 CTCL/ECAV 路径不等于已经取得“直接读取任意 Name/Field”的正式应用合同；文档描述的是方法调用。也不能把枚举对象名当读取其运行时值。此判断限于文档支持的合同，未声称所有内部实现都拒绝非 Method 对象。 |
| `ACPI_INTERFACE_STANDARD2` | [结构定义](https://learn.microsoft.com/en-us/windows-hardware/drivers/ddi/wdm/ns-wdm-acpi_interface_standard2)：GPE 连接/开关/清状态、设备通知。 | 成员表没有 EC 任意读、AML Name 读取或 AML Mutex acquire。不能根据名称补造 `EcRead`。 |
| `RegisterOpRegionHandler` | [注册函数](https://learn.microsoft.com/en-us/windows-hardware/drivers/ddi/oprghdlr/nf-oprghdlr-registeropregionhandler) 由 ACPI 设备函数驱动提供回调；[执行方向](https://learn.microsoft.com/en-us/windows-hardware/drivers/acpi/implementing-an-operation-region-handler) 是 Acpi.sys 调用该回调访问驱动区域。 | 回调里的 offset/size 是 Acpi.sys 交给驱动的参数，不是应用可 pull 任意现有区域的 getter。新增/替换 handler 不属于已有读取通路，也不自动继承 ECMT/ECAV；本轮未注册。 |
| `IOCTL_ACPI_ACQUIRE_GLOBAL_LOCK` | [微软明确仅供内部使用](https://learn.microsoft.com/en-us/windows-hardware/drivers/ddi/acpiioct/ni-acpiioct-ioctl_acpi_acquire_global_lock)。 | 不能作为受支持应用合同；Global Lock 与命名 AML Mutex ECMT 是不同对象，不能互相替代。 |
| 任意物理内存复制 | [MmCopyMemory](https://learn.microsoft.com/en-us/windows-hardware/drivers/ddi/ntddk/nf-ntddk-mmcopymemory) 是内核 API；physical 模式要求 OS 管理的普通内存，对 MMIO/固件 I/O 空间报错。 | `SystemMemory` ASL 声明本身不能证明该地址满足普通 RAM 条件；改用映射也不补来源身份、decode、ECAV、锁和快照。不是本轮可采用的新用户态入口。 |

## 新增候选：ECRD 的 String 参数

[ACPI 6.5 DerefOf](https://uefi.org/specs/ACPI/6.5/19_ASL_Reference.html) 允许 Source 为 String，并按当前 scope 中的 ASL 名称解析；[Windows ACPI_METHOD_ARGUMENT](https://learn.microsoft.com/en-us/windows-hardware/drivers/ddi/acpiioct/ns-acpiioct-_acpi_method_argument_v1) 允许 String。因此，**不能用“Windows 没有 ObjectReference 参数类型”否定现有 ECRD**。

仅描述未来已具备受信任设备栈入口时的规范候选，未执行：方法路径 `\_SB.PCI0.LPC0.H_EC.ECRD`，单 String 参数 `\_SB.PCI0.LPC0.H_EC.CTCL`，其他字段同理。这利用现有 AML，不新增方法，也不做 SuperIO/PCI 发现写；尚未验证本机 Windows 解释器/设备栈可达性，不能据此宣称实机 getter 已成立。

同理可表达 `ECRD("\\_SB.PCI0.LPC0.H_EC.ECAV")`；非零结果可作为**该次** ECRD 通过其内部 ECAV 检查的证据，零仍混合失败。前后两次读 ECAV 不能保证中间字段调用没发生 ECMT 获取失败、`_REG` 生命周期变化或配置变化。即使三项字段均非零，也没有一次锁区间覆盖整组原配置。ECRD 不接受批量路径并返回状态包；传入 Package 不能自动把单个 DerefOf 变成多字段事务。

ECRD 的读取路径未显式调用 setter，但不能升级为整个 EC 传输绝无内部协议写；此处仅静态确认避免重走 IsaBridge 发现配置写。失败返回零不得填入原配置，也不得按“合理范围/重复稳定/PM吻合”猜有效。

## 已有 LHM getter 是否足够

当前候选 DLL 新鲜 SHA256 仍为 `984B539048880D37257A5EDEAB36378152C54943069F400D68A34565292D35DA`，路径为 `src/Jiaolong.Service/bin/Debug/net10.0-windows10.0.26100.0/win-x64/LibreHardwareMonitorLib.dll`。源码合同固定 LHM `3d331e3370efb858411f19511373eff65a218701`；以下两份包装源码以 Git blob SHA1 精确核对，不是新增模块二进制构建等价证明。

| 已有接口 | 本轮新增核对 | 对 ECF2 的结论 |
| --- | --- | --- |
| [`RyzenSmu.ReadPmTable(int size)`](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/blob/3d331e3370efb858411f19511373eff65a218701/LibreHardwareMonitorLib/PawnIo/RyzenSmu.cs#L36-L49) | 仅发送 `ioctl_read_pm_table`、空输入、指定输出容量；Resolve 返回 PM version/base，无目标物理地址参数。PCI mutex 由该包装器获取。blob=`6ca834cbfa262b6808e419566b759b877f1bedfb`。 | size 是返回容量，不是映射地址；返回 PM base 也不允许覆盖模块内部目标。已有 PM getter 不能据此读取 FE800400 或获取 ECAV/ECMT。PCI mutex 不是 AML ECMT。 |
| [`LpcAcpiEc.ReadPort(byte)`](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/blob/3d331e3370efb858411f19511373eff65a218701/LibreHardwareMonitorLib/PawnIo/LpcACPIEC.cs#L7-L12) | 输入单个 byte port，执行 `ioctl_pio_read`；另有 WritePort。blob=`850535b2e6e1e652173a7d5f8bd258644a74ca39`。 | 端口包装器没有 ECF2 物理地址或 ACPI 字段路径输入，也不是 Acpi.sys 的正式 evaluate/EC 设备接口。类名不能证明受 ACPI 锁保护。 |
| IsaBridge / Pawn Execute | 复用前次报告；本轮未实例化任何包装器。 | Execute 是调用既有模块导出，并不创造任意物理读取或 AML 执行权限；此前窗口发现/有效性缺口仍在。 |

检索先用 jCodemunch `resolve_repo/search_symbols/search_text`；索引报告 446 项未收录变更、负结果不可引用，因此仅对已知调用文件做定点文本核对。未以陈旧索引声称全库没有其他入口，也未声称已穷尽机器上全部 OEM 驱动。

## 可继续条件与交付

下一有效输入须是**已存在且受信任的 OEM/平台设备接口固定合同**：明确现有句柄/驱动栈来源、实际允许的 ECRD 或等效调用，并在一次受保护事务中给出原配置字节、与本次读取绑定的有效性、失败状态、完整长度及一致性/生命周期标识。亦可提供静态可证等价保护的现有平台实现。单独补一层 C# P/Invoke、UMDF 占位驱动、任意物理地址 reader 或两次相同数值均不满足。

本轮没有这样的入口，故不实现假后端、不执行候选、不解除 CPU-P02；SPL 命令60当前状态/精确恢复门槛仍独立存在。此结论是所审正式接口与现有包装器不足，不是全平台不存在 getter 的证明。

独占附件目录：`C:/Users/Administrator/AppData/Local/Temp/XisuraV39AcpiReadContract-20261021`。保留9份微软 markdown（含官方 gitcommit 元数据）、2份固定 LHM 包装源码、本机选定行、UEFI 规范释义、`source-manifest.json`、采集脚本及 `verification.json`，用于复核；UEFI 页面经浏览工具验证，直接 Python 抓取403，释义明确不是原文快照。没有保存完整 HTML、下载二进制或生成构建/测试缓存。旧证据、生产代码、总表未改；附件核验由本轮独立执行，root负责最终登记。
