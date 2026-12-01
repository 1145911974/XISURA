# GPU跟随开关与单页即时应用（2026-10-16）

- 实窗创建Turbo:1测试槽：另存当前GPU读回，管理页仅把显存草稿改为1000kHz并保存。硬件保持0；锁频/MUX/功率/电压意图Keep，核心0和127点原偏移。临时把当前模式记忆槽设为1，不选择原Turbo:2旧锁频预设。
- 22:28实窗开启GPU随模式：当前Turbo不变，显存0→1000kHz，签名原厂DLL独立读数一致；直接禁写NVAPI确认偏移表一致。关闭开关、等待3秒后仍为1000；随后受保护已有IPC恢复0，独立读取一致，持久恢复Fields空/Unresolved空。CPU全参数、原生模式、MUX、强冷/快捷设置和紫色灯光均保持。
- 只证明开启即时应用、关闭保持和恢复；未做跨原生模式切换、键盘模式跟随或退出客户端后GPU跟随。灯光后台跟随的既有通过证据不能替代GPU证据。
- 源码审查发现开启非灯光页面跟随会重新应用所有已勾选页。本轮先新增真实IPC假服务回归，修复前预期1页/实际4页失败；修复后ApplyAsync仅在开关即时应用传applyOnlyPage，筛选当次请求。普通模式切换/显式预设不传该参数，保留全部已跟随页及显式页；关闭仍仅发布元数据，版本/取消门禁不变。灯光继续独立协调。
- 新增测试分Performance/GPU/Fan核验开启单页、关闭不追加硬件请求、模式切换仍含所有剩余页；与既有灯光独立开关、模式/显式预设两项共3项通过，过期follow enable用例另1项通过。红测试因quiet缺断言详情以no-build补跑一次，共2次红/4次绿，未超10次。本机未开启其他页跟随验证四页连带风险，避免改CPU/风扇。
- 22:30受控停客户端/后台，备份测试配置后恢复GPU JSON/BAK及preferences，10原配置哈希全一致；冷启清除临时目录缓存，复用原已闭合隔离journal，无重放。host3704/客户端22964为此阶段进程，后续候选替换以交接末节为准。
- 最终辅助校验原先比较整份VF节点并假定累计日志6条，误报：驱动读回BaseFrequencyMhz部分变化（例225→240MHz），电压档位和全部可写OffsetKhz均一致；日志另外含2条disabled的SetAdaptiveAutomationConfiguration元数据。校验分离驱动基础频率与可写偏移、元数据与硬件指令后通过；未为匹配读数改写硬件。累计4条旧VF+本轮2条显存，未写原生模式/CPU/风扇。
- 证据 `C:/Users/Administrator/AppData/Local/Temp/XisuraGpuFollowUi-20261016/`：follow-report、before/during/disabled/after及-oem、test-preset、original-config-restored、final-result/final-config-hashes、driver-base-frequency-observation、follow-red-detail/follow-green/follow-superseded。原配置/源码/脚本及当前候选为后续复核回退保留；历史被拒清理不重试。
- 全follow/adaptive关闭，109Stopped/Disabled；无游戏/跑分/轨迹/显示切换/睡眠/重启操作，未安装发布。用户之前主动重启后的Turbo/紫色现场保持，完整目标仍active。
- Release单页修复候选0警告0错误，22:36已换客户端**8180**：`C:/Users/Administrator/AppData/Local/Temp/XisuraGpuFollowScopedCandidate-20261016/bin/Jiaolong.ControlCenter/release_win-x64/Jiaolong.ControlCenter.exe`；host3704不变。启动日志哈希不变、最终原配置/偏移表/CPU/模式/灯光/空归属再次通过。新筛页多开关情形为假服务回归，不冒充实机四页全开验证。
- 清理前检查新构建obj含project.assets.json/AssemblyInfo等生成文件，另4个依赖bin目录为冗余构建产物；计划保留运行客户端bin。删除该新root的obj及4依赖bin命令被自动审批blocked by policy拒绝，整条未执行，不重试/绕过，全部仍留C: Temp；没有删除源码/原配置/活动journal。
