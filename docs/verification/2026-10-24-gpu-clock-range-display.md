# GPU-02 支持范围显示：真实 RED/GREEN

阶段4/7；本机 V35 / EC0.35 / 7745HX / RTX4070。仅显示缺陷闭合，锁频功能未通过。

- 原因：`--query-supported-clocks=graphics` 得到驱动支持包络，不是当前锁定范围。只读分支提前返回，留下 XAML 示例 2280 与 1800–2685 MHz。
- 改动：仅 `GpuWorkspaceV2.Clock.cs`、`GpuWorkspaceV2.xaml.cs`、`GpuWorkspaceV2.Presets.cs`。当前电脑隐藏示例输入/滑杆，现有状态行显示“支持 210–3105 MHz · 当前上限未知”；预设草稿恢复编辑控件。服务、契约、范围与权限未改。
- RED：旧候选实际窗口保留示例值，断言按预期失败；原截图/回包/正式退出/后验保留。旧三源码冻结；811 输入逐项以原冻结字节复核。
- GREEN：新候选实际窗口和 UIA 均显示正确范围/未知上限，示例值不再出现；根代理已查看截图。独立 System32 nvidia-smi 前后同 UUID、范围 210–3105。四份独立捕获的锁频 capability 均 Readable=false/Writable=false、nvidiaSmiRangeOnly。
- GUI/host 构建均成功，0警告/0错误；811 输入仅上述3项变化。972 运行依赖、821 执行输入通过哈希核对，26程序集/PDB另存冻结字节；没有新增测试方法。
- 两轮均只读检查，无参数编辑。正式托盘退出；完整 controls（仅移除 GPU/模式观察时间）、Windows、OEM 前后相等；14配置保持，3真实 journal 正常前进；Completed，无恢复错误。最新17边界：`XisuraGpuRangeDisplay-20261024/green/final-boundary.json`。
- Sol 静态复核未发现必须修复项；空值回调不触发 dirty/写入，预设加载保护保留。**限制**：首帧与预设编辑→返回的视觉分支未作实窗验收；不能据此标通过。真正锁频 getter、安全写入及精确恢复仍待，不解锁、不扩滑杆、不重复既有偏移点。
- 生成中间目录 `artifacts/obj`（517文件/19,463,803字节）清理被自动审批以 `blocked by policy` 拒绝，无删除；禁止重试。新候选/冻结程序集、截图和输入清单留作复用与验收证据。

证据根：`C:/Users/Administrator/AppData/Local/Temp/XisuraGpuRangeDisplay-20261024`。计划：`docs/superpowers/plans/2026-10-24-gpu-clock-range-display.md`。下一 HOME-06/07 独立验收范围；70ID、阶段6/7及用户总验收保留，不安装发布。
