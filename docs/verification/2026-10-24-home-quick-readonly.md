# HOME-06/07 独立只读准入

阶段4/7；复用GPU显示修复候选，没有源码改动/重建/新测试方法。

- 新鲜基线、客户端运行中、正式退出后：独立CIM读取触控板method12、FnLock method11，全响应/请求保留。`root/WMI` / `MICommonInterface` / 唯一实例 `ACPI\PNP0C14\MIFS_0`；32字节请求仅[1]=250、[3]=method，其余0；不发送251。
- 六次原始[4]均0，前/中/后不变。服务返回enabled=false表示原始锁定位；UI `!raw`，实际窗口/UIA均为触控板已开启、Fn已开启且入口可用。两次独立服务捕获 capability 均available；这仅是软件允许状态，不证明真实写入成功。
- 主对话已查看 `home-current.png`。972依赖/818执行输入哈希保持，所复用811源码构建输入保持；退出Completed、正式TrayExit，完整控制/Windows/OEM前后相等（仅排除GPU/模式观察时间）；14配置保持、3原journal真实前进、17边界全部核对；候选/IPC已结束。
- 无开关往返/参数编辑，无实体输入注入，**不标实际触控板或实体Fn行为/恢复通过**。静态查到同method写回准确原byte的逆操作，但成功切换没有自动退出恢复归属；未来往返不能依赖TrayExit代替立即恢复。触控板先确认独立指针/键盘恢复通路；Fn需不会触发模式/联网变更的实物观察。
- Sol范围审查已完成；未找到可原样执行的11/12模板，复用既有CIM骨架并固定白名单；未知命令未探测。
- 本轮窗口同时发现RAM/显存容量未知，已排入同页采集链诊断；尚不能判定根因。HOME实体效果保留最终集中人工验收，不重复Logo/Win键/已过模式动画。

证据：`C:/Users/Administrator/AppData/Local/Temp/XisuraHomeQuickReadonly-20261024`。最新边界 `final-boundary.json`。70ID/阶段4及用户总验收未完成，不安装、不发布。仅新增必要证据，无新build/obj；旧自动拒绝清理路径不重试。
