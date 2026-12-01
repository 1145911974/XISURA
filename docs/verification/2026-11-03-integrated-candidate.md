# 默认自包含构建与候选依赖一致性

2026-11-03；仅源码修复、Release构建及软件回归；未启动GUI/候选后台、操作硬件、安装或发布。固定79项仍完成31、Open48，39.2%，本轮闭合0。

## 根因与最小修复

初始GUI输出的Automation/Diagnostics仍是旧SHA，与Service不一致。同步构建后检查runtimeconfig，又发现GUI和Service均为framework依赖型，未包含自带.NET运行时。`Directory.Build.props`按OutputType设置SelfContained时，项目尚未声明WinExe/Exe；本工作树固定SDK10.0.302最终把空值推断为false。

三个产品配置改动：移除props过早的SelfContained规则；GUI、Service各在项目PropertyGroup加`SelfContained`空值条件默认true。保留显式false覆盖，不修改项目引用安全校验，不把其他工具或测试项目改成自包含。既有正式安装包采用什么发布参数需独立证据，本结论不倒推113正式包有缺陷。

## 原件与验证

所有脚本、TRX、前态runtimeconfig与审计位于[retained/2026-11-03-integrated-candidate](retained/2026-11-03-integrated-candidate/)。原始初轮文件未覆盖。

| 检查 | 初轮 | 修复后 |
|---|---:|---:|
| GUI/Service默认true及显式false覆盖 | 2/4；两个默认值实际false | 4/4 |
| GUI Release | 成功 | 成功，0警告/错误 |
| Service Release | 未新增构建 | 成功，0警告/错误 |
| ControlCenter回归 | 600/600 | 600/600 |
| Diagnostics回归 | 15/15 | 15/15 |
| Service提升回归 | 本轮初轮未跑 | 617/617 |

修复后相关三项目1232/1232、零跳过；不是全解决方案统计，不与前轮结果重复相加。Service测试构建成功，未出现NETSDK1151；管理员runner Elevated=true/ExitCode=0。GUI测试资源打包仍提示PRI257/PRI263（测试adapter默认语言），实际GUI产品构建无此警告；未为消警告改产品语言。

主对话核TRX计数与UnitTestResult数量、runner结果及输出；Luna独立解析。Sol只读复核三处默认值/覆盖修法无阻断。外层SDK10.0.401不作为本次构建依据，实际由工作树global.json固定10.0.302。

`output-audit.json`核实两产品EXE/DLL/deps/runtimeconfig、coreclr/hostfxr/hostpolicy/CoreLib真实文件及SHA；runtimeconfig均includedFrameworks，无外置framework依赖。GUI/Service共享Automation、Contracts、Diagnostics三程序集SHA逐一相等。该结构性检查不等于实际启动通过。

- GUI DLL：`483F06B8CEC723760742203198DBC8BA9A57977AA8F30C12DEDC8026E58FDCCB`
- Service DLL：`BE0562A555059FE65EA134E5F744D717FF9CA456D6D502946DA5AC275767682F`
- Automation：`0C73EA8C83148D5B6657E6E6E7090E73852740C95B4AED258F1323061A8FB33B`
- Diagnostics：`5772FA2D88D6F83A2BE36089DCC302853A2A5B50E7E2AC5172C2DA5E661B6A1C`

输出沿用src各项目bin/Release目录，没有新增另一份publish/安装包。保留当前候选供副屏生命周期验收，保留已构建测试程序集供同组复跑；小体积TRX/脚本为恢复和验收证据，不重试先前被拒清理。

## 剩余

PPT漂移未定责、副屏缺失的实机限制保持。本地版本字段仍113，是新候选组合，不能沿用旧GUI或09:36候选的运行证据。下一步只在副屏可用、归属与新鲜基线清楚后，关联新启动日志、退出派发/跳过与同次raw/decoded；未解协议及禁测项目仍Open。全量收束时间无法可靠估算。
