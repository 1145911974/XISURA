# HOME-07 Fn：单次界面写入与立即恢复

阶段4/7，复用PhysicalMemory候选；未改生产源码或重建。仅Fn method11单点，不发送实体按键、不切模式或调整性能/触控板。

- 当前release108调用链：主页按钮名乐观更新，IsEnabled不能证明IPC终态。沿现有服务diagnostics取得唯一新 `SetQuickSettingCommand` / `command.applied`、Applied/Changed、Error=null，再独立CIM核目标byte；不依赖UI回显或TrayExit。
- 新鲜method11锁定位0/UI开启→GUI一次切换→原始1；操作 `6fd0c67e-4c9d-42e0-b7c5-1f7c1ed0a093`，服务135ms。finally检测后491.092ms发起同method11准确原byte恢复，独立读回0；method12触控板四次均0。请求/完整回包、目标及恢复时刻保留。
- 恢复请求严格32字节，只[1]=251、[3]=11、[4]=原byte，其余0；不回送整份响应。当前唯一MI实例 `ACPI\PNP0C14\MIFS_0`；读请求250。恢复后界面跟随开启，root已查看恢复截图。
- 日志隔离：只允许一个新quick command；写前冻结command-journal长度/hash，拒绝>=3MiB当前文件，4MiB轮转阈值至少留1MiB余量；偏移缩水/歧义/无终态不进行并发恢复写。实际增量已冻结且仅唯一相关Applied，未发生轮转。admission中的双日志/更大余量为建议，实际采用本段可核单日志游标及余量；没有修改生产日志。
- 正式TrayExit/同会话Completed、字段/owner/pending/unresolved空，候选/IPC0。独立完整controls、WindowsSchemes、OEMConfiguration前后完全一致（仅移除GPU与模式观察时间）；14配置一致、3原journal真实前进，17边界核验。CO单独前中后保持；972依赖及820执行输入执行期间保持。
- 执行清单含原计划，勾完成前已冻结 `plan-executed.md` 与 `execution-document-mapping.json`；后续核旧820清单时仅该文档项按映射核冻结值。811生产构建输入未变，不以新计划字节冒充原执行输入。

通过范围：GUI单次关闭的接口写入、独立立即恢复、UI跟随及完整退出后验。没有第二次GUI点击、实体Fn组合键或Fn全功能/最终候选/用户总验收结论。触控板未切换。

证据根 `C:/Users/Administrator/AppData/Local/Temp/XisuraFnRoundtrip-20261024`，最新真实17边界 `final-boundary.json`。仅保留必要截图/日志/执行证据，没有build/obj或待删生成物；旧清理拒绝路径不重试。下一独立HOME06触控板的无指针依赖恢复准入，不重复Fn；OEM/Fan/AUTO仍按新协议事实推进。70ID/阶段4及总验收保持，不安装发布。
