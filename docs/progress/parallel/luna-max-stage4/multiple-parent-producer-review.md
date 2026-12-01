# 多父恢复 producer 审计

结论：当前真实 producer 不会在首个未决 mode/CPU 操作后再合法产生第二个未决 parent；待补场景是同一会话多次成功操作后，最后一次 CPU batch 部分未决。

`ApplyControlRequestCommand` 属 managed command（`ControlExecutionCoordinator.cs:161-165`）。公共入口先宽松检查（`HomeServiceRuntime.cs:249`），执行前又以 `blockAnyPending: true` 重查（`:264`）；`HomeServiceRuntime.LunaPendingAdmission.cs:22-23` 对已有任意 unresolved 返回 `persistedRecoveryRequired`。拒绝结果在同文件 `:41-46` 是 `RecoveryRequired`、`NoMutation`、`writeAttempted=False`。

`ControlExecutionJournal.cs:62-80` 仅为 pending/unknown 写入 unresolved；成功操作移除本 operation 的 unresolved。故连续成功请求不形成多个 unresolved parent。恢复端 `HomeServiceRuntime.ClientSession.CompoundCpu.cs:18-28,48-56` 要求恰好一个 unresolved；若人为/旧日志出现多个，`Restart.cs:131,144-145` 不识别并保留为 `UnresolvedOperationVerificationRequired`。当前树未发现合法生成这种多父状态的 producer。

现有 `PriorKnownModeBatch.cs:50-54` 与 `CompoundCpu.cs` 都只真实产生一个未决操作，随后通过 Exited probe 恢复；没有同会话多次成功后再产生末次未决的覆盖。

最小真实调用序列：同一 `Fixture.Begin` handle 发布三个有效 Performance preset；依次用独立 operation ID 执行 slot 1 / Balanced 成功、slot 2 / Quiet 成功；设 `InterruptCpuBatchAfterPlans = 1`，slot 3 / Balanced 真实 `ApplyControlRequestCommand` 部分未决；再提交新 ID 请求，断言拒绝 `NoMutation`、写计数与 journal 不变；最后以 `RestartForPartialCpuEnd` 和 Exited probe 恢复。

测试需保留证据：末次 parent 的 `OperationId`/`CommandKind`/`OwnerSid`/`Identity`；`pending.State.HardwareEpoch == handle.HardwareEpoch`；`NativeModeAttempt` 的 `StepId`、service session、epoch、owner、client session、identity、before/target/observed（`ControlExecutionJournal.NativeMode.cs:44-57,74-80`）；Current 的确认 mode/session owner，以及 `CpuWriteBatch.OperationId` 与 target plans。不要直接编辑 journal 制造多 parent。
