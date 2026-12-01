# V35 功耗／温限独立事务接入

阶段4单元，完整目标未完成。缓存：`C:/Users/Administrator/AppData/Local/Temp/XisuraV35DirectLimits-20261022`。

## 实现

- 沿用上一单元固定来源及540105布局；PPT明确MP1 `3E`，温限`3F`，不触OEM保存字节、CMEN或整机模式。540108原路由保留。
- snapshot携带PM版本；PPT捕获保留整数mW精度，容忍最多2个float ULP，拒绝非有限及无法准确恢复的值。内部恢复允许可靠原PPT 1–250W；普通输入45–75W／step0.001W保持。
- 原Advanced IPC格式保留；内部拆`pptWatts`／`mp1TemperatureC`，各自生成single-field batch plan。Set／Keep／Official、Read、Commands及legacy归属一致；其他高级字段保留在受门控的aggregate，不静默丢弃。
- 复用原WAL、首次baseline、parent、归属及退出计划。PPT用double；独立字段不绑定Windows方案归属，预设重复应用跨方案仍保留首次原值。
- Official先检查verified capability并持久化单字段PendingStep；marker只描述恢复意图，实际dispatch仅走内部`RestoreCpuScalarAsync`，不放宽普通命令范围。中断后可恢复。
- PendingCpu独立核对scalar Before／最后Target／首次Baseline／合法batch中间值；完整batch证据先校验，再接受中间值。外漂／损坏拒写，部分失败保留原parent，不受Windows proof跳过。
- 同一MP1温限的两种UI表示，内部Read只保留一个所有权key，避免恢复误判外改；外部CpuTuningState及UI格式保留。
- Provider内部恢复锁内fresh expected比较，再走transport恢复及刷新读回。真实scalar、aggregate及OEM写能力均关闭；只读能力显示准确范围／精度。

## 验证

最终Hardware **2/2**＋Service **8/8**，共10个关键方法；输入716项，运行中无变化。

| 范围 | 证据 |
|---|---|
| MP1路由、fractional恢复、无OEM访问、精度拒绝 | `tests/hardware-final` |
| 编译拆分、残余、冲突、Keep／Official及别名校验 | `tests/service-final`：DirectSmuCompilationTests两方法 |
| 首次baseline／WAL、正式退出、pending中间值、外漂／损坏拒写、部分续跑、预设Official中断 | 同目录：ClientSessionExitRecoveryTests.DirectSmu五方法 |
| 新scalar只读，不开放OEM／aggregate | 同目录：Fractional_cpu_readback_is_readable_without_granting_oem_write_access |

保留有效行为RED：hardware／compiler原红、single-dispatch红、lifecycle红、首次baseline红、metadata红、温限双表示红（4失败／3通过）。初次fixture payload不一致、缺using、cached capability及外部scheme测试语义均已纠正，失败记录保留，不冒充有效行为RED。最终GREEN见上，不重跑无关GPU／灯光矩阵。

最新ReadOnlyHost已重建并实际运行`--capture-oem-current-state`，退出0；PPT120W／MP1温限99°C。三个高级能力均readOnly／writable=false，PPT step0.001、温限step1。17原件前后哈希一致、host哈希一致、采集进程退出；没有控制会话或性能setter。见`host-build.json`、`capture-launch.json`、`capture-direct-limits-process.json`、`current-state-direct-limits.json`。

## 边界／下一步

只证明后台接线、隔离恢复及最新host只读集成，**不是实机调参／效果／准确恢复通过**。未改UI，未声称已启动最新图形客户端。下一现有页面逐字段门控、实际候选集成及恢复准入→SPL附加状态→Fan映射／恢复合同；CPU-01..03、完整70ID及用户总验收保留。真实写能力需满足对应完整准入后开放，不能整体解锁Advanced。

整机会话恢复仍拒绝未拥有的Windows方案外改；正常退出的独立scalar不因方案不同误拒。两类测试分别覆盖。

日志、TRX、冻结源码／必要产物仅留C:供追溯及后续集成；未生成安装包，未安装／发布／提交／推送。此前清理拒绝保持，不重试。
