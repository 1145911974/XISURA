# 主页内存来源修正：真实 RED/GREEN

阶段4/7；本机V35。无性能数值写入、无新协议/权限/依赖。

- 首轮HOME只读图出现RAM/显存未知。追加单次暖机观察：1秒仍未知，累计6秒出现25.5/47.2GB与1.8/8.0GB，21秒保持；说明首次异步采样完成前暂时未知，不需要fallback。暖机观察972依赖/817执行输入及完整退出后验已核。
- **独立核对发现真实缺陷**：Windows TotalVisibleMemorySize=32690716KiB，即31.176296GiB，旧窗口却47.2。memory-only读取实际LHM0.9.6传感器，Virtual Memory在前，Total Memory在后；两者都是Memory硬件且传感器同名。冻结版本源确认顺序，标识分别/vram与/ram；前者是pagefile/commit容量。
- 最小修复：仅 `WindowsHomeHardwareProvider.cs` 的memory集合增加 `Hardware.Identifier.ToString()=="/ram"`。不依赖可改硬件名，不改采样节奏、契约、GPU或任何写入；物理源缺失继续未知。
- 实际RED断言旧窗口总量不等于Windows（期望31.2、实际47.2）。新候选GREEN断言/实际截图为17.1/31.2GB，与Windows总量一致；显存8.0GB与独立nvidia-smi8188MiB四舍五入一致。使用量会随正常程序运行变化，不要求跨时刻完全相等。
- 两个构建均0警告/0错误。811构建输入仅1源码变化；972依赖/818执行输入均哈希通过；26程序集/PDB冻结。无新增镜像测试方法，以真实窗口前后断言验证。Sol窄审无必须修复项。
- 两轮均正式TrayExit、Completed，完整controls/Windows/OEM前后相等（仅排除GPU及模式观察时间）；14配置保持、3真实journal前进，17边界核对通过。独立后验前候选/host/IPC结束。旧Provider字节冻结，可验证暖机817输入历史清单，不要求旧清单匹配新源码。
- 生成obj517文件/19,462,205字节的清理被自动审批以 `blocked by policy` 拒绝，无删除、不重试。保留新候选、冻结文件/截图/清单供复用及审计；全部C:。

证据根 `C:/Users/Administrator/AppData/Local/Temp/XisuraPhysicalMemory-20261024`；原暖机观察 `XisuraHomeTelemetryObserve-20261024` 一并登记。最新17边界 `XisuraPhysicalMemory-20261024/green/final-boundary.json`。

下一：同候选GPU预设管理→返回当前电脑的只读视觉分支，干净新会话/跟随关闭/无待保存或待跟随，不换槽、不保存/应用。真正锁频与HOME06/07实体效果仍待；70ID、阶段6/7及用户总验收保留，不安装发布。
