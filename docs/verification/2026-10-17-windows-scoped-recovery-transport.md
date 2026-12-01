# Windows按方案恢复接口（07:39，进行中）

07:53后续：跨方案会话记录及End调用已接入，10项模拟通过；以下为07:39阶段记录。最新见[会话恢复报告](2026-10-17-windows-session-exit-recovery.md)，仍未做实机恢复验收。

根因：现有ReadAsync只读活动方案；RestoreAsync按快照GUID写后激活该方案，不能用于恢复非活动方案。OwnedField仅按字段保留一份Scheme，连续访问多个方案还会丢失先前方案的归属。**本轮只补正确的底层/服务内部接口，完整跨方案退出恢复尚未完成。**

- WindowsPowerSettingsTransport新增ReadSchemeAsync(Guid)、RestoreSettingAsync(Guid, WindowsCpuSetting, expected,target)。只支持AC/DC频率、boost、parking六个已知索引；比较当前值，外改则写前拒绝；已达目标幂等。非活动方案不激活；活动方案只刷新自身；检测外部切换或写后不符则抛出并标记windowsPowerWriteAttempted。
- 单字段写不覆盖AC/DC兄弟字段。删除方案不重建；取消/生命周期禁止/非法值写前拒绝。频率接受已有非负int默认值（含0），不因UI范围缩窄丢掉恢复目标；boost0..6、parking0..100。Windows没有跨进程原子CAS，此接口是在调用前后核对，不能声称完全排除外部同时写入。
- 旧DTO的ActiveSchemeId在ReadSchemeAsync返回中表示**被查询方案**，不代表OS活动方案；源码已注释，使用者不能拿它推断当前方案。
- IHomeHardwareProvider/WindowsHomeHardwareProvider提供内部指定方案读/恢复；Adaptive桥显式转发全部scheme/setting/expected/target；Readonly provider封锁新恢复入口。没有新增IPC调参命令或放宽UI/未知协议。

验证：新增3项先NotImplementedException红；最终硬件6/6（新3+原生命周期2+新鲜快照1），服务4/4（只读3+桥转发1），本轮**10个方法均通过**；服务编译/diffcheck通过。覆盖非活动方案/兄弟字段不变、幂等、外改/取消/范围/只读生命周期零写、活动刷新、并发切方案不抢回、读回失败留证据、删除方案、只读封锁新入口和转发保真。均fake native API，不运行实机PowerCfg或索引写入。证据C: Temp XisuraCpuProtocolAudit-20261016/windows-scope-{red,green,final}.log、windows-scope-service.log。

接续必须落到完整流程：按本次会话/方案/字段保存首次写前基线与最近目标，先持久化再写；启动方案用已冻结启动值，其他方案按ID首次进入前读回；覆盖手动及编译预设/批计划，不能只修单命令。退出逐项CAS恢复所有被管理方案，非活动方案不激活，最后只在活动方案归属仍匹配时回启动方案。模式写可能改变Windows方案/索引，须写前排除外改并持久化已知副作用；保留跨方案多份归属，完成/重试/归档一致。**现有End的SchemeRecoveryRequired安全保留，未调用新接口，不得标为跨方案通过。**

其他未完项继续：特殊字段/QS、原GPU/模式中断、并发/风扇租约、服务重启旧会话/客户端重连，以及正常/异常退出实机验收。本机−30配置未创建，全功能目标active，不安装发布。

现场07:39：候选/host0；109 Stopped/Disabled；原10配置哈希一致，无本轮实机写入。最新实机证据仍上轮只读07:26～07:27（Turbo/Discrete/CO−50/#3FFF00/VF57点+75MHz），不是07:39新读回。测试自建目录已清，C:必要构建及证据保留，历史清理拒绝未重试。
