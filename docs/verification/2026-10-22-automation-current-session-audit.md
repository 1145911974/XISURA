# 自动化：当前会话与历史快照边界

AUTO-01／AUTO-12不能一概被旧852E缺件阻断。root与Sol独立源码复核确认当前存在真实worker producer；未发现因此需要修复的生产缺陷。本轮未启用自动化、未启动候选、未读写硬件、未构建或运行测试。

## 当前链路

1. `AutomationWorkspaceV2.Service.cs:140`提交Enable／Disable配置；`:154`提交新鲜客户端上下文。
2. `AdaptiveRuntimeSignals.cs:57`由 `GetLastInputInfo` 计算会话空闲秒数；失败或不可信跨度返回未知，不猜测。
3. `AdaptiveAutomationWorker.cs:75`每轮先检查有效Active客户端、owner及实际Recovery；`:144–176`取新鲜上下文和遥测，经规则机决定目标；`:244–269`发布当前目录、生成Adaptive请求。
4. `AdaptiveAutomationBridge.cs:550`登记自动请求后进入当前runtime；`HomeServiceRuntime.Control.cs:103,190`在当前客户端归属和WAL下写模式／所选页。
5. Disable只停后续调度，不回写历史整机快照（worker:97）；正式End先Freeze封入口，再按当前会话恢复。`CanRunClientAutomation` 要求Active、owner、epoch相符且未closing。

页全Keep也不能视为零硬件写：Adaptive请求仍可能切整机模式。新会话实机启用仍须准确模式副作用与恢复合同，不能只因Recovery为空直接启用。

## 历史缺口的实际范围

独立 `AdaptiveAutomationStateStore.Recovery` 的TryBegin／ReplaceOwned／Complete／Clear方法仍无生产调用方；非空旧记录确实阻断Enable、Begin及worker，保持原案有必要。但这不等于当前会话没有自动producer，也不能从旧852E缺件推导本机当前Recovery非空。历史记录支持缺口保留，禁止猜恢复。

00:41只读磁盘观察：当前 `C:\ProgramData\JiaolongControlCenter\adaptive-automation.json` revision37、Enabled=false、Recovery=null，owner存在；读取前后SHA相同。原件未复制或修改，此观察只证明该时点磁盘状态，不替代运行服务的鲜核或硬件准入。

缓存：`C:\Users\Administrator\AppData\Local\Temp\XisuraAutoWorkerAudit-20261022`；保留9份准确源码快照、哈希清单及只读配置摘要。旧索引2026-10-13仅用于导航，结论由当前源码定点核实。

## 下一步及验收边界

优先补全新会话的真实worker：fresh idle条件→当前目录／Apply→当前session归属→Disable无后续写→Freeze／End准确恢复的隔离证据；复用已有冻结零探测、自动归属及重启恢复证据，最多补一个缺失的连贯关键路径。完全使用隔离C:文件和fake硬件，禁止借此接触实际参数。

若已有完整有效证据则直接复用，避免重新构建。随后再决定真实非游戏事件是否满足模式副作用与准确恢复门槛。当前硬件自动触发、计时及用户总验收仍待，完整目标保持阶段4 active，不安装发布。
