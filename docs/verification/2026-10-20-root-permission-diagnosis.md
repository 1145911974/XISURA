# 主对话：候选启动权限排查

2026-10-20 19:29。用户要求由主对话直接解决，暂停Luna分派；未启动候选或硬件探针，未调参、构建、安装或发布。

## 已确认

- 当前执行进程通过WindowsPrincipal.IsInRole(Administrator)实测false，属于普通权限令牌。
- 本地Codex配置为approval_policy=never、sandbox_mode=danger-full-access；项目trusted。文件完整访问不等于Windows管理员令牌。未修改这些设置或系统策略。
- 已核原始rollout第29040/29042行：被拒外层命令包含两个Start-Process -Verb RunAs，拟分别启动Start-Host.ps1和Run-Stages.ps1；工具在CreateProcess阶段返回Rejected/blocked by policy。没有Windows子进程退出码或UAC拒绝证据。
- 因而“普通令牌”与“命令审批拒绝”是两个已知事实；尚不能证明前者就是后者的触发原因。原审批未给更细原因，不宣称已解决、不换API绕过。
- 19:29鲜核14配置及原三日志哈希完全不变；候选/构建/测试进程0、控制pipe不存在，109服务Stopped/Disabled。

## 正规环境配置及后续门槛

[OpenAI官方Windows说明](https://learn.chatgpt.com/docs/windows/windows-app#run-commands-with-elevated-permissions)说明，需要管理员命令时由用户以管理员身份启动桌面应用，代理继承令牌。该操作只能解决管理员令牌配置，不能据此断言自动审批会放行。

用户重开后，主对话先重新验证令牌、第三方控制占用、14配置/原三日志及当前产物；仅在执行策略允许时继续候选集成，先取得新鲜独立硬件基线，不沿用17:03样本、不直接调数值。被拒启动动作若仍不允许，保留阻断并报告具体拒绝，不改审批配置、不用其他进程/计划任务绕过。

主目标工具本轮实读仍blocked；不新建较小目标替换，不以本次环境诊断冒称实机集成通过。完整70ID、协议及恢复依据缺口、最终实物和发布门槛全部保留。
