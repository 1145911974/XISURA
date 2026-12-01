# GPU预设实窗：保存/使用与精确恢复

- 使用已授权的小幅可恢复参数验收。先复制本地10份原JSON/BAK到独立临时备份并记录SHA256，未覆盖早先灯光恢复备份。当前候选GpuRangeFinalCandidate，原客户端21264/host4436。
- UIA实际点击GPU→更多→另存为预设，ComboBox选择“游戏模式·安静”（Gaming:1）→保存。新payload来自实机：核心/显存0/0、完整127点表；锁频null/Reset=false、MUX/功率/电压Keep。界面显示“已保存，但未使用”，硬件指令仍6条，保存未下发。
- 管理预设→游戏→槽1，确认正在编辑游戏·安静；通过显存滑块RangeValuePattern设1MHz→保存预设。文件MemoryOffsetKhz=1000、Core=0、Clock=null、revision4，硬件指令仍6条、实机仍0/0；草稿保存与实机设置分离通过。
- 返回当前电脑→使用预设→游戏→槽1，实际显存变1000kHz，原厂签名DLL独立读1000、核心0。GPU页Confirmed，字段包含memory/core/VF；仅显存持有presetUse归属，baseline0/lastWritten1000。模式保持Balanced，曲线及CPU/灯光保持。
- **新问题待修**：使用预设先下发SetPerformanceModeCommand(Balanced)，beforeRawMode与rawMode相同仍Applied/Changed，再下发显存。不是保存触发、不是用户切模式。硬件无关配置此次保持，仍不能认为该重复模式请求无副作用。相关路径GpuWorkspaceV2.Presets.ApplyGpuPresetAsync→Catalog.ApplyAsync→HomeServiceRuntime.Control applyNativeMode/CanReuseNativeConfirmation；需先核清现有确认语义，再针对相同模式的非性能页请求修复，不能把逻辑模式相同冒充性能确认。
- 已通过既有CAS显存命令1000→0恢复，原厂读0、整表保持、内存Fields空，磁盘Current.Fields空、Unresolved=[]。原文件仅GPU JSON/BAK和preferences三份变化，已受控停客户端/host并逐字节恢复，10份原文件全哈希一致，测试Gaming:1槽撤销。
- 为清除测试目录缓存，使用隔离resume-host：启动前明确检查既有验收journal的MRID6-23/V39身份、Current.Fields空、Unresolved空后复用原日志；没有删除/迁移日志，没有读取安装版ProgramData，没有性能自动worker或执行重放。编译0警告0错误。新host27756、新客户端24004，冷启动后原配置哈希保持、零硬件指令。
- 21:35新鲜状态游戏/GPU0/0/CO=-50/原曲线，CPU/模式/灯光无差异、全follow/adaptive关闭，109Stopped/Disabled。不安装发布。界面保存/使用基础链路实测通过，重复模式请求、GPU随模式应用/节点编辑、负载稳定性和安装版跨重启仍待。
- 证据 `C:/Users/Administrator/AppData/Local/Temp/XisuraGpuPresetUi-20261016/`：原配置及hash、UIA快照/动作脚本、test-preset、before-use/after-use、ui-hardware-restoration及独立OEM读数、original-config-restored、final-restored-readback/verification；test-config-before-restore为已撤销测试文件。resume-host源码与完整临时构建为后续修复/当前后台保留；历史自动审批拒绝清理未重试或绕过。

- 21:48后续：[相同模式重复写入已修复并实窗复验](2026-10-16-gpu-preset-native-mode.md)，五项针对性回归通过；同一GPU预设应用只有显存指令，无模式指令，模式有效性能状态仍不夸报。原10配置再次精确恢复，最新进程/现场以该报告为准。本文“新问题待修”保留为发现记录。
