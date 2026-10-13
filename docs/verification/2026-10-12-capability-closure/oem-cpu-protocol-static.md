# 原厂 CPU 限值协议静态核对（只读）

本机 `C:\Program Files (x86)\蛟龙游戏控制中心\蛟龙游戏控制中心.dll`：文件版本 0.3.14，`Shenzhen Bitland Information Technology Co., Ltd.` 签名有效，SHA-256 `9CF8AA88492862C55A2918B59C95C26A7A675CC547BAC3C43B1FB6878E347A79`。使用本机 Windows SDK `ildasm.exe /text /nobar /noca /item:<类型::方法>` 静态查看 IL；没有启动原厂程序或发出 WMI 写入。

| 原厂 IL 路径 | 静态证据 | 对 XISURA 的意义 |
|---|---|---|
| `MainWindow.<Set_CPUTempWall>b__123_0`、`<Set_SPLSlider>b__124_0`、`<Set_SPPTSlider>b__125_0` | 向 `BLD.WMIOperation.WMIMethodServices.SetValue` 传方法 23，分别传 `[4,值]`、`[2,值]`、`[3,值]` | 与现有 `MiCpuPowerCodec` 编码一致；只证明原厂使用此写入格式 |
| `WMIMethodServices.ExcMethod` | 通过 `root\WMI`、`MICommonInterface.InstanceName='ACPI\PNP0C14\MIFS_0'` 的 `MiInterface` 发送 32 字节 `InData`、接收 `OutData` | 与当前 MI 通道吻合；不是字段效果读回 |
| `MainWindow.<SetSP_CustomMode>b__0` | 先写自定义模式；若启用，再依次写温限、SPL、SPPT；各次 `SetValue` 返回值直接丢弃 | 原厂顺序提示模式与限值可能有关联，但不能据此认定副作用或成功 |
| `WMIMethodServices.GetValue<WMICPUPower>`、`MainWindow.ReadFromFile_AppMachineInfo` | 前者只返回 `OutData[4]` 的模式枚举；后者从本地 `AppMachineInfo` 读取温限、SPL、SPPT 缓存 | 已检查的原厂路径没有三个任意限值的独立硬件读回；本地缓存不能充当硬件验证 |

XISURA 另有独立 SMU 性能表读数：`PawnIoCurveOptimizerTransport.ReadLimitSnapshot` 读取表版本 `0x540108`，`RyzenSmuAdvancedLimits.DecodeSnapshot` 将索引 10/6/2 映射为温限/SPL/SPPT。`candidate-elevated-readonly.json` 为 `99°C / 45W / 55W`；原开发工作树 `docs/verification/2026-10-12-stable109/{gaming,turbo}-roundtrip109.json` 显示办公 `45/55W`、游戏 `60/120W`、狂飙 `82/120W`，恢复办公后回到 `45/55W`。这些记录验证**预设模式切换时**读数可随之变化；尚未测试任意单字段写入后的映射、模式副作用及精确恢复。

高级字段的当前解码还有三组读回别名：`FastPptWatts`/`PptWatts` 均取 PM 表索引 2，`VrmCurrentMilliamps`/`TdcCurrentMilliamps` 均取索引 8，`Mp1TemperatureC`/`RsmuTemperatureC` 均取索引 10；对应写入却使用不同的 MP1/RSMU 命令。故同一 PM 表值不能证明每组中两个命令分别生效，也不足以构成逐字段恢复证据。当前 `advancedProtocolUnsupported` 门禁正确；后续须找到可区分的独立读数或效果证据。

结论：原厂签名程序补强了写入**格式**证据，XISURA 已有独立的 SMU 读数来源，但任意写入的实际效果和恢复尚未闭合。`cpuTuning:smu`/OEM 单字段仍按当前只读与 Unknown 门禁处理；不得用原厂滑杆存在、同一接口成功返回或模式预设读数变化直接解锁。下一步须在可恢复事务中逐字段验证写入、SMU 读回、模式变化及完整恢复。

候选事务层另修正恢复状态：回滚失败一律返回 `RecoveryRequired`；取消发生在写入之后且恢复失败时，也返回 `RecoveryRequired`/`RollbackFailed`，避免把未恢复状态报成 `RolledBack` 或仅报取消。测试先复现两个旧行为，再以模拟失败路径通过 15 项 CPU 事务/协议测试；相关服务测试 31 项通过。这是失败报告的源码验证，**不证明本机 OEM 单字段写入或恢复安全**；字段仍只读。
