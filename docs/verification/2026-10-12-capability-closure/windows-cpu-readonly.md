# Windows CPU 设置本机只读交叉核对

2026-10-12 22:43–22:44（北京时间），目标机 MRID6-23 / V39。只读调用 `powercfg /getactivescheme`、`powercfg /qh SCHEME_CURRENT 54533251-82be-4824-96c1-47b60b740d00 <设置 GUID>`，并通过已安装 1.0.109 服务的 `getDeviceState` IPC 读取状态；未修改电源方案或发送硬件命令。

| 字段（设置 GUID） | Windows `powercfg` AC / DC | 服务 IPC AC / DC |
|---|---:|---:|
| 活动方案 | `381b4222-f694-41f0-9685-ff5bb260df2e`（平衡） | 同一 GUID |
| 最高频率 `75b0ae3f-bce0-45a7-8c89-c9611c25e100` | 4700 / 3200 MHz | 4700 / 3200 MHz |
| Boost 模式 `be337238-0d82-4146-a960-4f3749d470c7` | 2 / 2 | 2 / 2 |
| 最低活动核心百分比 `0cc5b647-c1df-4637-891a-dec35c318583` | 100 / 17% | 100 / 17% |

两条读取路径当前一致；这只是**初值与读回一致性**证据。仍须分别通过候选版执行受控变更、独立读回、恢复原值并检查模式/自动策略副作用，才能验收这些控制项。

随后 AC 最高频率的服务写入/独立读回/设置值恢复见 `windows-cpu-frequency-roundtrip.md`；其他字段及候选 UI 仍未完成该链路。
