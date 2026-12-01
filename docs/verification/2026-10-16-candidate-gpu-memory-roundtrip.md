# 候选GPU显存偏移：1MHz往返及归属恢复

- 用户已授权同类小幅可恢复参数调节由AI执行。本轮MRID6-23/V39/RTX4070、接通电源、GPU55°C、Balanced；跟随/自动调度均关。预检0/0kHz偏移、127点曲线可读、无GPU归属，原厂签名KaronOC.dll独立读0/0。
- 第一次临时host未配置ControlExecutionJournal，生产GPU保护拒绝gpuRecoveryJournalUnavailable、writeAttempted=False；独立最终读回0/0、曲线/配置不变。保留失败证据，不将拒绝算往返通过，也未关闭保护。
- 为验收单独复制临时host源码：显式创建全新C:临时ControlExecutionJournal，同时传给WindowsHomeHardwareProvider及HomeServiceRuntime；不读取ProgramData、不启动性能自动worker/执行重放。既有日志目录存在即拒绝再次启动，防止隐藏遗留恢复证据。源码 `XisuraGpuMemoryRoundtrip-20261016/host`，Release构建0警告0错误；仅替换旧临时host，候选客户端21264保持并自动重连。
- 21:13:04、21:13:10两次SetGpuMemoryOffsetCommand均Applied/Changed：显存0→1000→0kHz；服务状态与原厂只读函数均读到0→1000→0，核心始终0。127点偏移表完全相同；模式、CPU（CO=-50、AC/DC4700等）、灯光原色/亮度3/Logo开保持。两原配置哈希不变。仅三阶段状态/独立读数，无新性能轨迹/负载。
- 中间gpu.memoryOffsetKhz归属Confirmed、原基线0、最后1000；恢复后内存Fields空，隔离磁盘control-execution.json Current.Fields空、Unresolved=[]。新host仅两条显存Applied，未发送其他硬件指令；模式总标记仍submittedUnverified，不借字段证据宣称模式性能已验证。
- 实际证明：候选显存最小非零指令、独立数值读回、相邻配置保持、恢复及本进程/磁盘归属释放。未证明高偏移稳定性、负载性能、界面拖动/预设跟随、安装版跨重启恢复；本轮没有测试这些，也未安装发布。
- 当前host4436：`C:/Users/Administrator/AppData/Local/Temp/XisuraGpuJournalHost-20261016/bin/ManualHost/release_win-x64/ManualHost.exe`；客户端21264仍GpuRangeFinalCandidate。旧48248已受控停止，旧out有stop.txt，不可直接复用。所有跟随/调度仍关，109服务Stopped/Disabled。
- 证据 `C:/Users/Administrator/AppData/Local/Temp/XisuraGpuMemoryRoundtrip-20261016/`：第一轮trial-report为零写拒绝；with-durable-journal/trial-report及before/during/after与对应-oem为通过证据；durable-final-verification/readback为最终状态。活动恢复日志需保留供故障恢复/接续，不删除。完整host构建及隔离源码保留供当前后台、复核及回退；历史构建清理自动审批拒绝未重试绕过。
