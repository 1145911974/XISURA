# 会话捕获Windows启动时间证明（12:19）

源码接入，尚未部署；未开放跨服务恢复权限。

- WindowsSystemBootProbe只查询Win32_OperatingSystem.LastBootUpTime（[官方字段说明](https://learn.microsoft.com/en-us/windows/win32/cimwin32prov/win32-operatingsystem#lastbootuptime)）；5秒WMI查询期限，支持取消，读取失败返回未知。严格解析完整DMTF日期及原始UTC偏移，拒绝星号、无效日期/偏移/尾随字符，不用当前时区重新解释启动时间。
- 正式Program向Runtime注入该读取函数。新会话在高级基线前后读取，两次相同且晚于UnixEpoch、不晚于已核验客户端出生时间才保存BootStartedAtUtc。已有同服务会话再次Begin复核同一时间，不刷新原capture/基线；缺失/变化返回RecoveryRequired，零硬件写入。未注入读取函数的legacy/fake入口保持原用法，缺启动证明不增加跨服务权限。
- ClientControlSessionStore可读旧无字段记录；有启动时间则校验其不晚于进程出生/捕获时间，损坏记录拒绝并保留原文。SameCapture自然包含该不可变字段。

新增3测试先红，最终10/10（新增模拟/解析3、本机WMI只读1、原会话4、整体End与Completed跨服务2）；编译及diffcheck通过。覆盖双读、同值重连不重捕获、缺失/未来/晚于进程出生/跨读变化、磁盘损坏保留、明确时区转换、本机连续两次一致和预取消零查询。首次脚手架参数未读编译错误已修正，随后有效红测为三项行为失败；boot-proof-red.log保存有效红测。

12:19独立只读CIM核对LastBootUpTime UTC=2026-10-16T16:24:40.5000000Z；未重启、未睡眠。10原配置哈希不变，原实机GPU journal完整SHA256不变，无真实会话文件；候选/host0，109Stopped/Disabled。证据C:\Users\Administrator\AppData\Local\Temp\CpuProtocolAudit\boot-proof-{red,green,final}.log及boot-proof-boundaries.json。测试GUID目录自行清理；必要C:构建/证据保留，不重试历史被拒清理。

启动时间只是恢复条件之一，不能单独证明设备/进程/固件状态连续，尚未解决快速启动/电源生命周期或跨服务接手。必须继续原capture/deviceKey、PID出生时间、新鲜字段比较、风扇EC原始基线持久化、旧未决操作/模式副作用及新会话交接；不得改写原服务/硬件epoch绕过门禁。通用只读弹窗、实际正常模式/退出恢复与全功能用户验收仍待，不安装发布。
