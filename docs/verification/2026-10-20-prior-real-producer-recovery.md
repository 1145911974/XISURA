# 真实自动归属与已知混合批：重启恢复证据

4方法最终通过；仅新增测试，没有修改恢复器或放宽生产校验。全部在独立C盘fake硬件/原案fixture运行，不操作实机。

- `XisuraKnownPriorRecovery-20261020/prior-real-producers-final.trx` 4/4：真实自动producer正常及未决灯光归属恢复、NativeMode＋CO/Windows混合批及篡改拒绝、灯光无会话/冻结拒读、自动worker冻结后零硬件探测。
- 自动测试使用原`AdaptiveAutomationHardwareProvider.ExecuteAutomaticCommandAsync`，以实际自动目录owner发布预设，再执行`ControlOrigin.Adaptive`请求。命令不提供ClientSessionId，生产admission归入当前会话。断言持久化用户SID、会话ID、硬件epoch及Adaptive origin；正常写入和已知RGB部分写入失败分别重启恢复，原client会话Completed、归属字段/未决清零。
- 纠正旧计划假设：`adaptive:<SID>`是目录发布owner，不是当前自动硬件字段owner。没有造该别名的“合法硬件归属”日志来通过测试。
- 已知混合批沿PublishPresetCatalog→ApplyControlRequest实际producer：Turbo→已确认Balanced，再中断CO/AC/DC/boost批。核对原单父NativeModeAttempt和目标、SID/会话及CPU batch.NativeMode=null；恢复Turbo、原CO/频率、Completed/字段0/未决0。owner或target篡改时RecoveryRequired，零额外写入、无新恢复计划，原journal字节不变。
- 此处“已知”限定为整机模式及本次归属CO/Windows字段。payload中85/55/65是完整预设格式所需参考值，Settings不设置温度/SPL/SPPT/PBO，实际CPU计划也断言这些为空；不能当成未知OEM读数或恢复证明。
- 保留首次编译错误（错误读取FieldExecutionState不存在的属性，改用持久化RecoveryScope）；两轮无效preset payload失败（null方案/基本参考值）及修正后通过。生产PresetValidation未改。原四方法先通过后，自动测试再加强为真实Adaptive请求/未决分支，最终联合4/4。
- 独立自动快照的crash-pending/override语义、历史多父、未知OEM/PBO、实机真实触发仍未因此闭合；不声称所有自动化重启情形支持。

当前构建仅Service.Tests DLL更新；其余七项原产物均核对原哈希不变。当前源码/产物、原权威及十配置一致性由本目录build.json/sources.csv/checkpoint.json登记；必要候选、失败与验收证据保留，无安装发布。
