# Stage 5 SET-01/02/04 软件路径核对

- SET-01：启动修复此前可能把现有登录任务重指候选进程（`App.xaml.cs:125`、`StartupRegistrationService.cs:39,69–74`）；root 已加 Candidate 自动修复保护，实窗/任务核验见 `2026-10-19-stage5-co-and-startup.md`。
- SET-02：`PrototypeWindow.xaml.cs:355–367,499–520` 按偏好恢复/保存窗口尺寸；`WindowPlacementTests.cs:12–42` 覆盖边界，真实重开/多显示器仍需实窗验收。
- SET-04：`HomeSidebar.xaml.cs:359–391` 先应用内存布局再异步串行写偏好；原 `catch(IOException) { }` 隐藏失败，拒绝访问/坏 JSON 也可能逸出 fire-and-forget。
- 原补丁的提示只写控件文本；关闭弹窗后重开会调用 `ApplyLayout`，它重置提示，故失败发生在关闭期间时用户看不到。
- 更新后的最小补丁让 `QuickMenuEditor` 保存错误状态；`ApplyLayout` 恢复提示，成功写入清除。`preferenceSaveGate` 串行化写入，提示按完成顺序更新：较新的成功会清旧错，较新的失败保留错误。
- 更新补丁仍未应用/测试；`git apply --check` 报两文件上下文不匹配，需在主线程重核；布局继续立即生效，失败提示说明重启会恢复上次保存布局，并记录应用日志。
- 隔离设施：`UserPreferencesStoreTests.cs:136–143` 的 `RecordingPathProvider` 指向 GUID 临时目录；`:105–129` 用文件锁注入失败并核验原文件未变。
- 测试建议：现有存储文件锁测已覆盖 IO 失败；若提供真实 WinUI 宿主，可加一次锁文件→失败→关/开编辑器仍报错→解锁并快速连改→末布局落盘且提示清除。当前 `HomeSidebar` 内部直接 new store，未见可用 UI 宿主；不建议源字符串测或架空包装测试。
- 本次只读源码和测试设施；未运行测试/客户端，未接触真实偏好、注册表、任务或硬件。

root 2026-10-20：提案已按当前源码手动集成两UI文件，实际红/绿/成功清错及准确恢复通过；旧apply-check失败/未应用为历史状态。详见 docs/verification/2026-10-20-set04-save-feedback.md。
