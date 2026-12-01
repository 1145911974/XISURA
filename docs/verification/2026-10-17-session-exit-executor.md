# 退出恢复执行器：组件进展（00:37）

实现：`HomeServiceRuntime.ClientSession.Exit.cs`；仍未接入实际客户端/IPC/进程退出保护，Program强制会话开关未启用。

- End核验进程、会话、epoch、原捕获文件；先关闭写入入口，再持硬件锁恢复。内部Admission使用原SID/父操作，沿用原GPU journal。
- 同根`client-session-recovery.json`保存每项目标、预期、Applying/Verified/Conflict/Failed等状态；失败保留原归属与父操作。全部目标最终新鲜读回一致才清归属、完成会话；重复End不写硬件。
- CO按匹配设备配置或本次启动完整逐核值；没有写过CPU也执行明确覆盖。本机−30没有写入真实配置或通用默认。
- GPU核心0→127点0→显存0；核心写入连带表预期在硬件前持久化，外部曲线变化拒绝覆盖。节点0不参与核心偏移。动态基频不当作偏移。
- 灯光恢复启动完整计划；风扇目标EC Auto并检查EC控制位/目标值。模式恢复前检查CPU/灯光外部冲突，已确认模式写入后的相关副作用另存为恢复预期。
- 修复重试比较：JSON持久化缩进不是数值变化，退出CAS使用JsonElement.DeepEquals。

验证：`dotnet test tests/Jiaolong.Service.Tests/Jiaolong.Service.Tests.csproj --no-restore --filter FullyQualifiedName~ClientSessionExitRecoveryTests`：9/9。覆盖整体恢复/重复End、外部CPU改动及其他项恢复、失败保留重试、身份/会话/epoch拒绝、另一设备CO−17、无CPU写入仍CO−30、GPU核心/显存联合复位、快照丢失零写入、外部VF改动保护。初始5项因NotImplementedException失败。证据在C: Temp `XisuraCpuProtocolAudit-20261016/session-exit-recovery-{red,final}.log`。这是模拟provider证据；尚不覆盖真实风扇手动租约、原GPU provider故障/中断、并发Exit、跨电源方案、服务重启恢复。

**明确未完**：跨Windows方案撤销/切回次序当前保留SchemeRecoveryRequired；不把启动方案数值写进其他方案。特殊CPU范围/未知项、QuickSetting归属补齐；GPU/模式中断与原持久journal重试核验；完成会话归档与下一次Begin；IPC End、进程结束保护、PrototypeWindow真实退出、停止全部跟随、强制门禁、实际候选回归。须补齐后才能实机完整退出验收，不能将当前组件当交付。

现场（00:35～00:37）：CIM未发现ManualHost.exe或Jiaolong.ControlCenter.exe；旧3704/8180已不存在，未启动/替换。安装服务Stopped/Disabled。只读重连守卫报Candidate host identity changed，未执行硬件命令、未取得新鲜参数。10/10原配置哈希一致；原GPU journal Fields0/Unresolved0；真实exit-defaults目录不存在。

宿主累计命令由旧记录6变7，新增`SetMuxModeCommand`时间2026-10-17 00:22:51（UTC16:22:51）、服务session121d86c668804165981e4f5130b44370；并非本轮工具发出，来源未确认。不得将旧Turbo/Hybrid/CO等读回当当前实机状态。证据：`session-exit-file-boundaries.json`、`session-exit-executor-error.txt`。后续先只读核实进程/路由/参数，禁止主动切MUX或显示器。

全部功能总目标active；继承总账验收和禁止项，不安装、不发布。构建中间文件留C:供继续联调，测试GUID目录由fixture清理；保留最少红绿测试/现场失败证据。
