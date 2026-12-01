# SET-05：原生定位后离线GUI保存/取消通过

2026-10-20 16:50。证据根`C:/Users/Administrator/AppData/Local/Temp/XisuraSettingsNativePicker-20261020/`；当前8产物/40源码复用，无构建、服务或硬件操作。

原生EnumWindows在8秒观察中确认实际“另存为”：#32770、PID34824，与候选同进程，GW_OWNER/GA_ROOTOWNER均为候选主窗口2625154；现场截图确认标准保存窗口正常显示。**此前观察失败是验收脚本的定位问题，不是已证实的产品失败，也不能据此长期阻塞目标。** 从原生HWND取得UIA后仍未找到其Edit；改用同一已核归属窗口的EnumChildWindows/WM_GETTEXT，唯一建议文件名Edit id1001、保存id1/取消id2均核对文本后操作，未遍历全桌面UIA或模拟全局按键。

实际流程：离线候选设置页展开设备/服务→导出→将唯一文件名输入框设为C:本点新ZIP→保存；成功反馈“诊断日志已导出”，按钮重新启用。再次导出→原生取消，按钮恢复、原ZIP SHA不变；随后正式托盘退出，无候选遗留。

独立校验（系统ZipArchive与SHA256，不复用产品验证器）：11条目、10份校验和全部匹配、3个JSON可解析；无telemetry-60s或ETL项，support.ipcConnected=false；当前用户目录路径及SID扫描无匹配。仅导出现有日志，不启动新性能采样/轨迹。

ZIP SHA256：`291C3F7D48BB87732551E40653940F5283A43CE2A73DDE07D5F8FE031CC43F3F`。单份实际导出为复核/用户查看证据保留，不额外复制；检查本点时段暂存前缀无新ZIP遗留，见artifact-retention.json。

16:50边界：14配置、原journal、8产物/40源码逐哈希相同；无硬件pipe/候选，109Stopped/Disabled。原会话仍a05fd164-7559-410d-978f-45ac2a9d0092 Completed/5Verified/字段未决0。没有新硬件采集，沿15:40完整后验，之后仅离线GUI。

通过范围是当前候选**离线GUI新建保存、取消、完整包校验和准确收尾**。连接态服务导出/独立留存、最终安装包范围沿原证据及待验，不冒称本轮覆盖。前次观察失败报告保留，本报告更新其SET-05结论；SET-03托盘图标另处理。
