# 客户端退出后的原生模式灯光跟随

- 用户选择：完全退出客户端后仍跟随；灯光预设只应用灯光。当前仅完成实现、离线回归和候选启动，实物验收待反馈。
- 专用 `NativeModeLightingFollowWorker` 使用可信SID、配置revision、连续两次原生模式观察，复用统一执行器的Lighting单页租约；模式仅验证，不发送模式/CPU/GPU/风扇命令，Logo不写。启动/epoch/owner变化不重放；取消或失败不循环重试旧意图。
- 调度关闭但灯光开启时仍发布三个原生模式的冻结快照；沿用原配置协议。自适应整机worker未在临时harness中启动，109服务继续Stopped/Disabled。
- 纠正并发观察竞态：首个候选模式先交给runtime观察；runtime在硬件门内再次检查lastExternalMode，避免同一外部变化重复取消新意图。

## 离线证据

- 新服务测试先因缺worker/租约失败；客户端快照测试先因空目标缺三模式失败。完成后3项服务测试、1项客户端测试通过：启动/关闭无重放；无客户端时只写一次灯光并保持Logo；排队后关闭/换owner/换原生模式取消；调度目标为空仍包含三模式快照。
- 中间失败另有测试NullLogger反射字段及假设备缺字段能力两处，已修正；不把编译/夹具故障冒充业务回归通过。
- 服务最后测试命令：`dotnet test tests/Jiaolong.Service.Tests/Jiaolong.Service.Tests.csproj --no-restore --filter FullyQualifiedName~NativeModeLightingFollowTests --logger 'console;verbosity=normal' --verbosity quiet`，3/3通过；正向用例包含先前手动原生模式状态，验证外部观察接管后仍可跟随。
- 客户端命令同上对应ControlCenter.Tests及过滤 `Lighting_follow_snapshots_cover_native_modes_when_adaptive_targets_are_empty`，1/1通过。
- 客户端与隔离ManualHost Release均0警告0错误；host在最后竞态修正后重建。`git diff --check`通过。主模式路径不重复应用的执行状态守卫已检查源码；未将该检查当作新的实物证明。

## 当前现场（17:08启动）

- 原候选25704/后台27284已不在；25704被系统其他进程复用，因此未按旧PID结束任何进程。启动前确认无ManualHost/客户端。
- 后台PID **17004**：`C:/Users/Administrator/AppData/Local/Temp/XisuraBackgroundLightingHost-20261016/bin/ManualHost/release_win-x64/ManualHost.exe`。
- 客户端PID **2908**：`C:/Users/Administrator/AppData/Local/Temp/XisuraBackgroundLightingCandidate-20261016/bin/Jiaolong.ControlCenter/release_win-x64/Jiaolong.ControlCenter.exe`；灯光页已打开。
- 17:08:38新鲜读回Balanced、Fixed、#CCFF00、亮度3、速度1、Logo开。原生模式接口仍为RequestStateUnverified，不据此宣称有效性能验证。
- 启动后IPC仅getDeviceState/subscribeTelemetry，无executeCommand；Execution为空、没有硬件命令日志目录，全部跟随和自适应关闭。preferences及灯光存档与启动前备份哈希相同。
- 证据及harness源码：`C:/Users/Administrator/AppData/Local/Temp/XisuraBackgroundLighting-20261016/`；运行目录含ready/readback-request/readback/ipc-receipt/session-state。后续读回必须核对新鲜时间；仅受控重启临时后台，不启109或整机自动worker。

## 待用户与恢复

- 已请求开启灯光随模式，键盘办公→游戏；托盘完全退出客户端后再键盘办公→游戏。期待蓝色→灰色。先留游戏，待AI只读核对并重开同一候选，再由用户关闭跟随、恢复#CCFF00/亮度3。
- 两份原配置仍待精确恢复，权威原备份始终为 `C:/Users/Administrator/AppData/Local/Temp/XisuraLightingPreset-20261016/preferences-backup/`；本轮preferences-before只是保留含测试差异的现场，不替代原备份。恢复前重新比较差异，避免覆盖新的个人更改；必要时重启临时后台清理目录高修订缓存。
- 当前运行候选、harness、证据和原备份保留用于验收/回滚；不安装、不发布。全功能总账其余缺口继续保留。
- 后续只读复核：17004/2908仍运行，跟随仍关、IPC无executeCommand，用户尚未提交本轮效果反馈。已准备证据目录下 `Restore-OriginalProfiles.ps1`；默认仅检查原备份差异且已通过，不写配置或停止进程。`-Apply`须等用户恢复基线后才运行，要求新鲜硬件读回、全跟随关闭、进程路径及109服务边界一致，核对仅已知测试差异，备份当前文件，停止临时进程后再恢复原文件并比较哈希；完成后进程仍停止。尚未执行Apply。
- 17:14:53复核上述运行/关闭状态保持，IPC1443次成功状态回复且无执行命令。三轮仍待同一人工实物反馈，目标blocked等待验收；不将等待或只读回复计为灯光实物通过，不执行原文件恢复。

## 开启报错：过期配置版本（17:20用户反馈后）

- 用户勾选随模式时出现“操作未完成”，因此尚未验收键盘或完全退出路径。日志：17:20:58键盘灯光Applied；17:20:59配置Rejected/idempotencyConflict；17:21:12定时重试配置Applied。只有一次灯光写入，无模式/CPU/GPU/风扇写入。
- 根因：显式开启会立即应用本页灯光，手动接管栅栏推进配置revision；并发构建的跟随元数据仍以入队前的旧revision提交。服务正确拒绝，通用通知形成弹窗，10秒重试后才成功。现场已是Balanced/灰色#BCBCBC/亮度2、Logo开、速度1，灯光跟随=true、自动调度=false，后台revision2且三模式快照齐备。
- `HomeControlSession.ExecuteAsync`仅针对Update且Enabled=false的配置，在controlStateGate出队后先读新鲜状态，再在服务调度仍关闭时绑定最新ExpectedRevision。只发送一次元数据；不改Enable/Disable意图，不重试硬件，不屏蔽真正冲突通知，服务CAS不变。
- 隔离命名管道测试先失败（expected revision1/actual0），修复后与灯光启用隔离测试2/2通过；同组验证启用/关闭仍保留原revision，真正持久冲突仍通知且不重发。初次构建有MSTest断言参数分析错误，调整测试局部变量后才取得有效红灯；未将编译失败算业务复现。
- 新证据 `C:/Users/Administrator/AppData/Local/Temp/XisuraLightingRevisionAudit-20261016/`；调查期间原后台/候选未重启，日志3条保持。新客户端Release0警告0错误；两项测试通过后Debug输出已clean。
- 17:30受控更换客户端，旧2908已按准确路径停止；新候选PID **18484**：`C:/Users/Administrator/AppData/Local/Temp/XisuraLightingRevisionCandidate-20261016/bin/Jiaolong.ControlCenter/release_win-x64/Jiaolong.ControlCenter.exe`。后台17004不变，109停止/禁用。启动后配置两文件哈希不变，命令日志3→3，没有新增硬件请求。新鲜读回仍Balanced/灰色/亮度2/Logo开/速度1、跟随开、调度关；未恢复原色，不误写成原基线。
- 已请求用户取消→重新勾选随模式；无报错后再键盘办公→游戏，暂不退出客户端。开启报错复验和键盘跟随仍待反馈；完全退出路径随后再验。原文件恢复脚本已更新为新候选准确路径，但未运行Apply；恢复前仍需用户关跟随并手动恢复#CCFF00/亮度3/游戏。运行候选、证据及增量构建目录为未完成复验保留。

## 开启/键盘通过，跟随延迟候选（17:43）

- 用户确认取消→重新开启及键盘跟随“整个过程都已经没有问题”，但灯效比模式稍慢，要求缩小延迟。开启报错复验及键盘实物跟随通过；完全退出仍待。
- 瓶颈候选：worker观察与租约校验均调用完整ReadModeEvidenceAsync；Windows实现除原生模式外还读Windows电源和OEM CPU参数。专用灯光跟随只需新鲜原生模式，现新增ReadNativeModeEvidenceAsync并接入这两处；原完整证据路径保持，不能将轻量证据当有效性能确认。250ms间隔、两次一致观察及每次写前SID/revision/模式校验不变；本轮只比较轻量查询这一变量。
- 新隔离回归先失败（启动观察的完整参数查询计数1，预期0）；修复后4/4服务测试通过，包括完整参数查询0、首个变化样本不写、稳定后仅灯光、取消/启动保护。Release隔离host0警告0错误，diff检查通过，Debug输出已clean。未采集性能轨迹或运行跑分；实机延迟改善仍待用户比较，未宣称毫秒级收益。
- 旧host17004经准确路径核验后受控停止，新host **32448**：`C:/Users/Administrator/AppData/Local/Temp/XisuraLightingNativeReadHost-20261016/bin/ManualHost/release_win-x64/ManualHost.exe`。客户端 **18484**保持且自动重连，无需重开。
- 临时harness经校验只携带同一SID、Enabled=false且recovery=null的冻结配置，保留永久手动接管栅栏；不启动AdaptiveAutomationWorker/执行日志重放。一次性交接输入已移至证据目录 `consumed-lighting-follow-handoff.json`，避免将旧On输入重复用作重启授权。此临时harness继续loaded=true隔离，不从ProgramData读取。后续重启若无新的安全交接，默认空配置，需明确重新发布；不能把它当生产持久化实现。
- 17:43:29新鲜快照仍Balanced/Fixed/#BCBCBC/亮度2/Logo开/速度1、Execution空；跟随开、调度关、SID有值、手动栅栏保留。启动IPC仅状态/订阅，无executeCommand及硬件日志目录；配置两文件哈希不变，109停止/禁用，无安装发布。证据与harness源码 `C:/Users/Administrator/AppData/Local/Temp/XisuraLightingNativeRead-20261016/`。
- 已请求用户键盘办公→游戏比较延迟，若可接受且无异常，再完全退出客户端重复；暂留游戏。之后重开同一18484候选，由用户关闭跟随并恢复原色/3，再精确恢复原文件。原Restore-OriginalProfiles.ps1已更新为新host路径，未运行Apply；原备份不变。运行候选/host、证据及增量构建输出为未完成复验保留。

## 延迟及完全退出通过，待恢复（18:04后）

- 用户对延迟比较及完全退出后重复键盘切换回复“没问题”，两项实物验收通过；不据此声称精确毫秒收益。
- 只读核对仅host32448运行，客户端已不存在；最后客户端状态回复18:04:18，之后18:04:27/30/32三次SetKeyboardLightingCommand均Applied，无错误、无模式/性能命令。该时序与用户退出后键盘操作一致。18:04:56新鲜读回Balanced/Fixed/#BCBCBC/亮度2/Logo开/速度1；跟随仍开，尚未恢复原基线。
- 原目录新增accepted-keyboard-exit-journal/readback证据；已重开同一LightingRevisionCandidate，当前客户端PID **30268**，临时后台32448保持。新的恢复阶段证据 `C:/Users/Administrator/AppData/Local/Temp/XisuraLightingFollowRestore-20261016/`。
- 待用户关闭随模式、当前电脑HEX恢复#CCFF00、亮度3并等3秒确认保持；之后AI新鲜读回核对，才能运行原两文件精确恢复。109停止/禁用，未安装发布；原备份仍完整，CPU/GPU/风扇等总账缺口继续保留。

## 硬件及原文件恢复闭合（19:24后）

- 用户确认关闭跟随、恢复#CCFF00/亮度3并保持“没问题”。19:23新鲜读回Balanced/Fixed/#CCFF00/亮度3/速度1/Logo开，保存计划相符，所有页跟随及自动调度关闭；恢复脚本默认只读差异检查通过。
- 受控运行原文件恢复：先取得新鲜硬件快照并校验SID/进程路径/109边界，备份当前测试配置，再停止30268客户端及32448临时host，恢复两原文件。preferences.json哈希 `5F9BB831B2F509EC1A81455E70FF69EBAACD5BC761607BE4466CEB41C9694F70`，control-presets-lighting.json哈希 `7E3B958A6A2C9B04FBAF0659871C1118E087E4F650DB543FB94A0B46437228A6`，均与原备份逐字节一致。临时Office:1及两选槽差异已撤销，原备份未改。
- 归档准确的生成哨兵/状态文件后，重启隔离host清空内存目录高修订缓存；一次性跟随交接输入已消费，无执行重放/整机worker。当前host **30076**，同一LightingRevisionCandidate重开为客户端 **17380**。19:25:35新鲜快照保持完整原基线，自动配置为空；客户端启动早期命令日志哈希未变，原文件重开后仍原哈希。
- 此计划7项已闭合；实际模式选择、键盘跟随、客户端完全退出后的跟随及恢复均获用户确认，未推导其他性能功能完成。恢复证据 `C:/Users/Administrator/AppData/Local/Temp/XisuraLightingFollowRestore-20261016/`，含original-restoration.json、user-restored-baseline.json、post-original-profile-restart.json；当前进程/入口验收接续见基础快捷项报告。109保持停止/禁用，不安装发布。
