# GPU 显存实际UI与正式退出复位

阶段4单点通过；不代表整页、跟随、负载性能/稳定性或最终验收通过。沿用当前8产物，无新构建、服务/驱动改动或安装发布。

- 证据目录 `C:/Users/Administrator/AppData/Local/Temp/XisuraGpuMemoryUiExit-20261020/`；同原20261016-memory-roundtrip恢复权威，旧核心会话Completed后正常新捕获。GUI18700，会话 `c9e2e4c2-6d78-4c65-b2f0-366dd922ffb2`。
- 新鲜NVAPI/原厂签名DLL均读核心/显存0、VF127全零；当前驱动显存范围−1000000..3000000kHz，测试−1MHz在范围内。
- 实际显存UI输入−1MHz；03:26:25.226双路独立确认显存−1000kHz、核心0、127点全零。立即从正常托盘完全退出，03:26:27.638确认显存/核心0、VF全零、电压delta与试前一致。
- 原会话Completed、5步Verified、未决0/字段0；host正常停止exit0。完整只读后验零差异、十配置原哈希一致，CO8核−50、模式/Windows/灯光保持；FanEC未知不计通过。全部候选/控制器结束。
- 复用核心确认轮已修的观察/恢复脚本：提交禁用不当丢失、日志IO瞬态有限重试、finally先正常退出/独立恢复。本点一次通过，无异常或补写清理。

主要附件：`build.json`、`before.json`、`baseline-before.json`、`memory-exit-independent-{before,target,restored}.json`、`memory-exit-oem-{before,target,restored}.json`、`memory-exit-target-journal.json`、`memory-exit-client-session-recovery.json`、`memory-exit-result.json`、`stages-result.json`、`host-exit.json`、`baseline-after-1.json`、`after-result-1.json`。

独立NVAPI为独立进程调用当前产品解析实现，原厂DLL另行解析Pstate偏移；不冒称两个独立协议实现。GPU-04增加实际UI/非零正式退出证据；其他GPU VF/默认按钮、跟随及灯光退出继续逐点，不重复已闭合核心/显存往返。
