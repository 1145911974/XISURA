# 管理员启动后的实际令牌

2026-10-20 19:49，主对话只读诊断。用户确认：对Codex桌面应用选择管理员启动，但未出现UAC。

- 新桌面主进程ChatGPT.exe PID8944，19:41:48启动，父进程Explorer PID16116；其代理codex.exe PID13748/31776和执行终端均为TokenElevation=0、TokenElevationType=3（Limited），令牌读取错误码0。不是仅凭终端权限推测桌面权限。
- 原始元数据：`C:\Users\Administrator\AppData\Local\Temp\XisuraLegacyAdmission-20261020\admin-inheritance.json`。保留供下一次启动对照；未生成构建产物。
- 应用包runFullTrust不等于管理员。微软文档将full-trust应用描述为mediumIL；allowElevation说明针对自动提升，不能凭其缺失推断手动管理员启动必定不可用。当前仅确认实际令牌未提升，未确定启动路径失效原因。
- 下一正规步骤：用户完全退出Codex桌面应用后，从开始菜单选择以管理员身份运行；重开后先检查实际令牌。不改UAC、注册表、包清单或审批设置，不用替代进程绕过原拒绝。
- 19:44已核70项文件哈希一致；19:49未重跑硬件探针或文件总账，不将旧17:03硬件样本当新基线。未启动候选、调参、构建、安装或发布。
- 19:49主目标工具实际返回paused，覆盖旧快照blocked；此为工具状态记录，未调用工具更改状态。完整70ID、阶段4待验与历史约束保留。
- 原18:04候选启动命令仍是CreateProcess前自动审批拒绝：blocked by policy，无更细原因。此次没有重试该命令；普通令牌不能被认定为审批拒绝原因。

官方依据：[OpenAI管理员启动说明](https://learn.chatgpt.com/docs/windows/windows-app#run-commands-with-elevated-permissions)、[Microsoft应用能力声明](https://learn.microsoft.com/en-us/windows/apps/package-and-deploy/app-capability-declarations)。
