# 跟随开关不重写整机模式：实施与集成

2026-10-21，唯一阶段4继续。root＋三路6.1 Sol：固件来源／ACPI读取／剩余跟随准入独立调查，root承担最终调用安全、实现、构建、测试及实窗。三路均交付结束。此前一轮为有效progress，不沿用旧blocked审计。

## 已修问题

开启CPU／GPU／Fan跟随原先走`PresetUse`。GPU模式证据过期或不符时，服务可能补发`SetPerformanceModeCommand`；旧“GPU跟随不写模式”fake测试仅检查客户端顶层命令，没有覆盖服务内部派发。`follow-remaining-admission`为修前静态报告，其“未发现新缺陷”由后续调用核对和本单元真实RED覆盖；不因此否定其无硬件写准入结论。

- `ControlOrigin`末尾新增`ModeFollow`，既有数值保持；共享跟随开关入口仅改该来源。
- 服务仅接受CPU／GPU／Fan单页、Follow=true；不执行模式写。最终基线读取后核对独立模式证据raw非空、模式一致、时间0～1秒；不符返回CancelledBeforeApply。普通主动切模式／明确使用预设原行为保留。
- 不把请求态模式一致升级为本次VerifiedPerformanceMode，不建立客户端模式恢复记录；原页字段归属／baseline／WAL继续使用原逻辑。
- ModeFollow不进入人工切模式准备分支，不改自动化配置／人工驻留。关联新测试真实RED后修复。

四生产文件：`ControlExecutionModels.cs`、`PresetCatalogController.cs`、`HomeServiceRuntime.Control.cs`、`AdaptiveAutomationBridge.cs`；三测试文件。仅上述7个输入相对前单元变化，705最终输入零漂移，9产物中7变化。设计见`docs/superpowers/specs/2026-10-21-mode-follow-no-mode-write.md`；未提交／推送。

## 真实RED／GREEN

| 轮次 | 实际结果 | 证明范围 |
|---|---|---|
| service-red | 3编译成功后失败、0 skip | 旧实现未知模式仍Applied，匹配模式仍额外写模式，Follow=false亦被接受 |
| ui-red | 1失败、0 skip | 实际跟随开关仍发PresetUse，而非ModeFollow |
| service-automation-red | 1失败、0 skip | 准备阶段错误改自动化配置／驻留 |
| 最终service | 6/6通过、0 skip | 3新服务场景＋1自动化准备＋2原PresetUse回归；unknown／stale／future／changed在一方法分组 |
| 最终ui | 2/2通过、0 skip | 开关新来源及原模式槽位请求；fake明确拒绝，不声称实机应用 |

本单元共8个不同关键方法，最终执行期间源码均不变。原始TRX、日志及输入清单保留，中间5项GREEN不替代最终6项。root独占`Local\Xisura-release108-build`。因Contracts／Service依赖变化重建ReadOnlyHost，最终0警告／0错误。辅助构建脚本首次数个字符的catch语法错误发生于任何构建之前，修观察器后正常执行；不隐去失败。

## 当前普通窗口集成

新strict readonly host PID34392、普通无参GUI PID17792，沿用原已结算journal，未启用accept-page或pending-session模拟。首次窗口隐藏，按原PID／出生时间核对仍活后使用普通single-instance激活展示同一个GUI；未重建或另开控制会话。

root实际导航GPU页、查看自有HWND的PrintWindow截图及UIA，未点跟随／预设／模式／MUX或数值控件。通过原托盘菜单正式退出，host由本次stop标记正常结束；审计296请求全allowed getDeviceState，其他／拒绝0；17原配置与恢复权威哈希不变，候选进程0。此轮只证明当前依赖只读集成，不证明真实GPU跟随、跨模式触发或字段恢复已通过。

## 三路新增证据

- V39固件来源：官方Microsoft Catalog同板1.0.0.4两包实际INF指向P_V33及非P_V33，不能绑定本机V39；官网快照未提供对应EC包。论坛V39.exe只有转传文件名线索且直取403，未下载／执行。无新增可供V39 EC反编译的镜像。辨明错版后精确清理两CAB／两BIN／两CAT，保留INF／来源／双摘要／清理记录。
- ACPI读取：`ECRD(String字段路径)`符合DerefOf规范，是新候选；不能以参数无Reference类型断言完全不可表达。但未取得当前应用可达可信设备栈、可区分失败及原子一致快照；GlobalLock不是ECMT，OpRegion回调不是应用getter。未执行AML／加载模块，不解除CPU-P02。
- 跟随准入：匹配当前值只产生Unchanged，不建立新字段恢复负担；空操作退出或strict host不能证明活动worker停止。因此不以零写空跑补全实机验收；后续窄复核发现并帮助关闭上述服务分流缺陷。

CPU／Fan原配置与协议门槛、GPU私有锁表语义及独立锁区间getter、实际全部跟随停止／恢复及最终用户总验收仍待；原70ID不缩减。没有性能数值写、游戏／跑分／性能轨迹／切屏／MUX／睡眠／重启／旧109服务／驱动安装／安装发布。

## 证据留存与下一步

`C:/Users/Administrator/AppData/Local/Temp/XisuraModeFollowGuard-20261021`保存源码定格、6轮测试、host构建／实窗／退出及根核验；另外两个独占来源缓存`XisuraV39EcPackageSource-20261021`、`XisuraV39AcpiReadContract-20261021`只保留必要研究资料。旧E-1802..1960共159行哈希不变，不覆写旧产物身份或索引。空host stderr已精确清理；当前候选供下一步集成复用。

下一在既有有效授权／可靠前值和精确恢复门槛内验收ModeFollow真实应用与退出；缺CPU／Fan原配置和固件不猜写。GPU真实跟随尚无非写入替代证据，不能把本单元局部软件通过当完整阶段4／全功能通过。未取得新输入时不重复来源搜索、八项测试或本轮窗口。
