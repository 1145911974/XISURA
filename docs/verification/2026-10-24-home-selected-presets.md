# HOME-03当前选槽与有效意图区分

本轮只读原配置并核17保护文件SHA不变；无硬件读取／调参、无GUI、测试或构建。证据：`C:/Users/Administrator/AppData/Local/Temp/XisuraHomeSelectedPreset-20261024`。

- 当前4页Follow及AUTO均false；Custom1/2/3记忆槽均2，UserModified=false，Revision=2，磁盘旧factoryRevision=2026-10-10.control-v3；原CustomBaseModes为office/gaming/turbo。
- 磁盘旧Settings含CO Set −30及Boost Set，不能据此认定当前客户端实际会提交这些值。ControlPresetStore.cs:138-141调用DefaultControlPresets.Complete(resolveFactory:true,baseline)，PublishAsync:267-271重新Load各槽；加载可在内存重解factory，而不改原文件。
- DefaultPerformancePresets.cs:60-113在slot2有完整SchedulingBaseline时先全Keep，再按可信能力构造本机基线Set；NativeModeFor:452-453也优先使用baseline.NativeMode。因此旧磁盘mode/payload/Settings均不能代替提交前有效envelope。
- 显式未修改slot2缺SchedulingBaseline会被PresetCatalogController.cs:347-349提前拒绝。默认槽2可能是准确同值应用，不能把不变误报为切换失败，也不能把它当所有槽实际效果验收。

下一获取当前客户端Complete后的实际CPU envelope（key/revision/各Set、Official、Keep）和fresh SchedulingBaseline，核无活动Turbo分支、准确试前值及独立恢复。不能直接按磁盘旧CO−30发命令，不能为制造测试差异修改用户槽；不重复已过隔离方法。HOME-03实机与一般持久恢复仍待，阶段4/7、目标active，不安装发布。
