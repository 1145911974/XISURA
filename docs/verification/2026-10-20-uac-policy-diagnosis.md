# 无UAC提示的设置依据

2026-10-20 20:01:20，只读查询；用户要求寻找其他方案或拉起UAC。

- 当前为内置Administrator账户；EnableLUA=1、FilterAdministratorToken=1、ConsentPromptBehaviorAdmin=0、PromptOnSecureDesktop=0、ValidateAdminCodeSignatures=0、EnableInstallerDetection=1。未改任何值。
- 微软定义ConsentPromptBehaviorAdmin=0为Elevate without prompting。因此此前将“是否看到UAC”作为关键分诊条件不足，现明确纠正；不应继续要求用户重启直到出现弹窗。无弹窗本身既不能证明提升成功，也不能证明失败。
- 19:54独立实际令牌证据仍有效：新桌面、代理、终端全部Elevation=0/Type3。该事实独立于弹窗策略；应用启动链未提升的具体原因仍未确定。
- 开始菜单条目显示名ChatGPT，AppID=OpenAI.Codex_2p2nqsd0c76g0!App。AppModel-Runtime/Admin事件201确认19:51:31启动PID25132，211为加入桌面AppX容器；均信息事件，不能称激活报错。Operational日志不存在。
- 不通过修改UAC或替代启动通道绕过原工具审批拒绝；本轮未调用RunAs、未启动候选/探针、未修改硬件/配置/系统策略。当前接口没有可调用的提权审批入口；实际集成仍待具备允许的执行环境，不能算通过。
- 只生成本诊断文档，无构建/临时日志待清理；完整目标及所有待验保留。当前任务撤销“再次重启/等待UAC”建议。

依据：[Microsoft UAC设置表](https://learn.microsoft.com/en-us/windows/security/application-security/application-control/user-account-control/settings-and-configuration?tabs=reg)。原始命令输出已留在本聊天工具记录，未重新采样硬件或文件总账。
