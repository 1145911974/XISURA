# Windows已回滚：确认后恢复旧归属

2026-10-17 21:03，阶段3正常返回路径10方法隔离通过；没有实机参数写入、方案切换、候选启动、安装或发布。

## 根因与修改

旧ExecuteTrackedCommandAsync在RolledBack时恢复previousOwnership，但CompleteWindowsWriteAsync仅Mutation.NoMutation回退分方案Writes。实际值已回旧用户值4400，Writes仍记新目标4300，后续退出无法按原归属恢复启动值4700。

CompleteWindowsWriteAsync改为返回最终CommandResult。收到RolledBack后两轮新鲜检查：原Windows文件等于本次准确捕获、当前选中方案等于本次InitialScheme、所有本次提交索引等于各自Before；最后再核对原记录。读取失败、实值不符、记录变化或取消均升级RecoveryRequired／Unknown，保留原父操作和本次归属，不凭回包清理。

确认成功后先将完整Attempt／Prior写入不可覆盖的`confirmed-windows-rollbacks/<OperationId>.json`，再恢复原分方案Writes和原PendingWrite；首次基线继续保留。已有归档必须精确相同，不能覆盖不同证据。ExecuteProviderAsync使用升级后的返回结果，因此未确认的“已回滚”不会触发字段归属退回。原NoMutation逻辑仍兼容。

## 验证范围

3新`Windows_rollback_confirmation_`方法：

- 先操作B3800、A4400，再提交B3700/A4300的批计划；fake执行并准确回滚到旧值。核对分方案LastWritten回3800/4400，随后退出两方案均回准确启动快照。
- 无原归属的首次请求已回滚时，保留可靠捕获，Writes均空；原Attempt先归档，退出通过，两方案完整快照保持。
- fake回RolledBack但B实值3512、读回失败、Windows记录变化三类故障均返回RecoveryRequired，原OperationId与字段OwnerOperationId保留，不写确认归档；外改值不覆盖。

7旧方法：跨方案未决4项、反复访问方案首次基线恢复、未启用方案外改保留、编译预设/NoMutation不接管。全部使用service fake provider；不替代上单元真实三层＋fake native API证据，也不宣称真实IPC/客户端生命周期已通过。

附件目录`C:/Users/Administrator/AppData/Local/Temp/CpuProtocolAudit/`：

| 附件 | 结论 |
|---|---|
| `windows-rollback-ownership-red.log` | 原3方法均失败，含新目标残留和未确认清归属 |
| **`windows-rollback-ownership-final.log`** | 最终3新＋7旧，10/10、退出码0 |
| `windows-rollback-ownership-build.json`、`windows-rollback-ownership-source-state.csv` | 完整命令、3 DLL及834文件独立快照；构建后采指纹，不冒充构建前冻结 |
| `windows-rollback-ownership-boundaries.json` | 21:03十原配置／原GPU日志哈希不变，无真实会话，候选/host为0，109 Stopped/Disabled |

Service已按依赖变化重建，Hardware副本与20:50原生跨方案修复一致。ControlCenter仍未构建/运行。fixture自清GUID目录，新增确认归档也仅在fake根目录；无实机试前值需恢复。保留必要当前输出和小型日志/快照，不重试已拒绝清理。

## 未完成

确认后“归档已落盘／scope已回退／原父操作尚未结清”的中断窗口尚未接消费逻辑；原Attempt/Prior保留为证据，不能声称已透明续接。下一单元先闭合该窗口，再继续NativeMode/OEM混合、复合/多父操作及自动化、旧完成计划/新Active、其他完成空隙、worker与客户端交接。

本次只确认Windows索引和选中方案，不替代带CO/PBO/OEM字段的整条混合RolledBack效果核对；未知恢复仍拒绝。阶段3未完成，全部功能及实机验收门槛不变。
