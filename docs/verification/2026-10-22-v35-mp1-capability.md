# V35 MP1能力反馈修复与两轮实机失败后验

- 唯一阶段4，完整70ID及用户总验收未通过；本单元没有新的性能控制写入。
- 缓存：`C:/Users/Administrator/AppData/Local/Temp/XisuraV35Mp1Capability-20261022`。
- 计划：[能力汇总反馈修复](../superpowers/plans/2026-10-22-v35-mp1-capability.md)。

## 两次失败保留

| 原始目录 | 实际结果 | 独立收尾 |
|---|---|---|
| `XisuraV35Mp1Roundtrip-20261022-retry` | Begin／Configure／内存恢复预设成功；PowerShell宿主System.Management 10.0.0.5与产品10.0.0.10加载冲突，Attempted=false，未发98 | `-retry-completion/boundary.json`：同会话Completed、5步Verified、17原件、14用户配置不变、10控制组一致、后台0；MP1仍99 |
| `XisuraV35Mp1Roundtrip-20261022-retry2` | OEM getter隔离进程成功；Attempted=true仅表示请求已发，产品返回Rejected／CapabilityUnavailable／NoMutation，独立MP1仍99 | `-retry2-completion/boundary.json`：Completed、5步Verified、17原件、14用户配置不变、10控制组一致、后台0 |

以上目录均位于`C:/Users/Administrator/AppData/Local/Temp/`。两份point-result保持Passed=false；独立收尾证据不覆盖原失败。3份journal合法前移保留，不回滚、不清空。下一硬件流程使用retry2-completion的当前边界。

## 根因与最小修改

1. `DiagnoseAsync`生成独立MP1可写字段；`WithFieldAvailability`却仅依据aggregate只读状态把父SMU降为ReadOnly，再回写compatibilityDecision。fresh派发因父能力降级始终拒绝。
2. `HomeCapabilityCatalog`仅在原父Available、独立MP1 Available／Readable／Writable且已验证时保留父Available；原父ReadOnly／Unavailable不升级。
3. `PerformanceCommandFactory`残余SMU目标与legacy高级面板同时要求aggregate verified writable；独立MP1不解锁整组。V2原逐字段门保留。
4. 设备profile、PM版本、1秒fresh、lifecycle、热保护、逐字段归属／epoch、单／批派发仅MP1限制均未放宽。PPT／OEM／aggregate仍只读。

## 验证与限制

- RED：Service归一化反馈1/1行为失败（父Available被降ReadOnly）；UI残余目标1/1行为失败（缺aggregate仍生成命令）。原结果保留。
- 最终Service5/5、UI6/6，失败／跳过0。实际11不同方法：原计划误将ScalarCpuUiTests的3方法计为2，首次UI运行虽6/6通过却因ExpectedMethods=5被核验脚本拒绝；该执行偏差超过单元10方法上限，如实保留，发现后未增加新方法。补同方法两个否定断言后UI最终6/6，Service最终5/5。
- 新用例经真实字段生成→summary→compatibilityDecision反馈→独立profile门；覆盖原父拒绝、aggregate仍只读、不完整MP1权限及混合残余拒绝。客户端覆盖缺aggregate、只读／无读回／无验证／uiSuggestion／epoch错／SMU关闭、已验证正例与独立scalar路径。
- Sol只读复核3生产文件及相关测试；root复核调用边界并执行全部验证。provider原始字段epoch=0合法，实际服务／客户端派发仍校验会话epoch。
- 最新host必要构建成功：783输入不变、11host产物。root最终核783输入／13集成产物／22冻结／17原件；见`root-final-verification.json`。
- 修复后实际raw采集：父SMU Available，MP1 Writable=true／40–100°C／step1；aggregate与PPT只读。两次采集均MP1=99、PPT=120、TDC=108000mA。EDC两次均160001mA，相对上轮历史160000mA存在1mA读数差异；未写该参数，不冒称跨轮CPU所有字段一致，不回写历史值。
- 最新真实候选已打开CPU高级→Fan→CPU；UIA读值和root实际截图检查通过。strict只读host下MP1／PPT及残余编辑均禁用；未知SPL／FastPPT保持未知。此证据不证明可写交互或实际调节通过。
- 正式TrayExit成功；同一host正常停止。162请求全部getDeviceState，未创建会话或派发控制。GUI／host／IPC剩余0、17原件SHA无差；独立前后10控制组一致（OEM仅排除采集时间）。
- 首次汇总比较把OEM采集时间也当配置，核验失败；仅时间不同，修正比较范围后通过，保留`finalize-first-failure.json`。
- 精确清理3个零字节生成日志；必要源码冻结／回退产物、失败和实窗证据保留C:。当前产物供下一单点，未安装、发布、提交或推送。

## 下一动作

- 新产物／783输入生成新的预执行清单；复用原journal、隔离OEM getter及finally立即恢复流程，不能继续使用旧811清单。
- 新鲜完整试前值／恢复准入后，MP1仅99→98→立即Official恢复99并独立确认；数值变化或外改先停止，不重写旧值。当前仅修复软件链，实际单点与非零温限退出恢复仍待。
- 随后PPT范围／SPL附加状态→Fan→自动化，已证GPU／灯光不重复。CPU-01..03、完整阶段4及用户总验收继续未完成。
