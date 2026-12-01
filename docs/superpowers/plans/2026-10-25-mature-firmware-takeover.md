# 成熟项目固件接管执行计划

**目标：** 按用户确认的固件接管标准继续阶段4，保留全部已知数值恢复要求。

**架构：** 优先使用现有原生模式、会话恢复、风扇释放链；只修真实调用缺陷，不为普通8槽接通无关OEM写入stub。源码不变则复用已冻结正式候选。

**依据：** [确认设计](../../progress/designs/2026-10-25-firmware-takeover-recovery.md)。工作树release108；本机V35；阶段4仍1/6。禁止项、硬件授权边界、逐点立即恢复和最终验收前不安装发布继续有效。

## 执行单元

- [x] 固定两个新同机型来源提交，区分上游验收脚本与产品退出钩子；不运行外部代码/安装器。
- [x] 三路复核：普通native槽走`HomeServiceRuntime.Control.cs:99–115`→`SetPerformanceModeCommand`→provider method8；退出走`ClientSession.Exit.cs:228–244,394–427,540`恢复mode后刷新已知CPU期望并继续恢复，不依赖OEM writer。
- [x] 无写入鲜读：设备V35/4070，Balanced/PPT120W/八核CO−50/AC-DC4700、Boost2/2/停泊100-17；固定橙色/亮度3；GPU127节点零偏移。17恢复文件SHA保持，无unresolved。只证明当前状态，不算新槽验收。
- [x] 真实模式退出缺陷已最小修复；最新ModeAckFreshness后台及原NativeRollbackIntegration GUI正常启动，原Completed/全部Verified、无pending/owner、AUTO及四Follow关已核。新运行目录独立，未覆盖旧失败证据。
- [x] 主页主模式办公后独立核对三个PM限值及ownership，真实托盘退出17/17、HostExit0，最终13组原值一致；同产物只读重开无旧待办重放，正常退出5/5、HostExit0、13组保持。仅此单点通过，不计Office:1槽。见[实机证据](../../verification/2026-10-25-mode-ack-freshness-lifecycle.md)。
- [x] Office:1单槽流程观察及立即恢复完成：独立13/13、HostExit0；仅Partial，不宣称全部硬件效果。
- [x] Office:3、Custom1:1/3、Turbo:1/3、Custom3:1/3逐点流程观察及立即恢复完成；各13/13、HostExit0。Office:3原监护失败及显式Set意图补审保留。H08c18/18仍为Partial；末槽后只读重开60597016、无待办重放、5/5、HostExit0及13/13完成。见[逐槽](../../verification/2026-10-26-native-slots-observation.md)及[最终重开](../../verification/2026-10-26-native-slots-final-reopen.md)。
- [ ] 风扇实际通道：查明既有1060/映射失败的具体原因，优先已有WMI及成熟EC释放路径；新标准只取消隐藏原字节要求，不授权扫描寄存器/重试未知写。先通道可用，再Auto/固定/曲线/全部跟随停止。
- [ ] OEM三控件保持只读，独立解决SPL/SPPT有效读回和编辑不变主模式；PM540105缺少OEM SPL，不引用保存字节或其他版本表冒充。生产代码确需变更时先RED、最小修复、≤10关键测试、构建受影响产物并实际运行。
- [ ] 汇总六项完整状态、实体待验与用户总验收；不跳到安装发布。

**复用候选：** `XisuraModeAckFreshness-20261025/bin/Jiaolong.Service/debug_win-x64`；GUI `XisuraNativeRollbackIntegration-20261025/artifacts/bin/Jiaolong.ControlCenter/debug_win-x64`，均位于C:既有Temp根下。下一槽入场prior为`XisuraModeAckFreshness-20261025/reopen-admission/latest-gui-admission/completed-boundary.json`（原sessionae41c603、5/5）；新候选一旦Active，恢复必须沿用新会话，不能按旧Completed另启。

**本轮证据：** `C:/Users/Administrator/AppData/Local/Temp/XisuraMatureAdoption-20261025`。只保留源码节选、固定提交、审查和鲜读；未产生构建缓存，无需清理既有候选。
