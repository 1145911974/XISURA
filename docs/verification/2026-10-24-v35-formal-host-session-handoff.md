# V35正式在线准入与未编辑会话交接缺陷

当前结论：H08b3c已实际启动正式可写后台和最新GUI；在线新会话及V35部分基准捕获成功，但会话交接未完成，不能计为生命周期通过。阶段4整项仍0/6。

## 已运行

- 复用host77/GUI895产物，SHA全匹配。823 host输入仅4客户端文件变化，无host依赖变化；未重建正式候选。
- 标准RunAs执行新的受限host-only观察脚本，未执行旧Start-Host/Run-Stages流程；运行当前正式 `Jiaolong.Service.exe --control-journal-root 原目录 --candidate-stop-file 新C:目录`。先fresh只读，再启动host PID33716，监督进程PID1240；控制pipe可用，原Completed/未决0/字段0。
- GUI PID42220，主页实际显示游戏模式；Begin/Configure生成Active会话 `e7ddb8e4-516a-4f48-8178-d5c5c665624f`，ExitDefaults=null，字段0、未决0，Follow/AUTO均关，无参数编辑。
- 实际AppData自动捕获V35 schema2基准 `C5F155E1C46B413B62E68F01EB41153189377B333AA30CEAA3BE815E03F96E4D.json`，未替换原V39基准。此处覆盖上一单元“实际AppData尚未创建”的状态。
- 首次截图因DPI坐标错误不可用；DPI修正后的主页截图已实际查看，无此前禁止的右下读回提示。未切换显示器/MUX；仅截取现有窗口。

## 本轮执行错误与保持状态

观察脚本六分钟期限过短，在GUI正常退出完成前触发正式正常stop（Exit0）；不是硬件异常退出。托盘正常退出随后因后台不可用超时，GUI保留，原Active/日志保持，没有强杀客户端或改写恢复记录。

本轮fresh-before/after精确对比：设备键相同、模式Balanced相同、CPU完整对象相同、灯光完整对象相同；GPU核心/显存0，127 VF点均0。没有数值测试，不以此证明完整逐请求零写；正式host现有日志没有全量请求审计。

原目录由 `XisuraHomeOnlineAdmission-20261024/read-only-admission.json.JournalRoot` 定位。17保护项中仅原 `client-control-session.json` 随正常Begin/Configure改变；不得将旧17项快照覆盖回Active会话。旧备份、原恢复计划与原journal均保留。新V35基准为有效启动捕获结果，保留供后续验证。

## 已证根因

1. `CaptureClientSessionAsync`保存新会话，却不为未编辑会话持久化当前执行状态/恢复范围。实际Active服务ID `4216d6f3-f534-4209-b86f-3b6d3e59bcc6`、epoch `639284451927748488`；journal仍是旧Completed服务ID `f768cebe-5434-4194-9c4e-3dac9fd392db`、epoch `639283849001929029`。
2. 服务重启生成新ID；旧活GUI保留handle/configured，不重新Begin。Begin/Configure/End均拒跨epoch。恢复worker对仍活客户端不接管；客户端退出后，旧范围也会被严格 `PriorScopeMatches` 拒绝。不能直接重启、伪造进程退出或改ID收尾。

新增隔离测试 `Unedited_capture_persists_its_own_recovery_scope_before_and_after_completed_session_handoff` 首轮RED：Begin/Configure成功但journal.Current=null。真实失败日志/TRX已保留；不是编译失败。

下一：先修新捕获的持久恢复范围（保留严格身份/epoch/归属校验），再解决旧活客户端的正式关闭交接，最后处理本轮原Active会话。未知Fan/OEM合同不放宽；不新开空journal，不清记录，不进入下一数值点。

附件根：`C:/Users/Administrator/AppData/Local/Temp/XisuraV35LifecycleAdmission-20261024`。保留监督脚本、真实前后快照、原/Ready/Active记录、截图、日志及隔离RED证据。后续增量以本报告和CURRENT-TASK.md为准。

## 软件修复与最终验证

- `HomeServiceRuntime.ClientSession.cs`：仅新捕获在Preparing持久化后，以SaveAsync/noMutation写入本服务ID/epoch的零归属journal，再发布内存状态。保留旧完整Fan记录；有旧待办/未完成Fan或内存残留归属时拒绝。未知模式仍标Unknown，不记Confirmed。
- `HomeServiceRuntime.ClientSession.Configuration.cs`：配置前核 `PriorScopeMatches`，堵住journal写失败后Preparing重试绕过；未放宽恢复边界。
- 新增2方法：首次/旧Completed后未编辑捕获、退出目标等现值时跨服务正常恢复零硬件写；journal写失败后Preparing不能转Active且原capture不变。
- 原worker测试仍把公开 `RecoverExitedClientSessionAsync` 当只检查，但当前生产明确执行restore:true；已更新为验证正式恢复CO−30/GPU0、原handle/serviceID/epoch不重建、旧handle拒绝且NoMutation、重跑无写。未修改正式恢复逻辑迁就测试。
- 中间两轮失败保留：一轮误用旧检查契约；另一轮无写fixture仍含VF60=75000，官方退出复位产生1写，现将该fixture先设零匹配测试前提。不是硬件操作，也不据此宣称产品RED→GREEN多处修复。
- 最终 `capture-verified` **5/5，零跳过**：新2＋worker恢复/活客户端保护2＋真实pipe全页生命周期1。相关diff检查无空白错误。独立Sol调用链审查通过，未另跑测试。

上述仅修复以后新捕获缺失恢复范围，**不修复/迁移本轮真实旧Active，不让旧活GUI跨服务直接End**。当前GUI42220仍保留、后台/监督进程已终止、pipe无；下一项是原会话的正式关闭/交接与旧记录兼容。不得手改旧scope、伪造进程退出或新开空日志。

实际AppData新V35基准、旧Active和旧备份均保留；本轮服务/测试产物用于后续交接修复的依赖复用与差异核对，不作为已实机运行的最新修复版。无效DPI截图已检查后删除，保留正确截图及必要回退/审计证据。未安装、发布或提交。
