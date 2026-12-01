# 已完成会话归档与退出IPC（00:42）

前轮为进展：End初版及9项模拟证据；本轮继续第3～4阶段，未缩减完整目标。

- `ClientControlSessionStore.WriteAsync`新增显式completedSessionId比较替换，仅原记录Completed且ID匹配才可换成新Preparing/Active；其他捕获仍不可变。
- Begin验证原GPU journal无未决/归属及旧恢复计划全部Verified后，将捕获+计划按旧会话GUID归档到同根`completed-client-sessions`。重复归档要求结构一致；缺失/损坏/冲突不覆盖。新设备键/硬件身份核对后捕获新鲜基线；新记录落盘后才重开入口。允许另一已核验进程或服务重新启动；旧未完成会话仍拒绝。
- 下一次End仅在旧计划与归档匹配且设备键/身份一致时替换已归档计划，避免旧恢复文件永久堵塞新会话。
- `RequestDispatcher.endClientSession`要求协议1.1、仅一个sessionId属性、合法非空GUID；不接受PID/CO/恢复目标等payload。实际身份来自管道核验。目标仍由服务冻结记录决定。

测试：3项新增先失败；最终3项新增+7项原关键回归，**10/10**，同轮不超过10个方法。覆盖新进程重新捕获4400MHz基线、再次调节/End回4400（假硬件）；服务重启/坏证据保护后重试；IPC版本/格式/注入目标/外进程拒绝及成功。原正常/部分失败/外改/epoch/他机默认/缺快照/VF保护回归通过。证据C: Temp `XisuraCpuProtocolAudit-20261016/session-relaunch-{red,final}.log`。git diff --check通过。

现场00:42仍无候选客户端/ManualHost进程；109 Stopped/Disabled。未启动候选、未发硬件命令、未创建真实CO配置。前轮00:22 MUX记录及当前路由/参数仍待新鲜只读确认。

下一步位置已窄查：`PrototypeWindow.ExitFromTray`→刷新/预览恢复→`ShutdownSessionAsync`；后者停自动化/取消等待后台→释放Turbo→Dispose会话。正式End应在最后一项硬件释放后、Dispose前，失败不能冒充退出完成；窗口X仍只Hide。所有页面命令汇入`HomeControlSession.ExecuteAsync`，应统一附会话ID；Begin/Configure必须早于任何启动恢复/自动写入。服务只有连接断开风扇释放，不能把单管道断开当进程退出；需PID+创建时间绑定的进程结束保护。

**未完成**：客户端启动/退出真实接入、进程保护、停止所有跟随、跨Windows方案与特殊字段/QS、原GPU provider中断和持久journal恢复、并发Exit/真实风扇租约证据、候选实机验收。Program仍未启用强制会话，未安装发布；前轮及总账所有限制继承，目标active。

测试生成GUID目录无残留；C:构建保留供继续联调，红/最终证据保留。历史被工具策略拒绝的清理未重试。
