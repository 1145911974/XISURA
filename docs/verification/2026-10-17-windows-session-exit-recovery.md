# Windows跨方案会话恢复（07:53）

已接入源码，未部署、未做实机恢复验收。

- `client-windows-<session>.json`按会话/方案/六个AC/DC索引保存首次基线、最近目标、恢复状态。启动方案用冻结启动值，其他方案按GUID首次写前读取；保留重复访问多个方案的历史。文件校验设备键、SID、service/epoch及取值。
- 统一provider dispatch前持久化记录和主journal关联，覆盖手动、编译预设、批计划；记录失败零硬件调用。编译子命令绑定父admission operation，避免遗留未完成子操作。已证明NoMutation不取得新索引归属。
- End恢复活动方案归属后，逐方案调用单索引CAS，非活动方案不激活，兄弟索引不覆盖。当前值已达基线则幂等；外部改值/不可读保留并返回RecoveryRequired，独立字段继续恢复。全部核对通过才清主journal归属并完成会话；归档/新Begin要求对应恢复证明完整。
- 源码核实原生SetPerformanceMode仅MI/EC，不写Windows方案/索引；恢复原生模式后不再重设Windows期望值，避免把外改归为模式副作用。批CPU命令的显式Windows写仍按各计划记录。

验证：新增前三方法先红；编译预设用例又复现父/子operation关联缺口，修复后最终10/10。4个新方法覆盖两方案反复访问、批计划六索引原值、外部非活动索引保护/独立恢复/重试、持久化失败零写、SID证据篡改/缺失零写、完成证明缺失拒绝新Begin、预设实际入口及NoMutation；6个既有回归覆盖整体恢复、外改、失败重试、身份/epoch、新会话及进程退出保护。均模拟provider，无实机PowerCfg或性能写入。服务/Contracts编译及diffcheck通过。

证据：`C:\Users\Administrator\AppData\Local\Temp\CpuProtocolAudit\windows-session-{red,green,final}.log`、`windows-session-boundaries.json`。测试自建GUID目录和空测试根已清；C:现有构建与日志保留供后续集成/故障核对，历史清理拒绝不重试。

现场只核文件/进程：候选/host为0，109 Stopped/Disabled，10原配置哈希一致；旧GPU journal未改变，fields/unresolved均0，真实会话和本机−30配置未创建。最新硬件参数仍07:26只读证据，本轮未刷新或修改实机参数。

仍待：特殊字段/QS、原GPU/模式中断、并发/风扇租约、服务重启旧会话/客户端重连、完整候选正常/异常退出实机验收。Windows跨进程CAS只能调用前后核对；同批多次写同索引若中断于中间值，无法确认归属时保留恢复记录，不猜测覆盖。全部功能目标继续，不安装发布。
