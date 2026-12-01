# HOME-02：字段恢复后native失败的原分支续跑

阶段4/7 active；70项范围不变。证据：`C:/Users/Administrator/AppData/Local/Temp/XisuraTurboPartialRelease-20261024`。

## 已证缺陷与修复

真实服务执行器／隔离provider：Quiet分支B恢复AC/DC和fan后，最终恢复Balanced被明确Rejected/NoMutation。新R2原本因generation和native确认丢失跳过模式恢复，仍返回Applied并退役B，实际保持Turbo。`red`准确失败在Balanced预期／Turbo实际；不是编译失败。

仅修改`HomeServiceRuntime.TurboBranches.cs`：

- 原B generation、原基线、PreviousOwners不改；另记最后受控native恢复generation。
- 派发前预记不可重试pending；抛异常／丢回包也不能走空页成功退役。
- 仅嵌套模式命令明确Rejected+NoMutation、页面全Confirmed时授予显式续跑资格；不能用整条Release的合并Mutation判断。
- R2须同owner／epoch／scheme，execution与lease待办generation一致且新admission连续，无外部意图；双次新鲜raw译码为Turbo并再次核基线后才写native。全局`CanReuseNativeConfirmation`不改，不伪造timestamp／Confirmed。
- reader缺失／不一致／陈旧／IO或Timeout时零写拒绝，保留原pending及连续的只读重试generation。Unknown／RolledBack／未验证native不授予便捷重写。
- native未Verified达原目标时不退役B；Applied但未验证改为RecoveryRequired。已恢复字段不重复写，原ManualLive归属保留。

## 验证

最终`complete` **5/5，0失败／跳过**，3个新方法+2个既有OEM保护方法。新方法覆盖：字段先恢复、native失败、同B新R2、仅补native、完成后幂等；原手动AC=3000归属；无reader／IO／第二次raw不一致／陈旧后显式重试；外部generation／epoch／scheme；Unknown／RolledBack／未验证；派发已改变Mode后丢回包。root核TRX、815输入、17原配置／日志、972当前产物，独立静态审查无新增问题。

执行记录完整保留：`green`为可空引用编译失败，已补显式null门槛；`final`为两例fixture raw8不符实际codec（Turbo=1）的失败，修测试后`verified`5/5；补IO和派发前pending后`accepted`／`complete`均5/5。不把编译或fixture失败算产品RED，不覆盖旧日志。

host构建0警告／错误；原GUI资源820/895缺失，来源未明，未沿用不完整产物，客户端已按相同源码补建（0警告／错误）、实际打开离线主页、UIA／截图核对并正常托盘退出。17文件保持，无后台／IPC，参数写0。新GUI895文件、host77文件保留供后续验收。历史离线证据仍有效，不声称旧候选目前完整或本轮已实机切档。

## 边界与接续

本单元只闭合“字段全Confirmed+最终native明确NoMutation失败”的同进程显式续跑。带Skipped／Partial、字段一成一败、Unknown、服务持久恢复，以及HOME-02/03实机效果仍待；不以隔离结果判全部HOME通过。

下一步：仅对同B两页面先成功、后字段明确失败做最小fixture，核原归属／原基线／generation及第二次恢复入口；先记录真实命令与失败边界，不能把原子batch当两个独立字段，也不放宽Unknown门槛。已过模式／灯光／槽回复边界不重复。

本轮obj／冗余bin清理被自动审批拒绝，仅给出“blocked by policy”；删除未执行、未换方式重试。原回退文件和必要候选保留。未安装发布。
