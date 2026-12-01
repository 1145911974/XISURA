# SET-02 窗口尺寸保存/重开：最小验收准备

只读准备，未启动客户端、未改配置/显示器、未构建。Root 预检：当前原偏好为 RememberWindowSize=false、Width/Height=0 DIP；服务停止、控制 pipe 不存在。SET-04 只覆盖快捷菜单保存失败反馈，不能计为尺寸保存验收。

候选启动尺寸：`PrototypeWindow.ConfigureWindow` 与 `OnWindowSurfaceLoaded` 都走主屏启动布局；`GetStartupClientSize` 在记忆开启且保存值为正时优先用保存 DIP，否则用默认 1966×1229 px@144 DPI（约 1311×819 DIP）。`ToPixels` 按当前窗口 DPI 还原；`GetWindowDpi` 取 `GetDpiForWindow` 且下限 96。保存时 `SaveWindowSizeIfEnabled` 把 `AppWindow.ClientSize` 按当时 DPI 转成 DIP，并在主窗关闭/托盘退出时写入。

尺寸换算：保存 DIP = round(client px × 96 / dpi)；重开期望 px = round(saved DIP × dpi / 96)，同 DPI 允许 ±1 px。启动以主屏 `GetMonitorInfo.rcWork` 为工作区，计入 `GetWindowRect - GetClientRect` 帧差并居中；若首选尺寸加帧超工作区，会按默认 .72 占用率拟合 16:10，故应先选能容纳的尺寸。交互拖动经过 `WM_SIZING`，由 `ConstrainSizingRect` 约束 16:10；不要用绕过该钩子的尺寸注入当作验收。

UIA入口：Settings 页 `Page.Settings`；`ToggleSwitch` 自动化名“记住窗口大小”，On 后状态文本说明下次启动沿用尺寸。SET-04 的 `Test-EditorSuccess.ps1` 可复用 UIA 根/AutomationId 查询写法，不能复用其菜单动作。正常托盘退出可复用 `Exit-Candidate.ps1` 的 PID 限定“退出”Invoke 路径，需将记录指向本轮候选 PID。

读数入口：`tools/Capture-ExistingWindow.ps1` 的只读采集段已设线程 PerMonitorV2 并取 `GetDpiForWindow`/`GetWindowRect`；不要传 Width/Height（它用 `MoveWindow` 改外框，旧报告证实会绕过客户端 16:10 约束）。重用采样框架补取 `GetClientRect` 与 primary `rcWork`，记录 DPI、client px、outer/client 帧差及工作区；不切换显示器。

最小步骤：先保留当前偏好原字节/哈希；候选 UI 开启尺寸记忆，手动拖到可容纳且 16:10 的目标尺寸；用托盘正常退出保存，重启同一候选并读回 client px/DPI/工作区，对照 DIP 往返和居中/约束；最后恢复原偏好字节并核对哈希。脚本只作为已验证入口/采样模式参考，未执行。

旧实窗证据 [settings-preferences-ui.md](../../../verification/2026-10-12-capability-closure/settings-preferences-ui.md) 已记录 1440×900 px→960×600 DIP→同 DPI 重开 1440×900；但它是 2026-10-13 旧候选，当前偏好又是关闭/0/0，不能代替本轮候选复核。当前换算与约束源见 `PrototypeWindow.xaml.cs:333–520,624–638,790–803`、`PrototypeWindowChrome.cs:72–153`、`WindowPlacement.cs:13–31`。

