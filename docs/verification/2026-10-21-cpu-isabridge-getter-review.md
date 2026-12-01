# CPU IsaBridgeEC 原配置 getter 静态核验（2026-10-21）

结论：**现有 LHM 0.9.6 IsaBridgeEC 不能提供符合当前无硬件写入边界的 V39 ECF2 探针，也不能解除 CPU 原配置 getter 门禁。** 发现窗口需要端口写入；LHM 的完整 `TryCreate` 还包含 PCI 配置写入。仅 IT87952E 分支在数学上可能覆盖目标地址，未取得本机型号、窗口、既有 decode 或 ECAV/锁证据。未调用任何硬件、WMI 方法、GUI、服务、构建、测试、安装或模块加载。

## 固定来源与实际候选绑定

- 当前候选：`src/Jiaolong.Service/bin/Debug/net10.0-windows10.0.26100.0/win-x64/LibreHardwareMonitorLib.dll`，SHA256 `984B539048880D37257A5EDEAB36378152C54943069F400D68A34565292D35DA`；与现有 NuGet `runtimes/win-x64/lib/net10.0` 字节哈希一致。旧报告的 net8 DLL `C227…` 不是本轮候选。
- NuGet `librehardwaremonitorlib.nuspec:14` 固定源码 commit 为 [`3d331e3370efb858411f19511373eff65a218701`](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/tree/3d331e3370efb858411f19511373eff65a218701)，与 `v0.9.6` tag 一致。
- 对候选 DLL 仅使用现有 Python `pefile` 读取 PE/CLI 字节，未 `Assembly.Load`。资源段 offset `38624`、长度 `51628` 的 payload，其 Git blob SHA1 为 `e5ac856d0eb0e4139c4a3c5fcec5b59f676b248c`，精确匹配上述 commit 的 `Resources/PawnIo/IsaBridgeEC.bin`；SHA256 `7218C633384BD019CCE09E8DF91F74996F980765AC44DDE0F22B0B5318C20F03`。未下载、提取保存或执行新二进制。
- LHM 资源历史显示该文件最后修改于 commit [`f6c2c70a509a882449990e2d91afd0b24a8b9a00`](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/commit/f6c2c70a509a882449990e2d91afd0b24a8b9a00)（2025-11-20）。此前最近的 PawnIO 模块源码提交为 [`21d211ad9d31138f76495a94f00f2aa284f2ada4`](https://github.com/namazso/PawnIO.Modules/commit/21d211ad9d31138f76495a94f00f2aa284f2ada4)（2025-11-02），`IsaBridgeEC.p` blob `cca4086e13c0aa37c58e691796315dd04ddb0a9d`。这是历史对应候选，**时间邻近不等于可复现构建证明**。
- 同时核对旧报告固定 tree `24425a5299e84410751da882c121f322fb030b82` 的模块 blob `bcf3dbf97bb0825d51160dd30db70b7cd0bd1338`。两份源码均有下述端口写入及窗口限制；新源码 rescan 另可能恢复之前修改过的 PCI 配置，不能拿新源码的修复宣称 0.9.6 模块已具备。

| 固定文件 | Git blob / SHA256 |
|---|---|
| [LHM `PawnIo/IsaBridgeEc.cs`](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/blob/3d331e3370efb858411f19511373eff65a218701/LibreHardwareMonitorLib/PawnIo/IsaBridgeEc.cs) | `2988bb65e53e43d193fc9a642a9e7712a659f093` / `A97A1171ECF0DC40039496362ED1F1144109AC868AF4D1A4F425F89DB1FD008D` |
| [LHM `IsaBridgeGigabyteController.cs`](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/blob/3d331e3370efb858411f19511373eff65a218701/LibreHardwareMonitorLib/Hardware/Motherboard/Lpc/IsaBridgeGigabyteController.cs) | `cc9398dc047347d6bfd19129cc00d6ee890e0143` / `5A0C1B3CC40F98C1ABBEC163F5E24341E255E999511DA98CB151824E471AAF8F` |
| [LHM `PawnIo/PawnIo.cs`](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/blob/3d331e3370efb858411f19511373eff65a218701/LibreHardwareMonitorLib/PawnIo/PawnIo.cs) | `8f10deb3ba35ac371bddaacaaa4c8b58e9a0346f` / `42D1602C9AF3D2524BE661CAC21F40FD87E38609482AA6DDAB4CC39F369D746A` |
| [Pawn 历史 `IsaBridgeEC.p`](https://github.com/namazso/PawnIO.Modules/blob/21d211ad9d31138f76495a94f00f2aa284f2ada4/IsaBridgeEC.p) | `cca4086e13c0aa37c58e691796315dd04ddb0a9d` / `FE9B56B670E41F6AE83DCC0BFB28F12B89128EE4195399B9C189C09CA22334A9` |
| [Pawn 旧报告固定 `IsaBridgeEC.p`](https://api.github.com/repos/namazso/PawnIO.Modules/git/blobs/bcf3dbf97bb0825d51160dd30db70b7cd0bd1338) | `bcf3dbf97bb0825d51160dd30db70b7cd0bd1338` / `C921C84DF57420095A52AA5D180DFE8316DF9EFE33AEE6BA309D74873B414E7D` |

## 初始化、发现、读取的实际副作用

以下 `.p` 行号取历史 `21d211…` 版本；新源码差异单列。

| 操作 | 源码证据与判定 |
|---|---|
| 构造 `IsaBridgeEc` | `IsaBridgeEc.cs:28` 字段初始化立即调用模块 loader；`PawnIo.cs:65–85` 以 ReadWrite 打开 PawnIO 并发送 `LoadBinary`。不能把实例化当纯元数据读取。本轮未执行。 |
| 模块 `main` | `.p:874–887` 仅检查 x64 与 CPU vendor；该源码路径未见端口、MMIO、PCI 配置写入。模块加载本身不能建立可读窗口。未证明候选字节由此源码可复现生成。 |
| `ioctl_find_superio_mmio` | `.p:58–81,84–118,122–150,162–175`：两轮扫描。2E 必写 `87,01,55,55` 解锁序列；退出写索引 `02`、数据 `02`。4E 读芯片 ID 已需向索引端口写 `20/21`；读 `FFFF` 时另写 `87,01,55,AA`。匹配 IT8790E/IT8792E/IT87952E 时实际写配置 `LDN(07)=0F`。没有保存/恢复原 LDN，4E 分支也没有匹配的退出调用。 |
| 发现是否写 MMIO 基址或 PCI decode | 历史发现路径只读 `24/F5/F6/FC` 地址寄存器，不写这些基址；也不直接写 PCI decode。这不能消除上述解锁、索引、LDN 写入。新 blob `.p:159–164` 的发现末尾还调用 `restore_config_if_needed()`，若同实例曾改 decode，会走恢复写入。 |
| `ioctl_map_superio_mmio` | `.p:200–225` 仅映射先前发现的两槽，**没有任意物理地址输入**。初始两槽基址为零；跳过发现不能映射 ECF2。map 成功也不证明桥已正确 decode。 |
| `ioctl_access_superio_mmio` | `.p:269–333` 接收 `[slot, offset, access_size, access_type, value]`；只允许 slot 0/1，size 1/2/4/8，访问不能越过已映射槽。`access_type=0` 仅 `virtual_read`；其余类型可写。绝对地址 `FE8004F8` 不能直接作为 offset。 |
| LHM `TryCreate` | `IsaBridgeGigabyteController.cs:34–76,179–205`：Find → GetOriginalState → Map → 必要时 `TrySetState(Enabled4E)` → 读 Gigabyte 风扇字节 → `TrySetState(Original)` → Unmap。进入或退出均可配置写入，不能复用为 CPU 只读探针。 |
| PCI 配置写入目标 | 历史 `.p:357–368,451–456,504–513` AMD setter/restore 写 `00:14.3` 配置 `48/60/6C`；Intel `.p:560–569` 写 `00:1F.0` 配置 `D8/98`。恢复原值仍是硬件写入。 |
| Close/unload | 历史 `.p:824–833,890–893` 依模块内部 `should_restore` 决定恢复配置，然后解除映射。不能将关闭统一描述为无写入；本轮没有打开句柄。 |

## 能否覆盖 `FE800400..FE8004FE`

所有受支持窗口长度均 `0x2000`，不是通用物理内存窗口；计算取 `.p:84–118`。

| 发现分支 | 可达性 |
|---|---|
| 2E：IT8688E/IT8689E/IT8696E/IT8698E | `base=((b|F0)<<24)|((b>>6)<<20)`，且要求 `b&20`。基址低 24 位只有 bits 20/21，8 KiB 窗口无法覆盖低位 `800400`，因此不能覆盖目标。 |
| 4E：IT8790E/IT8792E | `base=FF000000|(((b2<<4)|(b1>>4))<<12)`；窗口在 FF 地址段，不能覆盖 FE8004xx。 |
| 4E：IT87952E，芯片 ID `8695` | `base=F0000000|(b3<<24)|(((b2<<4)|(b1>>4))<<12)`；数学上可覆盖。要容纳整个 ECF2，4 KiB 对齐基址仅有 `FE7FF000` 或 `FE800000`：分别要求 `(b3&0F)=0E,b2=7F,(b1>>4)=0F` 或 `(b3&0F)=0E,b2=80,(b1>>4)=0`。此为地址运算条件，未证明本机具备该芯片或地址 decode。 |

若假设第二槽为 `FE800000/2000`，字段 offset 应为 `4E4/4F0/4F6/4F7/4F8`；若为 `FE7FF000/2000`，则为 `14E4/14F0/14F6/14F7/14F8`。这仅描述已有映射的寻址，**不是授权或可执行探针合同**。不能写 SuperIO 基址或 PCI decode 来制造匹配。

## ECAV 与零值：没有现成替代

- 本地 `V39-DSDT.dsl` SHA256 `F675F271275735A32930CA2839C9837A8DA01AC359180CB590F02F0FBA07967F`。全文件 ECAV 仅出现于 `4646,4682,4685,4916,4933`：`Name(ECAV,Zero)`，只由 `_REG(Arg0==3)` 更新，ECRD/ECWT 使用它作前置检查；不是 ECF2 字段。
- `4911–4941`：ECRD/ECWT 先取 ECMT，ECRD 失败返回零。原始 MMIO 模块既不读取 AML Name，也不取得该 ECMT；`4703` 的 AML Field `Lock` 语义也没有由原始 VM read 建立。即使读值稳定、非零、PM 值吻合或 PCI decode 已开，都不是同生命周期的 ECAV/快照证据。
- `_REG:4678–4698` 会清 CMEN、调用 FNQS/COMM，不能调用它来“验证”ECAV。旧报告已证 WMAA get23 只返回 CMEN，无传输失败/ECAV 标志；零无法区分真实关闭与 ECRD 失败。不能增加一次 getter 调用绕过此歧义。
- **LHM 0.9.6 另有可静态复现的零值陷阱**：`PawnIo.cs:131–135` 在模块未加载时 `ExecuteHr` 返回 `0`，同时 `returnSize=0`；`IsaBridgeEc.cs:68–86` 的 `ReadMmio` 忽略 returnSize，只判断 status==0，输出数组初始为零。因此未加载也可得到 `true, value=0`。Find 虽会因基址零返回 false，Read/GetState/Map 等包装器不能据 status 单独证明执行成功。
- 任何未来受信任读取器至少需要独立证明模块有效、原始返回完整字节数（六 cell=`48` bytes；单 cell=`8` bytes；LHM `returnSize` 单位是 cell）、来源身份、真实 ECF2 映射、ECAV 有效性及锁/一致性。只补长度检查仍不能补齐 ECAV。

## 本轮执行边界与交付

允许且已完成的探针仅为**离线文件探针**：候选 DLL/NuGet 新鲜 SHA256 → PE/CLI 资源字节 SHA256/Git blob → 固定源码副作用核对。没有符合约束的硬件步骤可继续：跳过 Find 没有窗口，调用 Find 有端口/配置选择写入，完整 TryCreate 另有 PCI 写入；即使放宽这些边界仍缺 ECAV/锁证据。

独占保留 `C:/Users/Administrator/AppData/Local/Temp/XisuraCurrentReadonlyClient-20261021/cpu` 内六份固定文本源码与 `embedded-resource-verification.json`，供本报告审计复核。已清理本轮生成的 tag/tree/history 大型元数据；未改旧 reports/cache/indexes，未新增或下载驱动、控制台二进制，未创建安装/构建输出。生产代码未改；最终验证由 root 统一。
