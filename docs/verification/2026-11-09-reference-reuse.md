# 同设备成熟项目复用核查

用户要求优先直接复用成熟项目实现。当前台账79项完成31、未完成48；本轮闭合0。未运行第三方软件、构建、GUI或写硬件；不将源码方法名视为实机成功。

## 新事实

- [JiaolongControl Windows分支](https://github.com/GaoXanSheng/JiaolongControl/compare/73f2ae839c323c3756337f9a3ffed641070fd618...0e5504769aa3f57fb6c5642802db40938b7b0125) 相对先前核查提交前进19次，head `0e5504769aa3f57fb6c5642802db40938b7b0125`，2026-11-07；GitHub仓库元数据标MIT。此次只读GitHub API/固定版本源码。
- 最新[风扇循环](https://github.com/GaoXanSheng/JiaolongControl/blob/0e5504769aa3f57fb6c5642802db40938b7b0125/JiaoLongControl/Server/Core/Controllers/AutoFanControl.cs#L109)改进温度缺失处理，但仍忽略风扇写返回且停止时没有恢复EC；不能当作当前V35准确恢复方案。现有本项目风扇策略已独立验证CPU/GPU温度，不能直接用CPU值填GPU温度。
- 最新[NVIDIA](https://github.com/GaoXanSheng/JiaolongControl/blob/0e5504769aa3f57fb6c5642802db40938b7b0125/JiaoLongControl/Server/Core/Controllers/NvidiaGpuController.cs#L181)优先读EC转速，退化按百分比乘固定6800估RPM，后者不是读回；VF能力按GPU索引缓存成功结果，但不提供锁频原值getter或准确恢复。当前XISURA已具备127点真实NVAPI读取、单GPU选择和2秒缓存；强制恢复读取绕缓存。不能以百分比估算冒充RPM或把能力范围当锁定配置。
- 最新[SMU telemetry](https://github.com/GaoXanSheng/JiaolongControl/blob/0e5504769aa3f57fb6c5642802db40938b7b0125/JiaoLongControl/Server/Core/Controllers/RyzenSmuController.cs#L178)的Ppt取CPU封装实时功率，非PPT配置限值。OEM GetCustomMode只返回开关，不返回4F/5F/60活动值或STSM准确逆。现有OEM双读快照与Windows电源字段原值读取继续保留，不能以实时功率或成功回包冒充配置原值。
- [同型号V35 Linux风扇源码](https://github.com/sakura-zsh/mrid6-fans-controler/blob/593cfd8e682290034e85c28466cca3ce532afd19/mrid6-fan.c)确为MRID6-23/7745HX/4070/V35参考，GPL-3.0；但与[JL16ProAiFan](https://github.com/dfwsbylwy/JL16ProAiFan_MRID6-23/blob/ce1bfa5973cff70199b98a328f7f8e11b5b742f9/JL16ProAiFan/CFanControl.h)的转速字节序/通道说法冲突，退出逻辑也不同。其可借鉴路径已在现有PawnIO/EC风扇实现中体现，未证明本机映射可靠。
- 本地`mechrevo-index-src/mech-forza-control`实现AP_CTL/AP_OEM10和RAM表接管/交还，但使用另一套EC寄存器/驱动并属GPL-3.0-only；不能直接把其寄存器或代码当本机V35适配。用户指定直接复用可行方案时仍须核实版本适配和第三方许可，不能假设本仓库无LICENSE即MIT。

## 当前限制与下一步

2026-11-09只读WinForms屏幕枚举仅DISPLAY32主屏；WMI仅TMX1601活动内屏。系统本次启动为2026-11-04 21:20:53 +08:00，旧会话数值不是新鲜基线。正式服务运行，未进行控制或GUI测试。副屏出现后先核当前基线与归属、PPT漂移及候选生命周期；具体风扇/CPU/GPU复用需分别补上可读原值和精确恢复证据。不要把本轮参考更新或调查视为完成这些功能。
