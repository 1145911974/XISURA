# SET-02：尺寸保存及重开

当前候选实际红绿、10项几何/持久化测试、准确原配置恢复通过。只改候选既有窗口启动分支；没有改显示设置、选择策略或硬件数值。

- 原偏好RememberWindowSize=false、Width/Height=0，实际客户区1573×983@96 DPI。`C:/Users/Administrator/AppData/Local/Temp/XisuraWindowSizeReopen-20261020/`保留首轮观察器作用域错误；发生于任何设置修改前，后用该PID正式托盘退出，十配置/原日志不变。
- `confirmation/`真实红例：UI开启记忆，经已有WM_SIZING钩子约束本窗口，再应用1477×923客户区，正常退出保存1477×923 DIP@96。重开却回1573×983。检测后立即关闭记忆、恢复原窗尺寸、正常退出，核对仅三个尺寸属性变化后恢复原偏好字节，十配置及原日志准确不变。
- 根因：候选既有MoveToSecondaryDisplay启动路径固定`.96`布局，忽略有效记忆；ConfigureWindow和SurfaceLoaded均调用它。修复仅在记忆开启且保存尺寸有效时走GetStartupClientSize，关闭/无效保持原默认；移动后沿现有路径按当前窗口DPI换算并拟合工作区。
- `window-size-final.trx` 3/3、`window-aspect-final.trx` 7/7：DPI往返/无效保存/定位及尺寸比例/帧/边沿约束。没有为简单条件新增测试抽象。
- `confirmation-fixed/`被250ms单次托盘菜单查询打断，finally重试正常退出和准确恢复，失败保留不计绿。观察器改为同PID菜单最多2秒有界等待，不改产品退出逻辑，无重建。
- `confirmation-menu-ready/`最终实窗：原1573×983、目标1477×923、保存1477×923 DIP，重开1477×923，前后DPI96且帧差16/8相同。13:23:10通过后立即关闭记忆/恢复原窗尺寸并正式退出；13:23:15十配置原哈希一致、原恢复日志哈希不变、无控制pipe/候选遗留。未附硬件后台。
- 两入口最终尺寸已实际证明没有再覆盖；不同DPI/工作区边界只由原几何测试覆盖，没有切显示器制造场景或冒称跨DPI实窗通过。

主要附件：各轮size-before/target/reopen-result、preferences.before/saved/after-test-retained、boundary-after与原失败；两个TRX、Luna准备及fix-review。保留候选和必要回退/验收证据，不安装发布。
