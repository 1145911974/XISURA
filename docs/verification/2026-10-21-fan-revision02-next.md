# IT5570 revision02：后续证据边界（2026-10-21）

**未关闭 FAN-P02。** 本机既有身份为 `2000/2001/2002=55/70/02`；本轮未获得覆盖 revision02 的原厂适用声明，也未证明 V39 的 `1060.bit7`、`C830` 转速映射或 `B20` 安全释放。继续保持拒写；不读200D/H2RAM、不重复身份采样、不为取得baseline先写1060。

仅查固定 GitHub 来源与既存离线 ACPI；未执行硬件、GUI、服务、驱动、构建、测试或EC值写入。生产代码、旧报告、证据总账均未修改。沿用[身份合同](2026-10-21-ec-identity-readonly-contract.md)、[既有映射证据](2026-10-21-fan-v39-mapping-evidence.md)及[协议差异](2026-10-21-sol-fan-protocol.md)，不重复研究旧仓库相互冲突的写法。

## 新候选及排除理由

| 来源 | 新事实 | 证明边界 |
|---|---|---|
| [Lecoo README:39–44](https://github.com/LaVashikk/Lecoo-Control-Center/blob/e6e57b4c380a3fa72eaaf253e6763acb5de4cf4c/README.md#L39-L44) | 作者将 N155D、N161A 均标为 IT5570-02，支持范围不同 | 是其他主板的作者记录；没有00/02与芯片字母版本对应关系，也不是本机V39记录 |
| [同提交 ec/mod.rs:80–117](https://github.com/LaVashikk/Lecoo-Control-Center/blob/e6e57b4c380a3fa72eaaf253e6763acb5de4cf4c/daemon/src/ec/mod.rs#L80-L117) | HRAM候选按温度范围筛选，多候选再以电量筛选或取首项；`:191–204`为间接读取 | 启发式选窗没有给出1060定义、窗口有效性证明或本机可信baseline；不执行其探测 |
| [同提交 offsets.rs:86–99,136–140](https://github.com/LaVashikk/Lecoo-Control-Center/blob/e6e57b4c380a3fa72eaaf253e6763acb5de4cf4c/daemon/src/ec/offsets.rs#L86-L99)、[boards.rs:114–127](https://github.com/LaVashikk/Lecoo-Control-Center/blob/e6e57b4c380a3fa72eaaf253e6763acb5de4cf4c/daemon/src/ec/profile/boards.rs#L114-L127) | 旧offset配置CPU为76/77、GPU为79/7A；当前N155D profile继承N155A | 不能与V39的9B..9E或C830作别名；没有直接关闭本轮缺口 |
| [System76 README:64–71](https://github.com/system76/ec/blob/8faf1c2c16e54dd1ea0b605de7bd5684f5e77931/README.md#L64-L71)、[ITE gctrl.h:8–15](https://github.com/system76/ec/blob/8faf1c2c16e54dd1ea0b605de7bd5684f5e77931/src/ec/ite/include/ec/gctrl.h#L8-L15) | 项目说明其使用的ITE手册不能对外分享；头文件声明200D，并有IT5570/5571条件字段 | 不是revision02适用声明。GitHub默认分支代码搜索`1060`与`ECHIPVER`返回零命中；下载来源固定到左列提交，只定点查阅README、gctrl及scratch，未做固定提交全仓内容穷举，不能声称该仓完全没有定义或芯片协议不存在 |
| [Tongfang参考手册说明:6–24](https://github.com/ElDavoo/tongfang-gm7mg7p-re/blob/db4fb2b9223a6371d4f511a4e3d0fc0963cc8914/ec/datasheets/README.md#L6-L24) | 另一来源仍是A版V0.3.1，公布PDF SHA256与现有手册相同；作者本机为另一EC | 重复PDF，未重下；不是revision02手册，不用其相邻芯片映射结论证明本机 |

## 本机离线材料能继续承担什么

重新核验 `C:/Users/Administrator/AppData/Local/Temp/XisuraProtocolResearch-20261021/V39-DSDT.dsl` SHA256为 `F675F271275735A32930CA2839C9837A8DA01AC359180CB590F02F0FBA07967F`。定点内容仍为 `ECF2=SystemMemory FE800400`（4702行）及F1HI/LO、F2HI/LO（4854–4857行）；没有新增C830桥接证据。

当前留存DSDT/SSDT属于ACPI表，不能当作EC处理器固件镜像。它们没有提供B20请求消费、自动基线与释放的完整处理代码；本轮未取得新的同V39 EC固件源码或镜像。因此不能把公开转速字段的存在提升成C83C/D有效性或释放保证。

## 最小下一步

1. 取得ITE/OEM原始材料，明确覆盖 `55/70/02`，说明200D/H2RAM读取属性及1060.bit7的字段、副作用和适用修订版。没有适用声明，先不继续本机配置读取。
2. 如仍研究V39内部风扇协议，先取得可绑定本机版本的EC处理器固件镜像/源码及哈希，离线追踪C830生产者、公开转速镜像及B20处理器。仅有同芯片或同地址的其他机器实现不够。

前者只能推进芯片级适用性，不独自授权风扇写；后者也须明确目标基线、归属与释放副作用，才可能重新审查门禁。当前没有可安全执行的初始化/释放事务。

## 留存与核验

材料仅存 `C:/Users/Administrator/AppData/Local/Temp/XisuraFanRevision02Next-20261021`，供root登记和后续复查，均为研究数据，不执行。`source-manifest.json`记录7份固定提交来源、URL、SHA256及Git blob SHA1；Lecoo四份、System76两份共6份blob与固定tree一致。Tongfang说明文件仅核验下载SHA256，未独立取得其tree对应项。两个tree响应及`search-boundaries.json`保留检索边界；搜索无命中不等于定义不存在。

主要SHA256：Lecoo README `D62F63B3DD42B91E89AE8DED6A7613441C6A1FD0D16BA53E956AED7CE927BD3E`；ec/mod.rs `F85826407AA09A9452B6326EB5BBAD9B151EC30FC4007AE2447F9A0ED89FE76B`；System76 README `B77ECB9BAA65A275475EE3AE299A6334E4D99B0451E8DA6E7FE572B5263B7FBD`；Tongfang说明 `D729871B23156FF67FB66B8F80904DCCAD81C4455A810F80868B932B9B240B2D`。未新增PDF、二进制、构建输出或截图；已精确删除查阅后不再需要的694字节 `system76-scratch.h`，保留来源与清单用于证据复查。
