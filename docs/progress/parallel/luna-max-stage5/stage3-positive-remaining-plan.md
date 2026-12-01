# Stage 3 正向缺口（只读）
- 基线 [gate audit](../../../verification/2026-10-19-stage3-gate-audit.md:13)：多父、自动归属、未知 OEM/PBO、CPU 批 NativeMode 混合仍无正向证据。
- 多父：恢复要求 `Unresolved` 唯一（`src/Jiaolong.Service/Home/HomeServiceRuntime.ClientSession.CompoundCpu.cs:18`）；先定跨父顺序/所有权契约，当前维持拒绝。
- 单父可复用：`src/Jiaolong.Service/Home/HomeServiceRuntime.ClientSession.Restart.cs:161-175` 绑定 service/session/epoch/identity 与 SID/`adaptive:<SID>`；`tests/Jiaolong.Service.Tests/ClientSessionExitRecoveryTests.PriorResume.cs:48` 已测续跑。
- 自动字段同 `ClientSessionId`/epoch 下可沿单父契约验；`tests/Jiaolong.Service.Tests/ClientSessionExitRecoveryTests.cs:1109` 仅测同会话。最小任务：用该 fixture 走 `RestorePriorClientSessionAsync`，验证匹配 owner 恢复、foreign owner 拒绝。
- 独立自动快照未接生命周期：`src/Jiaolong.Service/Home/AdaptiveAutomationBridge.cs:190,239` 有 expected-state/revision CAS 与手动覆盖门；先定 crash-pending/override 语义。
- NativeMode 批可按严门正向验：`src/Jiaolong.Service/Home/HomeServiceRuntime.ClientSession.CompoundCpu.cs:18-30,61-66` 校验单父/批次/同 owner-session-epoch/已确认目标；最小任务在 `tests/Jiaolong.Service.Tests/ClientSessionExitRecoveryTests.CpuBatchIntermediate.cs` 加有效混合重启恢复及 owner/target 篡改拒绝。
- 已知 PBO 1–10/有效读回有单测（`tests/Jiaolong.Service.Tests/AdaptivePboRecoveryTests.cs:53-87`）；未知 OEM/PBO 扩展字段需精确协议、可信读回及产品范围，不能放宽通用校验。
