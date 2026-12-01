# 遗留自动化恢复记录：新会话与手动写入门槛

2026-10-20；AUTO-01/AUTO-12及共享会话入口。仅隔离验证，无实机写入；阶段4及完整产品未通过。

- 原生产红：存在旧 `store.Recovery` 时，新的 Begin 仍返回 Applied，可捕获不可信新基线。此前仅自动worker/Enable受阻，手动入口没有同等保护。
- 窄修三个生产文件：Capture在读取/归档/保存新会话前检查遗留记录；managed命令在预检和硬件锁内再次检查，返回 RecoveryRequired/NoMutation；晚到的手动prepare保留原记录、修订及override，不覆盖证据。
- 新测试分别覆盖尚未捕获和已有会话：Begin或手动模式请求零写拒绝，旧自动化文件、会话、执行日志字节保持；prepare也不改变旧override。
- 红后第一轮fixture漏Configure，第二轮旧测试仍期待强写Max override；分别修正合法会话准备、改为验证原override保持。两个中间失败保留，不算通过。
- 最终6/6、0跳过：新入场方法、原Enable/Disable保留、自动入口零调用、灯光观察停止、连续成功后CPU未决恢复、正常End设备绑定恢复。未重复其他恢复矩阵。
- 当前8产物仅Service.dll与Service.Tests.dll相对预设档位轮变化，其余6项相同；45相关源码绑定。14真实配置及原三日志不变，原25c6会话Completed/5Verified、字段/未决0；无候选进程/pipe，109停用且禁用。

证据根：`C:/Users/Administrator/AppData/Local/Temp/XisuraLegacyAdmission-20261020/`。原红/两次中间失败/最终TRX、日志、run JSON和独立解析test-results保留；`gui-smoke/build.json`、`sources.csv`、`after-boundary.json`绑定当前输入。最后完整独立硬件后验仍为17:03:03；本单元文件核对不能更新该硬件采样时间。

旧producer复核：历史0fd5e36的AdaptiveAutomationWorker先存原模式/CPU计划，再存目标模式及Pending/Active；记录没有设备、会话、epoch、boot或电源连续性。Revision及ClientContext不能补归属。故保留并阻断，不自动重放，不宣称历史快照已可恢复；缺失852E原件另列审计缺口，不伪造回退。

实际集成尚未执行：提权启动候选后台及实窗集成的整条命令被自动审批拒绝（`blocked by policy`，未给更细原因），未启动、未重试绕过。17:36离线Fan窗口证明上一轮客户端，不能当作本轮新Service集成通过。预备helper仅供后续集成审查，名称不代表执行结果。

下一：核对新门槛调用边界；将已知PBO传输/历史往返与OEM未知模式副作用分开登记，再推进当前候选实际集成和集中物理验收。禁止项不转成待执行测试；不安装、不发布。
