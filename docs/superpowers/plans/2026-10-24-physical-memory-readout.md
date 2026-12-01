# 主页物理内存来源修正

阶段4/7，沿用户授权自主修复；Karpathy/brainstorming/writing-plans：单一问题、最小更改。用户既有自主解决/不提交要求覆盖技能重复审批与提交步骤。

证据：实际暖机窗口25.5/47.2GB；独立Windows总物理31.1763GiB。LHM0.9.6固定源与本机memory-only列表一致：Virtual Memory排在Total Memory前，两个硬件类型相同且传感器同名。47.2是pagefile/commit包络，不是RAM。

方案：仅修改Provider内memory筛选，要求HardwareType.Memory且Identifier=/ram。固定0.9.6 TotalMemory使用/ram，VirtualMemory使用/vram；标识不依赖可自定义Name。按Name筛选次优；新增Windows fallback无必要，已有可靠物理传感器。GPU显存实际8.0GB/独立8188MiB相符，单位保持。物理传感器缺失继续未知。

- [x] 保存实际RED窗口/传感器/独立容量及旧811输入；断言实际旧47.2不等于31.2。
- [x] 仅改WindowsHomeHardwareProvider.cs的RAM来源筛选；不改接口、采样调度或任何写入。
- [x] 命名构建mutex、新C:缓存重建候选/host；不增加低风险显示变更的镜像测试方法，实际RED/GREEN核对。
- [x] 新候选等待首次采样，主页RAM总量按独立Windows匹配、显存按独立驱动匹配；保留启动未知。正式退出、完整独立后验、14配置/3journal、输入与进程核验。
- [x] 更新四进度/主页记录/报告/证据及最新边界；70ID不减，GPU预设只读往返分支排后，实体HOME06/07留最终实物验收；不安装发布。

已通过；HOME06/07实体效果与GPU预设往返仍待。清理自动拒绝已记录，不重试。
