# Completed会话跨BIOS交接

范围：阶段4的软件交接缺陷；本机V35。完整目标、70ID及用户总验收未通过，不安装发布。

- 首次实机温限流程在Begin返回`RecoveryRequired / RollbackFailed / NoMutation`，`Attempted=false`；未发98°C。原V39会话Completed、五步Verified、无未决／字段归属，旧归档存在。失败原件保留于`XisuraV35Mp1Roundtrip-20261022`。
- 根因：Begin及旧退出计划校验都强制旧Completed与新会话Identity／DeviceKey相同，刷BIOS后无法创建新会话。
- 修复：严格归档旧Completed后，对同一份完整字节做record匹配及SHA256；新会话不可变捕获`PreviousCompletedArchiveSha256`。退出／重启恢复共用helper验证同份字节的摘要、旧session及完整plan；旧plan仅验证后替换，不重放旧基线。新会话捕获新身份及新基线。
- Active／Preparing／Closing、归属／未决、当前设备／进程／boot／power检查保留。缺失／损坏／联合篡改归档拒写。旧schema无摘要时仍要求原Identity／DeviceKey。

验证：缓存`C:/Users/Administrator/AppData/Local/Temp/XisuraCompletedFirmwareTransition-20261022`。

- `tests/red`：4/4在旧生产代码复现Begin误拒。`tests/green`首次2/4：两例在同runtime模拟刷BIOS，诊断缓存仍为旧身份；改为真实刷BIOS后的新runtime模型，保留初次失败。
- `tests/green-restart`4/4；最终采用`tests/final`8/8＋`tests/archive-regression`2/2，共10个不同关键方法，零跳过。覆盖fresh基线／End、跨身份服务重启、新Active中断恢复、缺失／device／plan／联合篡改归档零写、外部改动保护、三种未完成phase、摘要校验及不可变性、旧schema兼容、风扇完整归档和OEM不可变捕获。
- `integration/build.json`：783输入、11host产物，构建0、输入运行期间无变。Service实际产物与集成host中Service DLL一致；测试／host最新输入和冻结产物由`root-final-verification.json`核验。
- 最新host以一次性物理getter实际运行，退出0、后台0；17用户配置／原journal原件SHA全不变。与首次失败前独立采集比对14组控制状态全部相同（含CPU、GPU偏移／127VF、Windows、模式、OEM、灯光），见`control-comparison.json`。动态基础频率不要求静止。
- 只读运行证明新产物可加载、当前状态读取及无污染；未实机创建新会话，未调性能值，不证明98°C效果、即时恢复或非零温限退出恢复。

下一：保持原journal／旧Completed及失败证据，以本单元新输入／产物重新准备MP1单点流程；先核对准入及恢复条件，再在有效授权边界内99→98→立即99。之后PPT范围／SPL、Fan；不重复已过GPU／灯光单点。
