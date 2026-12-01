# 精确恢复 Windows Boost 基准

已批准的手动均衡恢复补缺，不操作实机。

- 兼容扩展：计划/草稿新增可选 `CpuBoostPolicy(AcMode,DcMode)`，保留原布尔 API；`isBoostEnabled` 意图允许明确的策略对象，必须与 payload 策略及布尔显示一致。
- 边界：模式仅 0–6，缺一、越界、与布尔计划并用或批次冲突拒绝。原始策略缺失时 Keep，不猜 2/2。
- 复用既有 Windows 字段、快照、精确读回和回滚；不加入 EC/SMU 调节。服务按两个索引确认、跳过相同目标，保留同一 Boost 所有权和并发变更检查。
- 编辑其他字段保留策略；修改开关使策略与显示不一致时清除，保存过程同步更新意图，兼容无策略旧预设。
- ≤10 项模拟：客户端基准/编辑/格式，硬件事务精确读回/回滚/旧开关，服务应用/无重复写入/缺失读回。编译后 clean，不安装发布。

结果：10 项通过；客户端/服务 Release 均零警告/错误，输出已 clean。另补齐旧关闭开关的双范围检查，部分关闭不得确认完全关闭。实机未验收；证据与临时文件清理限制见 `docs/verification/2026-10-14-exact-boost-baseline.md`。

参考：[Microsoft Boost 枚举（0–6）](https://learn.microsoft.com/en-us/dotnet/api/microsoft.windows.eventtracing.power.processorperformanceboostmode)、[PERFBOOSTMODE](https://learn.microsoft.com/en-us/windows-hardware/customize/power-settings/options-for-perf-state-engine-perfboostmode)。这些定义不证明本机硬件性能改善。
