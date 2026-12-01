# AtomicJsonStore publication guard 影响核对

- ClientControlSessionStore 的 Read/Write 会触发 guard；生命周期入口已有 IOException 处理：启动捕获并阻止建会话（HomeServiceRuntime.ClientSession.cs:39–46, 172–173），End 捕获并返回 RollbackFailed（HomeServiceRuntime.ClientSession.Exit.cs:164–168）。
- 普通 End 只有在退出计划及最终 Completed session 写入成功后才返回 SessionCaptured（HomeServiceRuntime.ClientSession.Exit.cs:391–398）；写入拒绝不会误报完成，硬件已恢复时可能保守报恢复失败/Unknown。
- Restart 的真实合法边界：Restart.cs:135–141 先核验已归档 A，再于 :139 删除当前 A，随后进入 RunPriorSessionExitAsync；若 A.1.bak 留存，新 guard 会拒绝合法 A→B。Restart.cs:147–149 将其转为 Retain("OriginalRecordsInvalid")，是误拒绝而非误完成。保留 A 直到 gate 内 B 的 File.Replace。
- PriorRestore 的 recovery-plan 写入在 HomeServiceRuntime.ClientSession.PriorRestore.cs:109–123 捕获 IOException 并返回 RollbackFailed，Mutation 为 Unknown/NoMutation；不会报告完成。
- ControlExecutionJournal.SaveAsync 在成功持久化后才更新内存快照（ControlExecutionJournal.cs:83–85）；写异常由 CommandOrchestrator.cs:154–159 转成 Recovery，不会变 Applied。
- 构造时例外无局部 catch：Program.cs:43 的 DI factory 会使服务依赖解析失败，表现为启动拒绝/不可用，不是成功命令。
- 结论：现有 End/Restart/PriorRestore 路径均 fail-closed；需先移除 Restart 的合法先删 current，再启用 guard。
