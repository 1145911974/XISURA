# CPU-P02：独立 getter 下一步的新增静态证据

结论：**新增 Dragon Range 的 MP1 `0x23` 查询候选，但没有找到可用于精确恢复的 ECF2 原配置 getter，当前拒写不变。** 查询候选仅有第三方命名、调用和返回位段证据；未证明它在本机 V39 返回当前生效上限、随单字段写入变化或等于原始 CTCL/FPPT。没有运行硬件、WMI/AML、驱动、GUI、服务、构建或测试。

## 新来源与可证边界

新增来源均不在此前 CPU 三份报告的固定来源集合中；只下载文本。ZenStates-Core 固定提交为 [`869b7e82572337e5a673e92230edc92bddf0e44b`](https://github.com/irusanov/ZenStates-Core/tree/869b7e82572337e5a673e92230edc92bddf0e44b)，许可证为 GPL-3.0；本轮只研究协议，没有移植代码。

| 固定源码 | 新证据 | 不能推出的结论 |
|---|---|---|
| [Cpu.cs:1283–1287](https://github.com/irusanov/ZenStates-Core/blob/869b7e82572337e5a673e92230edc92bddf0e44b/Cpu.cs#L1283-L1287)、[Hardware/SMU.cs:302–306](https://github.com/irusanov/ZenStates-Core/blob/869b7e82572337e5a673e92230edc92bddf0e44b/Hardware/SMU.cs#L302-L306) | family 19h 的 model 61h/package 1 被归为 DragonRange，使用 Zen4Settings。 | 源码适配分类不是本机固件执行成功或完整语义证明。 |
| [Zen4Settings.cs:56–90](https://github.com/irusanov/ZenStates-Core/blob/869b7e82572337e5a673e92230edc92bddf0e44b/Hardware/Smu/Settings/Zen4Settings.cs#L56-L90) | MP1 邮箱 `03B10530/03B1057C/03B109C4` 与本机 SSD1 一致；命令 `0x23` 名为 `GetSustainedPowerAndThmLimit`。 | 不是 WMAA get23；编号相同不代表相同入口。没有 CTCL/FPPT、ECAV 或命令60状态 getter。 |
| [GetSystemConfiguredPowerLimit.cs:14–24](https://github.com/irusanov/ZenStates-Core/blob/869b7e82572337e5a673e92230edc92bddf0e44b/Hardware/Smu/Commands/GetSystemConfiguredPowerLimit.cs#L14-L24)、[Cpu.cs:1790–1804](https://github.com/irusanov/ZenStates-Core/blob/869b7e82572337e5a673e92230edc92bddf0e44b/Cpu.cs#L1790-L1804) | 发送查询后，从 arg0 的 bits23:16 取单个整数功率、bits7:0 取整数温限；公共包装要求 Success 且功率>0，否则 null。 | 代码没有证明两个8位字段对应当前生效 SPL/CTCL；没有 Fast/SPPT 或原始 EC 镜像，也不能保存分数 PM 原值。不能把名称 `SystemConfigured` 升级成精确恢复合同。 |
| [Zen4Settings.cs:65–71](https://github.com/irusanov/ZenStates-Core/blob/869b7e82572337e5a673e92230edc92bddf0e44b/Hardware/Smu/Settings/Zen4Settings.cs#L65-L71) | 将 MP1 `0x60` 命名 `SetApuSlowLimit`，`0x61` 命名 `SetSlowTime`。 | 与此前 RyzenAdj 固定源码将 DragonRange `set_slow_time` 发至60冲突。既有本机 ALIB13→60 的实证接线不变；不能仅凭任一来源名称决定单位或恢复值。 |
| [Zen4Settings.cs:44–48](https://github.com/irusanov/ZenStates-Core/blob/869b7e82572337e5a673e92230edc92bddf0e44b/Hardware/Smu/Settings/Zen4Settings.cs#L44-L48)、[GetPboFusedLimits.cs:33–37](https://github.com/irusanov/ZenStates-Core/blob/869b7e82572337e5a673e92230edc92bddf0e44b/Hardware/Smu/Commands/GetPboFusedLimits.cs#L33-L37) | RSMU `DA/DC` 被标为 fused APU slow/power limit 查询。 | 熔丝/出厂上限不是命令60当前可变状态，更不是试前原值；不能用来恢复。 |
| [PowerTable.cs:304–311](https://github.com/irusanov/ZenStates-Core/blob/869b7e82572337e5a673e92230edc92bddf0e44b/Hardware/PowerTable.cs#L304-L311)、[PawnIo/RyzenSmu.cs:745–752](https://github.com/irusanov/ZenStates-Core/blob/869b7e82572337e5a673e92230edc92bddf0e44b/PawnIo/RyzenSmu.cs#L745-L752) | 高层表列出 `540108`/`6BC` bytes，并明确 Zen4 offsets 未验证；底层 Raphael size switch 没有该版本，default 为994。 | 不能作为本机 PM 温限槽10、FPPT槽2、SPL槽6、命令60槽位或完整长度的新增证明。 |

## 查询也有邮箱写，不能当零硬件写探针

[Hardware/SMU.cs:160–210](https://github.com/irusanov/ZenStates-Core/blob/869b7e82572337e5a673e92230edc92bddf0e44b/Hardware/SMU.cs#L160-L210) 的公共命令发送器取得 PCI 锁，清响应寄存器、写全部参数、写消息寄存器，再等待响应。`0x23` 候选没有显式温限/功耗 setter 或 EC 配置值写入，但**邮箱控制寄存器写入仍是硬件写**；本轮未调用，也未证明传输层不涉及 PCI 索引配置写入。仅从命令名不能证明固件无其他副作用。

[PawnIo/RyzenSmu.cs:288–310](https://github.com/irusanov/ZenStates-Core/blob/869b7e82572337e5a673e92230edc92bddf0e44b/PawnIo/RyzenSmu.cs#L288-L310) 还明确其直接发送接口仅支持 RSMU；不能向该接口直接塞 MP1 `0x23`。该包装将 returnSize=0 当6 cell，也不能照搬为可靠完整输出合同。现有项目的 MP1 接线必须另行核对，不能通过实例化第三方 Cpu 或加载模块来补静态缺证。

另查此前未覆盖的 [`leogx9r/ryzen_smu@913683d4e17bafe07e83087a5656fd16730c94e6/smu.c`](https://github.com/leogx9r/ryzen_smu/blob/913683d4e17bafe07e83087a5656fd16730c94e6/smu.c)：

- `67–92`：`smu_read_address` 也先 `pci_write_config_dword(SMU_PCI_ADDR_REG,address)`，再读数据。不是无配置写的替代路线。
- `274–299`：family19h没有 model61h 分支，进入 unknown；不能宣称支持7745HX。
- `722–785`：PM读取会先发现DRAM及表版本，并周期性发 transfer-to-DRAM；不能截取后面的 memcpy 声称整个getter纯读。

## 本机固件覆盖与停止条件

本轮只对既有离线 `V39-DSDT.dsl` 和6份已反编译 SSDT 做目标符号审计，不重取注册表/固件，也不重复既有 IsaBridge 发现路线。新增审计附件记录每份SHA256及 `CSPL/FPPT/CTCL/ECAV` 全部命中：除DSDT外，仅SSD3有相关符号，且上限字段引用为 External 与 setter ECWT；没有新增原配置返回入口。六份SSDT中也没有 `A018(0x23,...)` 调用。**这是所持七份DSL的符号覆盖，不是完整平台命名空间不存在getter的证明**；别名、数字寻址、未持有固件/SMM接口不能据此排除。

已排除旧路径：IsaBridge Find/TryCreate、LpcACPIEC、AMDFamily17、WMAA get23、PR21镜像及已审 RyzenAdj PM入口；未重新下载或执行它们。本轮新覆盖限定两仓库，不做无边界GitHub搜索。

## 可操作的最小下一动作

1. **先补原配置来源，继续阻断写入。** 需要平台现有受信任入口在同生命周期、ECMT一致性保护下返回 CTCL/FPPT（后续SPL含CSPL）、CMEN/ITSM，并独立报告 ECAV有效性与完整传输长度。现有七份DSL与已审模块没有这样的可调用合同；下一项有效输入是该入口的固定源码/厂商合同，或能静态证明等价有效性及一致性的受信任平台读取实现。重复MMIO读值、MI成功码或查询0x23不填此缺口。
2. **MP1 0x23只能列为后续独立生效值交叉校验候选。** 先取得本机SMU固件版本对应的官方/固定实现返回合同，证明功率及温限字段单位、当前值还是上电配置，并审完现有MP1传输的来源、邮箱选择、锁、返回长度和失败处理。只有root另定允许硬件交互的边界后，才能在不发setter的诊断中记录命令/状态/完整raw输出并对照同期PM；本轮没有执行。即使一致，也不证明原始EC配置或单字段可恢复性。
3. **SPL继续独立阻断。** 命令60的可变当前状态getter、单位与精确恢复仍缺；先解决60/61命名冲突及本机对应PM字段，不用fused DA/DC或STAPM槽替代。

停止条件：没有新增满足上述原配置合同的来源前，不继续扫描相同getter、构建占位后端或反复启动客户端；已有新证据已改变下一动作，但没有解除CPU-P02门禁。

## 交付与验证

独占目录：`C:/Users/Administrator/AppData/Local/Temp/XisuraCpuSafeGetterNext-20261021`。保留9份必要固定文本、`source-manifest.csv`、`firmware-reference-audit.json`、`verification.json`及`attachment-index.csv`；每份文本以远端固定blob和本地Git blob SHA1匹配，并登记SHA256。临时完整tree和5份未采用文本已精确清理，旧来源/manifest/注册证据未改。生产代码未改；未运行构建或测试。root统一登记附件。
