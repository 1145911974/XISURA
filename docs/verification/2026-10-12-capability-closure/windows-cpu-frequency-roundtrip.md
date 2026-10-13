# AC CPU 最高频率受控往返（部分验收）

2026-10-12 23:11 北京时间，已安装 **1.0.109.0** 服务仍在运行；自适应关闭，客户端未运行，AC 供电，CPU 温度低于 75°C。运行 `tools/Test-WindowsCpuFrequencyRoundTrip.ps1 -Trial`，仅通过服务现有 `SetCpuTuningCommand` 调节已知 Windows 电源字段；没有调用 OEM/SMU 写入、游戏或睡眠。脚本先只读核对 MRID6-23/V39、服务与 `powercfg /qh` 的原值一致。

| 检查 | 原值 | 短暂设置 | 恢复后 |
|---|---:|---:|---:|
| AC 最高频率，`powercfg /qh` 独立读回 | 4700 MHz | 4600 MHz | 4700 MHz |
| DC 最高频率 | 3200 MHz | 3200 MHz | 3200 MHz |
| Boost 模式 AC/DC | 2/2 | 2/2 | 2/2 |
| 最低活动核心比例 AC/DC | 100/17% | 100/17% | 100/17% |
| 活动方案 | 平衡 GUID `381b4222-f694-41f0-9685-ff5bb260df2e` | 相同 | 相同 |

服务命令日志 `C:\ProgramData\JiaolongControlCenter\Diagnostics\Logs\command-journal.ndjson` 中，应用操作 `49f0e7d4-fd6d-4c7f-a77d-deb810925045` 与恢复操作 `1f3b219d-9e76-47a5-92d9-5c49e36ea3b7` 均为 `command.applied`、无错误；这仅是服务回执，实际 AC 值由脚本另用 Windows `powercfg` 核对。脚本退出码 0；安装版偏好文件 SHA-256 仍为 `32508DE8584E3E94428CEEEE5FBEEEBA872FB795A5C5EE03250FE48AA7027A06`。首次试行因请求信封与命令 `operationId` 不一致，在写入前被 `unauthorizedClient` 拒绝，独立读回仍为原值；脚本已改为使用同一 ID 后才完成上述往返。

**剩余边界：**这证明 Windows 频率设置可经服务改值、独立读回并恢复设置值；没有在受控负载下证明实际 CPU 频率/性能变化，也没有验证候选版 UI。服务当前执行状态记录 AC/DC 字段为 `manualLive`，基线与最后写入均为原值；首次写入前未捕获归属快照，故不能证明服务内部归属也已恢复。后续验收须先记录归属，再通过正常客户端操作验证跟随/手动接管与恢复，不能把本次记为完整功能通过。

脚本随后增加了前后 AC/DC 执行状态对照；此修改尚未进行写入复测。只读预检读到 CPU 89°C、101°C，均在写入前拒绝；同时只读进程采样显示 `007FirstLight.exe` 在运行且占用较多 CPU。未操作该游戏进程，待机器空闲且满足温度门槛后再做后续验收。

源码核对：服务 `ExecuteTrackedCommandAsync` 将直接命令的目标字段登记为 `manualLive`；正常 CPU 实时编辑另经客户端 `RecordManualLive` 关闭预设跟随，再发布手动控制。本脚本直接调用 IPC，未走客户端偏好流程；当前“执行状态 `manualLive`、偏好仍跟随”的组合是脚本造成的测试状态，不能据此推断正常界面逻辑正确或错误。脚本已增加归属预检，现有 AC/DC 字段有归属时拒绝再次写入；当前只读预检同时因已有归属和 101°C 拒绝。下一步需在正常客户端中核对跟随恢复、服务归属与实际设置，恢复完成前不重复此脚本写入。

2026-10-13 只读恢复核对：服务执行日志当前仅两项归属 `performance.acMaxFrequencyMhz`、`performance.dcMaxFrequencyMhz`，均为 `manualLive`、基线=最后写入=4700/3200MHz；Windows 实值仍一致。当前逻辑模式 `gaming`、原生模式 `balanced`，但原生模式确认状态为 `submittedUnverified`；客户端偏好保持性能页跟随和 Gaming 2 槽位。已保存 Gaming 2 性能预设把两项频率设为 `Official`，但同时把 Boost 设为 `true`、CO 设为 `-30`；服务 `ApplyControlRequest` 还可能重新应用原生模式。故直接应用该预设不是已证实的纯归属清理，不能仅凭当前数值相同就执行。服务有内部按字段 `Official` 恢复路径，但没有核实可独立、安全调用的现成客户端命令；保持当前值和归属，直到能验证精确前置条件、无关字段不写入、失败恢复和独立读回。

补充排查（2026-10-13）：此前往返后到 19:02 首次发现 AC 上限 `3200 MHz` 之间，保留的服务命令日志只记录 4 项 GPU 核心偏移命令，无 CPU 命令；Windows System Event 12 记录 AMD `atieclxx.exe` 和第三方控制中心在 11:00、11:09、11:12、18:31 将 Balanced 计划重新设为同一 GUID。这些事件只证明方案重新激活，**不能证明谁把上限改为 3200**。18:31 开机后的只读状态：当前 AC/DC 上限 `3200/3200 MHz`，服务频率手动归属均为空；未改回旧值。原始时间窗、日志哈希、事件和当前读数见 [windows-cpu-frequency-drift.json](windows-cpu-frequency-drift.json)，SHA-256 `3315EC9BF0CD0966B15DCC0A541F950931F935605F333EBCC08230756A1B03E3`。候选服务已补上频率值确认回到同一电源计划内原基线时立即清除手动归属的逻辑；仍须安装实机复验。

候选服务补充：当同一客户端持有且已确认的 Windows AC/DC 频率归属仍与当前硬件值匹配、恢复基线也等于当前值时，`Official` 现在仅清除归属并计为确认，不再重复写入 Windows 频率。服务测试先复现重复批量写入 1 次，修改后为 0；不同基线真实恢复路径、重启后丢失归属路径的既有测试也通过。此行为尚未安装到本机服务，不能用于清理当前 1.0.109 的归属；仍需候选实机验证整次申请是否会触发原生模式或其他字段写入。

持久化复核：同一隔离服务测试先从新建的磁盘日志读取到 AC 字段归属，完成同值 `Official` 后再由新日志实例读取，AC/DC 归属均已消失；单次测试通过。服务 `ResolveNoMutationAsync` 会把当前执行状态写入日志。此证据只覆盖隔离服务与同值归属，未覆盖本机已安装服务、实窗跟随或重启后整机硬件状态。

严格复核：测试现先确认当前 `balanced` 原生模式可复用，再发同值 `Official`；结果明确为 `HardwareMutation.NoMutation`，整个申请期间模拟硬件写入计数不增加，重新读取磁盘日志仍无 AC/DC 归属。先前测试可能顺带提交原生模式，不能单独证明此无写入分支；本次通过后才覆盖 `ResolveNoMutationAsync` 持久化路径。
