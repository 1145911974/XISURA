# XISURA 当前目标与接续交接（2026-10-16）

本文记录用户要求、已有证据和未完成事项。历史文档是背景材料；与用户最新要求冲突时，以用户最新要求为准。不要重跑历史实机操作。

**执行顺序以[全功能交付主计划](../superpowers/plans/2026-10-17-product-completion-master.md)为准（2026-10-17 13:17用户要求收口）。先闭合完整会话链路并实际启动候选，再完成服务重启恢复、实机生命周期及逐页验收。文末历史“接续优先”不再单独改变顺序；全部约束、验收结果和未完成事项保留。**

## 目标：复制到新对话的目标栏

2026-10-20 19:49权威增量：用户管理员启动Codex但无UAC；root实测新桌面及代理/终端均普通令牌，未确定启动路径失效原因；目标工具实读paused（旧blocked为历史快照）。主对话负责，不分派Luna；完整目标/70ID/阶段4待验保留。下一用户完全退出Codex后按官方开始菜单管理员启动，先核令牌，再审实际执行条件；原自动审批拒绝未重试、不绕过。本轮未启动候选/硬件探针或修改数值。见[诊断](../verification/2026-10-20-admin-inheritance.md)、E-1259/1260。

**数值测试强制规则（2026-10-17用户补充）：每个测试点检测结束立即恢复准确试前原值，独立读回确认后才继续；报错/失败/取消同样立即恢复，恢复异常停止后续测试并优先处理。不得拖至整轮结束/软件退出，不得用默认值代替试前值。继承[执行规则](../progress/EXECUTION-RULES.md)，此条不授权AI擅改实机性能值。**

**目标执行记录（2026-10-17用户要求持久化）：必须继承[完整目标](../progress/CURRENT-GOAL.md)，从[项目进度文件夹](../progress/README.md)读取[当前执行位置](../progress/CURRENT-TASK.md)、七页逐功能记录和附件索引后继续。目标仍为全部功能实际达标并由用户验收后安装发布，不缩小为当前组件。七阶段按主计划推进，当前阶段3；每次工作结束更新对应进度及证据，不重复构建已有有效产物，不重跑未受影响的已验功能。**

**当前执行目标与顺序：先交付可真实启动、正常/异常退出能安全恢复的完整候选，再按主页/CPU/GPU/风扇/灯光/自动化/设置逐页闭合验收，最后用户确认后才安装、发布。只推进主计划中唯一“进行中”的阶段；第1项隔离集成、第2项只读实窗及两项展示修复已通过，当前进入第3项服务重启恢复。后续阶段状态只在主计划统一更新，不继续无序插入组件补丁。**

从 `codex/read-only-field-clarity-110` 继续完善 XISURA/蛟龙控制中心，使约定范围内所有已承诺及界面呈现的功能，在本机 MRID6-23 / V39 BIOS / Ryzen 7 7745HX / RTX 4070 Laptop 上实际可用，使用逻辑完善，并取得本机实际效果与安全恢复的验收证据。在现有证据和安全边界内完善本机适配，不以“完美优化”替代可核验标准。灯光按用户最新决定仅保留常亮、渐变，取消循环。使用已安装的 `andrej-karpathy-skills:karpathy-guidelines`，按功能缺口清单核实、最小修复。全部达标且用户验收后，更新本机已安装版本并发布至 GitHub `1145911974/XISURA`。开发期间不得擅自修改本机性能数值；硬件写入验证由用户亲自操作；不得启动游戏、跑分、录制性能轨迹、复现卡顿、切换显示器或做睡眠测试。不得绕过未知硬件协议开放控件，不得把已安装的 1.0.109 或本地 1.0.110 候选包称为全功能完成版。全功能达标前不安装、不发布。

## 给新对话的开场文本

> 请先阅读 `C:/Users/Administrator/Documents/ChatGPT/蛟龙/.worktrees/release108/docs/handoffs/2026-10-16-current-goal-handoff.md`，继承目标、全部约束、验收结果和未完成事项。在同一 worktree 使用 `andrej-karpathy-skills:karpathy-guidelines`，按 `docs/superpowers/plans/2026-10-17-product-completion-master.md` 当前阶段执行。不要重做已通过且未受改动影响的灯光验收，不研究循环灯效，不擅改本机性能数值，不启动109旧服务，不安装发布。不要再把历史“只读重连优先”或文末零散待办作为独立执行顺序；目标仍未完成。

## 用户边界与产品决定

- 不再调查电脑游戏掉帧，不启动游戏、跑分、WPR/性能轨迹或卡顿复现，不切换显示器。此前副屏测试与用户实际内屏场景不一致，禁止沿用旧文档的副屏优先指令。
- 禁止睡眠测试：此前发生无法唤醒。不要自行重启电脑、重置 BIOS、调整 CPU/GPU/风扇/模式参数。
- CO=-30、+10 都不是已确认的出厂默认值；60W/120W 是用户此前指定过的游戏档，不能当官方默认值。历史授权不等于当前允许 AI 再写硬件。
- 启动应以本机保存的调度基准呈现均衡，首次打开不写硬件；仅用户主动手动调节才提交。用户主动点击“使用均衡”时恢复可靠捕获的基准，未知或无法精确恢复的字段保留当前值。
- 当前机器实际模式读回曾为 `turbo`。均衡基准的产品要求不授权启动时把当前机器切换到均衡。
- 默认性能/GPU/风扇/灯光跟随和自适应均关闭。关闭性能跟随时不得启动恢复旧模式。勿通过打开这些开关来做重连验证。
- 用户已配合灯光手动验收；后续实际写入仍由用户操作，AI 可读回核对。界面成功、`Applied`、同接口读回、模拟测试均不能替代实物及恢复证据。
- **基础项最新授权覆盖上条对应范围**：用户要求“像这种基础的问题都由你来用不影响我电脑正常使用的方式进行验收”。AI自行做只读、隔离及不打断使用的可恢复基础验证，不再逐项请用户验基础开关；此授权不扩展至性能数值/模式写入、游戏/跑分/轨迹、睡眠/显示切换，也不在使用中中断网络或输入。隔离证据与实物效果仍分别记录。
- **20:01后性能调节授权更新**：用户确认已按指示试调频，并要求后续“像这种调节”由AI操作。同类小幅、可恢复、已有明确协议的参数往返可代操作；替代前述对应手动限制，不授权未知协议或盲调CO/PBO。用户另要求扩大过窄的软件输入范围并实际报告当前CO；范围以本机/协议证据核对，不能把历史-30、草稿或软件界限当当前值或稳定保证。其余禁止项和安装发布门槛不变。
- 最后要求：循环多次无实物变色，直接删除，仅留常亮、渐变，不再消耗精力研究循环。这是用户取消范围，不是循环已修好。

## 仓库与状态

- 主目录：`C:/Users/Administrator/Documents/ChatGPT/蛟龙`。
- 工作目录：`C:/Users/Administrator/Documents/ChatGPT/蛟龙/.worktrees/release108`。
- 分支：`codex/read-only-field-clarity-110`（交接时重新核对）。大量既有未提交改动；不要 reset、整体覆盖、清理或擅自暂存。保留继承的 `tools/Verify-WinRingFan-Ipc.ps1` 改动。
- 已安装版本仍为 1.0.109；`JiaolongControlService` 交接时查询为 **Stopped / Disabled**。不要启动旧客户端/服务，旧默认预设存在主动写 CO/频率的风险。
- 当前源码候选版本 1.0.110，尚未安装、发布。`release/1.0.110-candidate/` 的旧 MSI 来自较早源码，不能代表最新成果，不要使用。
- 旧对话目标工具实际返回状态为 **blocked**，不是完成；目标不会随 Markdown 自动迁移。新对话根据用户开场授权建立新目标，不要推断旧目标状态等于全部工作无法推进。
- 本次交接只读取状态并写文档，没有启动新测试、重启后台、修改参数或切换客户端。

## 已完成的主要源码修复

1. 默认预设 CO 和 Windows CPU 频率不再隐式写入；默认跟随/自动化关闭；关闭性能跟随阻止启动恢复旧模式。
2. 首次可靠捕获本机调度基准；用户手动使用均衡时按已知字段恢复。Boost 保留 AC/DC 精确枚举、逐核 CO；GPU 偏移/VF 恢复处理顺序与保护已补。
3. CPU 小数功耗如 40.5W/58.5W 按原值显示及保存；不能四舍五入后伪装精确可恢复。原厂整数字节写入路径遇到无法精确保存的原值，应拒绝而非猜测换算。
4. 旧直接 CPU/GPU 命令路径补逐字段可写性、epoch、范围和 OEM 条件检查；批量步骤逐项检查，服务执行前复查，不能绕过 UI 禁用状态。
5. 灯光亮度刻度文字按原生滑轨/滑块实际几何位置布局；用户当前窗口复验对齐。
6. 移除循环 UI；旧循环草稿/预设兼容转为渐变，保留颜色/亮度/速度/Logo、Keep、未知字段及未来版本保护；加载不自动应用硬件。底层旧枚举/快照兼容保留，不继续显示原生循环可用。
7. IPC 远端断开后释放原生管道句柄；连接、Hello、HelloAck 共用 10 秒期限，内部超时与调用方取消区分。

这些改动的针对性测试与构建记录见下述文档；不能由编译成功推断全功能本机验收通过。

## 用户已完成的灯光实机验收

| 项目 | 用户观察及恢复 |
|---|---|
| 亮度 | 3→2→3，实物可调；修正后无错误提示，文字对齐，恢复3 |
| 常亮 HEX | #CCFF00→#FF0000→#CCFF00，实物变红并恢复，无错误 |
| 渐变 | 实物连续变化；恢复常亮，无错误 |
| 渐变速度 | 0.5× 对比2×，2×明显更快；恢复1×及常亮，无错误 |
| 循环 | 多次实物无自动变色；用户取消该功能，不记通过 |

初次亮度虽生效却报“操作未完成”，根因是**临时验收后台**遗漏 `AdaptiveAutomationHardwareProvider` 配置桥接。补齐后用户复验无错误；不能据此声称生产服务也缺同一接口。亮度对齐只验证当前窗口，其他 DPI/尺寸仍未专门验证。

最后一次新鲜只读快照：常亮 `Fixed`、亮度3、RGB204/255/0（#CCFF00）、速度1、Logo开、模式turbo；所有跟随与自适应开关关闭。接续时重新读状态，不据旧快照写恢复值。

## IPC：已测与未测分开

- 隔离 Windows 随机命名管道测试 **8/8通过、0跳过**。新增原生句柄释放与静默握手超时两项修复前失败，修复后通过；调用方取消保持取消语义。
- 模拟普通服务重启在修复前本就通过，不能宣称两处修复已证明现场断线全部根因。
- 新候选 Release 编译 **0警告、0错误**；**尚未切换运行，也尚未完成真实临时后台重启后的自动重连验收**。
- 历史现场：临时后台更新后旧客户端未及时恢复，重新开客户端才继续。不能记作自动重连通过。
- 若继续失败，再基于证据查请求超时后的坏管道失效、断连状态通知等；这些目前只是待检查方向，不是已确认根因。

## 现场进程、产物和备份

交接查询看见客户端 PID **18608**、临时后台 PID **30264**。普通权限查询未返回其可执行路径；以下路径来自此前已记录会话。PID可能变化，停止前必须重新确认完整路径，不能按旧PID盲目关闭。

- 运行中的旧候选客户端：`src/Jiaolong.ControlCenter/bin/Release/net10.0-windows10.0.26100.0/win-x64/Jiaolong.ControlCenter.exe`（相对当前worktree）。已有两灯效精简和刻度修复，**没有最新 IPC 修复**。
- 最新未运行候选：`C:/Users/Administrator/AppData/Local/Temp/XisuraReconnectCandidate-20261016-1792122304881/bin/Jiaolong.ControlCenter/release_win-x64/Jiaolong.ControlCenter.exe`。交接时文件存在。采用 `--artifacts-path` 隔离构建，避免覆盖运行中的程序集。
- 临时验收根目录：`C:/Users/Administrator/AppData/Local/Temp/XisuraManualAcceptance-20261016-1792117927599`，下称 SESSION。
- 临时后台：`SESSION/bin/Release/net10.0-windows10.0.26100.0/win-x64/ManualHost.exe`，该输出目录下称 HOSTOUT。
- `SESSION/ManualHost.csproj`、`Program.cs`、`Start-ManualHost.ps1` 是临时验收工具，不属于正式安装服务。桥接配置存储隔离在临时目录；未运行 `AdaptiveAutomationWorker`、未载入生产执行恢复记录。
- `HOSTOUT/ready.txt` 记录后台PID；创建 `readback-request.txt` 可请求一次新鲜状态，等待 `readback.json` 更新时间；创建 `stop.txt` 会让该临时后台退出。重开前归档旧stop/ready/preflight单文件，避免立即退出或误读旧ready。
- `HOSTOUT/before-reconnect-live-test.json` 是最新已保存的只读快照；其他亮度/颜色/渐变恢复快照、`logs/command-journal.ndjson` 是证据。按时间/会话区分，不把旧指令当本轮写入。
- **保留** `SESSION/preferences-backup/` 的22份原配置和 `preferences-manifest.json`，用于最终恢复/比对；不要恢复一份会重新启用旧自动跟随的配置而不核对。
- 用户配置：`C:/Users/Administrator/AppData/Local/Jiaolong Control Center/`；应用日志在其 `logs/application.log`；本机调度基准在 `device-baselines/`，需按完整CPU/GPU身份区别历史模拟数据。
- 客户端与后台此前提权运行；普通权限UIA看不到其窗口。需要时使用提权的只读辅助脚本，后台隐藏启动；只对用户需要操作的候选窗口可见启动。
- 客户端初次启动进托盘，约3秒后再次运行同一exe可唤回窗口；不同路径共用单实例键，必须先退出旧候选再开新候选。不要为显示窗口切换或移动显示器。
- 旧辅助脚本可能硬编码过期PID，不直接复用。

## 接续优先顺序

1. 阅读本交接及下方账本；只读核对分支、旧服务仍禁用、当前进程路径、跟随/自适应仍关闭。保持机器当前性能值。
2. 关闭已核实身份的旧候选，启动上述最新独立候选；不动已安装版本。不自动恢复模式或预设。
3. 对临时后台做一次受控停启，保持新候选客户端存活，观察自动重连；通过新鲜 `getDeviceState` 成功回执/界面状态证明恢复，而非旧文本。需要时仅给临时harness加入单文件覆盖的请求计数/时间/PID回执，不写性能轨迹或硬件命令。
4. 重开前若重编临时后台，先停掉它避免DLL锁；不启用自适应worker。核对重连前后配置与指令日志，确认无CPU/GPU/模式/灯光自动重放。现场证据未成功则如实记未通过。
5. 更新验收账本，再逐项处理其余功能。需要实际硬件动作时向用户给出具体操作、初值和恢复步骤，由用户操作；无法可靠恢复的字段不试写。
6. 达到约定全功能、用户验收后再安装和GitHub发布；当前远未满足，不能提前做。

## 尚未闭合，不能声称完成

- CPU OEM温限/SPL/SPPT任意值写入的独立效果、保留模式、精确恢复。小数原值与整数字节接口不匹配，不能猜原请求值、比例或官方默认。
- 高级CPU/SMU协议仍有未验证和PM索引别名问题，维持只读；不改manifest强行放开。
- GPU绝对频率上限、任意功率/电压控制缺少可靠原值捕获及精确恢复；通用NVML API存在不代表此机支持。已读到的动态功率值不是固定恢复基线。
- GPU偏移/VF、风扇策略/联动/保护、CPU调节/恢复、各页预设跟随与自动化等仍按账本分别补最终候选的实机证据；历史109证据不能自动升级为候选全通过。
- 灯光Logo、色环/RGB输入等入口，开机自启、部分UI交互、安装版本验收等仍有缺口。四项灯光通过不等于整页/全软件通过。
- 临时后台构建仍报 `System.Security.Cryptography.Pkcs 10.0.10` 的NU1902/NU1903（GHSA-2fmv-rv2c-59x7、GHSA-846f-f764-76mx），发布前需处理实际依赖风险；不要掩盖为零警告。最新独立客户端构建零警告与此不矛盾。
- `tools/Jiaolong.DeviceAcceptance` 部分CLI是占位输出，返回0不能作为实际硬件验收。

## 证据入口（相对worktree）

- `docs/verification/2026-10-12-capability-closure/field-acceptance-ledger.md`：逐字段/页面缺口，主推进清单。
- `docs/verification/2026-10-16-manual-lighting-acceptance.md`：用户实物反馈、恢复、循环取消。
- `docs/verification/2026-10-16-ipc-handshake-lifetime.md`：两项红灯复现、8项回归、构建、现场未验及清理拒绝。
- `docs/verification/2026-10-16-legacy-tuning-field-gates.md`：直接命令安全门。
- `docs/verification/2026-10-15-fractional-cpu-readback.md`：小数功耗原值与恢复边界。
- `docs/verification/2026-10-14-{passive-cpu-defaults,device-scheduling-baseline,exact-boost-baseline,gpu-baseline-restore-order}.md`：基准与默认行为修复。
- `docs/verification/2026-10-12-capability-closure/gpu-driver-readonly.md`：GPU驱动只读能力。
- `docs/handoffs/2026-10-12-capability-closure-handoff.md`：仅历史背景，其“服务运行/干净工作树/副屏优先”等描述已过时，以本交接和用户最新要求为准。

## 环境与清理

- 所有新临时文件、依赖缓存、构建产物仅放C:。本机TEMP/TMP曾默认D:，构建/测试前设为 `C:/Users/Administrator/AppData/Local/Temp`。遵守仓库AGENTS、token-diet、jCodemunch导航优先；不用整仓重读。
- 新候选使用 `dotnet build src/Jiaolong.ControlCenter/Jiaolong.ControlCenter.csproj -c Release -p:XisuraBuildChannel=Candidate --artifacts-path <C盘独立目录> --verbosity quiet`；勿覆盖运行中的源码Release输出。
- 旧测试Debug输出已清理；最新候选、临时后台、配置备份和验收证据为接续/恢复保留。
- 曾申请整理最新候选输出并递归清理其bin/obj，**自动审批返回 `blocked by policy`，整条未执行，无更详细原因**。不得换API/壳绕过。目录暂留并已记录；不要声称清理完成。
- 本次仅交接，未更改硬件、安装版或目标完成状态。下一对话从“待做”接续，不重复已验证步骤。

## 新对话接续结果（2026-10-16 12:35）

- 已将“目标”段建立为新对话 active 目标，继承全部约束；没有标记完成。
- 现场自动重连已通过：新候选 PID4808 跨临时后台27860→25672停启保持；新鲜状态回包及界面恢复。首轮发现重连成功但错误模态框不关闭，已在 `HomeControlSession` 删除自动重试的操作失败通知；手动失败通知保留。修复前断言失败，修复后4项IPC回归通过。
- Pkcs更新至10.0.13及同步锁文件；3项签名门禁回归通过，服务依赖审计未列已知漏洞。临时后台及独立候选构建均0警告0错误；之前Debug资源警告仍如实保留。
- 新候选实际运行路径：`C:/Users/Administrator/AppData/Local/Temp/XisuraReconnectVerified-20261016/bin/Jiaolong.ControlCenter/release_win-x64/Jiaolong.ControlCenter.exe`。旧109安装服务仍停止/禁用，未安装或发布。此前旧候选清理拒绝路径未触碰。
- 临时后台仍用原SESSION与HOSTOUT，加入单文件IPC计数/时间/PID回执，不产生性能轨迹或硬件请求。原Program.cs备份：`C:/Users/Administrator/AppData/Local/Temp/XisuraReconnectAudit-20261016/Program.before.cs`；22份原配置备份保留。
- 12:35:05前验收窗口：23份用户配置与指令日志哈希不变，7组控制读回一致；无 `executeCommand`。所有跟随、自适应、启动/唤醒灯光恢复关闭；原值保持turbo、常亮3档/#CCFF00/1×/Logo开。不能用该快照自行写恢复值。
- 原始证据：`C:/Users/Administrator/AppData/Local/Temp/XisuraReconnectAudit-20261016/round2/`；报告：`docs/verification/2026-10-16-ipc-live-reconnect.md`，主账本已更新。
- 下一项已向用户请求：亲自操作灯光Logo开→关→开，反馈实物熄灭/重新亮起及有无错误；目前待反馈。不要自动代点。用户操作后再请求一次新鲜只读快照，核对恢复；之后继续账本缺口。原有亮度、常亮HEX、渐变与速度验收不重做，循环不再研究。
- 全功能未闭合，未取得最终用户验收；仍禁止安装、发布及全部已列禁止测试。
- 本轮测试Debug输出已 `dotnet clean` 清理；新候选 `obj` 与重复输出的清理整条被自动审批以 `blocked by policy` 拒绝，无详细原因，未执行或绕过。新候选、临时后台、原配置备份及原始验收证据暂留供接续。

### 验收CLI后续修正

- 进一步确认8个CLI阶段均共用占位 `AcceptancePrompt.RunAsync`。已将正确确认后的错误成功码0改为4及明确 `NOT_IMPLEMENTED` 输出；错误确认仍3。所有实际设备检查仍未实现，不能记作硬件验收通过。
- 新增 `tools/Verify-DeviceAcceptanceCli.ps1`，只对无设备动作的只读阶段做子进程分组验证：修复前因退出0失败，修复后正确确认/错误确认检查均通过。两次独立Release构建均0警告0错误。见 `docs/verification/2026-10-16-acceptance-cli-exit-status.md`。
- 客户端PID4808及后台PID25672保持，安装服务仍停止/禁用；Logo目视与恢复反馈仍待用户，未擅自代点硬件控件。其余字段实机验收缺口不变。
- CLI临时构建输出已 `dotnet clean --artifacts-path` 清理；剩余 `C:/Users/Administrator/AppData/Local/Temp/XisuraAcceptanceCliCheck-20261016` 生成中间缓存的递归删除被自动审批以 `blocked by policy` 拒绝，未执行、无详细原因，未绕过。

### 用户反馈后的界面修复（13:18）

- 用户已确认Logo开关及实灯显示正常；此前“未收到Logo实物反馈”过时。新增问题为按钮抖动、主页图标跳回默认，并重申禁止读回/待验证说明文字。
- 已修复：Logo请求期间缓存保持本次选择，快捷读回先于灯光页面渲染；模式图标保留上一次显示选择，主页/系统图标共用显示缓存，托盘选择不再因短暂读回缺失清空。删除主页右下角及主页/托盘同类验证说明和悬浮提示。硬件能力门禁不变。
- 回归：首个新断言修复前失败；6项针对性检查通过，收紧未确认执行记录边界后2项模式检查复跑通过。独立Release构建0警告0错误。
- 当前候选PID **13304**：`C:/Users/Administrator/AppData/Local/Temp/XisuraUiStabilityCandidate-20261016/bin/Jiaolong.ControlCenter/release_win-x64/Jiaolong.ControlCenter.exe`；后台仍PID25672、原SESSION/HOSTOUT。旧候选PID4808已核实路径后退出。安装109服务仍停止/禁用，无安装或发布。
- 13:18:47前只读验证：主页137个UIA元素、相关提示0项；灯光Logo两次静置快照均On/可用；24份配置及指令日志哈希相同，新增硬件命令0，模式turbo、Logo开。静置不等于点击动画通过。
- 已向用户请求新候选Logo关→开及主页观感复验，其他参数保持；等待该反馈，不代点硬件控件，不重做此前四项灯光效果验收。
- 报告 `docs/verification/2026-10-16-ui-readback-stability.md`；原始证据 `C:/Users/Administrator/AppData/Local/Temp/XisuraUiStability-20261016/`。新候选及证据供复验保留；此前被拒清理路径未触碰，未绕过。本轮不重复请求同类递归清理。

### 主模式错误与键盘同步接续（13:37）

- 用户确认图标不再跳回默认、右下角提示消失；未单独确认Logo按钮点击抖动完全消失。新增反馈为键盘模式切换后界面延迟、界面切模式失败。
- 已确认原因：主按钮误用槽位2均衡恢复基准；当前基准为turbo，办公/游戏也发turbo。新增 `PresetCatalogController.NativeModeForSelection` 区分主模式与显式预设，前者按所选模式/自定义基底映射，后者保留均衡基准恢复。
- 控制轮询从完整读取后等待1秒，改为500毫秒串行PeriodicTimer节拍。仍待用户实机延迟反馈，慢硬件读数不保证500毫秒响应；未新增性能轨迹或并行硬件读取。
- 回归6/6通过；主模式映射和900毫秒外部状态同步用例修复前失败、后通过。独立候选构建0警告0错误；Debug测试输出已clean，候选及证据供复验保留。
- 当前候选PID **9156**：`C:/Users/Administrator/AppData/Local/Temp/XisuraModeSelectionCandidate-20261016/bin/Jiaolong.ControlCenter/release_win-x64/Jiaolong.ControlCenter.exe`。之前客户端和临时后台在切换前已退出；核对无进程后仅恢复临时后台PID **27284**，SESSION/HOSTOUT不变。109安装服务仍停止/禁用，不启动。
- 13:37:43只读快照：turbo、Logo开；24份配置及指令日志哈希一致，新后台硬件命令0；主页读回说明0项。未自行切模式、改性能参数、安装或发布。
- 已请求用户主按钮Turbo→办公→Turbo，并观察键盘切换界面同步，最后手动恢复原Turbo；不要点均衡预设或改参数。实机/界面切换及恢复仍待用户反馈，异常即停止。报告 `docs/verification/2026-10-16-main-mode-selection.md`；证据 `C:/Users/Administrator/AppData/Local/Temp/XisuraModeSelection-20261016/`。
- 13:39追加只读证据：复验窗口出现Quiet→Turbo→Quiet请求，接口Applied/InterfaceAcknowledged且无错误码，证明已不再全部发Turbo；不等于实物或延迟通过。13:39:11新鲜模式为balanced（字节0），此前office执行记录superseded，**尚未恢复原Turbo**。AI未发写入、未代恢复；用户反馈仍待，勿把该状态归因于尚未确认的键盘动作。审计目录新增 `user-roundtrip-events.json`、`user-roundtrip-readback.json`。

### 页面/Logo展示同步接续（13:46）

- 用户确认主按钮能切换实际模式；仍反馈选中模式、Logo与页面效果更新不同步、键盘响应慢。未单独确认Logo按钮无抖动，早先Turbo恢复未确认。
- 已定位预览立即被旧读回覆盖、结束时先按旧state.Mode再按新读回二次重画。新增展示用途 `requestedDisplayMode`，开始和结束统一走共享展示解析；页面模式、选中项、Logo/系统图标共用目标，未将待完成请求标记为硬件确认。
- 模式展示移到其他工作区重画前；键盘/外部模式直接同步，遥测回调不再独立驱动主模式。串行轮询改250毫秒，慢硬件仍可能延迟；保留减少动态效果及鼠标原过渡。
- 两项复现修复前失败；最终6/6检查通过、Release构建0警告0错误，Debug测试输出clean。实际同步与键盘延迟仍待用户反馈，不冒充已达标。
- 当前候选PID **6624**：`C:/Users/Administrator/AppData/Local/Temp/XisuraModePresentationCandidate-20261016/bin/Jiaolong.ControlCenter/release_win-x64/Jiaolong.ControlCenter.exe`；后台仍PID27284、原SESSION/HOSTOUT。109服务停止/禁用，未安装发布。
- 13:46:48：balanced、Logo开，24份配置及指令日志哈希不变，新增硬件请求0，主页读回提示0。保持当前模式，不自行恢复Turbo。
- 已请求用户游戏→办公→游戏并观察同步，再观察键盘速度，最后恢复本轮游戏；不能把本轮恢复游戏当作早先Turbo恢复。异常停止。报告 `docs/verification/2026-10-16-mode-presentation-order.md`；证据 `C:/Users/Administrator/AppData/Local/Temp/XisuraModePresentation-20261016/`。候选和证据供未完成复验保留，不重试此前被拒递归清理。

### 快捷键动画接续（13:55）

- 用户反馈：键盘界面响应几乎立即，但缺少过渡动画；界面按钮切换实机约半秒，仍待处理。上一轮“外部直接同步”导致动画被跳过，已仅将统一展示入口改为 `animate: true`，保留250毫秒串行轮询、原动画与减少动态效果设置。
- 修复前合同复现失败；修复后4/4通过，Release构建0警告0错误。Debug资源有既有PRI257/PRI263警告，测试输出已clean。未做性能轨迹或代点硬件。
- 当前候选PID **10848**：`C:/Users/Administrator/AppData/Local/Temp/XisuraHotkeyMotionCandidate-20261016/bin/Jiaolong.ControlCenter/release_win-x64/Jiaolong.ControlCenter.exe`；后台27284、SESSION/HOSTOUT不变。109服务停止/禁用，未安装发布。
- 13:54:28快照balanced（游戏）、Logo开；24份配置/指令日志哈希不变，硬件命令计数23→23，主页读回提示0。保留当前游戏模式，早先Turbo恢复未确认。
- 待用户仅用键盘确认过渡动画及响应并回到本轮游戏，异常停止；其他缺口与全部约束继承。报告 `docs/verification/2026-10-16-mode-presentation-order.md` 最新节；证据 `C:/Users/Administrator/AppData/Local/Temp/XisuraHotkeyMotion-20261016/`，候选及证据保留供继续验收，不重试被拒递归清理。

### 按钮延迟接续（14:08）

- 用户已验收快捷键动画和响应，要求继续减少界面按钮轻微延迟。
- 发现无跟随主模式仍同步整份目录，使用普通连接、会排在状态读取后。已最小修复：仅ManualMode且无显式页面/预设、所有页面不跟随时直接走模式连接，保留Flush、版本/取消、服务准入及读回；跟随/显式预设完整流程不变。
- 阻塞读取隔离测试生产修复前超时、后通过；含门禁/过时跟随/映射共4/4通过。修复测试原确认断言的轮询时序问题。Release构建0警告0错误，Debug测试输出已clean；非实机速度测试。
- 当前候选PID **30776**：`C:/Users/Administrator/AppData/Local/Temp/XisuraModeLatencyCandidate-20261016/bin/Jiaolong.ControlCenter/release_win-x64/Jiaolong.ControlCenter.exe`；旧10848核实路径后退出，后台27284及SESSION/HOSTOUT不变。109服务停止/禁用，无安装发布。
- 14:08:09：balanced（游戏）、Logo开，24份配置/指令日志哈希不变，硬件请求32→32，主页读回提示0；不自行恢复Turbo。当前四页跟随、自适应均关。
- 待用户比较按钮切换响应并恢复本轮游戏。报告 `docs/verification/2026-10-16-mode-command-latency.md`；证据 `C:/Users/Administrator/AppData/Local/Temp/XisuraModeLatency-20261016/`。候选/证据保留，其他缺口及早先Turbo恢复未确认仍继承。

### 模式优化边界补验（14:16）

- 仅补测试：四页分别跟随、全不跟随但显式使用GPU第一档，模拟管道验证目录发布和所选页面/档位/版本没有被快速路径省略；模拟端拒绝硬件请求。新测试与阻塞读取回归2/2通过，不替代实机跟随效果。测试Debug输出已clean，未重建或更换当前候选。
- 14:15:57客户端30776、后台27284存活，新鲜状态回包持续；24份配置/指令日志哈希不变、硬件请求仍32。109服务仍停止/禁用，无安装发布。证据见上一报告最新节及 `XisuraModeLatency-20261016/follow-safety-verification.json`。
- 用户按钮延迟比较问题仍待回复，不重复提问；全功能及正式安装版未达标，其余缺口继续保留。

### 等待用户反馈（14:19）

- 连续三轮仍缺同一实机比较反馈，目标标记blocked（等待反馈，非完成）。已请求用户主页游戏→办公→游戏，比较按钮实际延迟及页面/Logo动画，异常停止；不重复提问或代点硬件。
- 14:19:08候选30776、后台27284存活，成功状态回包新鲜，硬件请求仍32，109服务停止/禁用；未安装发布。候选、配置备份及上述证据保留。
- 用户回复后从此候选及最新报告接续，不重跑已通过的快捷键动画和灯光四项；其余功能缺口、早先Turbo恢复未确认及所有禁止事项不变。

### 用户反馈后接续（15:05）

- 用户回复“当前的响应速度可以”：按钮响应验收通过，之前快捷键动画及响应已通过，不重测。只读快照15:04:52为balanced（游戏）、Logo开，常亮/亮度3/RGB204,255,0/速度1，本轮游戏恢复已确认；早先Turbo恢复未确认。
- 客户端30776、后台27284保持，109服务停止/禁用，无安装发布。证据 `XisuraModeLatency-20261016/mode-latency-accepted.json`，报告 `docs/verification/2026-10-16-mode-command-latency.md` 最新节。
- 下一项接续Logo开关按钮抖动，实灯开关已通过，只需用户确认按钮是否仍回弹/抖动及有无错误；不重测亮度/颜色/速度/两灯效。其余功能缺口及全部用户边界继续继承。
- 已核实候选路径，仅导航至灯光页，UIA确认LogoToggle可见/可用/On；已请求用户关→等稳定→开，仅反馈回弹/抖动及错误。15:06:35请求计数40，最新硬件日志为用户15:04模式操作，导航未产生新硬件日志。证据 `logo-check-ui.json`、`logo-check-ipc.json`；等待此条新问题，不再等待已通过的按钮响应。

### Logo通过，接续颜色入口（15:08）

- 用户回复“A面标志开关没有问题”，灯光页按钮复验通过；不再列抖动为缺口。15:08:06快照balanced、Logo开，常亮/亮度3/RGB204,255,0/速度1，证据 `logo-accepted.json`。不将灯光页通过自动算作快捷菜单入口/安装版通过。
- 同一候选30776/后台27284，只导航/读取UIA确认RGB编辑框、色环、HEX可见可用；硬件请求当前44（含用户Logo操作）。无源码或硬件修改，无安装发布。
- 下一项仅验RGB输入与色环：用户RGB设红→色环选蓝→HEX恢复 `#CCFF00`，其他参数保持，异常停止；等待实体反馈及恢复读回。不重测亮度、速度、两灯效。报告 `docs/verification/2026-10-16-lighting-input-acceptance.md`，原证据沿用 `XisuraModeLatency-20261016/`。

### 颜色通过，灯光预设语义待明确（15:12后）

- 用户回复“显示都没有问题”，RGB及色环入口通过；15:12:25快照恢复balanced/Logo开/常亮/亮度3/#CCFF00/速度1，证据 `color-accepted.json`。
- 检查下项灯光预设时发现 `UsePresetAsync` 调用 `Catalog.ApplyAsync(key.Mode, Catalog.NativeModeFor(key), PresetUse, Lighting, key)`，会进入整机模式链路（槽2还可采用历史均衡基准Turbo）；未让用户执行。已询问期望仅应用灯光（推荐）还是同时切整机模式，等待答案，依赖此决定的代码尚未修改。
- 独立处理用户既有“不要读回/待验证提示”要求：删除灯光成功路径的“指令已确认/实际发光待目视确认/实际生效未确认”说明；公共PagePresetToolbar上下文去掉“部分设置未读回”，仍显示提交名称，未改执行证据/错误路径。源码已改，尚未构建/替换候选。
- 当前运行仍候选30776、后台27284，安装109服务停止/禁用；无安装发布。下一步明确预设语义后最小修复并验证，再安排用户预设往返，不重测已通过灯光项目。

### 灯光预设隔离完成源码修复（15:25）

- 用户明确“只应用灯光”。`UsePresetAsync`改为仅SetKeyboardLightingCommand且Logo字段null，保留跟随开关，成功后保存槽位/独立设置并发布目录，按灯光读回设置当前预设。开启灯光跟随时Catalog只发布，由原灯光协调器处理；不重用整机应用。主页主动切模式仍保留整机流程。
- 两项修复前复现均失败；修复后4/4通过，最终Release构建0警告0错误。中途CS8602及XAML级联错误已修正并重跑；Debug测试输出已clean。相关调试说明文本已移除，实际错误与执行证据仍保留。
- 当前候选PID **28476**：`C:/Users/Administrator/AppData/Local/Temp/XisuraLightingPresetCandidate-20261016/bin/Jiaolong.ControlCenter/release_win-x64/Jiaolong.ControlCenter.exe`；旧30776核实路径后退出，后台27284、SESSION/HOSTOUT不变；109服务停止/禁用，无安装发布。
- 15:24:22快照balanced/常亮/亮度3/#CCFF00/速度1/Logo开。启动及打开管理界面后，24份配置/指令日志哈希不变、命令58→58。管理中当前编辑游戏·安静，实灯仍原值，没有代点硬件。
- 报告 `docs/verification/2026-10-16-lighting-preset-isolation.md`，证据 `C:/Users/Administrator/AppData/Local/Temp/XisuraLightingPreset-20261016/`；preferences-backup保留本轮原preferences及control-presets-lighting，测试后必须精确恢复，不能丢弃个人存档。原存档仅Gaming:1、Office:3，Office:1可临时测试。
- 下一项用户手动管理中选办公·安静，改蓝色并保存（实灯应不变），返回当前电脑使用该预设（只灯变蓝，整机仍游戏），最后HEX恢复#CCFF00。暂不启用跟随；等待此轮实物反馈和配置恢复，不重复已通过的基础灯光与模式响应。

### 保存/使用反馈后先处理恢复差异（15:31）

- 用户回复“当前没有问题”，记录保存/使用反馈；不能据此通过精确恢复。15:30:46新鲜快照balanced、常亮/#BCBCBC/亮度2/Logo开/速度1，并非原#CCFF00/亮度3。上一条恢复步骤漏了预设自带亮度2，已请求用户在当前电脑页面恢复HEX及亮度3、确认能保持。
- 日志15:29:23 Quiet、15:29:27 Balanced两次模式请求，15:29:51灯光请求；已询问用户是否另手动切办公→游戏或开启过随模式。未知来源不宣称无模式写入，也不擅自判为预设自动切换；当前新UsePreset/选择器接线仍仅本页灯光，无源码新改。
- 灯光跟随/其他页跟随/自适应现在均关。槽位Gaming:1原灰色/亮度2、Office:1新蓝色/亮度2；原备份及当前副本都保留在 `XisuraLightingPreset-20261016/`。原始preferences/control-presets-lighting文件尚未恢复，测试后需精确恢复；注意临时后台目录缓存可能保有较高修订，必要时按既有授权受控重启临时后台，不启旧服务或重放硬件。
- 下一步等待此条基线恢复及操作来源答复，再继续随模式验收。候选28476、后台27284保持，109服务停止/禁用；无安装发布。详细证据见灯光预设报告最新节。

### 恢复通过，开启跟随补漏（15:45）

- 用户说明主动选择游戏·安静导致灰色，已恢复颜色和亮度3。15:38:19读回balanced/常亮/#CCFF00/亮度3/Logo开/速度1，`XisuraLightingPreset-20261016/preset-use-restored.json`。历史两个模式请求未另获逐项说明，不以最终balanced断言整轮无模式写入。
- 纠正上轮实现假设：FollowCurrentPresetAsync实际只同步UI执行状态。移除整机应用后，开启灯光跟随的立即应用遗漏；已在显式开启事件中ResolveTarget后调用仅灯光UsePresetAsync。关闭及后台只读刷新未新增应用动作。
- 接线修复前失败、修复后2/2通过，Release构建0警告0错误，Debug输出已clean。当前候选PID **25704**：`C:/Users/Administrator/AppData/Local/Temp/XisuraLightingFollowCandidate-20261016/bin/Jiaolong.ControlCenter/release_win-x64/Jiaolong.ControlCenter.exe`；旧28476核实退出，后台27284及SESSION/HOSTOUT不变，109服务停止/禁用，无安装发布。
- 15:44:45快照基线保持；15:45:19，24份配置/指令日志哈希不变，命令89→89，所有跟随/自适应均关。新证据 `C:/Users/Administrator/AppData/Local/Temp/XisuraLightingFollow-20261016/`；原偏好及存档回滚仍用上一目录preferences-backup，不覆盖或丢弃。
- 待用户灯光随模式开→主页办公→游戏→关闭跟随→恢复#CCFF00/亮度3；按当前槽位，游戏灰色/亮度2，办公蓝色/亮度2。此次只验主页链路；键盘/外部模式灯光跟随仍待单独核实，ObserveExternalModeAsync自身只失效状态，不能当已应用。原配置文件精确恢复及其他全功能缺口保留。

### 随主页模式通过，硬件基线恢复（16:14）

- 用户确认整轮“都成功生效”，随主页模式灯光开启/办公→游戏/关闭实物通过；本轮日志2次原生模式、4次灯光请求。首次恢复亮度仍2，UI/保存值/读回一致；单独调3后用户确认可保持，16:14:12新鲜快照balanced/常亮/#CCFF00/亮度3/Logo开/速度1，跟随/自适应全关。证据 `XisuraLightingFollow-20261016/main-mode-follow-restored-final.json`等，报告最新节。
- 原备份对照仅2项差异：preferences.LightingPresetSlots、灯光存档新增Office:1；其他个人配置一致。原文件尚待恢复，继续用 `XisuraLightingPreset-20261016/preferences-backup/`，不覆盖备份。
- 当前候选25704、后台27284保持，109服务停止/禁用，无安装发布。键盘/外部模式跟随仍未通过：ObserveExternalMode仅失效状态，UI刷新只读，AdaptiveAutomationWorker在Enabled=false返回。正只读追踪受权威执行器管理的既有入口；未代启跟随、未新增硬件动作。主页通过不能冒充键盘或退出客户端后的跟随已达标。

### 完全退出后灯光跟随实现，待实物验收（17:08后）

- 用户明确要求“完全退出后也跟随”。已实现独立服务Lighting worker、三模式冻结快照及SID/revision/原生模式受限租约；仅单页灯光，不写原生模式、性能或Logo，不启整机自动调度。初始/epoch/owner变化只建立基线，关闭/换owner/模式取消排队请求。外部模式并发观察重复失效已修正。
- 服务3项、客户端快照1项回归通过；客户端/隔离host Release0警告0错误，diff检查通过。原25704/27284均已不在，25704被其他进程复用，未按旧PID停止进程。
- 当前候选PID **2908**：`C:/Users/Administrator/AppData/Local/Temp/XisuraBackgroundLightingCandidate-20261016/bin/Jiaolong.ControlCenter/release_win-x64/Jiaolong.ControlCenter.exe`。临时host PID **17004**：`C:/Users/Administrator/AppData/Local/Temp/XisuraBackgroundLightingHost-20261016/bin/ManualHost/release_win-x64/ManualHost.exe`。新harness仅加入专用Lighting worker，无AdaptiveAutomationWorker/执行日志重放；旧SESSION历史路径不再代表当前现场。
- 17:08:38读回Balanced/Fixed/#CCFF00/亮度3/速度1/Logo开；启动IPC仅读状态及订阅，Execution空，无硬件命令，配置两文件哈希不变，全部跟随/自适应关闭。109仍停止/禁用，无安装发布。
- 已请求用户灯光跟随开→键盘办公/游戏→托盘完全退出→再键盘办公/游戏，暂留游戏；等待反馈后只读核对，重开同一候选，请用户关闭跟随并恢复原色/亮度3。不能提前把键盘或退出路径标通过。
- 两原配置精确回滚未完成，仍用 `XisuraLightingPreset-20261016/preferences-backup/`，不要被本轮preferences-before覆盖。报告 `docs/verification/2026-10-16-background-lighting-follow.md`；证据 `C:/Users/Administrator/AppData/Local/Temp/XisuraBackgroundLighting-20261016/`。原始设计/计划位于docs/superpowers；其余全功能缺口及禁止项继续继承。
- 随后只读复核进程仍17004/2908、跟随关、IPC无executeCommand。恢复脚本已准备并通过默认只读差异检查：证据目录 `Restore-OriginalProfiles.ps1`。尚未运行 `-Apply`，须先等用户键盘/退出验收及手动恢复原色/亮度3/游戏/跟随关；脚本会校验新鲜硬件基线、配置差异和准确进程路径，备份后停止临时进程再恢复两原文件，完成后仍停机。临时host重开须先处理stop/ready哨兵，避免误启动或重放。
- 17:14:53再次核对：17004/2908活跃，109停止/禁用，所有跟随/自适应关；IPC仍仅读状态及订阅，无executeCommand。本轮实物验收反馈连续三轮仍缺；可独立完成的实现、离线检查和恢复脚本已完成，后续需用户亲自操作且反馈。目标标记blocked等待本轮反馈，未完成；不代启跟随、不执行恢复、不关闭候选或后台、不安装发布。收到反馈后从本节恢复，先核对进程身份和实际现场，不重复已验项。

### 开启跟随报错修复，当前候选已更换（17:30）

- 用户反馈勾选随模式即弹“操作未完成”；键盘及完全退出路径未验。17:20:58灯光Applied、17:20:59跟随配置IdempotencyConflict、17:21:12后台重试配置Applied。实际为手动灯光写入推进revision，而并发跟随元数据入队前绑定旧值；服务CAS正确拒绝。只有1次灯光写入，无模式/CPU/GPU/风扇写入。
- 最小修复 `HomeControlSession.ExecuteAsync`：仅Update且Enabled=false的配置，在队列出队后先刷新状态，服务调度仍关时再绑定新revision；单次提交。Enable/Disable保留旧CAS，真实拒绝仍通知，无硬件重试或错误隐藏。新隔离测试先expected1/actual0失败，修复后与灯光启用隔离测试2/2通过；Release0警告0错误，Debug输出已clean。
- 新候选PID **18484**：`C:/Users/Administrator/AppData/Local/Temp/XisuraLightingRevisionCandidate-20261016/bin/Jiaolong.ControlCenter/release_win-x64/Jiaolong.ControlCenter.exe`，旧2908准确路径核实后停止。临时host仍 **17004**，未重启、未更换服务；109保持停止/禁用，无安装发布。
- 重开前后两份配置哈希不变、日志3→3，无新硬件动作。新鲜读回Balanced/Fixed/灰色#BCBCBC/亮度2/速度1/Logo开，灯光跟随=true、自动调度=false（这是用户开启后的测试状态，尚未恢复#CCFF00/3）。后台revision2、三模式灯光快照已保存。
- 当前待反馈：用户取消→重新勾选随模式，确认无弹窗；无错再仅键盘办公→游戏，暂不退出。之后再验完全退出路径；用户手动关跟随及恢复原色/亮度3后，才执行原文件恢复。原恢复脚本已更新到18484候选路径，未运行Apply。证据 `C:/Users/Administrator/AppData/Local/Temp/XisuraLightingRevisionAudit-20261016/`，报告后台灯光跟随文档最新节。原备份与全功能缺口/约束不变；本轮收到新故障并完成修复，等待阻塞审计重新计数。

### 键盘跟随通过，轻量查询降低延迟候选（17:43）

- 用户确认开启及键盘跟随“整个过程都已经没有问题”，但灯效稍慢于模式，要求略降延迟。开启冲突实物复验与键盘跟随通过；完全退出未验。
- 专用灯光路径原来每次观察/租约检查都调用包含Windows电源及OEM CPU读取的完整ModeEvidence。现仅这两处改用新鲜ReadNativeModeEvidenceAsync，Windows仅查询原生模式，桥接转发；完整性能证据读取保持。250ms、两次稳定样本、SID/revision/模式守卫不变。新测试先完整读取计数1→期望0失败，修复后4/4服务回归通过，Release隔离host0警告0错误，Debug输出已clean、diff检查通过。实际延迟是否改善仍待，不记录虚构耗时收益。
- 临时后台已从17004受控换为 **32448**，路径 `C:/Users/Administrator/AppData/Local/Temp/XisuraLightingNativeReadHost-20261016/bin/ManualHost/release_win-x64/ManualHost.exe`。客户端仍 **18484**、LightingRevisionCandidate路径，已自动重连。109停止/禁用；无安装发布。
- harness只从一次性冻结输入携带同一SID的Enabled=false、recovery=null配置，并保留永久手动接管栅栏；仍不启AdaptiveAutomationWorker或执行日志重放。输入已移至新证据目录consumed-lighting-follow-handoff.json，不重复用于下次重启。此harness仍loaded=true，缺新安全交接时启动空配置；生产存储未改。
- 17:43:29新鲜读回Balanced/Fixed/灰色#BCBCBC/亮度2/速度1/Logo开，Execution空；跟随开、调度关。启动无executeCommand/硬件命令日志，原配置两文件哈希不变。新证据/源码 `C:/Users/Administrator/AppData/Local/Temp/XisuraLightingNativeRead-20261016/`；报告仍为后台灯光跟随文档最新节。
- 当前请求：用户键盘办公→游戏比较延迟；若可接受且无异常，托盘完全退出后再办公→游戏，暂留游戏并反馈。随后AI重开同一候选（18484路径，不是安装版），用户关跟随、恢复#CCFF00/亮度3/游戏，才精确恢复两原文件。原恢复脚本host路径已更新到LightingNativeReadHost，未运行Apply；原备份与全部剩余验收/安全约束继承。

### 延迟及完全退出通过，重开待恢复（18:04后）

- 用户对当前问题答“没问题”：键盘跟随延迟可接受、完全退出客户端后仍随键盘切灯光，两项通过。只读发现仅32448后台，客户端不存在；最后IPC状态回复18:04:18，18:04:27/30/32随后三次灯光Applied且无其他硬件命令，与退出后实物反馈相符。
- 18:04:56新鲜读回Balanced/Fixed/#BCBCBC/亮度2/Logo开/速度1；跟随开、调度关，原基线尚未恢复。证据在LightingNativeRead目录accepted-keyboard-exit-journal/readback文件。
- 已重开同一LightingRevisionCandidate路径，客户端PID **30268**，后台仍 **32448**；恢复阶段证据 `C:/Users/Administrator/AppData/Local/Temp/XisuraLightingFollowRestore-20261016/`。109服务停止/禁用，无安装发布。
- 接续先请用户关随模式，当前电脑HEX #CCFF00、亮度3并等3秒确认；AI核对新鲜读回和保存值后，才能运行原两文件恢复脚本。脚本在XisuraBackgroundLighting目录，已指向LightingRevisionCandidate与LightingNativeReadHost；原备份仍用XisuraLightingPreset/preferences-backup，不覆盖。此项实物通过不替代全部功能总账验收，禁止项及未完成事项继承。

### 灯光恢复闭合，快捷项通过及后续自验授权（19:24后，当前权威现场）

- 用户确认关跟随及原色/亮度3恢复“没问题”；19:23新鲜读回和保存值均为Balanced/Fixed/#CCFF00/亮度3/速度1/Logo开、所有跟随/调度关。受控运行Restore-OriginalProfiles.ps1 -Apply，备份测试配置后停止30268/32448，恢复两份原文件，哈希逐字节匹配原备份。临时Office:1及Gaming/Office选槽差异已撤销，原备份未改。
- 清空旧内存目录缓存的方式是受控重启临时host，不重放指令；一次性交接输入已消费。当前host **30076**：LightingNativeReadHost路径；客户端 **17380**：LightingRevisionCandidate路径。精确路径见基础快捷项报告。19:25:35重开后原基线保持、自动配置为空，启动早期命令日志哈希不变、两原文件原哈希保持；109停止/禁用，无安装发布。后台灯光跟随计划7项已完成，此项不等于全功能目标完成。
- 用户随后确认主页快捷菜单“背板灯”关→开“无问题”；最终新鲜Logo开、原色/3/游戏保持。Win键关闭时阻止开始菜单、开启后恢复并Esc收起亦获“没问题”。两基础入口实物通过。用户最新要求后续基础项由AI以不影响正常使用方式自验，不再逐项打扰（本文件边界段已同步）。
- 已自行检查并运行HomeQuickSettingSemantics、PendingQuickSettingStates、WindowsKeyLockController、KeyboardIndicatorService四组10/10回归；假钩子/纯映射，无真实输入或无线写入。后台UIA只读显示Win开、Logo开、Fn开、触控板开、Caps关，命令日志及两配置前后哈希不变。既有Debug PRI资源警告未变，测试输出已clean，无业务代码新改。
- 恢复证据 `C:/Users/Administrator/AppData/Local/Temp/XisuraLightingFollowRestore-20261016/`；快捷Logo `XisuraQuickLogoAcceptance-20261016/`；基础自验 `XisuraBasicQuickAcceptance-20261016/`。报告 `docs/verification/2026-10-16-basic-quick-controls.md` 及后台跟随报告最新节；总账已更新灯光与快捷入口，其他CPU/GPU/风扇、无线/Fn/触控板等实际缺口保留。后续基础检查独立推进，不用离线10项代替未测实物，不再重复恢复已闭合步骤。

### 离线诊断核心链路后台实测（19:43）

- 不打断用户：独立进程从实际LightingRevisionCandidate DLL运行离线Collect/SupportBundle/DestinationCopy；独立不存在管道，现有客户端17380/host30076连接保持。只读设备库存、已有日志与服务查询，不启新采样或硬件命令。
- 生成完整本地ZIP11条目、10校验、3JSON、个人路径/SID模式扫描、新建/覆盖/清暂存通过；8项打包及失败保旧文件回归通过。原始ZIP与候选目录临时加的3工具文件已清除；两原配置、命令日志及候选DLL哈希前后不变，109停止/禁用，无安装发布。
- 首次仅工具程序集加载失败，修正Bootstrap后实测通过；无业务代码改动。证据 `C:/Users/Administrator/AppData/Local/Temp/XisuraOfflineDiagnostics-20261016/verification.json`、host.log及源码；报告 `docs/verification/2026-10-16-offline-diagnostics-core.md`。离线GUI保存/断线交互未本轮验证，候选服务无客户端独立留存与最终安装版仍待，不泛化核心链路证据。
- 清理复合命令遭自动审批blocked by policy，未执行、未重试其中删除；首次错误日志656字节/空日志及工具构建目录因此保留C: Temp。只读状态检查已另行完成，两个测试项目标准clean成功。后续不要重试该被拒删除；保留基础自验授权和所有性能/睡眠/显示/游戏/跑分/轨迹边界，继续总账其余缺口。

### 候选性能页 AC 频率恢复准备（19:57，待用户）

- 已只读核对：当前接电、Balanced、Windows平衡方案，AC/DC均4700MHz，powercfg /qh独立一致。当前SPL54/SPPT108等是读回，不是默认值；不改回历史3200或45/55。源代码确认实时频率编辑保留DC，排除未变功耗/Boost等，同模式Windows-only批次不重写原生模式；未代写任何性能值。
- 已向用户发出**性能参数**往返请求，非基础快捷重复验收：性能页当前电脑AC4.7→4.6GHz，等约10秒→4.7，DC不改、不用预设/均衡/跟随；异常停止反馈。仍须用户操作，基础自验新授权不允许AI代写。
- 只读配置观察器PID **14640**，19:57:18启动、最多15分钟，2秒查询一次powercfg配置，首次4600仅存一份中间值，未采集运行性能轨迹。下轮先查真实进程及intermediate/error/timeout文件；不要因缺反馈重启观察器或重复发问题。原客户端17380/host30076保持，109停止/禁用。
- 报告 `docs/verification/2026-10-16-candidate-cpu-frequency.md`；证据 `C:/Users/Administrator/AppData/Local/Temp/XisuraCandidateCpuFrequency-20261016/`。收到反馈后核对独立Windows读回最终4700/4700、原生模式与CPU无关字段、Execution.Fields原归属清理。当前harness无持久执行日志，别把本轮归属验证泛化为安装版跨重启验证。全部目标仍未达标、不安装发布；其他总账缺口保留。

### AC 往返确认，CO=-50与范围修复（20:28，当前权威现场）

- 用户确认已按指示试调频，要求同类可恢复调节由AI操作，并要求可调范围足够广、明确当前CO。前述对应手动限制已由最新授权替代；其他禁止项、未知协议门禁、全部用户验收前不安装发布均继承。
- AC用户往返20:01独立捕获4700→4600→4700，DC4700不变；CPU无关字段保持，原host进程Execution.Fields清空，两原配置哈希不变。仅证明Windows配置及本进程归属恢复，非运行性能/安装服务跨重启。报告2026-10-16-candidate-cpu-frequency.md已更新；不重复调频。
- CO当前实际8核均**-50步**：20:09写权限关闭只读已有D5，8核均0xFFFFFFCE。原host±30范围误拒有效响应，非必须写硬件才能读。21个相关源文件将软件负边界扩至-50：全核/逐核UI、草稿/预设/命令、服务门禁、传输、完整快照与恢复；正向写仍拒绝，原正值读回合同/兼容性/拓扑门禁不变，不宣称通用硬件/稳定范围。3项服务+2项客户端回归通过，实机CO未改，当前PBO另为1×。
- **新运行目录** `C:/Users/Administrator/AppData/Local/Temp/XisuraCurveRangeCandidate-20261016/`。host **44232**：bin/ManualHost/release_win-x64/ManualHost.exe；客户端 **33048**：bin/Jiaolong.ControlCenter/release_win-x64/Jiaolong.ControlCenter.exe。两Release构建均0警告0错误。旧17380/30076已退出，不按旧路径/PID操作；旧host有stop.txt，勿直接重启。新host沿用BackgroundLighting/host源码，无性能自动worker/持久重放，store隔离空配置，所有跟随及调度偏好false。
- 正常接口新鲜hardwareReadback全核/8核-50，字段available、-50..0；性能当前电脑实窗ValueBox CO=-50、频率=4.7。启动及仅导航未产生硬件指令，新host日志0条、IPC仅读状态/订阅。游戏、其他CPU字段、原色#CCFF00/亮度3/常亮/速度1/Logo开及两原配置保持，109仍停止/禁用。不要把当前读回或假传输恢复测试当实机CO往返/稳定性通过。
- 报告 `docs/verification/2026-10-16-curve-optimizer-range.md`；证据仍 `C:/Users/Administrator/AppData/Local/Temp/XisuraCandidateCpuFrequency-20261016/`，新增range-final-readback/verification、UIA、启动记录，21文件改前副本供脏树精确回退。原LightingPreset/preferences-backup两原配置恢复已闭合，不再重复恢复。
- 清理新候选obj/7份非运行项目bin及两个测试Debug输出的组合命令遭自动审批blocked by policy，整条未执行；不重试绕过。精确清单generated-cleanup-targets.json；运行候选/证据/源改前副本为继续验收及回退保留。此前诊断helper清理拒绝仍保留。
- 接续：继续核对其他参数实际能力与过窄软件范围，及功能总账剩余CPU/GPU/风扇/基础/安装前验收缺口。CO本机实际写入和长期稳定性未验，不擅自跑负载或追求更低偏移；不泛化-50为所有CPU边界。已回答用户当前CO实际值，无需再追问其手动重做基础或已完成调频项；全目标保持active，未完成。
### GPU偏移范围修复与缓存包络校正（21:07，当前权威现场）

- 上轮为实际进展：CO=-50读回/范围修复已闭合。按用户扩大过窄软件范围要求，本轮只读查到GPU驱动核心±1000MHz、显存-1000..3000MHz，但UI/合同/预设都截±200MHz；现已同步P0目标合同/保存/设备基线/编辑器。显存用驱动范围；核心需同时保留当前127点V/F曲线（逐点±200MHz现有合同），当前0/75MHz节点余量故UI为-200..125MHz。未扩大V/F逐点合同，不把软件或驱动范围端点当稳定保证。
- GpuVfState.PstateOffsetRange共用计算、1MHz向内对齐及完整读回/拓扑/错误门禁。服务能力缓存必须保留驱动包络（core preserveCurve:false）；UI及预设使用前按最新曲线计算可执行范围，避免把启动余量缓存为永久限制。实际硬件写前动态范围/原值/AC/温度/曲线/恢复检查均保留，无NVAPI协议修改。
- 5项范围针对性回归通过，涵盖合同/预设宽基线、窄驱动/越界/风险门禁、假GPU显存500→0保留核心和曲线。缓存校正后两项服务/一项客户端再次通过。真实硬件本轮零写；不能把假设备500MHz往返视为本机GPU实测。
- 初版GpuRangeCandidate 34244/42840曾通过实窗范围及零命令检查，21:01复查两进程均已不存在，原因未确认；没有按旧PID重启。最终独立构建并核对原配置/参数基线后启动，两Release0警告0错误。
- **当前运行**根 `C:/Users/Administrator/AppData/Local/Temp/XisuraGpuRangeFinalCandidate-20261016/`：host **48248**，bin/ManualHost/release_win-x64/ManualHost.exe；客户端 **21264**，bin/Jiaolong.ControlCenter/release_win-x64/Jiaolong.ControlCenter.exe。所有以前PID/候选路径都是历史。host源码仍BackgroundLighting/host，无性能自动worker/持久执行重放，隔离空store；所有follow/adaptive偏好false。
- 21:07新鲜正常接口：游戏、8核CO=-50、AC/DC4700、其余CPU和灯光原色/亮度3/Logo开保持；GPU0/0及电压-偏移表不变。两原配置精确原哈希保持；新host命令0，IPC仅读状态/订阅；109Stopped/Disabled。GPU页实窗核心-200..125、显存-1000..3000MHz，值0，步进1，驱动能力core±1000MHz避免缓存误限。无需用户重复调节已验项。
- 报告 `docs/verification/2026-10-16-gpu-pstate-ranges.md`；证据 `C:/Users/Administrator/AppData/Local/Temp/XisuraGpuPstateRange-20261016/`，以gpu-final-*、final-cache-*为最终现场；source-before保留九文件脏树精确回退副本，勿git整文件恢复。源/协议/恢复正确性已核对，但候选实机GPU非零写入、独立读回/恢复、长期稳定性及其余总账仍待；不安装发布，完整目标active。
- 初版obj/7份非运行项目bin清理被自动审批blocked by policy，整条未执行、无更细理由；不重试绕过。早先CurveRange/诊断helper/测试Debug拒绝清理继续保留。最终完整构建暂留供下轮验收/增量构建，旧原配置恢复闭合，不重复恢复。下一步优先按总账推进已授权的小幅可恢复参数与基础功能验收，未知硬件协议/游戏/跑分/轨迹/睡眠/显示切换等限制不变。
### 候选显存1MHz实机往返闭合，GPU持久恢复日志验收后台（21:15，当前权威现场）

- 本轮实际进展：在用户同类小幅可恢复调节授权下，候选显存0→1000→0kHz于21:13通过；签名原厂KaronOC.dll只读独立读数0→1000→0，核心始终0，127点偏移曲线完全保持。CPU/模式/灯光和两原配置哈希不变。内存及隔离磁盘Fields恢复空、Unresolved=[]；两指令均Applied/Changed。无游戏/跑分/轨迹/睡眠/显示切换，不代表高偏移或长期稳定性通过。
- 首次原host48248因无持久GPU恢复日志被生产门禁拒绝gpuRecoveryJournalUnavailable、writeAttempted=False，读回基线保持。未绕过/弱化门禁，改为隔离验收host显式使用全新ControlExecutionJournal并传provider/runtime；不读ProgramData，不启动AdaptiveAutomationWorker或执行重放。临时host源码在XisuraGpuMemoryRoundtrip-20261016/host，构建0警告0错误。旧48248受控退出，旧out保留stop.txt；同客户端21264保持并自动重连。
- **当前host4436**：`C:/Users/Administrator/AppData/Local/Temp/XisuraGpuJournalHost-20261016/bin/ManualHost/release_win-x64/ManualHost.exe`。**当前客户端21264**：`C:/Users/Administrator/AppData/Local/Temp/XisuraGpuRangeFinalCandidate-20261016/bin/Jiaolong.ControlCenter/release_win-x64/Jiaolong.ControlCenter.exe`。旧hostPID全部过时，勿按旧路径请求读回。此host可用已有readback-request.txt/stop.txt协议。
- 活动恢复日志根：当前host out下 `gpu-recovery-session/20261016-memory-roundtrip/control-execution.json`。21:15已证实current.fields空、unresolved为空；应保留原始证据。新harness发现该session目录已存在会拒绝启动，**不要删除/换空目录掩盖恢复记录再重试**；需要受控重启时先检查既有磁盘证据、明确会话策略。该持久日志不代表启用了自动重放，也不读取安装版旧journal。
- 最终新鲜游戏、GPU0/0、CO=-50、AC/DC4700，灯光#CCFF00/3/Logo开保持；所有follow/adaptive仍false。109Stopped/Disabled；新host仅两次SetGpuMemoryOffsetCommand、仅读状态/订阅加两execute。未安装发布。报告 `docs/verification/2026-10-16-candidate-gpu-memory-roundtrip.md`，总账显存项更新。
- 证据 `C:/Users/Administrator/AppData/Local/Temp/XisuraGpuMemoryRoundtrip-20261016/`：根trial-report是最初零写拒绝；**with-durable-journal/trial-report及before/during/after、对应-oem是通过证据**；durable-final-readback/verification及journal-host-start是当前现场。三个阶段状态为配置证据，不连续采样性能。原两配置恢复已闭合，不重复恢复。
- 接续：候选GPU核心小幅实机往返/归属、曲线/界面预设跟随、其他CPU/GPU/风扇/基础缺口、最终全部用户验收仍未完成；继续按原安全边界与最新授权推进，不把本轮显存1MHz通过缩成全目标。构建/隔离源码/活动journal为接续及回退保留；此前自动审批拒绝的清理不重试绕过。完整目标active。
### 候选GPU核心1MHz往返与整表归属闭合（21:18）

- 本轮继续已有授权，实际核心0→1000→0kHz通过；预检接电/GPU56°C/全跟随关/0归属，原厂签名DLL与候选读数同序、显存始终0。126个可编辑VF点中间各+1000，恢复后127点完全相同，SHA256恢复8D01F6D05CFF5B89868521B6C4CB00FC7A47F4FB804E556E296F7BFC63975027。未启动游戏/跑分/轨迹等。
- 两条SetGpuCoreOffsetCommand均Applied/Changed，携带ExpectedVfOffsetsKhz，硬件/恢复门禁未绕过。中间manualLive核心字段Confirmed，恢复后内存/磁盘Fields空、Unresolved=[]，其他CPU/模式/灯光及两原配置哈希保持；21:17:57新鲜GPU0/0、CO=-50。
- 当前后台仍4436（GpuJournalHost），客户端21264（GpuRangeFinalCandidate），精确路径及隔离journal重启须先检查规则见前节，不改变。host累计4条Applied：两显存+两核心，未发送其他硬件命令；109Stopped/Disabled，未安装发布。
- 报告 `docs/verification/2026-10-16-candidate-gpu-core-roundtrip.md`，证据 `C:/Users/Administrator/AppData/Local/Temp/XisuraGpuCoreCandidateRoundtrip-20261016/`，包含trial-report、三阶段状态/OEM读数、127点node-checks、final-readback/verification及原配置哈希。全部是少量配置快照，不是性能轨迹；本轮不构建、不新增产物清理，被拒历史清理未重试。
- 总账已将候选GPU核心非零/独立读回/短时恢复与归属释放缺口关闭；仍保留直接VF曲线命令、实窗编辑/保存使用/跟随、负载稳定性及最终安装版跨重启等，不能用核心带动曲线的证据冒充直接VF命令已验。接续可优先直接VF小幅可恢复往返，随后其他功能缺口；完整目标active，全部用户验收前不安装发布。
### 直接VF曲线命令非零/恢复/持久归属闭合（21:23）

- 当前host4436/客户端21264不变。按已有小幅可恢复调节授权，两次直接SetGpuVfCurveCommand携带ExpectedOffsets原表，节点0不动、其余126点偏移各+1000kHz→完整恢复原表，于21:21 Applied/Changed；核心/显存全程0/0。与前轮SetGpuCoreOffset带动VF平移是独立入口，不混算。
- IPC与后台进程之外新NvapiVfInterop直接读取的三阶段127点哈希一致，原/恢复8D01F6D05CFF5B89868521B6C4CB00FC7A47F4FB804E556E296F7BFC63975027，中间2CC8167FB83DEA540CE2E96818746266103657F4060AD9311FD5FC4928ACAA9E。读取实例写权限false；共享产品解析，仅证明不依赖IPC缓存，不冒称独立供应商曲线解析。原厂签名DLL另证实两P0偏移始终0/0。
- 21:23新鲜状态GPU0/0、CO=-50、曲线完全原表；CPU/模式/灯光及两原配置原哈希保持；内存和隔离磁盘Fields空、Unresolved=[]。host累计6条Applied（各2次显存/核心/VF），无其他硬件命令；109Stopped/Disabled，所有follow/adaptive仍false，不安装发布。
- 报告 `docs/verification/2026-10-16-candidate-gpu-vf-roundtrip.md`；证据 `C:/Users/Administrator/AppData/Local/Temp/XisuraGpuVfCandidateRoundtrip-20261016/`，含trial-report、三阶段IPC与-oem/directOffsets、independent-stage-hashes、final-readback/verification及脚本。初版helper没插入直接读取而预检失败，未写入，first-helper-preflight保留；修正后只读预检和实际往返通过。
- 总账直接VF命令非零/恢复及归属缺口更新；仍待实窗节点编辑、GPU保存/使用/跟随、负载稳定性及安装服务跨重启。未跑负载/轨迹/睡眠/显示切换，本轮无构建，不重试被拒清理；活动隔离journal与证据继续保留。下一步按账本推进界面预设/跟随与其他功能缺口，完整目标保持active。
### GPU预设实窗保存/使用完成并恢复，发现重复同模式请求（21:35，当前权威现场）

- 新增实际进展：UIA点击另存当前→游戏安静Gaming:1；管理页改显存草稿1MHz→保存，两阶段均无硬件请求（原6条不增），payload无锁频/MUX/功率/电压写入。返回当前电脑后从使用预设选择Gaming:1，显存才变1000kHz；签名原厂DLL独立读1000，GPU页Confirmed，仅memory持有presetUse归属。
- **未完成问题**：本次使用先执行SetPerformanceModeCommand Balanced（21:30:58，beforeRawMode=rawMode）再显存；界面未主动切主模式。该重复模式请求可能有副作用，即使本次CPU/灯光/曲线保持。入口GpuWorkspaceV2.Presets.ApplyGpuPresetAsync→Catalog.ApplyAsync→HomeServiceRuntime.Control中applyNativeMode/CanReuseNativeConfirmation；下一步先系统性核清确认与页面模式语义，修复同模式非性能页应用的多余写入并回归，不能直接把逻辑模式等同有效性能确认。GPU跟随/节点编辑等仍待，不把已做硬件往返代替UI全验。
- 已用CAS显存1000→0恢复，原厂0/0、127点原表保持，其他CPU/模式/灯光无差异；内存/磁盘Fields空、Unresolved=[]。原10份配置仅GPU JSON/BAK及preferences三份改变；受控停止21264/4436、恢复这三份原文件后10份全哈希一致，临时槽已撤销。
- **当前host27756**：`C:/Users/Administrator/AppData/Local/Temp/XisuraGpuPresetResumeHost-20261016/bin/ManualHost/release_win-x64/ManualHost.exe`。**当前客户端24004**：`C:/Users/Administrator/AppData/Local/Temp/XisuraGpuRangeFinalCandidate-20261016/bin/Jiaolong.ControlCenter/release_win-x64/Jiaolong.ControlCenter.exe`。此前4436/21264已退出，旧host out有stop.txt，不按旧PID操作。
- resume-host源码 `XisuraGpuPresetUi-20261016/resume-host`，Release0警告0错误。它复用**原验收journal**绝对路径 `C:/Users/Administrator/AppData/Local/Temp/XisuraGpuJournalHost-20261016/bin/ManualHost/release_win-x64/gpu-recovery-session/20261016-memory-roundtrip/control-execution.json`，先验证文件存在、MRID6-23/V39身份、Current.Fields空及Unresolved空，否则拒绝启动。未删除/换空日志规避保护，没有性能自动worker/历史执行重放，不读安装版ProgramData。冷启动清掉测试预设目录缓存；源/活动日志保留供接续及恢复审计。
- 21:35最终新鲜游戏/GPU0/0/CO=-50/AC/DC4700/原曲线/灯光原色亮度3保持，全follow/adaptive false，原10文件哈希一致，新host命令0，109Stopped/Disabled，不安装发布。
- 报告 `docs/verification/2026-10-16-gpu-preset-ui.md`；证据 `C:/Users/Administrator/AppData/Local/Temp/XisuraGpuPresetUi-20261016/`，original-config/hashes为本轮原备份，test-config-before-restore为已撤销测试配置，原有灯光备份不覆盖、不重复恢复；original-config-restored和final-restored-*为当前现场。source动作/快照、test-preset、before/after-use及独立OEM读数保留。
- 本轮未改产品源码，仅临时验收host增加已闭合journal复用守卫。全部目标仍active，前述GPU核心/显存/VF小幅实机往返证据继续有效；重复模式请求和总账其他缺口未闭合。历史被拒清理未重试，当前完整构建/隔离源码/日志为后续修复及回退保留。
### GPU预设重复相同模式写入修复并实窗闭合（21:48，当前权威现场）

- 上节发现的问题已完成最小修复：HomeServiceRuntime.Control仅在Origin=PresetUse且仅GPU页时，新鲜ReadNativeModeEvidenceAsync与原控制基线都表明目标模式已选中，原始值存在、时间0..1秒才省略模式写。保持nativeConfirmed/VerifiedPerformanceMode严格语义，不把RequestStateUnverified升级成有效性能确认；变化/未知/过期/未来读回、主模式/性能页/多页/自动化保留原流程，读后复核并发/lifecycle/catalog守卫。
- 5项针对性回归通过（新测试先补全payload夹具后红绿）：同模式零重写/字段应用/不夸确认，未知/时间/变化回退，原GPU组合恢复、Boost精确策略、串行幂等及未确认模式需再请求。单个新case内覆盖多个相关条件，总体非全套回归。两临时host Release0警告0错误。
- 用上一轮UI已生成的Gaming:1测试fixture重现同一实际使用入口，显存1000→0实机/OEM独立恢复通过。修复host仅两条SetGpuMemoryOffsetCommand，**无SetPerformanceModeCommand**；GPU页Confirmed，NativeModeApplyState仍SubmittedUnverified。其他CPU/模式/灯光、原曲线及持久恢复记录保持。
- 原文件仅GPU JSON及preferences本轮改变，已恢复10份原JSON/BAK全哈希一致，测试槽撤销；受控冷启动清除测试目录缓存，新host零硬件指令，21:48新鲜GPU0/0、CO=-50、AC/DC4700、游戏/灯光原色亮度3保持，磁盘Fields空/Unresolved=[]，所有follow/adaptive仍false。109Stopped/Disabled，不安装发布。
- **当前host40284**：`C:/Users/Administrator/AppData/Local/Temp/XisuraGpuPresetModeFixRestoredHost-20261016/bin/ManualHost/release_win-x64/ManualHost.exe`。**当前客户端41320**：`C:/Users/Administrator/AppData/Local/Temp/XisuraGpuRangeFinalCandidate-20261016/bin/Jiaolong.ControlCenter/release_win-x64/Jiaolong.ControlCenter.exe`。临时host源码仍GpuPresetUi/resume-host，复用原GpuJournalHost隔离journal绝对路径，启动前要求身份匹配/字段空/无未解，不删除/换空/重放。27756/24004及中间48016/48604均历史，旧out有stop.txt。
- 报告 `docs/verification/2026-10-16-gpu-preset-native-mode.md`；证据 `C:/Users/Administrator/AppData/Local/Temp/XisuraGpuPresetModeFix-20261016/`，以final-restored-*、original-config-restored为当前；ui-pre-restore为确认应用已完成的中间态。早期UI快照早于异步命令完成，未因空日志而重发；helper首次新host缺readback文件仅预检失败，已修正临时工具Test-Path，不是产品问题。
- 下一步继续GPU随模式应用/节点实窗编辑及总账其他缺口。性能写仅限已有明确协议/读回/可恢复的同类小幅授权；不跑负载/轨迹/睡眠/显示切换。当前构建/原配置/测试fixture/活动恢复日志供后续验收回退保留，历史被自动审批拒绝清理未重试；完整目标仍active。

### GPU曲线三编辑入口草稿实窗通过（21:58，当前权威现场）

- 基础目标2625→2626MHz（当时可用2610～2750）；线性控制点0→1→0MHz；手动节点75→76→75MHz，201MHz越界拒绝。定向UIA失焦提交并等待900ms核对保持。仅当前电脑内存草稿，无保存/应用/恢复默认、无产品源码变更；基础平台草稿通过重开客户端丢弃，不以回填单值冒充完整曲线恢复。
- 最终新鲜127点原曲线/CPU全参数不变，GPU0/0、CO八核-50、AC/DC4700、游戏/Hybrid及原灯光保持，10原配置哈希一致，硬件命令0，持久Fields空/Unresolved空，109Stopped/Disabled。临时校验首次因时间戳比较及空对象Count误报，修正工具后通过，未触发硬件操作。
- **当前客户端13028**，路径仍GpuRangeFinalCandidate原bin；**host40284不变**，仍GpuPresetModeFixRestoredHost原out，复用GpuJournalHost原隔离journal。41320已退出，勿用历史PID。候选重开仅丢弃未应用内存草稿，无host重启/配置恢复必要。
- 报告 `docs/verification/2026-10-16-gpu-curve-editor-ui.md`；证据 `C:/Users/Administrator/AppData/Local/Temp/XisuraGpuCurveEditorUi-20261016/`，以final-result/final-readback（文件名final.json）及final-config-hashes为最终。本轮未生成构建/安装包/截图，脚本及小型证据供继续验收保留，历史被拒删除未重试。
- 接续：曲线“应用调整”实窗、GPU跟随/曲线重置及总账其余缺口仍待，既有直接VF实机往返证据不重复作废。禁止项和验收前不安装发布继续；完整目标仍active。

### 曲线实窗应用闭合，成功误报修复，用户主动重启后新基线（22:22，当前权威现场）

- 首次实窗950mV节点75→76MHz真实应用成功，但成功字符串“未提交项：无”被通用关键词识别误判，弹“操作未完成”并等待关闭，控件禁用。工具拒绝继续点禁用项，受保护IPC还原原曲线；独立读回/原配置/归属恢复通过。关闭误报窗后立即恢复控件，原因确认。只改GPU成功反馈：无跳过项用ShowTransientStatusAsync“已提交N项”，有跳过/真失败仍原错误流程。排查日志已全部撤销、HomeControlSession精确等于排查前。
- 用户22:14主动从开始菜单重启（系统1074及用户确认），工具连接因此中断，替换/复验未启动；未按观测超时盲重试。原40284/13028均结束。重启后只读见**Turbo/紫色常亮/亮度3/Logo开/速度1**，功耗读数变更，CO八核-50/AC/DC4700及GPU0/0保持。此为新现场，**不恢复旧游戏/黄绿色/旧功耗**。
- Release0警告0错误；两项现有针对性回归通过。22:21修复候选实窗节点75→76→75MHz两个方向都从更多/应用调整完成，IPC与直接禁写NVAPI三阶段全表一致，原厂DLL核心/显存0/0；不再弹错，三模式控件恢复enabled，FallbackRestore=null。全曲线/新基线CPU/模式/灯光等保持，原10配置哈希一致，持久Fields空/Unresolved空，109Stopped/Disabled。
- **当前host13220**：GpuPresetModeFixRestoredHost原out；**当前客户端18992**：`C:/Users/Administrator/AppData/Local/Temp/XisuraGpuApplyDiagnosticsCandidate-20261016/bin/Jiaolong.ControlCenter/release_win-x64/Jiaolong.ControlCenter.exe`。仅host专用灯光worker、隔离空store，无性能worker/执行重放；复用GpuJournalHost原journal。全follow/adaptive关闭。不得使用旧PID或把历史ready/readback当新现场。
- 报告 `docs/verification/2026-10-16-gpu-curve-apply-ui.md`；证据 `C:/Users/Administrator/AppData/Local/Temp/XisuraGpuCurveApplyUi-20261016/`：根trial-report为首次失败+备用恢复，**fixed-roundtrip/trial-report和final-ui/after-config-hashes及前中后读回**为通过；post-reboot-*记录新进程/基线。host原日志累计4条VF指令，首次2/修复后2，无模式/CPU等。直接NVAPI共用解析实现不冒充第二厂商验证。
- 下一步GPU随模式/曲线重置及总账剩余项目，已通过当前电脑曲线应用无需重复。当前构建供后续验收/回退，原源码副本/配置/证据保留；历史清理拒绝不重试。禁止项及全部验收前不安装发布继续，完整目标active。

### GPU跟随开关实窗通过，开启只应用本页（22:37，当前权威现场）

- UI另存当前到Turbo:1，仅把显存草稿设1000kHz并保存；锁频/MUX/功率/电压Keep，核心0/原127偏移。临时记忆槽指向1后，实窗开启GPU跟随0→1000，关闭后等3秒仍1000，再受保护IPC恢复0，原厂DLL/直接禁写NVAPI一致；未切原生模式、未改CPU/风扇/灯光，空恢复归属。未使用原Turbo:2旧锁频预设。
- 发现开启任意非灯光跟随页会连带应用其他已勾选页；真实IPC假服务回归预期1页/实际4页为红。最小修复PresetCatalogController.ApplyAsync加默认null的applyOnlyPage筛选，仅FollowPreferenceChangedAsync即时应用传page；正常模式/显式预设保持全部跟随页、关闭仅元数据、Current/version不变。新增分Performance/GPU/Fan开关测试，含关闭无写及后续模式多页保留；连同现有灯光/模式显式预设/过期开启共4项通过，审查无发现。共2红+4绿执行，未超10项。
- 实机单GPU开启/关闭在单页源码修复前已通过；新限制多页场景用假服务验证，未在实机开CPU/风扇等制造风险。跨模式/键盘GPU跟随、曲线重置及其余总账继续待验，不把开关验收泛化为全部跟随。
- 22:30受控冷启清临时目录缓存，GPU JSON/BAK与preferences恢复，原10文件全哈希一致。22:36新候选启动零新增指令，最终GPU0/0、原可写OffsetKhz127表及电压档位相同，CO八核-50/CPU参数、Turbo/紫色常亮亮度3/Logo开/速度1/Hybrid保持，journal Fields空/Unresolved空，109Stopped/Disabled，全follow/adaptive关闭。
- 辅助最终核对两次误报仅工具假设：驱动BaseFrequencyMhz节点读数部分+15MHz，可写偏移及档位未变；累计日志另有2条disabled的Adaptive配置元数据。已分开核对，不为匹配基础频率读数改写。host累计4条历史VF+本轮2条显存，原生模式/CPU/风扇指令0。
- **当前host3704**：GpuPresetModeFixRestoredHost原out；**当前客户端8180**：`C:/Users/Administrator/AppData/Local/Temp/XisuraGpuFollowScopedCandidate-20261016/bin/Jiaolong.ControlCenter/release_win-x64/Jiaolong.ControlCenter.exe`。13220/18992及中间22964均结束。host仍同原journal/隔离store/仅灯光worker，无性能worker或重放；当前候选包含曲线成功反馈及单页跟随两修复。
- 报告 `docs/verification/2026-10-16-gpu-follow-enable.md`；证据 `C:/Users/Administrator/AppData/Local/Temp/XisuraGpuFollowUi-20261016/`，follow-report为硬件开关/恢复，original-config-restored与final-result/final-config-hashes/final.json及scoped-client为最终；follow-red-detail/green/superseded为回归，原配置/test配置保留供复核。
- 新构建obj及4依赖bin经检查为生成产物，清理命令被自动审批blocked by policy拒绝，整条未执行、未重试；新目录全部仍保留C: Temp，当前客户端bin供运行/回退，勿声称已清理。旧被拒目标同样不碰。禁止项/不安装发布继续，完整目标active。

### GPU运行范围已明确，方案待调整；CPU只读协议复核（22:44）

- 用户明确GPU跟随**仅客户端运行时生效即可**，完全退出后无需；关闭窗口留托盘仍属运行。不能套用灯光的退出后后台范围。
- 源码确认现有外部键盘模式路径更新展示/失效归属，无GPU跟随应用。提出“客户端检测变化只提交对应GPU预设、服务复核过期/变更即拒绝且绝不重写原生模式、退出停止触发”，用户回复**需要调整方案**。已发自由文本追问具体调整点，待答；按brainstorming显式设计批准门禁，尚未写此新功能，不把前述范围答复当批准该方案。可继续独立只读/其他验收。
- 22:43正常IPC及22:44独立禁写PawnIO读取一致：8核CO=-50，PBO1×，AC/DC4700；CO-50..0/步进1能力保持。既有0x06逐核写/D5读、完整快照及恢复门禁只做源码核对，未实机CO/PBO写。温度墙/SPL/SPPT仍只读Unknown副作用，不解锁。功耗读数已随现场变化，不恢复历史73.8或45/55W。
- 10原配置不变、host累计仍6条既有硬件指令，本轮0新增，109Stopped/Disabled，host3704/客户端8180不变；报告 `docs/verification/2026-10-16-cpu-protocol-readonly-audit.md`，证据 `C:/Users/Administrator/AppData/Local/Temp/XisuraCpuProtocolAudit-20261016/`。无产品源码修改/构建/安装发布；GPU调整问题待答，其他总账完整继承，目标active。

### 用户改为完整退出恢复默认（最新产品要求，优先于旧灯光后台规则）

- 用户解释调整：客户端启动期间使用调节数值，关闭后恢复默认以撤销不合理调节。随后明确**完全退出客户端**才恢复（隐藏托盘仍运行）；CO当前-50而默认目标**-30**；GPU曲线偏移恢复**官方默认**；范围**全部，包括灯光**。
- 由此取消此前“完全退出仍继续灯光跟随”的产品要求；旧验收证据保留作历史，不能继续当最终目标。此前单GPU键盘跟随提案被用户回复需要调整，不实现旧提案。
- 未指定的CPU/Windows和灯光默认值无通用独立OEM复位依据，拟以本次启动前读回为恢复目标、风扇交还EC自动；CO-30及GPU官方复位为例外。此剩余语义待用户确认，尚未实施新退出流程或写任何新参数。
- 需求及只读架构边界见 `docs/verification/2026-10-16-exit-defaults-requirements.md`。已有journal/持久均衡基线不能冒充本次启动快照；未决GPU崩溃恢复不能冒充正常退出恢复。需要服务侧会话恢复、CAS/身份/epoch/完整读回与失败保留，不能先退出后盲写，不能解锁未知协议。
- Fn基础验收仅打开主页读到“Fn已开启”，没有执行开关或模拟按键；其只读源码盘点不当作实机通过。当前仍host3704/客户端8180、无新硬件指令，其他总账及禁止项继承，目标active、不安装发布。

### −30仅本机的设备配置组件已验（23:04，当前权威实现进展）

- 用户进一步明确“只有我的电脑是负三十，别人下载的话就恢复他们默认的值”。因此−30只能是具体设备绑定的本地覆盖；其他机器无匹配覆盖时使用调节前自身读回，不能按同型号/BIOS分配−30。其余CPU/Windows/灯光采用启动前读回、风扇交还EC是对其补充上下文的当前解释，用户未另指定数值。
- 已写实施计划 `docs/superpowers/plans/2026-10-16-session-exit-recovery.md`。完成第1步的组件：新Contracts/Models/ExitDeviceDefaults.cs定义nullable CO覆盖和SHA256设备键（有效MachineGuid+固件UUID+完整硬件身份）；ControlCenter/Services/ExitDeviceDefaultsStore.cs独立用户本地按键存储、无全局默认，严格schema/设备键/范围，损坏/未来/移植文件保留，原子更新。真实身份采集/会话绑定尚未接入，不把组件隔离当运行已隔离。
- ExitDeviceDefaultsStoreTests新4项先4红后4绿（另首次stub未用参数编译错误不算行为红）；覆盖跨同型号机器、空身份、无明文ID、无默认、无效/损坏/未来/错键保旧、null撤销及temp清理。审查无实质问题。未添加新依赖。
- **当前候选尚不具备退出恢复**；未实现服务会话基线/恢复命令、未改ExitFromTray/灯光后台生命周期、未写真实本机−30配置。勿退出候选冒充新策略验收。新鲜CO仍八核-50/PBO1/AC/DC4700，GPU及原10配置/硬件累计6指令保持，本轮0新增；真实exit-defaults目录不存在。host3704/客户端8180及其路径不变，109停止禁用。
- 报告 `docs/verification/2026-10-16-exit-device-defaults.md`，证据 `C:/Users/Administrator/AppData/Local/Temp/XisuraCpuProtocolAudit-20261016/` 中exit-defaults-*与defaults-stage-*。新3个仅测试配置的非递归清理也遭自动审批blocked by policy，整条未执行、不重试；精确路径/内容在generated-test-fixtures.json。历史被拒路径同样不碰。
- 接续第2步：服务真实设备键采集、服务签发应用会话（不能用SID或单条IPC连接替代）、每次启动前新鲜基线，退出时停止跟随并按明确目标恢复/核对/保留失败；再接真实PrototypeWindow。当前schema/存储未调用属于进行中的基础实现，不是最终交付。完整目标active，不安装发布，全部禁止项继承。

### 服务端应用会话与新鲜基线组件完成（23:24，当前权威进展）

- 第2阶段新增只读WindowsHomeHardwareProvider.DeviceRecovery：64位HKLM MachineGuid + WMI固件UUID调用已有设备键算法；Adaptive桥接转发。原始ID不记录。尚未在实机调用新API，也未写真实−30配置。
- 新`beginClientSession`协议1.1空载荷操作，可信PID/创建FILETIME由管道核验器同一进程句柄取得；服务会话绑定SID/登录会话/PID/出生时间，重连复用，其他进程/复用PID拒绝。CommandResult新增可空ClientSession句柄，客户端尚未调用。
- HomeServiceRuntime.ClientSession在硬件串行门内读取新鲜完整基线；新ClientControlSessionStore与原ControlExecutionJournal同根，独立client-control-session.json、AtomicJsonStore深拷贝落盘；旧服务/epoch/身份/损坏/未来版本及未决日志不覆盖。原journal仅新增内部RootDirectory，既有语义不变。生产仍默认原根，测试用GUID隔离Temp，未创建真实会话文件。
- 4项测试先红；初次实现3绿/1失败（InvalidDataException未转RecoveryRequired），补齐catch后失败项绿；加现有持久管道重连回归1绿，共10次执行、5个不同方法均有通过记录。首次测试int/ushort编译失误已修正，不计行为红。服务/Contracts编译成功，diff --check通过。详见`docs/verification/2026-10-16-client-control-session.md`及计划最新进度。
- 新鲜只读现场：host3704/客户端8180路径/出生时间匹配，109Stopped/Disabled；CO−50、PBO1、AC/DC4700，10原配置哈希一致，真实exit-defaults不存在；累计硬件6/禁用自动元数据2，原journal未决0/字段0。本轮0新增硬件指令。非提权进程路径读不到导致守卫先拒绝，提权只读核对通过，未重启候选。证据CpuProtocolAudit根client-session-{red,green,final}.log、client-session-stage-final/summary/boundaries及两个只读脚本。
- 测试自建GUID目录由fixture释放，XisuraClientSessionTests父目录为空。当前构建留C:供后续联调；历史所有被拒清理目标未碰，本轮无新清理拒绝，不需重复历史拒绝提示。
- 下一步第3阶段：先明确会话写入门禁/跟随收敛及归属CAS，恢复CO按设备配置或自身基线、GPU官方曲线复位及已管理偏移、其余CPU/Windows/灯光本次启动读回、风扇EC；读回失败保留记录；再接真正PrototypeWindow退出及进程结束保护。Begin组件**不等于退出恢复已可用**；当前运行旧候选尚无新规则，不能代退进行验收。全部其他总账缺口、禁止项及不安装发布继承，目标active。

### 会话写入校验与退出收敛完成组件验证（23:38，当前权威进展）

- 继续第3阶段：HardwareCommand可空ClientSessionId；Dispatcher传可信ClientIdentity，Coordinator显式携带到门内；Runtime执行前/门内双核对、先校验再重放。同SID外来进程不能复用旧指令；当前内部自动请求/预设发布限定当前会话归属。未使用请求AsyncLocal传身份。
- FreezeClientSessionWritesAsync先关入口再等硬件门，收敛已在执行的事务，拒绝排队/后续指令；取消/IO失败不重新开放，可信重试可继续。Closing持久化、不允许Begin重开。快照更新只准保留原捕获Active→Closing，缺失/损坏/未知版本/身份替换均保留拒绝，重试也复核磁盘；Begin缓存不得因文件丢失而重采调节后值。
- 新ClientSessionAdmissionTests7方法（5初始+2复查）和原会话3方法最终通过；最后组合9绿/1无效空catalog fixture失败，修为有效灯光预设后单项绿。全部记录见`docs/verification/2026-10-16-session-write-admission.md`；本轮10个不同方法，红绿有重复执行。服务/Contracts编译成功，diff --check通过。
- 强制开关`requireClientSessions`只在新测试启用，默认false、Program尚未开启；但Begin成功后即绑定。客户端尚不调用Begin/发送会话ID，Freeze尚无IPC/真实退出入口；不要先启用强制开关或更换实机候选而打断使用。不是已实现退出恢复，也不能永久保留兼容旁路作为最终方案。
- 新鲜只读现场/原日志与上一节一致：3704/8180、109Stopped/Disabled，CO−50/PBO1/AC/DC4700，10原配置哈希一致、真实exit-defaults不存在、硬件6/禁用元数据2、原journal未决0/字段0。本轮0新增硬件指令。证据CpuProtocolAudit根session-admission-*.log、session-admission-stage-final/summary/boundaries及两个只读脚本。测试自建GUID目录已由fixture释放，父目录为空；C:构建供后续联调保留，未碰历史被拒清理。
- 接续：会话字段归属/最近写入CAS及旧有效journal+会话文件丢失门禁；退出策略绑定和启动自动写入屏障；恢复CO本机覆盖/他机基线、GPU官方复位、其他基线与风扇EC；逐项核对/失败保留，然后进程结束保护/真实PrototypeWindow。CO本机覆盖和GPU复位是明确退出例外，不能因“本轮未改/无归属”直接略过；以启动值或最近写入值做外部变更比较。全功能目标active，所有禁止项及验收前不安装发布继承。

### 退出目标绑定/自动启动屏障/字段会话归属（23:56，当前权威进展）

- 强制模式Begin现在为Preparing；新增ConfigureClientSessionExitAsync及协议1.1 configureClientSession，设备配置（schema1/key严格匹配/CO null或−50..0）先落盘再Active，之后只准相同配置重试，Closing拒绝。未把−30写入默认值。普通/自动写入共用Preparing屏障。
- ClientControlSessionStore增ExitDefaults及Preparing转换；允许配置时仅改变明确目标，原捕获不变。Active发现配置重试/Begin读取快照失败等，BlockClientSessionForRecovery关闭后续写入；Preparing失败不开放。Freeze等待门后刷新当前快照并复核身份，保留并发配置结果。快照加QuickSettings；未知仍未知。
- OwnedField与FieldExecutionState增加nullable ClientSessionId，Control.cs三个创建点及SnapshotFields均转发，基线续用要求同会话。旧journal有字段归属而会话文件缺失时Begin拒绝，避免把已调值重采为默认。真正退出目标必须用启动快照，不能误用后来OwnedField.Baseline；最近值与SessionID供后续CAS。
- 新ClientSessionExitConfigurationTests5项先红/绿；复查Active失去可读持久记录仍能写入的缺口先红后补Block。最终组合10/10绿（新5+原会话/冻结/快照/精确boost5），编译及diff --check通过。模拟AC4700→4600→4500原值始终4700、最近值/会话ID落盘；他机CO−17无全局−30。旧Admission Fixture.Begin补无覆盖配置激活。
- 报告`docs/verification/2026-10-16-session-exit-configuration.md`；证据CpuProtocolAudit根session-exit-configuration-*.log及stage-final/summary/boundaries、只读核对脚本。实机仍3704/8180、109Stopped/Disabled，CO−50/PBO1/AC/DC4700，10原配置一致、exit-defaults不存在，硬件6/禁用元数据2、原journal未决0/归属0。本轮0实机写，测试自建GUID目录释放且父目录空；C:构建供接续，历史拒绝清理未碰。
- 下一步应直接完成End恢复/CAS/逐项结果持久化、模式归属及已完成会话归档，随后进程保护和PrototypeWindow；不要把本阶段当已经退出恢复。强制开关仍默认false且Program未启用，客户端未发Begin/Configure/会话ID，活动候选未更新。GPU键盘跟随/其他全账缺口继续，全部验收前不安装发布。
- GPU默认源码已定位ControlCenter/Services/GpuCurveFactoryDefaults.cs：核心0（带127点预期）→127点曲线0，确认失败可还原核心；显存不在该helper内。服务不可引用UI层或绕过ControlExecutionJournal.GpuRecovery；ExecuteProviderAsync通过CurrentAdmission绑定GPU父操作/epoch/SID。下一阶段需处理退出恢复时的服务内可信Admission与原GPU日志一致性，模式单独归属/归档也尚未实现。循环/游戏/跑分/轨迹/显示/睡眠等全部限制继承，完整目标active。

### 核心连带曲线/HEX/模式会话记录补齐（2026-10-17 00:11，当前权威进展）

- 着手End时发现原有归属数据不足，3项失败用例确认：core写会移动全曲线而未记录、灯光HEX无目标导致SubmittedUnverified、原生模式无会话ID。本轮修好必要前提；没有实现或部署End，不能声称已退出恢复。
- Control.cs新增TrackedCommandFields仅扩展归属集合（原CommandFields写门禁不扩大）；core目标带127点预期/新鲜曲线推导中间全表，手动/预设都跟踪依赖并延续初始表，预设未请求依赖不误列页面已提交项；IntendedValues补RGB→HEX。灯光确认回原值后释放归属。Contracts.ControlExecutionState新增NativeModeOwnerClientSessionId；已提交模式缓存会话ID由PersistExecutionAsync写入，Begin对模式单独归属也拒绝缺文件重采。
- 新SessionRecoveryOwnershipTests3红；10方法组合9绿/1回色后残留归属失败，补Lighting回原值释放后该单项绿，最终10不同方法均有通过记录。首次测试断言顺序MSTEST0017、实现switch变量重名CS0136均已修正，不当行为红。报告`docs/verification/2026-10-17-session-recovery-ownership.md`；编译及diff --check通过。
- 新鲜现场仍3704/8180、109Stopped/Disabled，CO−50/PBO1/AC/DC4700；10配置哈希一致、真实exit-defaults不存在、硬件6/禁用元数据2、原journal未决0/归属0。本轮0实机写。证据CpuProtocolAudit根recovery-ownership-{red,final,lighting-final}.log、stage-final/summary/boundaries及只读脚本；测试GUID目录释放且父目录空。C:构建供联调，历史拒绝清理未碰。
- 两现有agent仅做只读源定位，均已结束，未编辑/构建/实机操作。CPU精确恢复provider只支持boost的AC/DC索引及CO完整逐核字典，CO捕获需hardwareReadback；其余CPU需现有计划/门禁。GPU journal同父Admission下首次快照优先，provider清内存快照不等于持久未决消除，必须父End全部核对完成后才Resolve。fan生命周期可借串行Admission，但必须沿用真正会话SID/lease，不能用单IPC连接替代。
- 接续应直接做End（不再泛查）：冻结后可信内部Admission，持久保存目标/最近值与每项pending；CPU精确boost/CO走内部RestoreCpuField，其余按能力/方案恢复；GPU核心0→VF0→显存0与原GPU journal；灯光启动快照、风扇EC、模式归属、QS管理变化；外部变更拒绝覆盖，部分失败保留。注意Windows方案作用域及模式可能影响CPU参数的次序，先撤销本会话其他方案的已管理值，再还启动方案。全部成功才清本会话归属并完成/归档，再接进程保护与PrototypeWindow。强制开关仍false、客户端未接；GPU键盘跟随与其他总账缺口不丢，完整目标active，禁止项/验收前不安装发布继承。

### End执行器初版与现场变更（2026-10-17 00:37，当前权威进展）
- 新HomeServiceRuntime.ClientSession.Exit.cs实现冻结后串行恢复、逐项CAS/持久状态、CPU逐核/boost精确恢复、GPU核心0→VF127点0→显存0、启动灯光、EC Auto、模式归属；可信恢复Admission沿用原SID/原GPU journal。全部读回确认才清归属并Closing→Completed。JSON结构比较修复持久化缩进造成的重试误判。
- ClientSessionExitRecoveryTests 9/9，初始5项NotImplementedException红；覆盖总恢复/重复、外部CPU或VF变化保护、部分失败重试、身份/epoch/丢快照、他机CO−17/本机配置−30含无CPU写入、核心显存联合复位。仅模拟证据，报告docs/verification/2026-10-17-session-exit-executor.md。本机−30配置未创建，无本轮硬件写入。
- **尚未完成/部署**：跨Windows方案当前安全保留SchemeRecoveryRequired，特殊字段/QuickSetting、原GPU provider中断和原journal恢复、完成归档/下一次Begin、IPC End、进程保护、PrototypeWindow/停止所有跟随/Program强制开关。先完成这些再实际退出验收，不能把9项测试缩成全功能完成。
- **现场已变化**：00:35 CIM无ManualHost.exe/客户端，旧3704/8180已不存在；只读守卫报Candidate host identity changed，未重启候选、无新鲜实机读回。109仍Stopped/Disabled；10/10配置哈希一致，原GPU journal Fields0/Unresolved0，真实exit-defaults不存在。
- 累计硬件日志7（旧6），最新为2026-10-17 00:22:51 SetMuxModeCommand、服务session121d86c668804165981e4f5130b44370，不是本轮发出，来源未确认。**勿沿用旧Turbo/Hybrid/CO−50等作为当前事实**。接续先只读核验进程、显示路由和参数，不切MUX/显示器、不自动重放。证据C: Temp XisuraCpuProtocolAudit-20261016/session-exit-file-boundaries.json及session-exit-executor-error.txt。
- 完整目标保持active，总账及全部禁止项继承；不安装发布。测试目录自动清理，C:构建留作继续联调。
- 本轮清理补记：删除已检查的session-exit-recovery-green.log与session-exit-recovery-retry.log被工具策略拒绝；两文件保留，不重试/绕过。最终红绿证据为red/final.log。

### 完成会话归档/重新启动/退出IPC（2026-10-17 00:42，当前权威进展）
- ClientControlSessionStore显式completedSessionId比较替换；Begin先验证原journal无未决及恢复项全部Verified，将完整捕获+恢复计划归档至同根completed-client-sessions/<旧GUID>.json，已有归档必须一致。新设备键/硬件身份匹配后重新捕获启动基线；落盘后才重开入口。旧未完成/损坏记录继续拒绝；支持新客户端进程/服务重启。新End只能替换与已归档记录一致的旧计划。
- RequestDispatcher已加endClientSession（协议1.1、仅合法非空sessionId，禁止附带恢复目标/伪造身份）；三新增先红，最终新3+原7=10/10，涵盖新基线4400的再次恢复、服务重启/坏完成证据保护、IPC注入/版本/进程拒绝。模拟硬件证据见docs/verification/2026-10-17-session-relaunch-ipc.md，Temp XisuraCpuProtocolAudit-20261016/session-relaunch-{red,final}.log；diff --check通过。
- **真实客户端仍未接入/未部署**。接续：PrototypeWindow启动恢复前Begin+Configure；HomeControlSession.ExecuteAsync统一附ID；ExitFromTray→ShutdownSessionAsync停自动化/取消等待后台/释放Turbo后、Dispose前End；窗口X只Hide。服务进程结束保护尚无，须PID+创建时间核验，单管道断开不可代替。其余跨Windows方案/特殊字段QS/真实GPU中断/并发与风扇租约缺口继续，不丢总账。
- 00:42 CIM仍无候选或ManualHost；109停止禁用。没有启动候选或发硬件命令，本机−30配置未创建；前轮00:22 MUX记录/当前实机状态仍待只读重核，不能引用旧基线作为当前。全功能目标active，不安装发布。测试GUID目录无残留，C:构建与红/最终证据保留；历史清理拒绝未重试。

### 真实客户端会话/正常退出源码接入（2026-10-17 07:13，当前权威进展）
- ControlCenterClient新增Begin/Configure/End，ClientControlSessionLifecycle管理冻结handle、配置前门禁、同ID跨主/快速连接发送、退出前拦截新指令/排空在途、失败重试/成功幂等。HomeControlSession包装所有原SendCommand入口含启动恢复/自适应/发布/ControlRequest；连接后确认目标早于自动恢复。
- PrototypeWindow显式manageClientSession:true。ExitFromTray保存→停止前端自动化→释放Turbo→End；失败保留窗口和记录，成功才关闭。End后避免再次Turbo释放/灯光预览写入；X仍隐藏。End失败后后台循环停止，允许重试退出，尚无UI实测证据。
- 最终7/7客户端测试及WinUI编译通过：纯组件3、真实HomeSession/模拟管道2、旧revision/旧重连2；最后两项仍legacy默认，仅兼容回归。证据Temp XisuraCpuProtocolAudit-20261016/client-session-integrated-final.log；报告docs/verification/2026-10-17-client-session-integration.md，diff --check通过。
- **未部署/未实机退出验收**：库构造默认manageClientSession:false仍供legacy连接，真实Prototype已true；Program仍未requireClientSessions，最终必须开启。接续服务进程退出保护(PID+创建时间)、停止后台worker及防重开、跨Windows方案/特殊字段QS、原GPU中断、并发与风扇租约，再候选。不要把源码接入算实机通过，全部总账仍继承。
- 07:12仍无候选/host，109停止禁用，10/10配置哈希不变、真实exit-defaults不存在；没有硬件命令或新鲜基线。00:22 MUX记录来源/当前状态仍须只读核实。未安装发布。
- 用户00:44要求暂停到02:02；等待期间仅时钟等待，实际再次唤起07:06才继续，已说明未准时续上。当前goal已active，问题在既定约束内自行处理。新增管道测试GUID目录自动清理；C:构建/最终证据保留，历史被拒清理不重试。

### 服务进程结束保护/后台跟随门禁（2026-10-17 07:19，当前权威进展）
- WindowsClientProcessProbe同内核句柄核验PID+创建FILETIME/零等待存活；不存在或PID身份已换判旧进程退出，访问失败Unknown。服务内部RecoverExitedClientSessionAsync只用冻结可信身份，确认Exited复用End；Running/Unknown零写、旧epoch/挂起不写、Completed不重放。worker每秒检查，60s恢复期限/失败30s退避留证据。
- CanRunClientAutomation要求同SID/Active/未closing/当前服务epoch；NativeModeLightingFollowWorker和AdaptiveAutomationWorker在硬件读取/派发前检查，退出后不继续跟随，锁内不等待worker退出。Program**源码**现显式requireClientSessions:true并注册保护worker；未运行部署。后续ManualHost必须同样强制+worker，别沿用旧false。
- 修复预览租约：可见灯光等启动值但preview仍活跃时不跳过非preview恢复，避免过期计时器改回；Fixed恢复停效果timer，启动基线Gradient所需帧保留。
- 新2项先红；最终10/10（Windows进程真实只读探测1，其余模拟），覆盖进程状态/退出/失败重试/旧epoch、preview、两个worker门禁及原关键回归；服务编译/diffcheck通过。报告docs/verification/2026-10-17-client-process-recovery.md，C:Temp XisuraCpuProtocolAudit-20261016/process-guard-{red,final}.log。
- **未完成/部署**：服务重启旧会话未自动恢复（不跨旧epoch写入）、客户端服务重启处理、跨Windows方案/特殊字段QS、原GPU/模式中断、并发/风扇租约、候选只读重连和正常/异常退出实机验收。本机−30配置未创建，其他全部功能总账不丢。不可把10项测试当实机异常退出通过。
- 现场07:19仍无候选/host，109停用，10/10哈希，日志仍7（含00:22 MUX），原journal0归属/0未决，exit-defaults不存在。未写实机/未启动候选；当前基线仍待只读重核。全目标active，不安装发布。测试GUID已清，C:必要构建及证据保留，历史清理拒绝未重试。

### 优先项：候选客户端只读现场重连通过（2026-10-17 07:30，当前权威进展）
- 新tools/Xisura.ReadOnlyHost双层只读：dispatcher仅读操作；ReadOnlyHomeHardwareProvider拒绝Execute/CPU内部恢复，所有cap Writable false、Reinitialize只诊断。不加载自动化/灯光/进程恢复worker；沿原GPU journal，不复制空日志。3项离线测试+工具编译/diffcheck通过。
- 当前Debug客户端PID34788跨后台17460→30336同进程/出生时间自动重连；两阶段分别124/227个来自该PID的读请求，写入类0。未验可见UI/按钮/动画，更不算调节/正常或异常退出恢复实机验收。结束本轮核验过身份的测试客户端，后台正常stop，剩余候选/host0。
- **新鲜实机读回覆盖旧当前值**：07:26～07:27 Turbo、MUX Discrete独显直连；CO八核−50硬件读回，AC/DC4700、Boost2/2、停放100/17、PBO1/Windows平衡；灯光Fixed #3FFF00/亮度3/Logo开/速度1。GPU核心/显存0，但V/F127点为70点0、57点+75000，不是全零/未认定官方默认。两次调节字段/灯光/模式/MUX/偏移相同；动态基频不比哈希。没有改变任一项，未切路由/显示器，真实−30配置未创建。
- 10/10原配置哈希一致无需恢复；原GPUjournal Fields0/Unresolved0、最后写22:28:10、client-session文件不存在；109Stopped/Disabled。证据C: Temp XisuraReadOnlyReconnect-20261017/{stage1,stage2}-state/host、client-process、reconnect-gap/summary、final-boundaries。报告docs/verification/2026-10-17-readonly-live-reconnect.md。
- 工具bin/obj均已检查本轮生成/路径在项目内，删除被策略拒绝；保留，不重试绕过。C:必要构建、读回证据与原配置副本供继续联调/回滚。完整目标active，不安装发布。
- 接续恢复剩余缺口：跨Windows方案/特殊字段QS、原GPU/模式中断、并发/风扇租约、服务重启旧会话/客户端重连状态；然后强制会话/进程worker候选完整实机验收。只读host不具备调节与退出恢复用途，勿拿其替代功能候选。

### Windows按方案读/单索引CAS接口（2026-10-17 07:39，当前权威进展）
- 根因已核：旧ReadAsync只读活动方案，旧RestoreAsync会激活目标；现有单字段OwnedField会丢失多个方案的历史归属。不能拿启动方案值恢复另一个方案。
- WindowsPowerSettingsTransport新增ReadSchemeAsync(Guid)/RestoreSettingAsync(Guid,enumSetting,expected,target)，只操作六个已知AC/DC频率/boost/parking索引。非活动不激活、活动只刷新自身；外改/取消/非法值/生命周期/删除方案写前拒绝；部分写/读回错/外部切方案保留attempted标记，不抢回方案。旧DTO ActiveSchemeId在此读API仅指查询对象，不是当前OS方案。
- 服务内部IHomeProvider/WindowsProvider新按方案读/恢复；Adaptive桥保留所有参数转发；Readonly新入口拒绝。未新增IPC调参或开放未知硬件。新3先红；硬件最终6+服务4=10方法通过，服务编译/diffcheck通过。均fake，不跑实机PowerCfg。报告docs/verification/2026-10-17-windows-scoped-recovery-transport.md；Temp CpuProtocolAudit/windows-scope-{red,green,final}.log及windows-scope-service.log。
- **完整跨方案未完**：End仍SchemeRecoveryRequired，未调用新接口。接续必须会话/方案/字段首次写前持久基线+最近目标（启动方案用冻结值，其他方案按ID首次写前读），覆盖手动/编译预设/批计划，保留多方案归属；逐项恢复全部方案且不激活非活动方案，当前方案归属匹配才回启动方案；处理模式引起方案/索引副作用与重试/归档。勿只接一条命令或把接口测试当功能完成。
- 其他总账缺口/实机验收继续；07:39无候选/host，109停禁用，10原配置哈希一致，无实机写。本机−30配置未创建；最新参数仍07:26只读证据，非本轮新读。目标active不安装发布。测试目录自清，C:必要构建与证据保留，历史清理拒绝不重试。

### Windows跨方案会话/退出恢复接入（2026-10-17 07:53，当前权威进展）
- 新HomeServiceRuntime.ClientSession.Windows.cs：每会话/方案/六个索引首次基线+最近目标+恢复状态，独立client-windows-<session>.json，主journal/ExitPlan以WindowsScopeSessionId链接。启动方案冻结启动值，其他方案按GUID首次写前读，重复访问不丢历史。校验SID/device/service/epoch/范围；记录失败先于TrackHardwareDispatch，零硬件调用。
- ExecuteProvider统一覆盖手动/编译预设/批CPU，使用父admission OperationId，修复编译子操作遗留未完成记录。NoMutation回退新增索引归属。End绕过旧单Scheme字段恢复，按方案逐索引CAS，非活动不激活、外改保留/独立字段继续；全部核对后才清所有归属。完成归档及新Begin要求关联证明完整，缺失不重捕获。
- 原生模式源码只MI/EC，不改变Windows方案/索引；End原生恢复后不重设Windows期望值，显式CPU批计划照常跟踪。Windows并发CAS只能前后核对；同批同索引中断于无法确认的中间值仍保留RecoveryRequired，不猜测写回。
- 新前三方法先红，编译预设方法另暴露父子operation问题；修复后本轮10/10（新4+关键旧6），全部模拟provider，服务/Contracts编译与diffcheck通过。报告docs/verification/2026-10-17-windows-session-exit-recovery.md；C:Temp CpuProtocolAudit/windows-session-{red,green,final}.log及windows-session-boundaries.json。
- 07:53只核文件/进程：候选/host0，109 Stopped/Disabled，10原配置哈希一致，旧GPU journal fields/unresolved0且时间仍22:28:10，真实会话与−30配置均无。本轮无实机性能/灯光写；最新实机仍07:26证据。测试GUID目录/空根清除，C:必要构建/证据保留，历史清理拒绝不重试。
- **接续缺口**：特殊字段/QS、原GPU/模式中断、并发/风扇租约、服务重启旧会话/客户端重连、完整候选正常/异常退出实机验收。其余全功能总账/约束全部继承；目标active，不安装、不发布。用户休息期间独立推进软件/只读，不把自主解决问题扩成实机性能写授权。

### 快捷灯光/强冷别名及PBO专项（2026-10-17 07:58，当前权威进展）
- 发现真实主页背板灯发SetQuickSettingCommand(LidLogo)，未纳入managed归属，退出误判外改。服务Execute入口在身份/幂等/调度前规范为SetLidLogoCommand；StrongCooling同理规范为已有强冷命令，保留operation/session ID，不新增硬件协议。3个用例先红，最终10/10（新4+旧6），服务编译/diffcheck通过。
- 覆盖快捷归属/恢复、别名与直接命令幂等、伪造进程出生时间/冻结零写、外改灯光保留；PBO模拟10→启动1，外部切Windows方案不抢回、不创建Windows索引归属。CO/精确boost用已有路径，温度/SPL/SPPT/未知高级协议及GPU未证实字段继续禁写。恢复范围仍用户明确的CPU/GPU/风扇/灯光；未把Wi-Fi/蓝牙/Fn/触控板/Num/Caps/息屏等日常操作擅改为退出撤销，Win键锁本进程hook随退出释放。
- 报告docs/verification/2026-10-17-session-quick-aliases.md；C:Temp CpuProtocolAudit/session-quick-{red,final}.log及session-quick-boundaries.json。07:58文件/进程核对10配置哈希一致、候选/host0、109停禁用、原GPU journal时间/fields/unresolved不变；无本轮实机参数读写。测试临时GUID目录/空根清除，C:构建及证据保留供后续集成。
- **接续**：原GPU/模式中断、并发/风扇租约（特别核对外部EC变化及连接finally与End竞态）、服务重启旧会话/客户端重连、完整候选正常/异常退出实机验收，全功能总账其他项继承。不安装、不发布，目标active。

### 会话风扇租约/退出竞态（2026-10-17 08:03，当前权威进展）
- fanOwner原只绑定IPC连接，finally会在客户端仍运行/冻结到End间隙释放。新增fanOwnerClientSessionId同步取得/回退/清理；绑定会话的管道断开零写，仅完整End或确认进程Exited后的同一End释放。legacy无会话路径保留连接清理；原hardwareGate→fanGate锁序不变。
- End只为本会话fan归属/租约创建fan步骤，修复未调风扇却因真实provider无EC读回而退出失败，以及清除非本会话外部EC目标的问题。无归属时不声称核验EC自动。新3先红，最终10/10（旧7含进程保护补风扇），服务编译/diffcheck通过，均模拟。
- 报告docs/verification/2026-10-17-session-fan-lease.md；C:Temp CpuProtocolAudit/session-fan-{red,final}.log及session-fan-boundaries.json。10配置哈希不变、候选/host0、109停禁用、旧GPU journal时间/fields/unresolved不变，无实机参数/EC读写。测试GUID目录/空根清除，必要C:构建/证据保留。
- **接续优先**：已管理风扇的外部寄存器变化/CAS、provider FanTick/释放部分写；BldingFanEcTransport有internal端口读写注入构造，tests/Jiaolong.Service.Tests/BldingLifecycleTests.cs可模拟，无需实机。原GPU/模式中断、旧服务会话/客户端重连、候选正常/异常退出实机验收及总账继续。目标active，不安装发布。

### EC归属/部分写/限速重接管（2026-10-17 08:10，当前权威进展）
- BldingFanEcTransport记录四个已知寄存器原值/最近值/未核实尝试值，在SetTargets和Clear前后核对所属位（Init80/Control0A/两目标全字节）；外改零EC值写，保留HasWritten；部分事务只接受已知原值/尝试值。Clear核对两目标、控制、初始化恢复位，拒绝假清零。无关位保留，已达释放目标幂等；非配合驱动无原子保证/同值外改不可辨。
- Clear保留已释放比较基线，修复自动限速暂时释放后下一次接管覆盖外部目标；重新接管重新保存/启用已知初始化位，释放恢复该轮原位。所有定时器/退出共用传输，没有新增地址/协议。
- 新4先红，最终8/8（新4+原生命周期4），服务编译/diffcheck通过；更新旧暂停用例适配先读归属再写，仍严格证明事务边界/零后续IO。全部内存端口，不访问实机EC/初始化驱动。报告docs/verification/2026-10-17-fan-ec-ownership.md；C:Temp CpuProtocolAudit/fan-ec-cas-{red,green,final}.log、fan-ec-ceiling-red.log及fan-ec-cas-boundaries.json。
- 08:09文件/进程核对10配置不变、候选/host0、109停禁用、原GPU journal时间/fields/unresolved不变；无实机参数读写，无新增测试临时目录。必要C:构建/证据留作后续集成。
- **接续优先**：provider MI强冷0/1固件标志恢复仍可能覆盖外改，EC保护不等于MI保护；需补整条失败重试/状态收敛。然后GPU/模式中断、旧服务会话/客户端重连、完整候选正常/异常退出实机验收及总账。目标active，不安装发布。

### 固件消费请求位/MI强冷恢复（2026-10-17 08:14，当前权威进展）
- 纠正上一轮假设：已有StrongCooling适配说明固件消费0x0B20请求位，SetTargets不能要求0x0A保持1。现允许已发位1→0确认，以两目标及Init位核对写入；清位后新0→1请求拒绝，目标外改仍保护。不能辨别同值外部清位/硬件原子CAS。
- RestoreStrongCoolingLocked恢复时当前目标相等幂等，否则仅允许从程序留下的0写回原值；外部1/非法/未知不写并保留fanPreviousStrongCooling，写后丢读回/拒写重试也保留。新两方法先红；最终10/10（Blding9+MI1分组），服务编译/diffcheck通过，均内存端口/MI transport，无实机访问。
- 报告docs/verification/2026-10-17-fan-firmware-ack-mi-restore.md；C:Temp CpuProtocolAudit/fan-ack-{red,final}.log、fan-mi-restore-red.log、fan-ack-mi-final.log及fan-ack-mi-boundaries.json。10配置不变、候选/host0、109停禁用、旧GPU journal时间/fields/unresolved不变，无实机参数读写。无新临时目录，必要C:构建/日志保留。
- **接续优先**：完整风扇退出启动固件标志1场景：End目标StrongCooling固定false与provider恢复原1冲突；ExecuteStrongCoolingLocked(false)还会清fanPreviousStrongCooling，丢恢复依据。应释放程序EC目标并恢复原MI标志，不能用SetStrongCooling(true)的EC68/68冒充原MI1。补真实provider模拟链/重试及End证据。然后GPU/模式中断、服务重启旧会话/客户端重连、完整实机退出及总账。目标active，不安装发布。

### 原固件强冷/完整退出（2026-10-17 08:18，当前权威进展）
- End fan步骤新增持久FanStrongCoolingTarget=冻结启动StrongCooling，目标改为无程序计划+EC释放+初始化恢复+原固件强冷状态。原MI1可正常恢复，不调用EC满速冒充。启动未知或旧步骤无目标标BaselineUnreadable，不猜0/盲释放。
- ExecuteStrongCoolingLocked(false)改用PrepareFanStrongCoolingLocked(token,captureUnchanged:false)，需1→0时保留原标志直到Release，不清恢复依据；原0且没有旧归属不创建多余恢复租约。默认Prepare用于EC调节仍捕获0以保护管理期状态。
- 新3先红，最终10/10（新3+旧7），服务编译/diffcheck通过。End fake覆盖原1开/关、释放失败/重试/重复、未知基线；真实provider+fake MI覆盖关闭原0/1→完整Release、丢读回幂等，EC transport未创建；其余旧退出/快捷/进程/租约/MI保护/请求位/部分Clear回归通过。报告docs/verification/2026-10-17-fan-firmware-session-recovery.md；C:Temp CpuProtocolAudit/fan-firmware-session-{red,final}.log及fan-firmware-session-boundaries.json。
- 10原配置不变、候选/host0、109停禁用、旧GPU journal时间/fields/unresolved不变，无实机参数读写。测试GUID目录/空根清除，必要C:构建/日志保留。
- **接续**：原GPU journal/原生模式中断、其他并发恢复、旧服务会话/客户端重连、完整候选正常/异常退出实机验收及全功能总账。目标active，不安装发布。

### GPU退出依赖/已生效丢确认（2026-10-17 08:23，当前权威进展）
- End核心复位未Verified/实读未达目标时，V/F步骤Deferred，不再先清零破坏核心重试期望表；独立显存继续。核心已生效丢确认的重试按持久IntermediateVf核对并推进V/F期望，适用于非Verified状态，不限Applying；外部中间表变化保留Conflict/零新写。
- 原RecordGpuRecovery已支持多GPU步骤保留首份父基线，无需改日志语义。新真实Windows provider+fake NVAPI序列核心→V/F→更换provider重试显存，确认同父admission/session/原journal首次曲线/P0/adapter不丢，最终正常解除记录。Runtime故障case仍fake，不混称实际NVAPI中断已解决。
- 新4中2先红，最终10/10（新4+旧6），服务编译/diffcheck通过。报告docs/verification/2026-10-17-gpu-exit-checkpoint.md；C:Temp CpuProtocolAudit/gpu-exit-checkpoint-{red,final}.log及gpu-exit-checkpoint-boundaries.json。
- 10配置不变、候选/host0、109停禁用、旧GPU journal时间/fields/unresolved不变，无实机GPU/参数读写。测试自建目录/空根清除，必要C:构建/日志保留。
- **接续优先**：WindowsHomeHardwareProvider.GpuVf的gpuVf/Memory/CoreRecoveryRequired门禁当前无同会话恢复入口；真实部分P0/相邻表中断必须持久/内存快照核验后恢复，不能裸清flag。首份父快照可能早于最近失败步骤（例如显存已恢复0后核心重试才中断），不要盲还首份父快照而冲坏ExitPlan已Verified步骤。tests/GpuVfLifecycleTests.FakeGpu、GpuRecoveryJournalTests及原journal可模拟。然后模式中断、其他并发、旧会话/重连、实际退出及总账。目标active，不安装发布。

### GPU只读恢复状态核对（2026-10-17 08:30，当前权威进展）
- IHomeHardwareProvider新增ReconcileGpuRecoveryAsync：Windows provider只在原operation/service session/epoch/SID/identity/adapter及原journal admission一致时，核对最近步骤内存原快照（完整P0+127点offset），强制刷新/再次核对adapter、释放native contexts及生命周期检查后清本地恢复flag。零GPU写，不还整份父旧值、不清journal。缺本地快照/跨重启/外改仍false。
- End原admission下绑定原父GPU scope，执行前/完成前核对，持久ExitPlan.GpuRecoveryReady；false即使所有数值已达目标仍不Completed/不清记录，归档也校验。Adaptive显式转发；Readonly拒绝该入口。GpuFailure无写分支统一清多字段本地快照，避免残留旧capture身份。
- 新3中2先红，最终10/10（新3+旧7，扩充只读/桥2项），服务编译/diffcheck通过。真实provider+fake NVAPI覆盖scope/epoch/SID/session、adapter前后变、P0/曲线/header、暂停零读、最近步骤核对零写且父首次基线不变；Endfake已达数值未就绪及同父重试零写通过。报告docs/verification/2026-10-17-gpu-readonly-reconciliation.md；C:Temp CpuProtocolAudit/gpu-reconcile-{red,green,final}.log及gpu-reconcile-boundaries.json。
- 08:30只核文件/进程：10配置不变、候选/host0、109停禁用、旧GPU journal时间/fields/unresolved不变，无实机GPU/参数读写。自建测试目录/空根清除，C:必要构建/证据保留。
- **接续优先**：真正部分写且不等于最近原快照的受控恢复、持久最近步骤/尝试目标；服务重启丢内存快照；普通手动GPU pending早于End时仍exitUnresolvedPriorOperation，不能换成新End operation解锁。然后原生模式中断/并发/旧会话和客户端重连/实机退出及全功能总账。目标active，不安装发布。

### 最近GPU步骤/尝试目标持久化（2026-10-17 08:36，当前权威进展）
- 原UnresolvedControlOperation新增GpuAttempt(StepId,Kind,Before,VfOffsetsKhz,Pstate)，与首份GpuRecovery并存；RecordGpuRecoveryAsync可接attempt，Save保留/校验。provider VF/Core/Memory首次NVAPI写前存最近原曲线/完整P0及目标，不覆盖父首次快照。
- 校验类型/step/SID/service epoch/identity/adapter/表127点和范围/第0点不变/P0范围header电压不变；Core增量与表一致，Memory保留核心/表，VF保留P0。坏记录重载拒绝、原文留存。没有增加任何恢复写或放开范围。
- 新3先红，最终10/10（新3+旧7），服务编译/diffcheck通过。真实provider+fake NVAPI BeforeWrite读磁盘证明三类目标先存，后续父Save/重载仍分别保留父显存1000及最近步骤显存0；多类异常/原持久化/身份门禁/只读核对/End就绪回归通过。报告docs/verification/2026-10-17-gpu-latest-attempt.md；C:Temp CpuProtocolAudit/gpu-attempt-{red,green,final}.log及gpu-attempt-boundaries.json。
- 08:37文件/进程核对10原配置未改、候选/host0、109停禁用、旧GPU journal时间/fields/unresolved不变，无实机GPU/参数读写。自建测试目录/空根清除，必要C:构建/证据保留。
- **接续优先（具体实现）**：用GpuAttempt核对原scope、实际adapter/完整P0/127表及当前驱动范围，识别Before/Target/已知P0重建0表或可验证局部值，受控恢复最近Before；恢复操作自身中断仍要保留/重试，不能把父首次快照还回去。Readonly Reconcile仍只处理完全等于最近Before且有内存快照的情形。普通手动pending先于End/服务重启epoch/模式中断/并发/客户端重连/实机退出及总账继续。目标active，不安装发布。

### GPU已知部分写的受控恢复（2026-10-17 08:47，当前权威进展）
- 新WindowsHomeHardwareProvider.GpuRecovery.cs/RecoverPendingGpuAsync固定最近Before目标，原父scope+新鲜磁盘GpuAttempt核对身份/adapter/完整P0/header/电压/127表；只接受Before/Target及P0已知重建0。写前再次读磁盘比较、实际CAS、AC/有限温度<75/当前核心范围检查；需要时写P0再修复邻接表，完整刷新/adapter/原scope/native释放检查后清本地flag。原父/最近尝试记录不清，恢复自身部分失败可重试；无法解释/同值外写不乱猜。
- Kernel End原父admission下provider未就绪可尝试该恢复；NoMutation不冒充写。Adaptive转发/Readonly拒绝。End开始新鲜磁盘与缓存日志不符即拒绝（从未有日志的干净会话仍可首次创建），不重造丢失证据。只读Reconcile新增新鲜磁盘stepID/Before核对；捕获/清理同步gpuRecoveryStepId。
- 新4中3先红，最终10/10（新4+旧6含只读/桥扩充），服务编译/diffcheck通过。真实provider+fake NVAPI覆盖三类partial、恢复再次中断、最近显存0不回父1000、原记录保留/幂等，以及scope/adapter/P0/表/header/缺日志/断电临写变化/75与NaN/范围变化零写；Endfake原父恢复/NoMutation/缺原日志不重造。报告docs/verification/2026-10-17-gpu-controlled-pending-recovery.md；C:Temp CpuProtocolAudit/gpu-pending-recovery-{red,green,final}.log及gpu-pending-recovery-boundaries.json。
- 08:47文件/进程核对10配置不变、候选/host0、109停禁用、旧GPU journal时间/fields/unresolved不变，无实机GPU/供电/温度数值读写。自建测试目录/空根清除，必要C:构建/证据保留。
- **接续优先**：普通手动GPU失败早于End仍exitUnresolvedPriorOperation，需在冻结可信客户端下以原op恢复并确认字段归属、解决该原记录，再编译End；只支持已验证直接GPU命令，不能盲清含模式/CPU的复合preset未决记录。服务重启/旧epoch门禁保持，模式中断/其他并发、复核普通GPU温度NaN校验、客户端重连、完整实际退出及总账继续。目标active，不安装发布。

### 手动GPU未决→原操作恢复→退出（2026-10-17 11:15，当前权威进展）
- 新HomeServiceRuntime.ClientSession.GpuRecovery.cs：End遇到单个直接GPU未决时先校验原op/kind/step、SID/session/service/epoch/identity、确切字段归属和尝试值，原admission/GPU scope下恢复。仅core/memory/vf；复合/模式未知/多未决/其他会话继续保留。直接GPU页Unknown本属预期失败，校验已允许这个精确形态。
- 恢复后provider就绪、完整GPU读回等于最新Before，且epoch和原磁盘journal仍一致；更新原字段LastWritten=Before/Confirmed，保留此前基线/其他归属，原journal原子保存更新字段与解决该原记录。失败回退内存归属；成功后才编译End，不改绑新op绕过旧记录。
- 新3中2先红，最终10/10（新3+旧7），服务编译/diffcheck通过。新End fake链三种失败/原ID恢复/完整退出、恢复失败原记录和无End计划保留/重试、此前显存1000不丢归属直到正式退出、复合及外国会话零恢复调用；旧真实provider+fake NVAPI部分写/外改/恢复中断和End/丢确认/进程回归通过。不把组件拼合当实机整链。
- 报告docs/verification/2026-10-17-manual-gpu-exit-recovery.md；C:Temp CpuProtocolAudit/manual-gpu-exit-{red,green,final}.log、manual-gpu-exit-debug.log及manual-gpu-exit-boundaries.json。11:15只核文件/进程：10配置不变、候选/host0、109停禁用、旧GPU journal时间/fields/unresolved不变，无实机参数读写。测试GUID目录/空根清除，必要C:构建/证据保留。
- **接续**：模式/CPU/复合预设未决恢复，旧服务会话epoch和客户端重连、其他并发、普通GPU NaN温度守卫、完整候选正常/异常退出实机验收及全功能总账。用户休息期间软件/模拟/只读继续，无安装发布，目标active。

### 模式结果分类/已确认回滚（2026-10-17 11:19，当前权威进展）
- Windows provider MI空写响应转既有异常分类：RecoveryRequired/Mutation.Unknown/writeAttempted=True，原先普通Rejected会弱化实际已写未知状态。回滚成功并读回原标志时携带原ModeEvidence，不赋VerifiedPerformanceMode。
- 直接模式Runtime只在RolledBack且实际ModeEvidence解析为已知模式时，目标标Failed/NativeMode=读回原标志，原journal不再假留Unknown；无证据仍未决。未增加正常模式路径读取/等待，用户接受的延迟路径不变。标志读回不证明固件其他参数副作用已还原。
- 新2先红，最终10/10（新2+旧8），服务编译/diffcheck通过；真实provider+fake MI空响应/标志回滚及Runtimefake确认回滚→End/无证据保留，原MI暂停/退出/身份/进程/手动GPU恢复及fakeNVAPI回归。报告docs/verification/2026-10-17-mode-outcome-classification.md；C:Temp CpuProtocolAudit/mode-outcome-{red,final}.log和mode-outcome-boundaries.json。
- 11:19文件/进程核对10配置未改、候选/host0、109停禁用、旧GPU journal时间/fields/unresolved不变，无实机模式/参数读写。测试目录/空根清除，必要C:构建/日志保留。
- **接续**：未确认模式失败的原op恢复；复合预设ExecuteControlRequestAsync对RolledBack仍Unknown；模式CPU/灯光等副作用需有写前/后持久期望再恢复，不可只确认标志冒充整机恢复。旧服务会话epoch/客户端重连、普通GPU NaN温度守卫、并发和完整实机验收/全功能总账继续。目标active，不安装发布。

### 原生模式写前/读回持久依据（2026-10-17 11:24，当前权威进展）
- 新ControlExecutionJournal.NativeMode.cs：原未决记录NativeModeAttempt含step/service/epoch/SID/appSession/identity、Before/Target/Observed和OriginalBefore。父进度保留，重试最新step更新但父首份Before不丢，旧step观察不能改新step。记录前核对新鲜磁盘与缓存，缺失/变化不重造。
- ExecuteProvider对直接模式及CPU命令绑定可信NativeModeOperation（内部CPU有模式写的路径也覆盖），Windows provider复用已读MI写前/成功或回滚标志，在驱动写前持久化/已有读回后更新。没有新增MI查询。身份/epoch/scope/存盘/未知模式写前拒绝；写后存盘失败仍保留写前记录/RecoveryRequired。接口Observed不等于独立性能效果或参数副作用依据。
- 新3中provider2项集成前先红，坏枚举用例调整为接受解析JsonException/语义InvalidDataException两类安全拒绝并核对原文。最终10/10（新3+旧7），服务编译/diffcheck通过。真实provider+fake MI写前磁盘记录/原有1+1读/空响应、各门禁和父更新/损坏记录；Runtime fake核对普通模式和End app/service/epoch/SID scope，旧模式结果/退出/GPU日志通过。报告docs/verification/2026-10-17-native-mode-journal.md；C:Temp CpuProtocolAudit/native-mode-journal-{red,green,final}.log及native-mode-journal-boundaries.json。
- 11:24文件/进程核对10配置不变、候选/host0、109停禁用、旧GPU journal时间/fields/unresolved不变，无实机模式/参数读写。测试GUID目录及两个空根清除，必要C:构建/证据保留。
- **接续优先**：未确认模式原op恢复执行尚未接入；先核对可信NativeModeAttempt和新鲜原生标志，CPU/灯光等模式副作用还缺完整比较依据，不能盲清原记录。复合预设/CPU未决，旧服务epoch/客户端重连，普通GPU NaN温度守卫、并发、完整候选实际退出及总账继续。目标active，不安装发布。

### 直接模式未决的退出核对（2026-10-17 11:30，当前权威进展）
- 新HomeServiceRuntime.ClientSession.NativeMode.cs：End单个直接模式未决可凭原NativeModeAttempt及两次新鲜MI标志/原始字节解码、两次CPU/GPU/灯光/风扇完整已知状态（启动值+本会话最近归属）、精确CO/boost、原磁盘/epoch核对，在原op admission下解决记录再编译End。Observed到Target时保留模式归属供退出恢复；仍Before不冒认外部模式。只SubmittedUnverified，不宣称性能效果Confirmed。
- 修复RecoveryRequired但Error为空被直接模式Runtime误清的问题，优先保留Unknown。CO字典目标/标量读回用已有FieldMatches+完整LastDetails核对；接口形状差异不当参数变化。外改/未知/陈旧/抖动读回、复合或其他未知记录继续保留，未猜OEM参数副作用。
- 新3复现缺口，最终10/10（新3+旧7），服务编译/diffcheck通过。Endfake覆盖已生效/未生效/外部Before保留、原ID解决后完整退出及已有CPU/CO/GPU/灯光归属不丢；外部模式/多类参数/陈旧未知抖动/复合零新写，真实provider+fakeMI记录及模式/GPU回归通过。报告docs/verification/2026-10-17-native-mode-exit-reconciliation.md；C:Temp CpuProtocolAudit/native-mode-exit-{red,green,final}.log及native-mode-exit-boundaries.json。
- 11:30文件/进程核对10配置不变、候选/host0、109停禁用、旧GPU journal时间/fields/unresolved不变，无实机模式/参数读写。测试GUID目录/两个空根清除，必要C:构建/证据保留。
- **接续**：模式确实改变CPU/灯光等参数的可归属副作用仍拒绝，须补可靠持久前后比较/恢复；复合预设/CPU未决、旧服务epoch/客户端重连、普通GPU NaN温度守卫、其他并发、完整候选实际退出及总账继续。目标active，不安装发布。

### GPU非有限温度/供电变化门禁（2026-10-17 11:34，当前权威进展）
- 普通GPU原temperature<0/>=75未拒NaN；采集期间条件变化未在首次值写前再核对，VF写后也缺条件复核。新增共享有限0≤temp<75及AC/生命周期检查，普通三类入口/首次写前/完整写后使用，受控恢复复用；阈值/范围/模式按钮路径不变。
- 写前失败NoMutation，写后失读走原P0+曲线+刷新回滚；回滚刷新失败仍RecoveryRequired并保留/封锁。新3先红，最终10/10（GpuVfLifecycle8+原journal受控恢复2），服务编译/diffcheck通过；均真实provider+fakeNVAPI/注入温度供电，无实机读写。
- 报告docs/verification/2026-10-17-gpu-thermal-guard.md；C:Temp CpuProtocolAudit/gpu-thermal-{red,green,final}.log及gpu-thermal-boundaries.json。11:34文件/进程核对10原配置不变、候选/host0、109停禁用、旧GPU journal时间/fields/unresolved不变。自建测试目录自动清除，必要C:构建/证据保留。
- **接续**：模式参数副作用归属/恢复，复合预设/CPU未决，旧服务epoch/客户端重连、其他并发、完整候选正常/异常退出实机验收及全功能总账。普通GPU非有限温度缺口已源码闭合，不重复泛查。目标active，不安装发布。

### 服务实例与客户端写入隔离（2026-10-17 11:42，当前权威进展）
- HelloAck可选ServiceInstanceId，Host使用homeRuntime.SessionId或其自身GUID，同后台多管道一致。真实HomeControlSession启用绑定；ControlCenterClient主/快捷CreatePeer共享首个实例，WriteMessageAsync在stateGate下捕获pipe及实例后核对控制帧，断开不重置绑定。覆盖execute/Begin/Configure/End；读/订阅继续，不自动替代Begin或重放旧值。同实例重连正常，变更/缺标识阻止旧控制会话帧。legacy非managed兼容，Prototype原managed=true保持。
- 首轮红测构建期间嵌套类未补齐出现CS0246，非有效缺陷红测，已补齐；新3通过，最终客户端9+服务1=10方法通过，WinUI/Contracts/Service编译及diffcheck通过。真实临时管道+fake provider/dispatcher证明主/peer/配置/End零旧帧、继续读、同后台重连和Host跨两连接实例一致。报告docs/verification/2026-10-17-client-service-instance-binding.md；C:Temp CpuProtocolAudit/client-service-binding-{red,green,final}.log、service-instance-handshake-final.log及client-service-binding-boundaries.json。
- 11:42文件/进程核对10原配置不变、候选/host0、109停禁用、旧GPU journal时间/fields/unresolved不变，无实机参数读写。自建测试GUID目录自清/托管测试空根清除，不删既有未知临时目录；必要C:构建/证据保留。
- **接续优先**：服务重启后的旧epoch恢复执行/新会话交接和前端禁写状态呈现（目前仍可读但控制帧被拒，不能称恢复完成）；模式参数副作用、复合预设/CPU未决、其他并发及完整候选实际退出/全功能总账继续。用户完整验收前不安装发布，目标active。

### 服务重启后的界面禁写（2026-10-17 11:52，当前权威进展）
- 复用实例绑定判断，托管Home在原Ready快照上呈现ReadOnly，服务端能力/字段禁写；模式/参数/监控/身份/AC/范围及本地Wi-Fi/蓝牙能力保留，原Unsupported原因保留。禁止写帧继续防御刷新前竞态，不自动Begin/重放。仅此原因的自动只读通知抑制，不添加主页常驻提示，不改XAML。
- 扩1/新1先红，最终10/10真实临时管道+fake服务测试、WinUI/依赖编译、diffcheck通过。报告docs/verification/2026-10-17-client-restart-readonly-ui.md；C:Temp CpuProtocolAudit/client-restart-readonly-{red,green,final}.log及边界JSON。11:52十原配置哈希不变、候选/host0、109停禁用、原GPU journal fields0/unresolved0/修改时间不变，无实机参数读写。修正边界统计JSON层级/空集合计数，未改原日志；自建GUID测试目录自清，删除检查为空的测试根被自动审批拒绝，保留不重试，必要C:构建/证据保留。
- **接续优先**：旧epoch会话恢复执行/新会话交接仍未闭合；模式参数副作用、复合预设/CPU未决、并发、完整候选正常/异常退出实机和全功能用户验收继续。仅界面和传输禁写已验证，不能称退出恢复完成。不安装、不发布，目标active。

### 跨服务恢复归属元数据（2026-10-17 11:59，当前权威进展）
- 原ControlExecutionJournal新增可选RecoveryScope：服务ID，逐字段SID/epoch/Windows方案/代次，原生模式最近目标/epoch及风扇客户端会话归属；统一PersistExecution/NoMutation和原Current及未决父操作原子持久化，启动capture及GPU首次父基线不改。加载/保存校验字段集合及元数据有效性；旧日志仍可读，旧epoch仍禁止写，未增加外部IPC。
- 新3先红，最终10/10覆盖模拟派发前落盘、重开/原capture不变、失败保留/完成清空、损坏原文保留及CO/GPU/Windows/跨服务Completed回归。服务/依赖编译、diffcheck通过。报告docs/verification/2026-10-17-restart-ownership-journal.md；C:Temp CpuProtocolAudit/restart-ownership-{red,green,final}.log和边界JSON。11:59十原配置哈希不变、候选/host0、109停禁用，原实机GPU journal fields0/unresolved0/时间不变，无实机参数读写。测试GUID自清，必要C:构建/证据保留，不重试旧被拒清理。
- **接续优先**：元数据尚未成为跨服务恢复权限；须完成原capture/deviceKey/PID出生时间及新鲜读回、同次Windows启动证明、风扇EC原生基线持久化、旧未决/模式副作用校验，再接内部恢复及客户端新会话交接。不得改写原capture epoch绕过门禁。复合预设/CPU、并发、完整候选正常/异常退出实机及全部用户验收继续；目标active，不安装发布。

### 用户提醒后的可见候选检查（2026-10-17 12:09，当前权威现场）
- 用户指出近期未启动软件，已实际启动最新Debug前端27448/出生134366834216159164与只读host28072；单实例二次激活呈现真实主页，未用accept-page模拟入口。UIA+实际截图已检查，自适应/Turbo分支禁用，身份/GPU监控读取；普通权限host原生模式ReadFailed、CPU温度/风扇缺读，主页办公选中不能认定实机。原通用只读通知弹操作未完成；未修改实例失效静默门禁。后续补未知模式展示/只读通知及适当权限现场核对，界面改动增加实际可见候选检查。
- 12:09进程均已结束、原因未确认，本轮重连未完成，不能沿用07:30通过扩大结论。旧PID27448已被jcodemunch-mcp复用，未操作该PID；之后任何进程操作核对路径/出生时间。host673读，其中候选672，控制/会话写0；10原配置哈希/原GPU journal SHA256不变，无真实会话文件，109停禁用，无硬件写入/安装发布。
- 报告docs/verification/2026-10-17-visible-readonly-candidate.md；证据C:Temp XisuraVisibleReadOnly-20261017含最终前置home.png/UIA/原配置及原journal哈希/进程/IPC日志，供修复对照保留。启动证明仅查官方接口和源码，未实现；其余跨服务恢复和总账仍active。普通权限空读不作为硬件验收，不绕过未知协议，不擅自调参。

### 未知模式选中项与实窗重连复验（2026-10-17 12:14，当前权威现场）
- 根因启动RequestModeVisuals(Office)也绘制办公选中面。HomeModeBar新增SetModeSelectionKnown，启动隐藏四卡选中面/办公游戏下划线、ItemStatus全Unselected；RefreshReadbackBranding用原DisplayMode解析开放已知/历史/待切换选中。不改调节或动画时序、无新增提示文字。原模型2项/WinUI编译/diffcheck通过。
- 最新真实Debug候选33312/出生134366840220136125可见启动，同客户端跨只读host重启恢复读。两次UIA四主卡Unselected/禁写，前置截图实际检查办公默认高亮消失。首后台77读（候选76）、次143（候选143）、控制/会话请求0。只关只读通知、激活窗口，未用accept-page，不点模式或参数。
- 12:14核对路径/出生时间后停止本轮无控制会话只读候选，stop-file关闭host，均确认退出。10配置哈希/原GPU journal SHA256不变，无真实会话文件，109停禁用，无实机参数写入/安装发布。报告docs/verification/2026-10-17-unknown-mode-selection.md，证据C:Temp XisuraUnknownMode-20261017含最终截图/UIA/双后台审计/进程/哈希；CpuProtocolAudit/unknown-mode-selection.log。必要C:构建/实窗证据保留。
- **接续**：普通权限原生模式/CPU温度/风扇缺读仍非通过；通用只读启动弹窗尚未修复，已有模式/切换动画实窗及退出恢复未验。继续原跨服务权限/启动证明/EC基线/未决/模式副作用和全功能总账，目标active。

### 会话启动时间证明（2026-10-17 12:19，当前权威进展）
- WindowsSystemBootProbe只读WMI LastBootUpTime，5秒期限/取消/未知失败，完整DMTF原偏移解析不依赖当前时区。正式Program注入Runtime；新Begin在高级基线前后双读一致且有效/不晚于客户端出生才保存BootStartedAtUtc；已有同服务会话复核，不覆盖原capture。缺失/变化拒绝零写；legacy/fake未注入仍可读旧无证明日志，不因此取得跨服务权限。Store校验启动不晚于进程/捕获时间，损坏原文保留。
- 有效新3先红，最终10/10含模拟3/真实WMI只读1/旧会话4/整体End及Completed重启2，服务/依赖编译/diffcheck通过。报告docs/verification/2026-10-17-client-session-boot-proof.md；C:Temp CpuProtocolAudit/boot-proof-{red,green,final}.log及边界JSON。本机独立只读CIM启动UTC2026-10-16T16:24:40.5000000Z；未重启/睡眠。12:19十原配置及原GPU journal SHA256不变，无真实会话文件、候选/host0、109停禁用，无实机参数写入/安装发布。必要C:构建/证据保留，GUID自清，不重试旧拒删。
- **接续**：启动时间不是单独恢复权限，快速启动/电源连续性、原capture/deviceKey/核验进程/新鲜字段比较、EC原始基线、未决操作/模式副作用及内部接手/新会话交接仍待；不能改写原epoch绕过。通用只读弹窗、适当权限原生读回/正常模式/实际退出恢复和全功能验收继续，目标active。

### EC检查点/原日志组件（2026-10-17 12:27，当前权威进展）
- Blding transport新增可选同步checkpoint回调：首次4寄存器原基线、预期/中断候选在每值事务前记录，回调失败阻止值写；Clear成功读回并保存Released后才清原初始化位/HasWritten。快照分离，不增加原路径端口IO。原ControlExecutionJournal新增FanEcRecovery及内部Record，校验当前fan字段/RecoveryScope和服务/epoch/SID/设备/会话、鲜盘/缓存、首次基线不替换及Released安全条件；父进度/NoMutation保留，损坏拒绝不覆盖。
- 新5先红、最终10/10（transport3/journal2+旧5），服务编译/diffcheck通过，均模拟端口/临时日志，无实机EC读写/驱动初始化。报告docs/verification/2026-10-17-fan-ec-checkpoints.md；C:Temp CpuProtocolAudit/fan-checkpoint-{red,final}.log、fan-checkpoint-journal-red.log及边界JSON。12:27十配置/原实机GPU journal哈希不变，无真实会话文件、候选/host0、109停禁用。GUID自清，必要C:构建/证据保留，不重试旧拒删。
- **接续优先**：生产CreateFanTransport还未传checkpoint回调，不能称生产风扇持久恢复完成。补可信绑定（timer/释放/MI原强冷值）、初始化前记录、仅捕获无值写的NoMutation收敛、完成/新会话归档门禁，再接旧服务恢复。不同scope当前一律拒绝替换，Released也不授新会话权限。原启动/电源连续性、未决/模式副作用、只读弹窗/适当权限实窗、实际退出及全功能总账继续，目标active，不安装发布。

### EC未写入检查点收敛（2026-10-17 12:35，当前权威进展）
- 生产接入前定位检查点已落盘/确认丢失而EC尚未值写：新增Unchanged证据，要求原受管位=鲜读、pending0、不与Released同真。带回调transport在HasWritten=false的Clear/Dispose先核对/保存证据，外部目标不清零；存储失败/外改保留驱动和快照、零值写/零shutdown。checkpointSettled只在终态回调成功设定，新检查点尝试先撤销；已释放记录Dispose不重复改标。扩充原始目标非零释放测试先红后修。
- 新3/扩1先红，最终同10方法通过，服务/依赖编译/diffcheck通过，全部模拟EC/临时journal。报告docs/verification/2026-10-17-fan-unchanged-checkpoint.md；C:Temp CpuProtocolAudit/fan-unchanged-{red,final}.log、fan-unchanged-dispose-red.log和边界JSON。12:35十配置/原实机GPU journal哈希不变，无真实会话文件、候选/host0、109停禁用。GUID自清，必要C:构建/证据保留，不重试拒删。
- **接续优先**：CreateFanTransport仍未接回调。补原capture/RecoveryScope/实机身份可信绑定，EC初始化/MI写前检查、timer/释放同scope；同会话transport重开核对上一终态且保留首次基线；不同会话必须完整归档后才替换，区分Released/Unchanged。然后跨服务接手；不得改原epoch。其余只读提示/适当权限原生读回、实际正常/异常退出及全功能总账继续，目标active，不安装发布。

### 生产EC检查点接入/归档（2026-10-17 12:46，当前权威进展）
- CreateFanTransport已连接原journal回调，创建前核验鲜盘/缓存、冻结capture/身份/字段RecoveryScope，固定服务/epoch/会话/SID；MI写前同样校验。每回调复核capture/字段，Closing阻止非零目标/请求及非原初始化位写，只允许观察/释放；冻结provider内部暂停代次/生命周期对象版本。无journal legacy保持。
- 同会话transport重建须原终态，第一基线受管位等于上一预期，保留该会话首次基线；上一Released的无值写仍记Released。End本会话EC未终态/归属不符不能Completed；归档新增精确FanEcRecovery。新scope替换须原归档精确证据、Completed身份/设备key/epoch/会话与全Verified/GPU ready；篡改/缺失保留原scope，旧归档不变。旧epoch恢复仍未开放。
- 新factory3先红，补End/归档1，最终10/10含原日志/transport/End回归，服务/依赖编译/diffcheck通过。真实provider factory/MI前置门禁+模拟checkpoint/End，未native Open、未实机EC/MI写；内部暂停标志测试不涉及系统睡眠。报告docs/verification/2026-10-17-fan-production-binding.md；C:Temp CpuProtocolAudit/fan-production-{red,green,final}.log及边界JSON。12:46十配置/原实机GPU journal哈希不变，无真实会话文件、候选/host0、109停禁用，GUID自清/必要构建证据保留，不重试拒删。
- **接续优先**：MI原始强冷值中断持久证据/重试、自动编译风扇集成覆盖仍待；旧epoch接手须原capture/启动和电源连续性/鲜读CAS，不能改epoch。未决模式/CPU/复合预设、普通权限原生缺读/通用只读弹窗、完整候选正常/异常退出及全功能用户验收继续。目标active，不安装发布。

### 普通/编译风扇归属（2026-10-17 13:03，当前权威进展）
- 发现SetFanControl关闭强冷但旧归属仍true，End误判外改；现跟踪strongCooling=false与完整CPU/GPU曲线。编译计划用实际命令目标生成归属，包含可选字段消失的空目标，不残留上一计划；保留首次基线/父op/会话。强冷Set true与普通计划互斥，在编译命令及首次硬件写前的原始意图校验；覆盖强冷已经开导致字段被省略绕过旧检查的分支。
- 新3验证直接强冷→Fixed→End、真实Adaptive桥手动/自动编译Fan→原journal父op/客户端与生产writer权限→End、强冷当前开/关时矛盾计划零后续模式/EC写。有效红测直接残留和互斥绕过，fixture完整字段/gpu样本问题已纠正不当产品缺陷；最终10/10含原factory/End/编译GPU回归，服务编译/diffcheck通过，全部fake硬件/临时store，无实机EC/自动化启动。
- 报告docs/verification/2026-10-17-compiled-fan-ownership.md；C:Temp CpuProtocolAudit/compiled-fan-{red,green,final}.log、compiled-fan-preset-red.log、compiled-fan-enabled-red.log及边界JSON。13:03十配置/原GPU journal哈希不变，无真实会话文件、候选/host0、109停禁用；GUID自清，必要C:构建/证据保留，不重试拒删。
- **接续优先**：MI原强冷值中断持久证据/恢复、旧epoch接手/启动电源连续性、未决模式/CPU/复合预设；原生只读缺读/通用只读弹窗、完整候选实际退出和全功能用户验收仍待。自动编译风扇的本轮模拟集成通过，不泛化为实机验收。目标active，不安装发布。

### 强冷固件中断记录（2026-10-17 13:12，当前权威进展）
- 生产WriteStrongCoolingLocked已接原journal FanFirmwareRecovery：scope含服务/epoch/客户端/SID/身份，OriginalBefore和最近Before/Target/Observed/Restoring。实际读到1才执行1→0并建记录，原0零写/无记录；恢复原1而非通用默认1。写前Observed=null，现有读回成功后确认；写前记录/权限失败零MI写，坏观察拒绝/原文保留，父进度保留证据。Restore读到原值时只补确认零重复MI写，失败不丢内存原值，不自动给新服务授恢复权。
- End新增固件证据完整归属/恢复确认才Completed，归档含精确固件记录；EC/固件共享完整归档身份/设备key/步骤/GPU校验，各自精确比较。跨scope替换必须原终态与归档匹配。新3有效先红，补写前坏日志1/扩End归档，最终10/10含原强冷/普通和自动Fan/factory门禁；服务/依赖编译/diffcheck通过，全部FakeBus/临时journal，无实机MI/EC或睡眠。
- 报告docs/verification/2026-10-17-fan-firmware-journal.md；C:Temp CpuProtocolAudit/fan-firmware-{red,green,final}.log及边界JSON。13:12十配置/原GPU journal哈希不变，无真实会话文件、候选/host0、109停禁用；GUID自清，必要C:构建/证据保留，不重试拒删。
- **接续优先**：旧epoch恢复接手仍未开放。须原capture/deviceKey/核验进程出生/启动及电源连续性/鲜读CAS，按原EC/固件等记录有限恢复，不改epoch、不凭日志推断实际已写。跨进程原生访问非原子，同值外改无法归因。未决CPU/模式/复合预设、普通权限只读缺读/通用弹窗、完整候选实际正常/异常退出和全功能用户验收继续。目标active，不安装发布。
