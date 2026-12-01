# SET-02 尺寸恢复补丁复核

只读复核 `MoveToSecondaryDisplay` 的尺寸分支；未构建或运行客户端。
- 条件同时要求记忆开启及 DIP 宽高有效；有效时走 `GetStartupClientSize()`，否则保留旧 `.96` 工作区默认行为。范围窄，避免关闭记忆或空值配置改变候选启动尺寸。
- 启动有两次布局入口：`ConfigureWindow` 在首次激活前调用；`OnWindowSurfaceLoaded` 在 HWND/XAML surface 加载后再次调用。候选两处都进入 `MoveToSecondaryDisplay`，因此后一次不会再用 `.96` 覆盖记忆尺寸。
- 顺序为查询目标 `rcWork` → `AppWindow.Move(+1,+1)` → 检查偏好并调用 `GetStartupClientSize` → `GetDpiForWindow(hwnd)` 进行 DIP→px → 按帧差限制并居中。与原注释要求“先移动到目标 DPI 再 resize”一致；配置清楚且不改候选显示器选择策略。
- `AppWindow.Move` 后立即采样 DPI，没有显式等待 `WM_DPICHANGED`；这是唯一待绿测确认点。实窗读数应记录移动后的 DPI 和两入口结束后的 `GetClientRect`，确认最终尺寸为保存 DIP×DPI/96（±1 px），且第二次布局未回退。
- `WindowPlacementTests` / aspect tests 验算换算与约束函数，不覆盖两处 host 调用；root 正在进行的同位置重开绿测才覆盖集成路径。
