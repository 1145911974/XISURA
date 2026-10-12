# CPU 实时编辑的接管边界

候选源码：客户端先暂停自适应；计划有效且至少有一项待发送时，在批量命令提交前保存 `PerformanceFollowPreset=false` 并切换界面，再由服务执行命令。预检失败或零命令不再提前改变跟随。`ApplySavedDraftAsync` 的 `bool` 代表完整应用判定：某项已写入、另有字段被跳过时仍可返回 `false`，不能用它推断没有硬件变更。

| 命令结果 | 当前处理 | 必须补的验收 |
|---|---|---|
| 未提交（预检失败、无命令） | 不记录手动接管；提交前的自适应暂停可能已生效 | 候选 UI、偏好文件及服务中的跟随状态；自适应暂停后的恢复语义 |
| `Changed` 或 `Unknown` | 保留手动接管，避免预设覆盖可能生效的设置 | 独立读回、失败恢复、重连后归属 |
| `NoMutation` / 已确认回滚 | 若原先跟随，恢复原跟随偏好和界面，再发布目录；`RecoveryRequired` 不走此路径 | 候选 UI、偏好和服务目录的实际恢复；确认无隐式硬件重放 |

服务 `ExecuteTrackedCommandAsync` 对 `NoMutation` 或 `RolledBack` 恢复原字段归属；客户端实时编辑入口现从批量命令取得 `CommandResult` 分类，不再将完整应用布尔值误作未变更证据。2026-10-13 在本机单并发编译客户端，既有 `ControlPresetStoreTests` 9/9、新增 `PerformanceLiveOwnershipTests` 1/1 通过；测试覆盖了 `NoMutation`、已回滚、`Unknown`、`Changed` 和 `RecoveryRequired` 分类。仍须候选 UI、服务目录与偏好实测，补提交前自适应暂停后失败的恢复语义；没有新的硬件写入。此项尚未通过完整验收。
