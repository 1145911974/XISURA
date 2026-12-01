# AUTO 前台退出计时测试交付

- 新增 `tests/Jiaolong.Service.Tests/AdaptiveForegroundExitGraceTests.cs`，2 个确定性 fake-time / foreground 测试；未改现有测试或生产代码。
- 已核对当前 API：`AdaptiveFilteredSession.Evaluate(policy, input, sampleAt, monotonicSeconds)`；`AdaptiveApplicationRule.ForegroundOnly` 与 `AdaptiveTrialInput.Foreground` 实际参与匹配，`ruleAbsent` grace 为 3 秒（`AdaptiveFilteredSession.cs:43,149-167`）。没有为测试新增生产抽象。
- 覆盖未满 grace 保持规则目标、超时单次回退、前台重现取消旧计时并要求新一轮完整 grace。
- 完全退出/冻结后不触发已有覆盖：`tests/Jiaolong.Service.Tests/ClientSessionExitRecoveryTests.cs:343` `Automation_worker_does_not_probe_hardware_after_session_freeze`；本提案不复制。
- 未运行测试或构建；硬件及公共进度未触碰。JCode索引未含当前未提交变更，API以当前源码直接核验。
