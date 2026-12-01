# CPU PBO Scalar 当前范围审查

## 已证范围
- 2026-10-19 提权只读鲜读 PBO=1；报告将普通 token 缺读归因为权限，未写硬件。10-12 readFailed 不代表当前未知。
- 协议审计记录 PBO 范围 1..10、Get 0x6D / Set 0x5B；旧 ledger 已记实体 1→2→1，协议往返已覆盖，不重复同范围协议测试。
- 10-17 PBO 启动恢复为模拟 provider；不算实体 UI/退出证据。

## UI 与会话归属
- V2 控件从硬件状态设置 PBO 当前值/可用性；编辑行进入 liveEditedRows，ReadLiveDraft 输出 PboScalar。
- PerformanceWorkspaceV2.OnAdvancedChanged 将 advancedCpuTuning 纳入 live edit；延迟提交进入 ApplyLiveEditAsync → ApplySavedDraftAsync。
- HomeServiceRuntime 的 CpuFields/IntendedValues 含 pboScalar；跟踪命令记录通用基线、目标值及 owner。旧 PerformanceWorkspace 的 PreviewOnly 门禁不等于 V2 路径缺陷。
- 通用 owner 源码不等于实体退出恢复证明；未找到 PBO 来源于真实 UI、退出 journal 和恢复后独立鲜读的闭环证据。

## 结论 / 最小下一步
- 确证缺陷：未发现 V2 UI→命令/通用 owner 的确定源码错误。待证：真实 V2 路由是否发出 PBO 命令、owner 是否收录 pboScalar、正式退出是否准确恢复该次新鲜捕获原值（不能预设仍为 1）。
- 02-cpu.md 的“本轮实体往返及稳定性待”与旧 1→2→1 冲突；稳定性属禁测，应拆分历史协议证据与当前 UI/退出待证。
- 本轮提权后台/实窗命令被自动审批 blocked by policy，未执行；不重发旧命令。阻断变化且有有效授权后，如补 UI+退出单点，须以当次鲜读值为基线并验证正式退出后准确恢复；不重做旧协议往返。