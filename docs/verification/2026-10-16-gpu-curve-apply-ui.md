# GPU曲线实窗应用与成功反馈修复（2026-10-16 22:22）

- 22:03首次实窗：当前电脑→手动→950mV节点75→76MHz→更多/应用调整，实际曲线与直接NVAPI读回一致。但成功反馈“已提交1项；未提交项：无”被PagePresetToolbar.IsFailureFeedback的“未提交”误判为失败，弹“操作未完成”；ApplyGpuPresetAsync等待弹窗关闭，页面维持禁用。不是硬件写入失败。
- 首次试验工具拒绝继续操作禁用控件，受保护IPC恢复原127点曲线；独立读回、相邻参数、10原配置哈希及空恢复归属通过。关闭误报弹窗后控件立即恢复，实窗因果确认。原始trial-report为失败证据，不覆盖。
- 最小修复仅GpuWorkspaceV2.Presets：无跳过项时调用ShowTransientStatusAsync显示“已提交N项”；有跳过项仍经ShowStatusAsync错误路径。真实失败/未知状态和通用失败识别不改。排查期间临时日志已完整撤销；HomeControlSession与排查前精确哈希一致。
- Release编译0警告/0错误；现有Advanced_curve_edits_a_draft_and_has_an_explicit_verified_factory_restore与Wider_offsets_survive_balanced_baseline_presets_and_command_bounds两项通过。红绿实窗回归检查实际曲线、误报弹窗和控件恢复，非仅源码字符串检查。
- 22:14:44系统重启，User32/1074显示开始菜单发起，用户明确确认主动重启。此前替换/复验命令未启动，未重发历史操作。重启后只读基线变为Turbo、紫色灯光及新的功耗读数；保留该现场，不恢复旧游戏/黄绿色。CO仍8核-50、AC/DC4700，GPU核心/显存0/0。
- 22:21修复候选实窗：950mV节点75→76→75MHz，两方向都用“应用调整”，独立直接NVAPI各阶段与IPC曲线全表一致；原厂签名DLL核心/显存始终0。UiApplied/UiRestored/RestoredBaselinePassed均true，FallbackRestore=null，最终无错误弹窗且三模式按钮enabled。
- 127点完整曲线恢复；本轮前后CPU全参数、Turbo模式、Hybrid、强冷/快捷设置及紫色常亮/亮度3/Logo开/速度1一致。10原配置哈希全一致，持久Fields空/Unresolved空。该host累计4条SetGpuVfCurveCommand，前两条首次应用/备用恢复，后两条修复后UI往返；无原生模式/CPU/其他硬件命令。109Stopped/Disabled。
- 当前host **13220**：GpuPresetModeFixRestoredHost原out；客户端 **18992**：`C:/Users/Administrator/AppData/Local/Temp/XisuraGpuApplyDiagnosticsCandidate-20261016/bin/Jiaolong.ControlCenter/release_win-x64/Jiaolong.ControlCenter.exe`。原40284/13028已随用户重启结束。host复用GpuJournalHost原持久隔离journal，启动先核对身份/字段空/未解空，无重放/性能worker。
- 证据根 `C:/Users/Administrator/AppData/Local/Temp/XisuraGpuCurveApplyUi-20261016/`：根trial-report/post-fallback/after-dismiss为失败与因果证据；**fixed-roundtrip/trial-report.json、before/during/after及-oem、after-config-hashes、final-ui**为通过证据。直接NVAPI读取禁写、独立于后台缓存，但共享产品解析代码，不宣称第二厂商VF实现验证。
- 当前候选构建用于继续验收；原源码精确副本、原配置与小型日志/脚本为复核回退保留。未创建安装包/截图；历史被拒清理不重试。未运行游戏、跑分、轨迹、睡眠、显示切换或稳定性负载；GPU跟随/曲线重置及其他总账缺口保留，不安装发布，完整目标active。
