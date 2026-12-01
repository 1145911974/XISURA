# 独立自动快照剩余缺口

- `AdaptiveAutomationStateStore` 会从独立 JSON 恢复 `Recovery`；`TryBeginRecoveryAsync` 是当前唯一生产 API，但全 `src`/测试无调用者，尚无合法运行 producer 或独立快照恢复器。
- `AdaptiveAutomationWorker.TickAsync` 在 `Enabled` 与手动覆盖检查后可继续写目标，未检查载入的 `Recovery`；自动命令入口也只核覆盖/修订。
- `SetConfigurationAsync(Enable)` 当前可清除永久手动覆盖而保留 `Recovery`，使上述调度分支重新可达。应拒绝启用并保持原文件；`Disable` 仍关闭调度并保留快照，不推导旧整机恢复。
- `NativeModeLightingFollowWorker.TickAsync` 同样在恢复 `Recovery` 后读 native mode；pending 快照应在该读取前暂停。
- `PriorAdaptiveOwner` 测试覆盖的是控制 journal 中 session/field owner 续恢复，不产生或验证 store 的 `Recovery`。
- 新增3项红绿覆盖：真实 `TryBeginRecoveryAsync` 后 Enable 字节不变、Disable 保留记录；自动入口零 provider 调用且文件不变；Lighting Follow pending 时零 native 读取/写入且文件不变。
- 未构建或运行测试；未新增旧自动快照恢复语义。
