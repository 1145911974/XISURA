# CPU OEM / SMU 协议静态核对（6.1 Sol，2026-10-21）

范围：只读本地固件反编译、固定提交源码和项目文件；未调用硬件、驱动、WMI 方法，未启动 GUI/service，未构建或修改配置/性能值。应用 Karpathy / token-diet。项目 HEAD：`aaf9418ed7ed480162526a283e8ffa237d2fad5f`；jCodemunch 索引为 10-13，以下生产文件关键范围已鲜读，不能以旧索引源码为准。

## 结论

- **可采用**：V39 字段布局用于独立的固件配置镜像解码；现有 `0x540108` PM 表 getter 是生效上限读回候选；本机SSDT已补全WMAA→EC字段→ALIB→MP1接线。子项3/4可评估跳过当前软件的“先开启custom”，作为保持模式的最小候选。
- **不适用**：PR21 的 CPU 镜像偏移、自定义开关位、部分 SMU 命令及温度倍率均与本机或交叉来源冲突，不能移植其 CPU setter/getter。
- **缺证**：没有本轮单字段写入、独立读回、副作用及精确恢复往返；静态接线不能替代这些证据。现有拒写仍应保留，直到所选候选通过验证。

## 本机 V39 固件证据

原件：`C:/Users/Administrator/AppData/Local/Temp/XisuraProtocolResearch-20261021/V39-DSDT.dsl`，SHA256 `F675F271275735A32930CA2839C9837A8DA01AC359180CB590F02F0FBA07967F`。字段位置复用同目录 `v39-field-analysis.json`；不是硬件读取结果。

| 对象 | 精确位置 / 行 | 静态可证语义 |
|---|---|---|
| ECF2 | DSDT:4702 起；字段:4896–4908 | 基址 `0xFE800400`；CMEN=`0xF0.bit7`；CSPL=`0xF6`；FPPT=`0xF7`；CTCL=`0xF8`。镜像是配置，不是已生效 SMU 状态。 |
| MSPL | DSDT:5157–5188 | 读 CSPL；`DBFS=1` 时按 CPUT `07/05` 夹至45、`09`夹至55；×1000；依次 `MODP(05/07/13,value)`。单个 OEM SPL 语义覆盖三个 ALIB 子项。 |
| MFPT | DSDT:5191–5220 | 读 FPPT；`DBFS=1` 时 CPUT `07/05` 夹至65、`09`夹至75；×1000；`MODP(06,value)`。 |
| COMM | DSDT:5223–5231 | 仅 CMEN=1 执行 MSPL、MFPT，再 `MODP(03,CTCL)`；整组重放。不能假设只改一个镜像只影响一个硬件值。 |
| MODP | DSDT:5234–5243 | 七字节缓冲：LE size word=7，byte2=子项，DWORD byte3=参数；调用 `ALIB(0x0C,buffer)`。方法未检查 ALIB 返回状态。 |
| FNQS / THMD | DSDT:5034–5154 / 5007–5031 | 按 AC、适配器、CPUT、DBFS 和 mode 选 THMP；THMD遍历18个元素，即9组子项/值，且调用NVDX、Notify NPCF。模式变更具有复合重配路径。 |
| 固件重放 | DSDT:1108–1121、4678–4698、5588–5606 | 唤醒、EC region可用、DBFS事件都会经 FNQS/COMM 重新应用；`_Q81/_Q82` 改 DBFS。配置镜像保持不变也不能证明实际上限未变。 |
| 自定义退出 | DSDT:5422–5432；5509–5524 | 部分 EC 事件会清 CMEN；`_Q0A` 可先 FNQS(1) 再清开关。不是“custom 永久不影响原生模式”的证据。 |
| 接线边界 | DSDT:24、35–36 | ALIB、WMID、EVBU 是 External；现已用下述本机SSDT补全，不能只读DSDT就宣称整机无getter。 |

`ECRD`（4911–4925）受 ECMT/ECAV 门禁，失败返回0；镜像解码时不能把来源失败产生的0当有效关闭/原值。本报告没有读取或填入当前 CSPL/FPPT/CTCL/CMEN、CPUT、DBFS 或原生模式值。

## 本机 SSDT 接线补全

root通过HKLM HARDWARE ACPI只读导出的表，长度/校验由root核验；本agent仅读其离线反编译DSL：

- `firmware/SSD3-6B9E39582A65.dsl`，SHA256 `5C023B4B6C09B9C26EFECE6D6862DEAE7C4D1B1AC15F06511CFDFE329C5CF025`。
- `firmware/SSD1-7ACB73369784.dsl`，SHA256 `6B530A7B94C2A8099ED2FD251D5C70F3F22967BB56033E75B89DFE3EEA893FE0`。

SSD3 `WMAA:343–360`定义FUN1=byte0起word、FUN2=byte2起word、FUN3=byte4、FUN4=byte5。FA00=get（364），FB00=set（482）；CPUPower编号23在FUN2中表现为`0x1700`，**不是事件分发里的Arg0==0x23（776），不要混淆**。

| WMAA 分支 | SSD3 行 | 已证行为 |
|---|---|---|
| get23 | 429–438 | 只把CMEN转换为FRD0 0/1；不返回CSPL/FPPT/CTCL。因此此入口没有三项上限getter。 |
| set23 / 0 | 619–632 | CMEN=1时STSM→ITSM，FNQS(STSM)，发mode通知；最后清CMEN。关闭custom会复合恢复模式。 |
| set23 / 1 | 634–650 | 只在AC且适配器值>200时启用；首次保存ITSM→STSM、ITSM=1、FNQS(1)，然后CMEN=1。这里有明确原生模式副作用。 |
| set23 / 2 | 654–657 | FUN4→CSPL，直接MSPL；不经COMM，不检查CMEN，不改ITSM。 |
| set23 / 3 | 659–662 | FUN4→FPPT，直接MFPT；同样无custom或mode前置。 |
| set23 / 4 | 664–667 | FUN4→CTCL，直接MODP(03,FUN4)；同样无custom或mode前置。 |

SSD1 `ALIB:320–325`将0C路由至A032；`A032:1911–2009`解码子项/参数，映射03→3F、05→4F、06→3E、07→5F、**13→60**。`A018:1827–1846`写参数后发命令；`1308/1315/1322`的BankField为MP1命令/响应/参数地址`03B10530/03B1057C/03B109C4`。故本机MSPL实际复合发送MP1 `4F/5F/60`，不能用第三方ALIB13命名或仅STAPM4F替代。RyzenAdj把MP1 60称slow-time（552–580）；这里只保留已证命令映射，不擅自修正OEM固件参数单位。

## 固定提交交叉来源

1. [JiaolongControl CpuController:43–89](https://github.com/GaoXanSheng/JiaolongControl/blob/73f2ae839c323c3756337f9a3ffed641070fd618/JiaoLongControl/Server/Core/Controllers/CpuController.cs#L43-L89) 给出 WMI CPUPower 子项：0关闭、1开启、2长时、3短时、4温度（枚举见同提交 `Models/SysEnums.cs:3–9,50`）。[MethodServices:10–48](https://github.com/GaoXanSheng/JiaolongControl/blob/73f2ae839c323c3756337f9a3ffed641070fd618/JiaoLongControl/Server/Core/Services/MethodServices.cs#L10-L48) 把 method 类型置byte1、名称置byte3、数据置byte4起；默认 getter 只取byte4。**它只证明第三方调用合同，没有独立硬件上限或本机完整副作用证明。**
2. [RyzenAdj api.c:444–550](https://github.com/FlyGoat/RyzenAdj/blob/5775fc3e6dbb25c7030ee2d100a1bdd6e8bf2d0a/lib/api.c#L444-L550)：Dragon Range STAPM/Fast/Slow 为 MP1 `4F/3E/5F`；[620–648](https://github.com/FlyGoat/RyzenAdj/blob/5775fc3e6dbb25c7030ee2d100a1bdd6e8bf2d0a/lib/api.c#L620-L648) 温度为MP1 `3F`。ALIB注释将05/06/07对应上述三类，03对应温度。`1139–1162`把13称APU slow但无Dragon Range分支，**与本机13→60不同，不能套用**。
3. [RyzenAdj PM入口:109–132](https://github.com/FlyGoat/RyzenAdj/blob/5775fc3e6dbb25c7030ee2d100a1bdd6e8bf2d0a/lib/api.c#L109-L132)、[刷新:242–268](https://github.com/FlyGoat/RyzenAdj/blob/5775fc3e6dbb25c7030ee2d100a1bdd6e8bf2d0a/lib/api.c#L242-L268) 没有Dragon Range，进入 unsupported；该固定版本也没有 `0x540108` 布局。`1470/1472/1474`的STAPM/Fast/Slow通用偏移可交叉对照，**不能证明本机table[6]/[10]/[62]，也不能直接替换现有getter**。
4. [PR21 jlctl.py:64–67](https://github.com/GiftedScout/JiaolongControl/blob/c818e110d8e7ba6bf41089be643d7759f788121d/linux-port/jlctl.py#L64-L67) 的CMEN=`F0.bit0`、CSPL/FPPT/CTCL=`F5/F6/F7`与本机不符；`777–779`还将CTCL命名为fppt。**CPU镜像读取不适用。**
5. [PR21 jlctl.py:632–639](https://github.com/GiftedScout/JiaolongControl/blob/c818e110d8e7ba6bf41089be643d7759f788121d/linux-port/jlctl.py#L632-L639) 的fast/slow为MP1 `57/58`，与`3E/5F`冲突；stapm与ppt_rsmu共用RSMU56；所有参数×1000。`667`温度setter也走此函数，存在倍率冲突。对照 [Windows原源温度setter:307–326](https://github.com/GaoXanSheng/JiaolongControl/blob/73f2ae839c323c3756337f9a3ffed641070fd618/JiaoLongControl/Server/Core/Controllers/RyzenSmuController.cs#L307-L326)，温度直接发送摄氏度。**该PR不能作为CPU替代实现依据。**

源码捕获与SHA沿用研究根 `source-manifest.csv`；未修改manifest，也未下载或执行第三方程序。

## 现有实现与下一最小实施点

鲜读项目文件：

- `src/Jiaolong.Hardware.Mechrevo/Controls/RyzenSmuAdvancedLimits.cs:16–32,95–123`：只接收table ID `0x540108`、至少64 floats；OEM SPL取table[6]，Fast取[2]，温度取[10]；Fast/PPT、VRM/TDC、MP1/RSMU温度共用各自读槽。MP1 `4F/3E/5F/3F`与上述交叉来源一致，但共享读槽不足以证明每条setter可独立控制或恢复。软件45–75W/40–100°C不是固件能力上限。
- `src/Jiaolong.Hardware.Mechrevo/Controls/WindowsCpuTuningTransport.cs:435–452`：有SMU时通过独立PM快照读取OEM上限，整数OEM接口会拒绝分数值；缺SMU时走MI codec。不得把MI响应或EC镜像自动升级为独立生效读回。
- 同文件`:463–489`：`WriteMiPowerFieldAsync`先调用`EnableMiCustomPowerModeAsync`，再写子项。这是当前路径明确触发原生模式副作用的位置；本机单字段子项2/3/4本身没有此要求。
- `src/Jiaolong.Service/Home/PawnIoCurveOptimizerTransport.cs:322–349`：已有 resolve→最多3次update→read PM getter，严格检查table ID；本轮没有执行它。其update/resolve含硬件交互，不能伪称纯内存只读。
- `src/Jiaolong.Service/Home/WindowsHomeHardwareProvider.FieldCapabilities.cs:31–34`：三项OEM上限明确`oemModeSideEffectUnknown`、不可写。当前拒写有证据依据；静态存在SMU命令不能消除恢复与副作用缺证。

最小顺序：

1. **静态接线已完成**：优先评估仅发WMAA子项3/4、跳过`EnableMiCustomPowerModeAsync`，沿用现有PM独立getter；相较另建直接SMU通道，这是更小的候选改动。尚未实施，不能标成已验证可写。
2. **可先做离线实现**：V39专用纯解码器与固件身份门禁，输出 `requestedConfiguration`（F6/F7/F8/F0.bit7），与PM `effectiveLimits`分开；静态fixture验证偏移与失败来源。只做读取设计，不写MMIO，不开放门禁。
3. **后续允许硬件往返时**：写前记录当时完整PM上限、原生模式、CMEN及镜像；选温度或Fast单字段候选，跳过custom开启；写后独立PM读回全部相关槽与模式；恢复当时原值并复读。WMAA只收byte，PM原值若为分数，不能用四舍五入作精确恢复；需另证直接SMU恢复路线。同一PM槽别名、固件重放、其他字段副作用都要验证。
4. **SPL另行研究**：OEM MSPL覆盖4F/5F/60；现有getter未解码60对应状态，当前`BuildSingle`也没有60。未补齐该状态的原值、getter及恢复合同前，不把STAPM4F或RSMU56称为OEM SPL等价替代，也不恢复所谓历史默认。

本轮交付只有本报告；没有新建临时执行脚本、构建产物或需要清理的截图/日志。未运行测试：没有代码变更，验证为固定提交、精确源码范围及本机DSL交叉核对。
