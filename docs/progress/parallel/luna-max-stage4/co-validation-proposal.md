# CO 范围校验提案

- 仅将全核/逐核高级 CO 上限从 +30 收紧到 0，保留 -50 下限与派发端拒发保护。
- 提案修改 `PresetValidation.cs`、`PerformanceDraftValidator.cs`；附两项边界测试，调用真实 payload/draft validator。
- 测试覆盖全核与逐核 -50/0 接受、+1/+30 拒绝；不新增框架，不触发硬件。
- 未应用、未运行。请 root 在阶段5审阅后应用并验证。
