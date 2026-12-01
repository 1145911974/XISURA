# H08a：在线联调前的原会话与入口检查

2026-10-24，阶段4/7 active。仅读取既有文件、进程、服务及当前进程令牌，无硬件访问、无构建/测试、无host启动或提权尝试。

| 小步骤 | 新鲜检查结果 | 证明边界 / 下一步 |
|---|---|---|
| 原恢复记录 | 原capture Completed、退出计划5/5 Verified、journal未决0/字段0/native owner空 | 没有待处理的旧恢复归属；不是最新硬件值 |
| 文件保护 | 17原文件与各自备份SHA仍一致 | 未修改原配置/原日志，不另开空日志 |
| 在线入口 | 候选进程0、IPC不存在；旧JiaolongControlService为Stopped/Disabled | 当前没有可接入后台；未启动旧服务 |
| 执行权限 | 当前agent进程管理员token=false | 仅说明本进程，不能推断用户没有以管理员启动其他程序 |
| HOME-03基准文件 | 新鲜扫描仅1个schema1/V39身份文件，没有V35基准 | 当前代码允许按fresh V35快照独立捕获schema2；不能把V39文件迁移冒充V35，在线捕获/Complete仍待 |
| 已有拒绝 | 既有管理员host启动审批拒绝未重试、未换通道 | H08b在线联调尚未执行，不将前检当联调或实机通过 |

证据：`C:/Users/Administrator/AppData/Local/Temp/XisuraHomeOnlineAdmission-20261024`，`entry-state.json`、`read-only-admission.json`、`baseline-identities.json`。记录原权威目录、全部保护文件/备份SHA及基准文件身份/SHA，`Inspect.py`可复核前两项检查范围，禁止覆盖已有结果。

root核源码：`HomeControlSession.cs:96,539–541`仅返回匹配identity的基准，刷新时allowPartial:true；`DeviceSchedulingBaselineStore.cs:28–74`按身份指纹查/建文件并拒绝错身份；`PresetCatalogController.cs:368`对未修改slot2缺基准仍前置拒绝。本次没有新的无host可完成的HOME-03前置缺陷，不修改正确身份隔离，不重测已过单元。

H07混合失确认新1+旧3最终4/4及来源冻结沿用[报告](2026-10-24-compound-fan-confirmation.md)，不重复构建；GUI/host输入产物已核一致，本轮未再运行。H08b须有合法可用后台才做在线查询；逐槽/子档的硬件效果及立即精确恢复仍待，Fan/OEM等协议门不解除。无新审批问题要求用户处理；目标继续active、70ID/Gates保持，不安装发布。
