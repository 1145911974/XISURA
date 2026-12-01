# 连续请求后的末次未决恢复

2026-10-20 17:22；仅测试新增，生产代码未改。证据根：`C:/Users/Administrator/AppData/Local/Temp/XisuraRepeatedKnownRequests-20261020/`。

当前公共 managed 请求在硬件 gate 内再次执行 `CheckPersistedAdmissionAsync(blockAnyPending: true)`；已有任意 unresolved 时返回 RecoveryRequired / NoMutation / writeAttempted=False。连续成功请求不积累 unresolved。恢复端的单未决限制不能据此解释为“不支持连续成功操作”。多个历史或损坏未决仍不自动恢复，保留原案；未证明旧版本存在合法多父 producer。

新增 `ClientSessionExitRecoveryTests.RepeatedKnownModeRequests.cs`，经真实 Publish/Apply 入口及 fake 硬件执行：

1. 同会话两次独立请求成功，各自验证 AC/DC/CO 确实改变且 unresolved=0。
2. 第三次切模式后 CPU batch 部分失败，由真实 producer 写入唯一未决；检查 parent、owner、设备、epoch、服务与客户端会话、模式 Before/Target/Observed。
3. 第四次请求拒绝，写计数和原 journal 字节不变。
4. 新 runtime 的公开恢复入口确认原客户端已退出后，恢复到初始 Turbo / AC与DC 4700 / 原 CO，字段和未决清空，原会话 Completed。未编辑 JSON 伪造合法日志。

命令：`dotnet test tests/Jiaolong.Service.Tests/Jiaolong.Service.Tests.csproj -c Debug --no-restore --filter <test-run.json中的4方法> --logger trx --results-directory <证据根>`。持 `Local\Xisura-release108-build` mutex，TEMP/TMP 显式 C:。TRX 独立解析为4/4 Passed、0跳过：新增连续请求、原 known-mode 批及 owner/target 篡改拒绝、真实 automatic 灯光归属重启恢复、required-session 冻结门。无必要生产修复，不扩恢复协议。

8产物只有 Service.Tests.dll 更新，其余7项哈希一致；原40源码一致，新增测试后绑定41份相关源码。14份实际配置及原三份恢复日志逐字节哈希不变；原会话 `25c6e53f-73b6-49af-bb9a-302b8bcdb007` 仍 Completed / 5 Verified / 字段与未决0，当前归属空。候选进程0，109服务 Stopped/Disabled。本单元未启动硬件 host/GUI、未调实机数值，不替代实机效果证据；未改生产程序，无须重复已有实窗验收。

边界勘误：`XisuraSettingsTray-20261020/connected/final-boundary.json` 实际是继承的03:45副本，不能作17:07最新 journal 哈希依据；同目录 checkpoint 的25c6会话摘要经本次原始日志复核一致。当前后验改用本单元 `after-boundary.json`，原三份日志未重写。17:03完整硬件独立采集仍为最近实机证据，本单元的新文件时间不是新硬件采集时间。旧附件保留，不覆盖或伪造。

证据 E-1188–E-1198。TRX、原始日志、前后边界及manifest为复核保留；未生成导出包或截图，无新增可弃交付物。当前合法连续请求缺口已补；历史多未决、旧自动快照语义、未知协议、FAN-07行为证据、SET-03实际图标及最终用户实物/总验收仍保留。阶段4整体未通过，不安装发布。
