# AUTO-11：后台应用按当前用户及Windows会话隔离

2026-10-28；固定79项：完成31、未完成48（39.2%），本轮新增闭合0。修复真实输入采集缺陷，不宣称完成AUTO-11全部调度/恢复验收。

## 根因与修复

`AdaptiveRuntimeSignals.ReadRunningExecutables`原枚举全机进程，仅按名称匹配。`AutomationWorkspaceV2.Service`把名单提交服务，Worker的RequireActivity=false规则直接匹配名单；其他用户/会话的同名进程会造成误触发，当前用户退出程序后也可能继续命中。

只修改该共享采集入口：先限定当前Session，再用query-only进程句柄核对映像名及同句柄Token SID/Session。无法读取候选归属时返回null，不伪装成已运行或可信空名单；现有上下文协议将null判为ApplicationContextAvailable=false，不累计应用候选。名称仍忽略大小写、去重，不改现有规则合同。

全Process数组外层finally统一Dispose，涵盖提前返回；原生进程句柄、Token、WindowsIdentity分别using释放。不新增依赖、不改IPC权限、不改硬件调度或已应用配置。

## 真实证据及回归

证据目录：`retained/2026-10-28-auto11-process-scope/`。

- RED：实际交互Session请求services.exe与自身测试进程，旧代码返回2项，应只含自身；scope-red.trx保留原失败。
- GREEN：系统Session0排除、自身保留、名称去重及空候选通过。
- 真实Token：本进程句柄分别核对正确SID/Session、错误SID、错误Session；无效句柄返回null。没有创建其他用户或修改ACL。
- 真实启停：C盘Temp唯一名称的cmd.exe生成副本，以Hidden无窗口、stdin等待方式启动，不造负载；启动前[]→运行时唯一名称→stdin正常结束后[]。副本已删除，无该类进程/文件残留。
- 最终GUI相关5/5、Service相关5/5，零失败/跳过；scope-identity-final.trx及scope-service-regression.trx。服务回归覆盖CPU/GPU活动派发、停用停止采样、会话owner/epoch及未知输入；其硬件provider为隔离fixture，不冒充实机调度。
- 最终GUI/测试Release实际构建通过；GUI DLL SHA `050073619258D00A6D861833B98E873C3AAB541834EF98E283D051F668A40690`。未启动GUI或修改硬件/偏好；未安装、提交、推送或发布。
- 独立窄审确认调用链、未知传播、PID身份核验及提前返回资源释放；最后Token判断提取再次由主对话测试验证。

测试GUI bin/Release为生成物281,790,136字节（268.7MiB）、无跟踪文件/reparse/运行测试进程。删除命令被自动审批`blocked by policy`拒绝，未执行；输出暂留，不换工具重试。同轮唯一名临时副本的正常测试清理已成功，不涉及被拒输出路径。

## 仍缺

实际多用户会话切换未执行；Token谓词验证与真实Session0排除不可外推完整多用户实机调度。AUTO-11的真实活动阈值、跨native/硬件目标、停止/恢复仍Open。PPT65→120→65事故未归因，其他硬件验收继续暂停；不重复已有45次稳定采样。新版整体冻结/实机运行/安装发布仍由EXT-08统一验收。
