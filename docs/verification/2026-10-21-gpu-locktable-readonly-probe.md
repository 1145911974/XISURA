# GPU-P01：私有锁表只读探针（离线／实机证据）

## 当前状态

2项离线测试通过；root 安全审查后已实机执行一次只读 getter，`Accepted=true`，Initialize／Enum／Get／Unload均返回0，DLL已释放。仅证明本机单卡候选绑定下V2原始布局可读，字段语义及写入／恢复仍未证明。未改变生产代码、写控件或能力门禁，未构建产品、安装、发布或提交。

## 准备产物与来源

仅本报告为仓库新增文件。辅助保留在 `C:\Users\Administrator\AppData\Local\Temp\XisuraProtocolImplementation-20261021\gpu`，作为审查、实际执行及追溯所需交付；不写已有缓存／reports／indexes。

| 文件 | SHA256 |
|---|---|
| `GpuLockTableProbe.cs` | `EECCE8DFCD0CC49A5BEDEA6B0CD8C7FB70EF19C442B1CD6EC07AD1184176C3F8` |
| `Invoke-GpuLockTableProbe.ps1` | `E6EFB23ED00E406E3D9B5ACBC5D85106834509BDF0A9BBE9D7D12A14E576C023` |

依据 [前次固定来源核对](2026-10-21-sol-gpu-protocol.md)：NvAPIWrapper commit `2a41eb4d6b1bceff5dbb33a3b5ea70bd582214a7` 的 `PrivateClockBoostLockV2` 布局；仅研究协议事实，未引入其实现或依赖。V2固定780字节：12字节头、32×24字节条目，version=`(2<<16)|780`=`0x0002030C`。本辅助直接读取原始DWORD。

## 安全边界与拒绝条件

- PS仅接受确切 System32 `nvapi64.dll`／`nvidia-smi.exe`，两者执行前后校验 Authenticode `Valid`、记录签名主体、SHA256与大小；C#再次限制DLL确切路径并用 `LOAD_LIBRARY_SEARCH_SYSTEM32`。
- QueryInterface白名单仅 `Initialize 0x0150E828`、`EnumPhysicalGPUs 0xE5AC921F`、`GetClockBoostLock 0xE440B867`、`Unload 0xD22BDD7E`。无setter、reset、OC、显示切换、驱动／服务操作；未知或缺失接口立即失败。
- 实机入口要求显式提供新鲜预期PCI／UUID。System32 nvidia-smi只读查询必须恰好一张卡且匹配预期；WMI必须恰好一个NVIDIA PCI控制器，PNP BusNumber／Address必须对应同一PCI；NVAPI枚举也必须恰好一个非空物理句柄，多卡零getter即拒绝。执行后再查PCI／UUID及PNP身份。
- 这是**唯一设备基数约束的单卡候选绑定**：并未通过句柄级PCI getter证明多卡映射，不能扩展到多卡；PNP无PCI domain信息，非零domain拒绝。
- buffer先清零，仅填写V2版本；getter只调用一次。无GPU、枚举失败、getter失败均停止，无fallback。getter返回失败仍保留原始状态码与完整780字节raw。
- 解码拒绝未知长度、版本不符、count>32；完整保存所有32槽（含inactive）、头unknown及每槽unknown1/2/3、domain/mode/voltage原始DWORD、完整hex／base64。无法因返回0或版本匹配证明字段语义。
- `finally`释放buffer，成功Initialize后调用Unload，释放DLL并记录结果。每次新建GUID输出目录，`CreateNew`写result.json，不覆盖旧证据。后置校验失败也保留已有raw，但不接受为成功。
- 单卡枚举是身份门禁的附加条件。名称仅记录，ordinal不用于跨API匹配。index/domain值6保留原数值，不命名Graphics；原始voltage字段不能证明固定电压或可写任意电压。

## 离线验证

2026-10-21 05:38:45–05:38:46 UTC，仅Add-Type编译自建helper并运行managed fake；无原生DLL加载、硬件查询或产品构建。

1. decoder：完整32槽及unknown保存，domain6保持原数值；长度779、V1版本、count33均拒绝。
2. fake QueryInterface：仅4个白名单接口；检查buffer除版本外全零；模拟getter状态-1，断言完整raw保留、无解码／fallback、仅一次getter、Unload一次。

证据：`C:\Users\Administrator\AppData\Local\Temp\XisuraProtocolImplementation-20261021\gpu\20261021-133845-441-9f6ef39174da4fd29b7f23b371b86bf0\result.json`；`Failure=null`，`PASS 2 offline tests`。这只能证明上述离线合同，不能证明本机getter支持或实际native ABI行为。

## 已审查的实机入口

用64位PowerShell开启独立进程，传入当次只读查询取得的新鲜值：

```powershell
& 'C:\Users\Administrator\AppData\Local\Temp\XisuraProtocolImplementation-20261021\gpu\Invoke-GpuLockTableProbe.ps1' -RunNative -ExpectedPciBusId '<fresh pci.bus_id>' -ExpectedUuid '<fresh uuid>'
```

未带 `-RunNative` 只运行2项离线测试。执行窗口应保持设备与驱动不变；PS校验和加载之间不是OS级原子锁，前后签名／hash一致也不能替代该限制。

## 实机证据

2026-10-21 05:41:46.834–05:41:49.593 UTC，root执行 `NativeReadOnly`，仅一次getter，无setter。证据保留用于追溯：

- `C:\Users\Administrator\AppData\Local\Temp\XisuraProtocolImplementation-20261021\gpu\20261021-134146-825-0210e10487994b5a878dabfe53daf904\result.json`
- SHA256：`71FCD06EACBFAABD888FEDC54DE23BFF90C0B6616E359F5CD164DED7F0A2EB62`。
- `Accepted=true`；外层及native `Failure=null`；Initialize／Enum／Get／Unload状态均0，`LibraryFreed=true`。
- 唯一候选GPU：PCI `00000000:01:00.0`，UUID `GPU-603acbd9-d976-5cbc-9f78-1516fd0e4dc8`；前后smi／WMI身份一致，NVAPI物理句柄数1。仍是单卡基数约束，未证明句柄级PCI映射或多卡支持。
- System32 DLL及smi前后签名均 `Valid`，大小／SHA256一致；DLL SHA256 `912AC885975DA8D8DF80AA0D1C04704E7DD2CA42FA2A02D341AE70237890E9BB`，smi SHA256 `4EBA0ACB47D0707AA0901D52E94B340823C12B773B820DDE9A8ABC9B3A36782F`。

| 原始字段 | 读数 |
|---|---|
| 完整raw | 780字节，hex及base64保留 |
| VersionRaw | 131852（`0x0002030C`，V2） |
| UnknownHeader／Count | 0／7 |
| active槽0..6的DomainRaw | 依次0、1、2、3、4、5、6 |
| active槽LockModeRaw／VoltageInMicroVRaw／Unknown1/2/3 | 全0 |
| inactive槽7..31 | 所有DWORD全0 |

### 固定来源复核：为何不能按PublicClockDomain解释0..6

同一固定提交的 [PrivateClockBoostLockV2.cs:60–91](https://github.com/falahati/NvAPIWrapper/blob/2a41eb4d6b1bceff5dbb33a3b5ea70bd582214a7/NvAPIWrapper/Native/GPU/Structures/PrivateClockBoostLockV2.cs#L60) 将每个24字节条目的首DWORD声明为 `PublicClockDomain`，随后为unknown、mode、unknown、voltage、unknown；`ClockBoostLocks` 只按count截取条目（:32）。[PublicClockDomain.cs:13–33](https://github.com/falahati/NvAPIWrapper/blob/2a41eb4d6b1bceff5dbb33a3b5ea70bd582214a7/NvAPIWrapper/Native/GPU/PublicClockDomain.cs#L13) 定义 `Graphics=0, Memory=4, Processor=7, Video=8` 及Undefined哨兵，没有1／2／3／5／6。C#枚举字段可容纳未命名整数，声明类型不会验证驱动返回值；[getter封装:102–110](https://github.com/falahati/NvAPIWrapper/blob/2a41eb4d6b1bceff5dbb33a3b5ea70bd582214a7/NvAPIWrapper/Native/GPUApi.Performance.cs#L102) 也只是创建V2并传给私有接口。这解释了为何该第三方布局能容纳这些原数值，**不能解释这些值在本机驱动中的真实含义**。

`FunctionId.cs:529,605` 还将Get／Set名称标注为 `unknown name`。本次连续0..6既不能证明它是公共时钟域，也不能证明它是可写槽序号；不能据此把slot6或DomainRaw=6命名为Graphics。0与4虽与公共枚举名称重合，仍缺该私有接口在本机采用同一域语义的独立证据。`ClockLockMode.None=0`／`Manual=3`及 `VoltageInMicroV` 都只是固定第三方解释：全0读数不能证明未锁定、实际电压为0、固定电压支持或任意电压可写。

### setter／restore接入仍缺的证据

- 本机驱动上条目身份、域／槽映射、模式及电压单位的独立确认；setter接受的V2布局、count、unknown保留规则、合法范围／步进与相互约束。
- 同一明确设备上的原状态快照、单项受限写入及独立读回；频率／电压实际行为与负载稳定性证据。getter成功或第三方存在setter声明均不能代替。
- 用原快照精确恢复并读回的闭环；部分写入失败、超时、异常退出及设备身份变化时的恢复或拒绝策略。全0返回不能作为恢复目标或reset语义的依据。

本报告不标GPU-02／GPU-08可写、恢复验证、锁频上限读回、固定电压、负载稳定性或跨重启通过；不解除现有能力门禁。本轮更新仅静态复核固定来源与既有JSON，没有新增测试或再次访问硬件。
