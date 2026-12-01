# 阶段5：自动化意图校验事务

关联AUTO-01/05..09。Karpathy最小改动；不连接硬件、不启动自动化worker。新用户授权已登记，实机未知项仍不判通过。

## 变更

- `AdaptiveAutomationStateStore.SetConfigurationAsync`先在锁内核对修订号、按Enable/Disable/Update确定有效Enabled，再校验候选并替换内存/落盘；校验失败不修改配置、owner、修订或手动接管标志。null仍拒绝。
- 原逻辑先校验payload.Enabled，再覆盖为意图对应值：禁用payload可绕过启用时的电池Turbo限制；启用payload也可能错误阻止合法停用。现按将实际持久化的状态校验，不禁止停用策略的离线编辑。
- 旧`ExecuteAsync`入口传递意图及ExpectedRevision，与协调入口一致；版本冲突返回Rejected/IdempotencyConflict/NoMutation。原协调入口及硬件gate未改，不放松会话归属或恢复门槛。
- 既有handoff测试的重新启用命令改用明确Enable及新鲜修订号，断言Applied；不以忽略修订通过旧测试。

## 证据

目录：`C:/Users/Administrator/AppData/Local/Temp/CpuProtocolAudit/`。

| 附件 | 结果 |
|---|---|
| stage5-automation-intent-red.log | 新6方法：2通过、4失败，实际复现启用/更新绕过、停用误拒、命令入口Applied |
| stage5-automation-intent-final.log/run.json | 修复后新6全过；原handoff1因测试命令默认修订0失败，保留失败，不称通过 |
| stage5-automation-intent-final-v2.log/run-v2.json | 最终同输入7/7通过，指纹稳定：电池双目标、有效Update/Disable、合法意图与过期修订、发布故障精确回滚、两命令入口及旧handoff |
| stage5-automation-intent-inputs-v2.csv、build.json | 当前Service/Tests必要重建，客户端及其他依赖复用，共8产物；测试3源码前后哈希一致 |
| stage5-automation-intent-before.json、boundaries.json | 十用户配置＋原控制日志＋真实自动化配置共12文件哈希不变；fixture残留0 |
| stage5-automation-intent-preflight.json/log | 当前8产物只读预检通过，旧109服务停用且禁用，无相关候选进程；不授予硬件写入 |

新测试直接调用真实配置事务和AtomicJsonStore，唯一存储位于独立C盘临时目录。沿用已有测试seam绑定存储，不接触ProgramData；故障钩子模拟文件发布失败、证明原current及状态保留。两条命令入口以DispatchProxy拒绝任何硬件调用。检查后逐文件删除fixture，仅保留必要日志、产物和证据。

此结果证明软件事务，不代表真实自动触发、灯光/风扇/GPU效果或退出恢复已验收。无本轮GUI修改，复用上一候选实际离线窗口证据。

## 新授权后的只读实机基线

用户明确关闭第三方控制台并将可完成验收交AI。使用固定哈希的既有one-shot只读采集器，未创建控制会话/IPC/新恢复日志。证据根：`C:/Users/Administrator/AppData/Local/Temp/XisuraStage4-20261019-1902/`；`Capture-Elevated-ReadOnly-AfterConsoleClosed.ps1`、`after-console-closed-process.json`、`baseline-elevated-after-console-closed.json`、`elevated-after-console-closed-result.json`及`elevated-capture-after-console-closed.log`。helper管理员执行退出0、原配置/日志未变；没有据旧进程ID重启任务。

23:54新状态：设备键仍46D5E620BA1DC0E490276400611EF4C302DAEE5609D132AAE74CCA8878DEAEB8；Turbo/强冷true、8核CO−50、AC/DC4700/Boost2/2/parking100/17、PBO1。高级读回STAPM/Slow73.8、Fast/PPT108、温度99；基础SPL未知，不能用observed73.8替代可恢复原设置。GPU核心/显存及127VF偏移全0；风扇EC仍null。灯光Fixed #FFA500/亮度3/速度1/Logo开。与20:31不同的是新的试前状态，不回写旧颜色/模式；本机−30覆盖仍未激活。

待SET-04失败反馈及CPU剩余范围差异闭合后再集中生命周期；任何实际数值点仍先核对准确可恢复前值。风扇未知/实物效果/禁止负载等保留最终用户验收或明确待验，绝不由此宣称全软件完成。
