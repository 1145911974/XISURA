# 直接V/F曲线命令：1MHz往返与持久归属恢复

- 2026-10-16 21:21，MRID6-23/V39/RTX4070，已有小幅可恢复参数调节授权。预检接通电源/GPU57°C、Balanced、核心/显存0/0、127点表有效、无GPU归属，所有follow/adaptive关。使用既有隔离持久恢复journal；不重启客户端/后台。
- 两次直接SetGpuVfCurveCommand携带完整原表作ExpectedOffsets：节点0保持0、节点1..126偏移各+1000kHz，然后完整恢复原表。两次Applied/Changed，无错误。与前轮P0核心命令带动曲线分别验证，未把两入口混为一项。
- 候选状态与后台进程之外新建的NvapiVfInterop直接ReadDeltas三阶段表哈希一致：原/恢复8D01F6D05CFF5B89868521B6C4CB00FC7A47F4FB804E556E296F7BFC63975027，中间2CC8167FB83DEA540CE2E96818746266103657F4060AD9311FD5FC4928ACAA9E。直接读取实例hardwareAccessAllowed=false、hardwareReadAllowed=true；它共享产品解析实现，证明不依赖IPC缓存，不冒充另一供应商的曲线实现。签名原厂DLL另确认核心/显存全程0/0，其导出不提供VF表，未夸称能独立读曲线。
- 中间gpu.vfOffsetsKhz=Confirmed、baseline原表/lastWritten目标表；恢复后内存Fields及磁盘Current.Fields空、Unresolved=[]。CPU（CO=-50、频率上限4700/4700等）、模式、灯光及两原配置哈希保持。当前host累计六条Applied：两显存、两核心、两VF，无其他硬件命令；109Stopped/Disabled，不安装发布。
- 证据 `C:/Users/Administrator/AppData/Local/Temp/XisuraGpuVfCandidateRoundtrip-20261016/`：preflight-report/trial-report、三阶段状态及-oem（附directOffsets与写权限false）、independent-stage-hashes、final-readback/verification、before-hashes、Test-Vf-Roundtrip.ps1。初版helper未插入直接读取代码，预检比较失败、尚未写入；修正临时脚本后只读预检通过，失败记录first-helper-preflight保留。
- 本轮无游戏/跑分/性能轨迹/睡眠/显示切换、无负载稳定性验证；不证明实窗节点编辑/保存使用/跟随或安装服务跨重启恢复。host4436/客户端21264及隔离恢复日志路径沿用[显存报告](2026-10-16-candidate-gpu-memory-roundtrip.md)。运行候选/日志/证据保留；不新增项目构建、未重试历史被拒清理。
