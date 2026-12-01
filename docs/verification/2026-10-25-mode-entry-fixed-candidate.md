# 模式入场修正版候选：已运行，待实机退出复验

当前阶段4：**1/6**；H08c仍10/18流程观察。原故障及恢复见[修复报告](2026-10-25-mode-entry-exit-conflict.md)。

- 源码输入1321项；相对上轮仅Control.cs、fixture两修改及ModeEffects、ModeEntryEffects两新增。独立测试10/10通过。
- 启动输出967项；原GUI895文件无变化，新Service72文件。7个本项目程序集的DLL/PDB共14项重建差异；7个程序集名称/版本/公钥身份一致，输入差额已核对，未变更协议或GUI源码。第三方、配置及exe无差额。
- 旧会话17文件边界和准确恢复证据已冻结。沿用原JournalRoot，未清空待办；新启动前必须验证旧Completed、17/17 Verified、GPU ready、无ownership/unresolved及无控制进程/pipe。
- 修正版正式Service PID31636，出生filetime134374107628645677；GUI PID36948，出生filetime134374107635519096；启动监护PID34008。
- 新session`007738be-eed3-4d05-bfb8-0232f959790b`，epoch`639285339634685776`，Active。GUI无验收预览参数，exitDefaults=null，所有跟随及AUTO关闭。
- hello/getDeviceState绑定通过，启动前/启动后13组原值比较全部一致；主页截图已由主对话查看，游戏模式选中。未执行模式按钮或其他调参测试。
- 已请求用户仅点办公主按钮后托盘退出；反馈及退出后的独立准确恢复核对待完成。出现异常保留原会话并优先收尾，禁止启动另一候选覆盖。

证据根：`C:/Users/Administrator/AppData/Local/Temp/XisuraModeEntryEffects-20261025/candidate-admission/`；候选Service位于该根上级`bin/Jiaolong.Service/debug_win-x64/`，保留用于当前验收。原GUI沿用`XisuraNativeRollbackIntegration-20261025`有效产物。

构建对象和重复测试输出清理命令被自动审批以`blocked by policy`拒绝；未绕过或重试，生成缓存暂留。当前运行候选、TRX及原恢复材料必须保留。不安装、不发布。
