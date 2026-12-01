# 真实闲置AC单点重试（2026-10-26）

阶段4仍 **1/6**，03完成，其余部分完成。真实AC闲置/低负载回Office:1已观察：先出现gaming:2配置重编译，再经实际等待出现office:1且独立读回Quiet；不把重编译计为闲置事件。

| 轮次 | Accepted | Restored | 原结果 |
|---|---|---|---|
| run1 | False | True | System.Management.Automation.RuntimeException: One visible enabled scroll owner required |
| run2 | False | True | System.Management.Automation.RuntimeException: Fresh low-temperature/load AUTO enable gate not met |
| run3 | True | True | 无 |

- run1：真实idle满300秒，监护切页时未等待控件显现，在编辑/保存/启用前拒绝；正常退出与准确原值恢复。未改产品。
- run2：修正监护等待后，实际GUI保存Office:1及IdleReturnEnabled=true；其余映射、300秒时长不变。启用前真实GPU负载33%超过既有20%预检门，未开启AUTO；准确恢复13组与五份配置原字节。
- run3：仅将监护预热改为最多10秒等两个连续真实低温/低负载AC样本，阈值不变，仅保存最终门控样本，不生成性能轨迹。启用前硬断言AC及原300秒；Office事件再次要求真实低负载。结果按上表保留。
- 各轮仍用原JournalRoot、同一冻结Service/GUI。四Follow=false；没有游戏、造负载、显示切换、睡眠或重启。未改产品源码、未构建、未安装发布。
- 每点立即关闭AUTO（若已开启）、真实TrayExit，再独立确认13组控制值与17文件/快照SHA。run1未编辑配置，原字节保持；run2/3按已冻结五配置exclusive CAS恢复准确原字节。FullGpuSnapshotEqual=false，不称完整GPU快照相等。
- 本轮恢复权威：`C:\Users\Administrator\AppData\Local\Temp\XisuraAutoIdleRetry-20261026\candidate-admission\auto-toggle\run3\completed-boundary.json`；session `e183a3bc-4967-4e8d-aa7c-c99492f81eb0`，HostExit `0`。原失败不改成成功。

触发证据：`{"Execution":{"generation":2,"hardwareEpoch":639285846976834824,"configurationRevision":1,"logicalMode":"office","nativeMode":"quiet","pages":[],"fields":{"performance.pptWatts":{"ownerOperationId":"d8e61b8b-1cd2-4cda-8da7-96e360c23c74","origin":"manualLive","baseline":{"intent":"set","value":120},"lastWritten":{"intent":"set","value":55},"writeState":"confirmed","clientSessionId":"e183a3bc-4967-4e8d-aa7c-c99492f81eb0","writeBefore":{"intent":"set","value":120}},"performance.tdcCurrentMilliamps":{"ownerOperationId":"d8e61b8b-1cd2-4cda-8da7-96e360c23c74","origin":"manualLive","baseline":{"intent":"set","value":108000},"lastWritten":{"intent":"set","value":80000},"writeState":"confirmed","clientSessionId":"e183a3bc-4967-4e8d-aa7c-c99492f81eb0","writeBefore":{"intent":"set","value":108000}},"performance.edcCurrentMilliamps":{"ownerOperationId":"d8e61b8b-1cd2-4cda-8da7-96e360c23c74","origin":"manualLive","baseline":{"intent":"set","value":160001},"lastWritten":{"intent":"set","value":120000},"writeState":"confirmed","clientSessionId":"e183a3bc-4967-4e8d-aa7c-c99492f81eb0","writeBefore":{"intent":"set","value":160001}}},"nativeModeApplyState":"submittedUnverified","nativeModeOwnerClientSessionId":"e183a3bc-4967-4e8d-aa7c-c99492f81eb0"},"RealIdleSeconds":716,"ElapsedMs":27821.5169,"Status":{"enabled":true,"running":true,"reason":"已提交办公预设 1；模式与字段是否确认以独立读回证据为准。","lastEvaluationUtc":"2026-10-26T12:12:25.668498+08:00","lastApplyUtc":"2026-10-26T12:12:26.3418471+08:00","ownerConfigurationIdentity":"1A8E7A1466BCBA7A","candidateTarget":{"mode":"office","slot":1},"revision":58,"submittedTarget":{"mode":"office","slot":1},"targetApplyState":"submittedUnverified"},"SyntheticContext":false,"AllFollowFalse":true,"RequestedMode":"quiet","GameRecompileSeen":true,"IndependentMode":"quiet"}`。

## 下一动作

真实idle单点不重复；下一先关闭状态应用规则编辑/保存/恢复，再按自然出现、低风险且可准确恢复的真实前台应用上下文验证。 AC负载/温控、DC电池、全部Follow、Fan/OEM、Turbo子档及实物/用户总验收仍待。不造负载或绕过禁测项目。

与前轮五映射入口：[逐点报告](2026-10-26-auto-disabled-mappings.md)。必要证据保留以支持审计、恢复和后续准入；不重试被策略拒绝的清理。

附件：E-11600–E-11854，共255项，不作功能完成率。

最终root复核：1323构建输入、967既有输出、本轮531+255附件SHA全部零差异；CURRENT-ACCEPTANCE保留70行/70唯一ID。没有新构建或产品源码变更。
