# V35受限只读采集与生产部分基准隔离验证

结论：H08b3a、b3b通过；b3c在线联调及H08c实际应用/恢复待验。普通进程WMI查询0x80041003保留为历史失败，不再据此声称当前没有合法模式读取办法。

## 采集边界

- 执行既有 `Xisura.ReadOnlyHost.exe --capture-current-state` 单次分支，标准RunAs，退出0。该分支先于host/runtime/pipe入口返回；未启动在线后台、创建控制会话或派发控制API。
- 原10/20拒绝动作是完整 `Start-Host.ps1 + Run-Stages.ps1`；本轮未重试该流程，未改权限/服务/计划任务。
- 采集会Diagnose并读取现有WMI/PawnIO/CO/PBO/GPU，随后释放资源；不能简写为“仅WMI”。无控制归属时Dispose不触发Fan/灯光恢复写。
- 复用后台77产物均核SHA；823输入中4项变动仅在客户端，不在host依赖图。生产GUI895产物核SHA通过；本轮无构建、产品源码修改或新增测试方法。

## 真实快照

2026-10-24 13:04 UTC，MRID6-23 / V35 / EC0.35 / Ryzen 7 7745HX / RTX4070，Ready。

| 字段 | 本轮读数 |
|---|---|
| 设备键 | `A8C85A796DD852B04C695AD542FADAF5F795E6D01DE904B40D102DED17F2A70C` |
| 模式 | `root\WMI/MICommonInterface/8`，raw0，Balanced |
| CO | 八核均−50 |
| Windows | AC/DC4700 MHz，Boost2/2，停泊100/17 |
| PBO/MP1 | PBO1，温限99，PPT65，TDC108000mA，EDC160001mA |
| SPL/SPPT | null，仍未知 |
| GPU | 核心/显存偏移0，完整VF127点 |
| 灯光 | Fixed，RGB255/127/0，亮度3，速度1，Logo开 |
| MUX | 观察discrete，未切换 |

历史PPT120/EDC160000不能当本轮原值；本轮未写，不“恢复”历史值。此快照是本轮证据，后续任何数值测试仍须重新鲜读准确前值。

## 生产逻辑与隔离范围

真实快照送入最新GUI生产程序集，路径提供器只指向C:隔离目录：

- 调用 `DeviceSchedulingBaselineStore.LoadOrCaptureAsync(...allowPartial:true)`；捕获schema2、V35准确身份及Balanced。
- 新store重新加载，时间戳不变、RecordWrite仅1次。捕获9字段：`acMaxFrequencyMhz, acMinActiveCoresPercent, advancedCpuTuning, dcMaxFrequencyMhz, dcMinActiveCoresPercent, isBoostEnabled, negativeCurveOptimizer, temperatureLimitC, windowsPowerSchemeId`。
- 基准指纹 `C5F155E1C46B413B62E68F01EB41153189377B333AA30CEAA3BE815E03F96E4D`；独立核CPU等于真实controls、身份正确、无重捕。
- 三个Custom slot2实际调用生产 `DefaultControlPresets.Complete`，factoryRevision `2026-10-24.control-v7`；未知SPL/SPPT均Keep。
- 实际AppData未创建V35基准；未在线应用预设，未验证实际效果或退出恢复。

## 保护、附件与接续

17原件及各自备份SHA一致；结束候选0、pipe无、无新控制会话。`root-verification.json`为PASS，仅覆盖上述范围。

附件根：`C:/Users/Administrator/AppData/Local/Temp/XisuraV35ElevatedSnapshot-20261024`。保留采集/解析脚本、前后检、真实快照、三份有效预设及隔离基准供审计，不重复采集。附件SHA登记 `docs/progress/evidence.csv`。

下一H08b3c合法在线联调→H08c逐槽/子档实际效果及立即精确恢复。Fan/OEM/CMEN准确恢复合同仍待；不能省略Fan而称完整子档通过。旧完整host拒绝不重试，受限只读成功不等同在线后台已验。

阶段4计数沿用LIFE4-01～06：当前整项完成0/6，各项已有部分证据。LIFE4-02旧临时−30绑定键为 `46D5E620BA1DC0E490276400611EF4C302DAEE5609D132AAE74CCA8878DEAEB8`，不能当当前V35设备键的退出证明；LIFE4-03旧正式候选和V35只读wrapper均不能替代当前正式可写候选启动请求链证据。其他项的剩余见STAGE4-LIFECYCLE.md当前表。
