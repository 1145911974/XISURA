# 第2阶段闭合：只读状态与退出规则

2026-10-17 13:51，主计划第2项通过，进入第3项。沿用[7页/托盘检查](2026-10-17-candidate-page-inspection.md)，本轮补齐当时的两项缺口；不代表调节和实机退出恢复已验收。

## 修改及验证

仅改两个生产文件：

- `Prototype/Controls/PrototypePageWorkspace.xaml`：设置说明改为关闭窗口留托盘；完全退出停止调节、跟随和自动调度，恢复本次会话约定设置。
- `Prototype/Controls/AutomationWorkspaceV2.Service.cs`：无可用控制会话时根据连接状态显示未运行/连接中/需修复，不把保留的待同步标记当正在执行；候选模式不显示旧调度目标。连接状态计时器在断线时也刷新展示。待同步数据、离线编辑、实际提交/失败通知流程保留；详情说明同步新退出规则。

此前13:32实窗为“正在同步策略”，且零配置请求，构成原错误的实际证据。本轮实际UIA与截图核对：

| 路径 | 状态 / 候选模式 | 编辑 / 设置说明 |
|---|---|---|
| 最终候选首次连接只读host | 只读，未运行 / 未运行；原因为“服务只读，自动调度未运行。” | 保存方案按钮可用；新退出说明可见、旧继续调度说明不存在 |
| 同一候选后台停止后 | 正在连接 / 未运行；原因为“正在连接，自动调度尚未运行。” | 保存方案按钮可用，无正在同步或调度中的误报 |
| 同一候选连接新host | 再次只读，未运行 / 未运行 | 保存方案按钮可用；新退出说明保持，无通用失败弹窗 |

初次实窗发现原因文案换行挤占卡片底部，已缩短原因文字；最终截图确认原因及底部说明均完整。保留初次截图用于对照，验收以 `final-*`、`offline-*`、`reconnect-*` 为准。

4个相关方法通过：正常配置/命令/退出IPC、只读启动无通知、缺服务身份保持只读、服务重启后继续读取但不发旧租约。执行：

```powershell
$env:TEMP='C:\Users\Administrator\AppData\Local\Temp'; $env:TMP=$env:TEMP
dotnet test tests/Jiaolong.ControlCenter.Tests/Jiaolong.ControlCenter.Tests.csproj --no-restore --filter 'FullyQualifiedName~Read_only_service_startup_is_quiet|FullyQualifiedName~Managed_session_keeps_reading_after_service_restart|FullyQualifiedName~Managed_session_without_service_identity|FullyQualifiedName~Managed_session_pipe_configures_tags_commands_and_restores_before_disposal' --logger 'console;verbosity=normal'
dotnet build src/Jiaolong.ControlCenter/Jiaolong.ControlCenter.csproj --no-restore
```

最后构建0警告/0错误；diff检查通过。未新增源文本断言或测试专用生产接口。RepairRequired展示分支未做本轮实窗模拟，不将三个已观察路径泛化为所有状态均验收。

## 现场边界

最终候选PID36840/出生134366895907481346，客户端程序集SHA256 `BD95D5AC97AF0D339B2310ED31F4C175043AAC43EBD4E77BF00DCF9D8E7EA2DB`；同一进程经后台停止/重连仍保持。首次观察和缩短文案后重新构建使用不同候选，记录分别为first-processes.json和final-processes.json。

13:51:15最终核对：三个只读host审计共1970次IPC，全为getDeviceState；非读取请求0、拒写0。10原配置/原GPU日志哈希不变，无真实client-control-session.json；109 Stopped/Disabled；候选/host均0。核对路径、出生时间及无控制会话后结束测试候选，host用停止标记正常结束。无性能值、模式、灯光、显示路由写入；未安装发布。

证据：`C:\Users\Administrator\AppData\Local\Temp\XisuraStage2Closure-20261017`，含UIA、正确物理像素截图、三阶段检查JSON、进程/程序集身份、审计及前后边界。截图工具初次混用DPI坐标，已改线程DPI上下文并以UIA物理矩形复核，重拍覆盖错误裁切图；未移动窗口或切换显示器。临时脚本匹配错误已修正，未更换客户端或影响硬件。

日志：`CpuProtocolAudit/automation-readonly-ui-regression.log`、`stage2-final-client-build.log`。必要C:构建与阶段证据保留，供第3～4项集成与恢复验收；不重试被拒绝的递归清理。
