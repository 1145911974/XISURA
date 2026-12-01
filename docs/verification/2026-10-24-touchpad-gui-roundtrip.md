# HOME-06 触控板：单次界面写入与立即恢复

阶段4/7，复用PhysicalMemory候选，沿HOME07已验证终态/恢复骨架；未改生产源码或重建。单点method12，method11 Fn旁观；不发送实体鼠标或按键，不改模式/性能/灯光。

- 新鲜锁定位0/UI开启→一次GUI切换→原始1。唯一新SetQuickSettingCommand / command.applied，Applied/Changed且Error=null，操作aaa09d29-23a3-4ac4-a185-9b7f519e5433、服务147ms；独立CIM目标读回1，Fn均0。没有将乐观UI名/IsEnabled当终态。
- finally检测后497.959ms发起method12原byte恢复，独立读回0且Fn0；恢复不依赖触控板/鼠标/实体键盘，不依赖TrayExit。32字节请求仅[1]=251、[3]=12、[4]=原byte，其余0；完整请求/回包留档。恢复后UI开启，root已查看截图。
- command-journal写前游标/hash、当前文件<3MiB（4MiB轮转阈值），至少1MiB余量，实际无轮转；增量仅唯一相关Applied。无终态/歧义不并发写。只有一次GUI应用，未检验第二次GUI点击或实体触控禁用/恢复。
- 正式TrayExit及同会话Completed，owner/fields/pending/unresolved空；独立完整controls、WindowsSchemes、OEMConfiguration前后一致（仅去GPU/模式时间戳），CO旁观保持。14配置一致，3原journal真实前进，17边界通过；候选/IPC0。972依赖/821执行输入执行期间保持，811生产输入无变化。
- 执行计划勾完成前冻结plan-executed.md，execution-document-mapping.json明确原执行清单中的该文档映射；不改写执行证据。首个准备期语法检查命令因PowerShell路径数组写法返回1、无硬件启动，原失败记录保留；修正调用后两个脚本解析通过，测试无失败。

证据根C:/Users/Administrator/AppData/Local/Temp/XisuraTouchpadRoundtrip-20261024，最新真实边界final-boundary.json。无build/obj；必要截图/日志/原始证据保留，旧清理拒绝路径不重试。HOME06/07各自单向GUI应用与独立立即恢复已验，实体效果/反向GUI点击/最终候选及用户总验收仍待。

下一回到剩余整体队列，优先有独立恢复依据的UI/软件缺口；已过HOME06/07、CPU数值点及GPU显示不重复。OEM活动值/CMEN影子逆操作、Fan1060及相关AUTO仍须新事实；AUTO关、未知6B不调用，不无据硬件写入。完整70ID/阶段4保持，不安装发布。
