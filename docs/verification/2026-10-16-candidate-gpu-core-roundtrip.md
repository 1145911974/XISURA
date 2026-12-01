# 候选GPU核心偏移：1MHz往返与整表/归属恢复

- 2026-10-16 21:17，MRID6-23/V39/RTX4070，用户已授权同类小幅可恢复调节由AI执行。预检接电、GPU56°C、Balanced、GPU核心/显存0/0、127点表可读，所有follow/adaptive关闭，无已有GPU归属；签名原厂KaronOC.dll独立读0/0。
- 当前临时host4436使用全新隔离GPU恢复journal，原客户端21264保持；运行路径沿用上一份[显存报告](2026-10-16-candidate-gpu-memory-roundtrip.md)。两次SetGpuCoreOffsetCommand携带读回的ExpectedVfOffsetsKhz并核对原偏移：0→1000→0kHz；两次Applied/Changed，无错误。
- 原厂只读函数与候选状态均0→1000→0，显存全程0。V/F节点0始终0；其余126点中间各比原偏移+1000kHz，恢复后127点逐点完全相同。恢复前后表SHA256均8D01F6D05CFF5B89868521B6C4CB00FC7A47F4FB804E556E296F7BFC63975027，中间2CC8167FB83DEA540CE2E96818746266103657F4060AD9311FD5FC4928ACAA9E。
- 中间gpu.coreOffsetKhz=Confirmed、baseline0、lastWritten1000；恢复后内存Fields与磁盘Current.Fields空、Unresolved=[]。21:17:57再取新鲜状态0/0、CO=-50；模式/CPU/灯光及两原配置哈希均保持。当前host累计四条Applied，仅上一轮两次显存和本轮两次核心，无其他硬件命令。109Stopped/Disabled。
- 本轮仅配置往返、独立原厂读数、曲线随P0平移及恢复/归属证明；未测负载性能或长期稳定性，未验直接SetGpuVfCurveCommand、实窗编辑/预设跟随、正式安装服务跨重启，不安装发布。
- 证据 `C:/Users/Administrator/AppData/Local/Temp/XisuraGpuCoreCandidateRoundtrip-20261016/`：Test-Core-Roundtrip.ps1（按已验显存工具改为核心命令及逐点平移断言，具有finally按精确当前状态恢复）、preflight-report、trial-report、before/during/after及对应-oem、node-checks、final-readback/verification、before-hashes。全部保留为验收/恢复证据；未生成项目构建输出，历史被自动审批拒绝的清理未重试。
