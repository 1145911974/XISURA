# 部分本机基准实施计划

依据：[已批准方案A](../../progress/designs/2026-10-24-partial-scheduling-baseline-proposal.md)。2026-10-24用户明确选择A；仅该规则替代原完整基本CPU门。阶段4继续，硬件/退出恢复/最终验收边界不变。不提交、不发布。

当前结果：步骤1–5软件链及步骤6离线窗口/登记完成；最终10/10、Home已接allowPartial:true。合法后台联调、实机捕获/槽位效果/恢复仍待。[报告](../../verification/2026-10-24-partial-scheduling-baseline.md)。

原定执行顺序（保留设计依据）：

1. **存储兼容（主对话）**：DeviceSchedulingBaselineStore分开schema1严格与schema2部分捕获，保留原件/身份/原子写/首次值。新增来源字段，最少Windows完整及真实native门；已知无效OEM不能当未知通过。初期用明确调用参数隔离Home；最终链通过后已开放allowPartial:true。最多3新测试方法；先RED后GREEN。
2. **投影（Sol独立，主对话复核）**：来源与SettingRequests分离，draft保留已知但不可写和未知的差异。复用参数行nullable显示，不全仓nullable重构。限定ViewModels/PerformanceViewModel.cs、新Services/PerformancePresetProjection.cs及独立测试文件；不得碰store/默认预设/GUI工作区。最多2新方法。
3. **默认与合同（主对话）**：DefaultPerformancePresets按来源生成均衡payload及Keep/Set，GPU/Fan缺项保留Keep；需要新preset语义时使用版本边界并保留1/2旧校验严格性。SavedPerformancePreset传递来源，工厂版本失效处理保留用户修改。
4. **保存与编辑（主对话，必要时独立代理窄改）**：ApplyDraft/推荐/摘要未知显示；TryCreateDraft、显式编辑（含等于占位值）、dirty、manual/autosave/failedSaves/Flush/MergeDraft完整保存来源及意图。不得数值diff误推未知为Set。剩余测试预算最多5方法，全单元不超过10。
5. **最终接入**：仅上述链及隔离检查通过才让Home捕获/使用schema2。应用/恢复逐字段门不删；原ClientSession恢复baseline/journal不改。未完成中间单元不得称功能可用。
6. **验证与记录**：输入改变才构建；当前管理员host启动/指定生成物清理被自动审批拒绝，不换通道重试。对同一最新GUI做实际窗口检查；合法后台联调/实机准入缺口保留。每个数值测试立即精确恢复及独立确认。更新70ID、当前四文件和证据索引；保持唯一阶段4。

已完成异常修复的2个DataRow不重跑成旧矩阵；正式支持schema2时把“未知版本”夹具改为真正未知版本，保留错误拒绝覆盖。
