# 本机 AC 核心停泊往返

2026-10-13 19:02 北京时间，MRID6-23 / V39，已安装 1.0.109 服务；候选版未安装。通过 [Test-WindowsCpuParkingRoundTrip.ps1](../../../tools/Test-WindowsCpuParkingRoundTrip.ps1) 调用服务 `setCpuTuning`，再用 Windows `powercfg /qh` 独立读取。原始[往返报告](cpu-parking-ac-roundtrip.json) SHA-256 `6C778474D94823BF82292DAE5C504366BC8B832308A5BDA55227F2C6020DEE8A`；[事后只读报告](cpu-parking-postflight.json) SHA-256 `F6F9E78AFC85F9212EFAEF8255EFC556BB4259F246DFC2DC54B8EC497A8220C8`。

预检：Balanced 电源计划；AC/DC 核心停泊 `100/17%`，服务读数一致；AC 电源、温度低于 75°C、自动化关闭、客户端未运行，且两个停泊字段无已有手动归属。短暂提交 `AC 99% / DC 17%` 后，服务回 `applied`，Windows 独立读回 `99/17%`。随即经服务提交原值，Windows 和服务均读回 `100/17%`；计划、AC/DC 最大频率 `3200/3200 MHz`、Boost 模式 `2/2` 均未变。偏好文件 SHA-256 保持 `32508DE8584E3E94428CEEEE5FBEEEBA872FB795A5C5EE03250FE48AA7027A06`。

事后只读状态仍有 `performance.acMinActiveCoresPercent` 和 `performance.dcMinActiveCoresPercent` 两个 `manualLive` 归属，`baseline` 与 `lastWritten` 均为 `100/17`、`writeState=confirmed`。这不影响已核实的 Windows 数值恢复，但服务的控制归属未回到试验前状态；进一步写入被预检阻止。候选服务现仅在已确认读回等于原基线时清除这两个字段的归属，未确认读回仍保留，Service.Tests 119 项通过；候选/最终安装版实机复验待。DC 项仅确认本次保持 `17%`，未做电池现场效果试验。

此前交流最大频率记录为 `4700 MHz`，本轮预检已是 `3200 MHz`，变化来源未查明；频率往返脚本因旧基线不匹配只读拒绝，未修改该值。此项不构成持续性能、温噪或正式版验收。
