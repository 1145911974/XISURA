# IPC 握手与管道释放

## 复现与修复

正式验收中曾发现临时后台重启后，旧客户端未及时恢复，需重新打开客户端。本轮先使用独立随机管道名复现，未操作当前验收后台或硬件。

- 远端关闭时，`ControlCenterClient.ReadLoopAsync` 清空管道引用却未释放原生句柄。修复前，断开后等待 1 秒，捕获的 `SafePipeHandle.IsClosed` 仍为 false。现于读循环结束时调用 `DisposeAsync`。
- 原有 10 秒超时只覆盖管道连接，不覆盖后续 Hello/HelloAck。测试服务接受连接但不回握手时，修复前等待 15 秒仍未结束。现用共同的 10 秒期限覆盖连接、发送及接收握手；内部超时返回 `TimeoutException`，调用方取消保持 `OperationCanceledException`。
- 普通服务重启场景在修复前已能通过模拟测试；上述两项是确认存在的风险，尚不能据此宣称此前现场断线的全部根因已定位。

接口语义依据 Microsoft [.NET 连接及取消文档](https://learn.microsoft.com/en-us/dotnet/api/system.io.pipes.namedpipeclientstream.connectasync?view=net-10.0)与[管道释放文档](https://learn.microsoft.com/en-us/dotnet/api/system.io.pipes.pipestream.dispose?view=net-10.0)。本机 Windows 命名管道隔离测试提供实际句柄和超时证据，测试服务的控制状态为虚构数据。

## 验证

`dotnet test tests/Jiaolong.ControlCenter.Tests/Jiaolong.ControlCenter.Tests.csproj --no-restore --filter '<下列八方法的 FullyQualifiedName OR 条件>' --logger 'console;verbosity=normal' --verbosity quiet`

修复前新增前三项：1 通过、2 失败；修复后下列 8/8 通过，0 跳过，总测试时间约 11.5 秒：

1. `Disconnected_client_releases_the_native_pipe_handle`
2. `Silent_handshake_times_out_without_requiring_caller_cancellation`
3. `Session_reconnects_after_service_restart_without_replaying_saved_mode`
4. `Caller_cancellation_of_a_silent_handshake_is_preserved`
5. `Mode_peer_bypasses_blocked_monitor_poll_and_keeps_newer_readback`
6. `Failed_control_read_recovers_after_startup_restore_is_superseded`
7. `Startup_mode_restore_requires_explicit_performance_following`
8. `Fresh_preferences_leave_all_preset_following_off`

重连用例在关闭性能跟随的前提下，预存一个均衡模式，再让模拟服务从狂飙变为办公；同一会话自动读到新状态，两个模拟服务均未收到硬件命令。未启动游戏、跑分、性能轨迹、睡眠或显示器切换，未写本机 CPU/GPU 数值、安装或发布。

测试初次 Debug 资源生成仍有既有 PRI257/PRI263 警告；最终 8 项测试运行通过。`git diff --check` 通过。Release 编译及现场复验分别记录，不能用本报告代替全部功能验收。

独立候选编译通过：`dotnet build src/Jiaolong.ControlCenter/Jiaolong.ControlCenter.csproj -c Release -p:XisuraBuildChannel=Candidate --artifacts-path C:/Users/Administrator/AppData/Local/Temp/XisuraReconnectCandidate-20261016-1792122304881 --verbosity quiet`，0 警告、0 错误，约 1 分 47 秒。构建期间原验收客户端 PID18608、后台 PID30264 保持运行；没有替换运行中的程序集，没有改变包锁文件。

独立目录中的候选程序留作后续现场重连验收，不代表已安装、已发布或已完成现场验证。

候选程序实际路径：`C:/Users/Administrator/AppData/Local/Temp/XisuraReconnectCandidate-20261016-1792122304881/bin/Jiaolong.ControlCenter/release_win-x64/Jiaolong.ControlCenter.exe`。当前已运行的验收客户端未切换到此文件，不能称现场修复已通过。

测试 Debug 输出已 `dotnet clean` 成功清理并确认测试程序集不存在。准备将单一候选输出整理后删除生成的 `obj`、重复 `bin` 时，自动审批以 `blocked by policy` 拒绝整条操作，未执行、未提供更详细原因，未尝试其他方式绕过。原目录及中间缓存暂留；必要交付项仍只有上述候选程序目录。
