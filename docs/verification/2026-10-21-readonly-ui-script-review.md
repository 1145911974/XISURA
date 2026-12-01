# 当前 readonlyhost：CPU/Fan 导航与正式退出脚本静态审阅

仅静态检查并准备脚本；本子任务未启动 GUI/host、未调用硬件/service、未构建/测试、未改产品源码。实际启动与证据核对由 root 独占。按 Karpathy 最小改动及 token-diet 执行；当前可见工具无 jCodemunch 方法，使用定点 rg/行段读取。

## 合法入口与边界

- `tools/Xisura.ReadOnlyHost/Program.cs:45`：参数仅原 journal 目录、C: stop-file、可选 `--pending-session-probe`。启动要求原 `control-execution.json` 存在，未决0、当前归属字段0、无 native-mode client owner；拒绝带待恢复权威启动。该 guard 未显式检查 WindowsScopeSessionId，root 应同时确认原三 authority 状态。
- `Program.cs:82`：仅放行 `getCapabilities/getDeviceState/getSnapshot/getDiagnostics/subscribeTelemetry`。`beginClientSession/configureClientSession/endClientSession/executeCommand` 均拒绝；不能建立新的 Active 客户端会话。
- `ReadOnlyHomeHardwareProvider.cs:11`：SupportState 改为 ReadOnly、Available 能力改为 ReadOnly、字段 Writable=false；只读读取转发，Execute/CPU/Windows/Fan 恢复均返回 Rejected/ReadOnlySafeMode/NoMutation。外层审计与 provider 双重拒写。
- `HomeControlSession.cs:493` 仅 Ready 状态尝试 Begin；默认 readonlyhost 不应出现 Begin。`ClientControlSessionLifecycle.cs:69` 无 handle 时 End 返回 null，因此实际 PrototypeWindow 的托盘正式退出允许完成且不发送 End。原已 Completed authority 应保持原记录/哈希，不会生成新的 Completed/5Verified 证明。
- **本轮无需 `--pending-session-probe`**：该模式故意把 getDeviceState 总体 SupportState 伪为 Ready，并对 Begin 返回模拟 RecoveryRequired/NoMutation，供“会话未就绪”视觉场景。不能作为实际只读成功、Active 会话或恢复成功证据。
- `Program.cs:62` host 自限10分钟或 stop-file 退出；脚本不启动/停止 host。

原三 authority 均位于：

`C:\Users\Administrator\AppData\Local\Temp\XisuraGpuJournalHost-20261016\bin\ManualHost\release_win-x64\gpu-recovery-session\20261016-memory-roundtrip`

文件：`control-execution.json`、`client-control-session.json`、`client-session-recovery.json`。不得换空 journal 或复制成另一“原会话”。旧 `gui-smoke/Test-ReadOnlyExit.ps1` 要求 Active 与五步恢复完成，属于真实后台路径，不能复用其断言到 readonlyhost。

## 可执行脚本

`C:\Users\Administrator\AppData\Local\Temp\XisuraCurrentReadonlyClient-20261021\ui\Inspect-ReadonlyClient.ps1`

root 提供本轮真实进程的路径、PID、UTC file-time 出生值；每个动作重新核对身份。不依赖旧 build manifest、旧 gui-process 或旧 helper。

```powershell
$uiScript = 'C:\Users\Administrator\AppData\Local\Temp\XisuraCurrentReadonlyClient-20261021\ui\Inspect-ReadonlyClient.ps1'
# 使用本轮进程对象；此行只组装参数，不启动产品。
$identity = @{ ClientProcessId=$gui.Id; ClientPath=$gui.Path; ClientBirth=$gui.StartTime.ToFileTimeUtc() }
& $uiScript @identity -Action NavigateCpuFan
& $uiScript @identity -Action CloseWindow
& $uiScript @identity -Action TrayExit
```

- 默认 `NavigateCpuFan`：Invoke `Nav.Performance` → 只在“展开高级 CPU 调校”状态 Invoke `PerformanceV2AdvancedButton` → Invoke `Nav.Fan`。三个 UIA JSON 记录可见性、禁用状态、Value/RangeValue/Selected、矩形。高级按钮仅展开布局（`PerformanceWorkspaceV2.xaml.cs:1131/1172`）；不选择曲线模式/核心、不点预设、数值、开关、保存或应用。
- `Observe` 只读取进程所属窗口和 UIA。无截图、无鼠标/键盘注入；自动化树中 offscreen 内容不代表肉眼可见。readonly 模式的 capability 不可用可能使 CPU currentState 为空（`PerformanceWorkspaceV2.xaml.cs:381/390`）；显示占位不构成硬件读回已验证。
- `CloseWindow`：对身份绑定的主 HWND `PostMessage(WM_CLOSE=0x0010)`。实际入口是 `PrototypeWindow.xaml.cs:628`，关闭只隐藏托盘并异步恢复灯光预览；进程必须保留。脚本不更改默认关闭规则。若 readonly 流程出现命令请求/弹窗，应保留失败证据，不能自动关闭弹窗。
- `TrayExit`：枚举 message-only parent `HWND_MESSAGE=-3` 下的 `Static/蛟龙控制中心托盘回调` 并匹配 PID；`PostMessage(0x8000,0,0x0205)` 打开实际托盘右键菜单，再 UIA Invoke 同 PID 的唯一可见启用 MenuItem“退出”。使用原应用正式路径，不直接终止进程。等待12秒失败则保留窗口观察及进程，不补 kill。

## root 实测应独立核对

1. 启动前绑定当前 rebuilt host/GUI 产物哈希和 PID/出生时间；确保后台 pipe 无竞争及原 authority 已完成/无未决，记录原三份哈希。
2. 默认模式下 CPU/高级区/Fan 观察；仅声明实际可见内容，FanEC 未知继续保留。全程审计请求限定五个只读 operation；拒写请求也属于异常证据。
3. close 后确认原 PID 仍在且主窗口隐藏；托盘正式退出后确认原 PID 消失。正式退出走 `PrototypeWindow.ExitFromTray:768`，`EndControlSessionAsync` 无 handle 应返回 null。
4. host 经本轮 stop-file 正常结束；原三 authority 哈希/会话ID/Completed/未决及归属状态保持；配置与独立硬件前后核对由 root 记录。窗口关闭/退出路径可能自动保存窗口尺寸、flush 原预设，不能把脚本未编辑配置等同于配置必然零变更。

PowerShell Parser 静态解析：0 errors；脚本 SHA256 `6787C6D5027928B5F7719D1AA3202C2E4B0D17EE21DEAECFC888C0AA6AA550FB`。只解析，未执行 UIA 脚本；未生成截图、构建输出或额外缓存，无待清理产物。脚本及本报告作为本轮审阅/执行附件保留。
