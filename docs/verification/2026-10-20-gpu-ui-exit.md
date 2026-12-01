# GPU 实际界面与核心非零偏移退出复位

阶段4；当前候选沿用CPU方式保持修复后的8产物，无GPU源码/服务改动或新构建。不证明负载性能/稳定性，禁止安装发布、MUX/显示切换及其他禁测项。

证据根：`C:/Users/Administrator/AppData/Local/Temp/XisuraGpuUiExit-20261020/`，恢复权威沿用原20261016-memory-roundtrip目录；未换日志/epoch绕过待办。

## 首轮不计通过

- 新鲜完整基线及独立只读NVAPI/原厂签名DLL：核心/显存0、127点全零；范围已读。原GUI会话 `629eec1f-3f60-4728-b56a-4f9e39d37934`。
- 生产UI核心−1MHz已确认归属−1000kHz及126点对应−1000kHz；测试脚本在提交期间筛掉临时禁用的输入框，误报控件不存在。finally复用同筛选，恢复入口中断。这是测试脚本缺陷，恢复迟于预定；不能把此轮称作立即恢复通过。
- 停止后续测点，通过同GUI正式托盘退出恢复：Completed、5步Verified；独立NVAPI与原厂DLL确认核心/显存0、127点全零，CO独立八核−50。host正常停止exit0；完整后验零差异、十配置一致、未决0/字段0。原失败及恢复证据全部保留。
- 原失败文件：`core-exit-failure.txt`、`core-exit-restore-failure.txt`；恢复：`exit-result.json`、`exit-client-session-recovery.json`、`independent-gpu-recovery-result.json`、`after-result-1.json`。另一次序列化观察器错误发生在写入之前，单独保留，不算生产故障。

## 确认轮

`confirmation/`：仅在原会话Completed、原待办为0、完整后验及配置准确恢复后正常重开，同原恢复权威。复用相同8产物，无重建。观察器撞上日志发布时的短暂缺文件；finally在03:15:19报错后、03:15:22自动正常退出并独立确认全零，未留调节值。该轮不计目标验证通过；原会话 `623331b0-8c57-44e7-a123-2bcb67ae748b` Completed、host正常停止、完整后验零差异/十配置一致。原错误及finally证明保留。

脚本已改：等待生产日志确认，不因输入框临时禁用抛错；对IO瞬态仅作700ms封顶重试，永久丢失/坏JSON仍失败。任何写后异常先走正常退出，独立确认原值，保留原待办。

`confirmation-final/` **核心点通过**，会话 `6ca05821-06cb-44a8-8125-08c6d1064908`，GUI34032：

- 新鲜双路读数0；实际核心UI输入−1MHz，独立NVAPI及原厂DLL均确认核心−1000kHz/显存0；VF首点0、其余126点−1000，符合核心偏移的已知联动。
- 观察目标03:22:06.779 UTC+8对应原文件UTC19:22:06.779；立即通过正常托盘完全退出，03:22:09.260独立确认核心/显存0、127点全零及电压delta不变。只证明设定值和恢复，不证明实际负载效果。
- 原会话Completed、5步Verified、未决0/字段0。host正常停止exit0；完整独立后验零差异、十配置原哈希一致；FanEC未知保留。所有候选/控制器已结束。
- `core-exit-result.json`、`core-exit-independent-{before,target,restored}.json`、`core-exit-oem-{before,target,restored}.json`、`core-exit-target-journal.json`及`core-exit-client-session-recovery.json`绑定实际目标/恢复/原权威；`after-result-1.json`、`baseline-before.json`、`baseline-after-1.json`绑定完整前后验；`build.json`为复用同8产物。

UI源未改，原厂DLL独立解析Pstate偏移；直接NVAPI使用当前产品解析实现、独立进程读驱动。不把同实现读数称作独立协议实现。GPU-03增加实际UI/正式退出非零复位证据；GPU-05仅核心联动表恢复，不替代V/F单节点退出复位。GPU-04显存非零/灯光跟随及其他项仍待。首轮两个失败不因确认轮通过而删除或改写。
