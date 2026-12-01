# GPU 均衡恢复：命令顺序验证

范围：已批准的手动均衡基准恢复。全部模拟，未连接实机服务、写硬件、启动应用或安装发布。

- 原因：核心 P0 偏移会按差值移动 V/F 曲线；一次编译的后续 VF 命令仍校验旧曲线，导致组合应用部分失败。
- 修复：核心命令绑定原曲线；VF 命令预期原曲线加本次核心差值，首节点保持 0。显存事务保持曲线。
- 安全：完整读回缺失或中间曲线越界，在模式写入前拒绝。第三方并发改动仍拒绝后续 VF 写入，保留 Partial 状态，不能宣称全部恢复。
- 红绿证据：最初两项新用例失败；修复后五项通过，包括核心上调/下调、核心+显存+曲线组合恢复、并发改动保留、越界零写入、独立恢复释放所有权、不可读绝对锁频跳过。
- 命令：`dotnet test tests/Jiaolong.Service.Tests/Jiaolong.Service.Tests.csproj -p:UseSharedCompilation=false --filter 'FullyQualifiedName~Gpu_preset_restores_core_memory_and_curve_after_the_core_shifts_the_table|FullyQualifiedName~Gpu_plan_preserves_the_original_curve_guard_and_rejects_unrestorable_intermediate_offsets|FullyQualifiedName~Gpu_restore_rejects_external_curve_changes_and_preflights_before_mode_writes|FullyQualifiedName~Direct_gpu_tuning_return_to_owned_baseline_releases_manual_ownership|FullyQualifiedName~Unreadable_gpu_clock_limit_is_skipped_for_follow_and_explicit_preset'`。
- 服务 Release 编译通过，0 警告、0 错误；无新的安装包。

未完成：本机实际恢复验收、整页失败原子恢复、未知 GPU 绝对锁频/功率/电压协议。当前软件修复不证明游戏掉帧原因或性能改善。
