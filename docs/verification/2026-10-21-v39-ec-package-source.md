# V39 EC处理器固件来源检索（2026-10-21）

**未取得可绑定本机 `MRID6-23 / MRID6_23_P_V39 / IT5570 revision02 (55/70/02)` 的EC处理器镜像或源码。** 找到官方渠道分发的同板V33系统固件，以及论坛V39 BIOS更新器线索；两者均不能关闭FAN-P02，继续拒写。

本轮仅联网查来源、下载官方CAB并离线解包辨认INF；没有执行包内程序、安装驱动、访问硬件/GUI/服务、读取本机SPI、构建或测试。只新增本报告及独占缓存，未改旧证据或生产代码。采用Karpathy与token-diet约束，定点检索，不重查第三方风扇协议。

## 官方来源与V39绑定边界

| 来源 | 实际取得 | 边界 |
|---|---|---|
| [机械革命蛟龙16 Pro驱动页](https://www.mechrevo.com/cn/products/jiao-long-16-pro/downloads) | 官方HTML及12条不同的 `driver.mechrevo.com` 驱动下载链接 | 该次HTML的 `MRID6`、`V39`、`BIOS` 均零命中；没有取得V39包或EC下载链接。仅为此页面快照结论，不代表官网其他渠道不存在 |
| [Microsoft Update Catalog板号检索](https://www.catalog.update.microsoft.com/Search.aspx?q=mrid6-23) | 5项官方目录记录；Provider=MRID6-23，Manufacturer=TF，Model=TongFang System Firmware 1.1 | 微软分发的OEM系统固件；不能把目录版本1.0.0.4解释成BIOS V39，也不是独立EC固件 |
| [P分支1.0.0.4记录](https://www.catalog.update.microsoft.com/ScopedViewInline.aspx?updateid=6f3d4858-e66c-4c33-821d-07b8b6f90d6b) | INF明确 `MRID6_23_P_V33.bin`；UEFI资源GUID `5D2F9EF4-9804-4500-9783-06508B1200E6`；DriverVer=10/11/2023,1.0.0.4；FirmwareVersion=0x71435012 | 同P分支但为V33；没有本机UEFI资源GUID匹配或V39等价证据 |
| [非P分支1.0.0.4记录](https://www.catalog.update.microsoft.com/ScopedViewInline.aspx?updateid=86ac9ff1-843b-421b-be1a-b64b23bb0363) | INF明确 `MRID6_23_V33.bin`；UEFI资源GUID `6F342922-C499-AEE3-507C-75827014ED32`；同DriverVer；FirmwareVersion=0x71435014 | 连P分支也不同，不以同板号混用 |
| [4PDA蛟龙16Pro第49页、#978](https://4pda.to/forum/index.php?showtopic=1097570&st=960) | 网页检索文本列出 `MRID6_23_P_V39.exe`，9.49MB，用户mihan3000转传，称适用R7 7745HX/4060；[另一主题#5](https://4pda.to/forum/index.php?showtopic=1097496)列同名文件 | 文件名是版本线索；未取得原厂链接、附件字节、签名或哈希。直接HTTP访问返回403，未下载论坛更新器；不能称可用固件镜像或可信官方包 |

目录其余三项为1.0.0.3两资源GUID（2023-07-05、2023-06-29）及1.0.0.1非P资源GUID（2023-04-21）。仅取得详情HTML，未下载。上述日期取详情中的Version Date；搜索页Last Updated可能相差一天。

## 官方CAB校验及清理

下载对话框提供Base64 SHA1/SHA256；两包下载后均与目录值逐字节匹配。仅用Windows自带 `expand.exe` 解CAB；每包三项：INF、CAT、BIN。未安装INF，未执行固件或更新器；未验证CAT签名链，因此不把摘要匹配提升为已验证Authenticode发布者。

| 固定下载地址 | 字节数 | SHA256 |
|---|---:|---|
| [P V33 CAB](https://catalog.s.download.windowsupdate.com/c/msdownload/update/driver/drvs/2023/11/f4eb5d7d-6b55-48a4-9058-5d3f02a04efe_05b75fd5608534598f68efa58a36fcc298f816d5.cab) | 9,360,017 | `73F31180BC68B3980DE67583D024C861EBF856905BA3FAE91BFE8A402F6E57DF` |
| [非P V33 CAB](https://catalog.s.download.windowsupdate.com/d/msdownload/update/driver/drvs/2023/11/65702ee2-1ef6-4d46-a8ba-e9f889a6a3fa_ef382458d3020d0867b46a3585bd86983d375884.cab) | 9,358,649 | `DFBB7BFC3B7E85763EC7C2EC51909E58E92B95BCD93A87655DB1C0D4EB8589EC` |

P V33 BIN为35,586,824字节，SHA256 `73338E1F05E836978EBB49CF75934D66B924775DD470D289E42672A72A84FDE2`；非P为35,586,696字节，SHA256 `D3413D0CA2CADE28E06F53C909E7DF9975AF1CD4B497CA55D52F548B4EBC3B38`。这些是系统固件更新payload候选；本轮只识别INF，没有解析BIN格式、定位EC区域或确认是否内嵌EC处理器代码。

辨明V33后精确删除两CAB、两BIN、两CAT共6项；保留两份INF、官方目录/详情/下载对话框HTML、摘要及清理清单。**当前没有新留存的可供V39 EC离线反编译的二进制文件。** 固定下载链接可复取V33系统固件，但这不是本机V39材料；无需为当前任务再次下载。既有V39 DSDT/SSDT是ACPI表，仍不能替代EC处理器镜像。

## 检索边界及下一份材料

本轮9个网页查询，限定精确版本/板号、原厂域名和官方下载入口；GitHub默认分支代码搜索 `MRID6_23_P_V39` 零结果。零命中不是GitHub全站、历史提交或私有资源不存在的证明；没有取得可固定提交的V39包镜像。未猜测下载目录、枚举个人目录或绕过论坛访问限制。

仍需新的外部材料：由机械革命官方/售后提供的 `MRID6_23_P_V39` 原始更新包及来源/摘要，最好包含独立EC固件、EC版本与IT5570 revision02适用说明；或可核验来源、精确版本绑定的EC镜像/源码。取得BIOS更新器后应先静态解包，确认其实际包含EC镜像及板号/版本/校验链，再追踪C830生产者、公开转速镜像及B20处理代码。只有V39文件名、同板V33系统固件或同芯片别机镜像均不足。

缓存：`C:/Users/Administrator/AppData/Local/Temp/XisuraV39EcPackageSource-20261021`。`catalog-package-manifest.json`记录官方URL及双摘要；`v33-file-manifest-before-cleanup.json`记录解包项；`cleanup.json`记录6项精确清理；`source-manifest.json`记录现存材料摘要；`search-boundaries.json`记录查询及限制。仅保留来源复查必需的文本与元数据，不留更新器/固件payload。
