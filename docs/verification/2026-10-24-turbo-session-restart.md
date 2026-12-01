# HOME-02：正式Turbo会话跨服务退出恢复

2026-10-24，阶段4/7、目标active。本轮仅增加两个隔离测试及细分进度记录，无产品代码修改、无实机访问。不能据此宣称完整持久恢复或阶段4完成。

## 本轮结论

1. 正式`requireClientSessions:true`服务重启后，旧B的Release在会话准入处即Unauthorized/NoMutation；原客户端Running时不恢复，原记录字节/写数保持。
2. 原客户端Exited后，统一退出恢复原会话baseline，沿原service scope/epoch执行，完成后归属与未决清空。重复恢复零写；新Begin获得独立session/epoch，旧会话归档。
3. 首次恢复风扇明确失败时保留Closing及计划；另一服务只补风扇一次，沿用原计划/原scope，CPU/native不再写，最终Completed、Released/Pending0。

未重建`TurboBranchLease`或`PreviousOwners`。会话退出恢复目标是启动基准，不是撤销B后的先前手动值；旧B独立重建不在本轮证明范围。

## 代码与调用链核对

新文件：`tests/Jiaolong.Service.Tests/ClientSessionExitRecoveryTests.TurboRestart.cs`。真实执行Begin及ApplyTurboBranch Extreme，得到DC4700→3800、Balanced→Turbo、strongCooling false→true，断言B的OwnerOperationId/Origin/session/Confirmed，不手造字段归属。

复杂CPU明细的疑点未形成已证产品缺陷：`Control.cs`的SpecialRestores将Boost/逐核Official送入`RestoreCpuFieldAsync`；正式`WindowsHomeHardwareProvider.CpuRestore.cs`仅精确after==baseline才Applied，否则RecoveryRequired/Unknown。Applied即移除字段归属，不形成该假设中的复杂SubmittedUnverified状态。因此没有放宽`TurboBranches.cs`明细拒绝门；不将这次静态排除视为全部混合CPU恢复通过。

## 验证步骤和证据

根目录：`C:/Users/Administrator/AppData/Local/Temp/XisuraTurboSessionRestart-20261024`。

| 小步骤 / 证据 | 结果与限制 |
|---|---|
| initial | 0/2；缺风扇专用WAL，正确触发NativeFanRecoveryVerificationRequired；不是产品RED |
| fixture-complete | 补齐本测试fake检查点后2/2，未改产品 |
| final-scope | 2/2；原计划检查移到必经FanRecovery，加入scope与planChecks>0、Released/Pending0 |
| final-counted | 最终2/2、失败0、跳过0；补总WriteCount前后相等，防BeforeWrite漏掉专用CPU恢复写路径 |
| 独立审查 | 原计划必达检查与写数漏检均已补，无其他实质问题；仍由root独立核最终结果 |
| 最终输入/输出 | 822输入、342测试产物SHA核对；测试DLL/PDB/deps/runtimeconfig单独保留 |
| GUI复用 | 491生产/根构建输入与895产物SHA保持；沿用上一单元实际离线窗口，不重新启动 |
| host复用 | 232相关生产/根构建输入与77产物SHA保持；客户端/测试变化单列，未称全部输入一致，未启动host |
| 保护和终态 | 17原文件及其备份SHA保持；实机写0、候选进程0、pipe=false |

风扇检查点在真实B写后由fixture补齐，地址仅沿用既有NativeFan假字典，值取fake provider前后状态；没有访问EC。它验证服务恢复路由、归属与重试，不验证真实provider写前WAL时序、映射协议或EC逆操作。fake FanRecovery不增加WriteCount，另断言其确实调用一次；WriteCount用于证明没有额外CPU/native实际写。

## 剩余与下一步

下一仅复核既有复杂CPU/GPU/Fan混合恢复及一般Partial合同，定位可复现缺口后最小补测。最新合法在线联调、HOME逐槽/子档实机及精确恢复、OEM/Fan/GPU/AUTO与最终用户总验收仍待；本轮不重跑前两单元10/10和5/5。

[小任务台账](../progress/STAGE4-SUBTASKS.md)同时列七页面入口与当前H01～H09具体步骤；[70项清单](../progress/CURRENT-ACCEPTANCE.csv)及Gates不缩减。数值测试必须fresh准确前值→最小变化→检测后立即精确恢复→独立确认；恢复值未知不写。AUTO关、禁止项目保持，不安装发布。

此前管理员host启动及指定生成物清理被自动审批拒绝；本轮未重试、未换通道，未收到新拒绝。保留测试/构建产物及失败证据用于本轮溯源和待验候选核验，分类见cleanup-retained.json；不声称已清理。
