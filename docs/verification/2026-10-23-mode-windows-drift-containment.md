# 原生模式与 Windows 漂移归属复核

阶段4/7，完整目标 active；生产未改、未操作实机、不安装发布。

## 结论

没有证据说明原生模式写入拥有 Windows 电源方案索引的变化。保留当前 `Conflict/RecoveryRequired`，不将事后读数自动登记为本软件写入，不增加模式专用 Windows WAL。

- `WindowsHomeHardwareProvider.cs:485–512` 的模式路径只调用 MI WMI 写入／回读模式字节；`PersistNativeModeRecovery` 记录原值／目标／观察值。
- Windows 索引写入走独立 CPU tuning 路径，`PrepareWindowsWriteAsync` 仅捕获相应 CPU 计划。这不证明固件绝不产生任何副作用，但不足以把相邻 OS 变化归属给模式命令。
- 上轮已登记 `windows-mode-recovery-review.md` 是待证假设；其“模式可能导致 Windows 恢复缺口”的归属推论经 root 与原审阅者复核后撤回。本报告补充结论，不改旧附件 SHA。

## 隔离证据

新增 `ClientSessionExitRecoveryTests.ModeWindowsEffects.cs` 两个方法，真实 runtime／journal／退出计划，fake 硬件：

1. 模式切换期间注入未归属 AC 频率变化：退出拒绝覆盖该频率／模式，保留未决；外部准确对齐原频率后，同一退出父任务成功恢复原模式。
2. 恢复原模式期间注入未归属 AC 频率变化：模式步骤 Verified，频率步骤 Conflict；外部准确对齐后，同父完成，不重写已验模式。

最终 **2/2，零跳过**；790输入运行中未变。只证明未归属漂移保留及恢复续接，不证明任何固件副作用已被本软件认领／恢复。

最初两个“注入后必须自动恢复”的用例均失败；其归属前提未获生产依据，不能称为产品 RED→GREEN 修复。原失败源码及 TRX保留。最终用例一次误将非空 `int` 当 nullable 导致编译错误，修正后通过；失败源码／日志同样保留。

## 边界与接续

818项既有执行清单 SHA／大小全部仍匹配；19候选产物未变化，无需重建 host／GUI或重复导航。新增测试源码、Service.Tests DLL及当前 Service DLL冻结3件；17准确原件仍匹配 FanLiveAdmission/boundary.json 的 After。

Windows 此疑点已收口，不再据此排队模式恢复改造。实际自动切档仍受 SPL三路／OEM保存字节／CMEN准确恢复合同约束，Fan实机效果仍待；保留用户既有模式／GPU／灯光验收。下一SET-01主动自启开关：鲜读任务／Run原态→正常RunAs候选开启→独立XML→立即关闭复核，不运行任务／登录／重启；已过数值及本轮漂移用例不重跑。

缓存：`C:/Users/Administrator/AppData/Local/Temp/XisuraModeWindows-20261023`。保留失败、最终运行记录和3份冻结用于追溯；未生成发布包，无新增可清理的一次性截图或下载，不重试已被拒清理。
