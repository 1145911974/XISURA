# GPU 锁表语义：固定源码第二轮静态核对

日期：2026-10-21。范围：GPU-02／GPU-08；仅网络／文件只读及本报告、新缓存写入。无硬件调用、GUI、驱动操作、构建／产品测试、setter、reset、安装。既有 [协议报告](2026-10-21-sol-gpu-protocol.md) 和 [GPU-P01 原始表报告](2026-10-21-gpu-locktable-readonly-probe.md) 保持原样。

## 本轮结论

- **布局增证，域语义未闭合。** 第二个语言实现也声明 V2、12 字节头、32×24 字节条目，支持780字节这一静态布局；未证明其研究独立性、字段单位或本机 setter 合同。
- **没有找到可证明当前 NVML GPU 锁频上下限及解锁状态的独立 getter。** 官方新增候选 `GetCurrentClockFreqs` 的 min/max 属于性能级时钟字段，不能替代用户锁区间。
- **保持 GPU-02／GPU-08 禁用门禁。** 本机既有 count7／首DWORD依次0..6／mode和voltage全0仍是原始读数；slot6不命名Graphics，全0不作reset或原状态恢复目标。本轮没有补写入／恢复／负载证据。

## 固定来源与留存

新增证据根：`C:/Users/Administrator/AppData/Local/Temp/XisuraGpuLockSemanticsNext-20261021/`。`source-manifest.csv` 逐文件保存固定 URL、提交、SHA256、许可和用途；`static-verification.json` 保存本轮哈希／定点断言结果。只留13份源码／许可、manifest与核验JSON，供复核；未产生二进制、截图、构建目录或待清理包。

| 来源／固定提交 | 本轮文件 | 许可／证据级别 |
|---|---|---|
| [Maassoft/ColorControl](https://github.com/Maassoft/ColorControl/tree/d0d3bb4682c483b0b2c14a794958abf2d142100e) `d0d3bb4682c483b0b2c14a794958abf2d142100e` | V2结构、PublicClockDomain、NvGpuInfo、2许可，共5份 | 产品GPL-3.0；嵌入NvAPIWrapper按第三方声明LGPL-3.0，仅研究 |
| [JustAMan/pynvraw](https://github.com/JustAMan/pynvraw/tree/9a860c547256cfc6f527bf4be3aeeed27d95fd85) `9a860c547256cfc6f527bf4be3aeeed27d95fd85` | `src/pynvraw/nvapi_api.py`、LICENSE | MIT；第二实现，不假设研究独立性 |
| [firoorg/ccminer](https://github.com/firoorg/ccminer/tree/3bf7b7e651e5d1d82cf978b5a0aa74351d5eb6be) `3bf7b7e651e5d1d82cf978b5a0aa74351d5eb6be` | `nvapi.cpp`、`compat/nvapi/nvapi_ccminer.h`、LICENSE.txt | 仓库GPL-3.0；头内原有声明保留，仅研究旧Pascal注释 |
| [NVIDIA/open-gpu-kernel-modules](https://github.com/NVIDIA/open-gpu-kernel-modules/tree/ca2d03e6fafd4d4b56b383497d931c25b283bfcf) `ca2d03e6fafd4d4b56b383497d931c25b283bfcf` | `ctrl2080clk.h`、`ctrl2080perf.h`、COPYING | 两头MIT；只核对这两个文件，不宣称全仓不存在私有接口 |

复用前轮官方缓存，不重复下载：[NVIDIA/nvapi `70d337db9186e968eab622f7e786de7e437faf3d`](https://github.com/NVIDIA/nvapi/blob/70d337db9186e968eab622f7e786de7e437faf3d/nvapi.h)、[NVIDIA/go-nvml `1a1e86da474d340d7cf58274588f4a4afc8772e7`](https://github.com/NVIDIA/go-nvml/blob/1a1e86da474d340d7cf58274588f4a4afc8772e7/pkg/nvml/nvml.h)，以及前轮NvAPIWrapper同源文件；原manifest不改。

关键新增文件SHA256：

| 文件 | SHA256 |
|---|---|
| ColorControl `PrivateClockBoostLockV2.cs` | `736F02E25F027F1C2D81122200223483DED5CF552C2D15D9CE7122E452E6BCBE` |
| ColorControl `PublicClockDomain.cs` | `D4BC7727F169F5E081BF0E1BBEA00FE2540415C79B025B6CC0E4B0674D7A7518` |
| pynvraw `nvapi_api.py` | `E94A8E355B082959ECC774CD3D3356F436998AC2EAF1528A5545F660E26153C8` |
| ccminer `nvapi.cpp` | `3247785EA58970E42E6BC17F47C3C6619C36199AA520AAABE92B55DE17129DE6` |
| ColorControl `NvGpuInfo.cs` | `35DC9ABBDBD9B48BE84D93B0E26D6F1845E8CFA4C4167C729636E02C9580E518` |

## 能证与不能证

### V2布局得到另一实现佐证；不能升级字段语义

[pynvraw:831–860](https://github.com/JustAMan/pynvraw/blob/9a860c547256cfc6f527bf4be3aeeed27d95fd85/src/pynvraw/nvapi_api.py#L831) 定义mode0/3、六DWORD条目及V2头，:27固定32槽；:973将其绑定getter `0xE440B867`。按源码布局为12+32×24=780，version为`0x0002030C`。该文件的单位转换和枚举仍是作者解释，不是NVIDIA对此私有接口的声明。

同文件 [时钟枚举:286–293](https://github.com/JustAMan/pynvraw/blob/9a860c547256cfc6f527bf4be3aeeed27d95fd85/src/pynvraw/nvapi_api.py#L286) 命名0..6为GRAPHICS、MEMORY、PROCESSOR、VIDEO、MEMORY2、UNDEFINED1、UNDEFINED2，:845–846将锁表首DWORD强转该枚举。它虽可容纳本机0..6，却把6明确留为未定义；其MEMORY=1／PROCESSOR=2／VIDEO=3与 [官方公共时钟域:1091–1098](https://github.com/NVIDIA/nvapi/blob/70d337db9186e968eab622f7e786de7e437faf3d/nvapi.h#L1091) 的4／7／8不一致。私有枚举与公共枚举可以属于不同命名空间，差异本身不证明私有定义错误；只说明两套不能直接互换。**覆盖数值及第三方命名尚不足以验证本机私有域语义，槽6仍未定义；不能据此命名本机槽或开放写入。**

ColorControl [V2结构:15–25、61–69](https://github.com/Maassoft/ColorControl/blob/d0d3bb4682c483b0b2c14a794958abf2d142100e/NvAPIWrapper/Native/GPU/Structures/PrivateClockBoostLockV2.cs#L15) 和前轮NvAPIWrapper文件SHA256相同；其PublicClockDomain文件亦相同，且 [第三方许可](https://github.com/Maassoft/ColorControl/blob/d0d3bb4682c483b0b2c14a794958abf2d142100e/LICENSE-THIRD-PARTY.txt#L1) 明确归属NvAPIWrapper。它不是独立域证据，不能按项目数量投票。

### 旧Pascal注释证明“出现6”，不证明“6是Graphics”

[ccminer nvapi.cpp:291–292](https://github.com/firoorg/ccminer/blob/3bf7b7e651e5d1d82cf978b5a0aa74351d5eb6be/nvapi.cpp#L291) 同时列Get／Set ID，并在Pascal注释中写出V2开头字节：版本`0x2030C`、头unknown0、count1、条目首值6。这里只是注释；该文件未提供这两个ID的调用封装或字段合同。不能证明本机连续七槽的含义、index6的电压目标、合法电压或可靠恢复。

### 第三方setter实例没有补精确恢复

[ColorControl NvGpuInfo:602–619](https://github.com/Maassoft/ColorControl/blob/d0d3bb4682c483b0b2c14a794958abf2d142100e/ColorControl/Services/NVIDIA/NvGpuInfo.cs#L602) 的`LockGpuClock`新建单条Graphics/mode3/目标电压表，随后还写Pstate20。它没有在该路径中保存并完整恢复原780字节锁表，也没有锁表写后独立读回。:202–203读表后只保留Manual条目；该筛选结果丢弃其余条目，不能用来精确恢复。本机count7全0不能据此等同“未锁定”。

### NVML当前性能级min/max仍不是locked区间getter

复用官方固定 `nvml.h`：`nvmlDeviceGetCurrentClockFreqs` [:6914–6960](https://github.com/NVIDIA/go-nvml/blob/1a1e86da474d340d7cf58274588f4a4afc8772e7/pkg/nvml/nvml.h#L6914) 确实返回`nvclockmin`／`nvclockmax`等token；文档将它们定义为性能级GPU时钟min/max，并说明包含`SetClockOffsets`的影响。没有定义这些token为`SetGpuLockedClocks`的当前用户区间，也没有给出“未锁定”表示。因此不能新增别名／解析此字段来绕过`gpuClockLimitReadbackUnavailable`。

同头`nvmlClockId_t` [:1348–1358](https://github.com/NVIDIA/go-nvml/blob/1a1e86da474d340d7cf58274588f4a4afc8772e7/pkg/nvml/nvml.h#L1348) 的CURRENT／APP_CLOCK_TARGET／APP_CLOCK_DEFAULT／CUSTOMER_BOOST_MAX亦各有独立语义，不是锁区间。固定头中`nvmlDeviceGetGpuLockedClocks`为0匹配，仅说明该版本公开头没有此名称，不证明私有接口绝对不存在。第三方同名声明、缓存已提交值或瞬时时钟都不能补这个合同。

官方open模块两个已下载头未找到该Windows私有锁表定义或NVML锁区间getter合同；`ctrl2080perf.h:351`的user locking指RATED_TDP vPstate，不是GPU锁频区间。Linux RM结构不能未经映射就作为Windows NVAPI字段定义。

## 最小下一步

1. 现有GPU-P01诊断只保留raw/count/version/unknown与原始身份；不增加公共域标签、mode0=已解锁判断或恢复目标。布局不需再改。
2. 后续只在出现**新来源**时继续：同一`0xE440B867`／`0x39442CFB`与本机代际适用的字段／槽映射、完整表保留及恢复合同；或明确返回NVML当前锁区间和未锁状态的独立getter。需要这类证据，重复搜索同源wrapper、VF偏移或瞬时时钟不会闭合缺口。
3. 未闭合前不准备写控件或用V1试写／V2 setter成功码验证猜测；GPU-02／GPU-08及精确恢复继续待证。

## 核验边界

本轮13份新增源码／许可按独立manifest重算SHA256；复用官方两头及同源两文件另与前manifest核对。核验结果和定点源码断言见`static-verification.json`。这是静态来源核验，不计产品测试或实机通过。仅新增本报告；不修改生产、既有报告、共享进度或共享证据索引。
