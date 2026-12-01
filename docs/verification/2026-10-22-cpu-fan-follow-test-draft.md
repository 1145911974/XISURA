# CPU／Fan外部跟随：失败用例草稿

状态：仅起草2个MSTest方法及静态复核，**未编译、未运行、未观察到RED**，不代表修复或验收通过。用户游戏限制持续；无生产代码修改、构建、候选／服务／GUI或硬件调用。

源码：`tests/Jiaolong.ControlCenter.Tests/HomeControlSessionPageFollowTests.cs`。沿用partial类的FollowEnableFixture、FollowState和WaitForAsync，通过真实HomeControlSession轮询事件进入现有ObserveGpuModeAsync，不直接Apply伪造producer。

| 方法 | 行为断言 |
|---|---|
| Polled_cpu_or_fan_mode_change_does_not_require_gpu_follow | CPU／Fan各自启用、GPU关闭且GPU能力缺失；启动不应用，稳定Balanced→Quiet后本页恰一次ModeFollow，Office槽与发布revision匹配，无模式／MUX命令 |
| Polled_cpu_and_fan_follow_emit_separate_single_page_requests | CPU／Fan同时开启：恰两请求，每次一页，CPU Office3／Fan Office1，不因后续poll重复，不合并成服务拒绝的多页请求 |

Sol静态复核后的修正：明确提供cpuTuning／fanControl而移除GPU能力；用不同槽防串页；额外3次poll观察去重；退订／Stop／排空后再断言；ConcurrentQueue记录fake命令，避免枚举后台正在写的List。fake仅接受Publish，其余请求Rejected并先记录；可验证producer组包，不能据此证明服务执行或真实字段效果。目录使用UserModified的现有默认数据，不证明原厂参数正确。

当前仍调用旧GPU名称，是为以后先在当前生产路径观察失败；实际修复若统一入口名称，需同时迁移窗口与测试，不能保留两个无关producer来让测试独自通过。

原709输入内容仍相同，但新增测试文件后目标输入集合为710。`XisuraCpuFanDraftTests-20261022/build-inputs-with-draft.csv`及源码副本记录此增量；现有9产物未重建，不能用旧测试DLL声称新方法已执行。已有产品实机证据仍绑定原候选，后续新构建需重新确认受影响路径。

下一：用户允许恢复执行后，先编译并确认失败来自缺少本页producer，再按[最小修复计划](../superpowers/plans/2026-10-21-cpu-fan-external-follow.md)改生产。每单元仍≤10关键方法；未知CPU／Fan协议、实际恢复和最终用户验收门槛保持。
