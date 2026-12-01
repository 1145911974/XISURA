# CPU-08：预设“沿用 BIOS”保存意图

阶段4/7，CPU-08软件残项；H08b3在线准入仍待，不改变主队列。未调实机数值、安装或发布。

| 子步骤 | 结果与边界 |
|---|---|
| S0 合同/根因 | 旧10/23实窗只证当前电脑编辑方式。预设分支使用ReadLiveDraft判断已编辑字段；SelectCurveMode清除数值编辑标记，单选BIOS无法进入保存目标，原曲线意图被保留。静态调用链确认，未称旧GUI已复现 |
| S1 最小修复 | 增加独立模式编辑标记及预设目标投影；显式BIOS进入保存目标，ApplyDraft清标记。当前电脑仍用ReadLiveDraft；仅选全核/逐核不生成数值请求 |
| S2 隔离验证 | 新增2方法；最终连PartialPerformanceSaveTests的2方法、CpuCurveModeTests的6方法，共10/10、零跳过 |
| S3 实际窗口 | 普通候选打开主页/CPU页、截图检查、正式托盘退出；未接后台，17原件及备份SHA保持。不是控件保存事件往返或实机应用验收 |
| S4 待验 | 最终候选控件“管理预设→选BIOS→保存→重开”事件链仍待。硬件旧CO有效证据沿用，不重复调参；H08b3/c及总验收仍待 |

实现：`PerformancePresetProjection.AdvancedEditTarget`仅在显式BIOS选择时添加非数值模式意图；高级控件`ReadPresetEditDraft`仅供预设分支使用。既有数值留在草稿；命令工厂依BIOS模式禁止全核、逐核及legacy CO请求，不撤销现有硬件偏移。

保存测试分别覆盖旧载荷及partial/SettingRequests：真实MergeDraft→SaveAsync→新store实例LoadAsync→ReadDraft→命令生成。重开保留BIOS及原−12草稿；全核/逐核/legacy CO命令为空；原PBO草稿2保留，partial中未指定的PBO不升级为写请求，SPL仍Keep。另一方法检查AllCore/PerCore/未改模式不从空数值编辑产生目标，混合PPT编辑不丢失。

RED：新增helper的无行为stub下2/2失败；不是旧生产方法的运行复现。GREEN及补partial断言后的最终结果均10/10。最终824输入SHA一致、895 GUI产物登记；GUI全部产物时间早于已观察启动，最终构建仅测试变化，实窗仍适用。未修改服务或硬件协议。

root完成实现/测试/实窗/保护核验；Luna只读核旧合同，独立Sol核保存、partial/legacy、标记重置与live边界，通过。审查不替代控件事件或硬件验收。

附件：`C:/Users/Administrator/AppData/Local/Temp/XisuraCurvePresetMode-20261024`。保留RED/GREEN/TRX、三生产原件、最终源码、候选依赖和文档快照供回退/后续联调；不覆盖旧附件、不重试此前被拒的清理类操作。`index.csv`及本单元账本登记号见`registration.json`。
