# 正常完整退出入口

2026-10-19主线程源码核对，接手额度失败任务；无UI点击、无实际进程退出验收。
- 托盘右键菜单项文本“退出”：TrayContextMenuWindow.xaml的ExitItem→OnExitClick→PrototypeWindow.ExitFromTray；TrayCommand.Exit也走同一入口。
- ExitItem未显式设置AutomationId；后续UIA定位须限定候选PID/窗口及菜单项名称，不能点击其他控制台托盘图标。
- ExitFromTray先Flush预设，再停止客户端自动化、释放turbo分支、等待EndControlSessionAsync成功；失败保留窗口/记录并取消退出。
- 成功后停止定时器、ShutdownSessionAsync、关闭托盘窗口和主窗口；进程消失还须结合服务退出记录/独立新鲜读回证明恢复，不能单独当通过。
- 当前主窗口X由OnAppWindowClosing取消native close并Hide，不作为完全退出；可能恢复灯光预览，也不能当无写入操作。
- 后续只通过正式UI路径退出，不用反射调用私有方法或Kill。新增后台停止标记只停止host，不替代客户端完整退出验收。
