# XISURA 项目进程与后续执行方案：供 DeepSeek 联合分析

日期：2026-10-26。用途：分析进度、关键路径、范围及提速方案；不是新对话交接指令。用户要求先暂停推进，待 DeepSeek 分析返回后共同汇总，再写交接文案。本次仅整理文档，不运行候选、后台、构建、测试或硬件控制。

## 1. 当前结论

- **当前阶段4：1/6**。LIFE4-03完成，其余五项部分完成；不是“软件只写完六分之一”。这是六项生命周期验收门槛的完成数，不能换算成代码完成率或剩余工时。
- 软件已有可启动候选和大量真实窗口、实机单点、正常退出及准确恢复证据。尚未闭合的是部分功能的实际协议、跨功能生命周期和最终统一候选验收。
- 最新追加“退出后保留配置修改”已实现，默认关闭；代码、服务8方法、偏好1方法、真实设置页开关保存和正常托盘退出已验。**连后台实机保留退出、重开、实际风扇保持尚未验**。
- AUTO基础启停、关闭状态五目标映射编辑、真实AC闲置触发、应用规则编辑/保存已取得证据；自然应用规则触发尚未通过。低负载样本和CPU占用样本缺失是当前诊断入口。
- 主页18槽已完成 **18/18 Partial流程观察**；不能升级为全部硬件实效通过，也不应按旧10/18重复剩余八槽。
- 当前目标工具实读为 **paused**，符合用户暂停要求；完整产品未完成。旧文档顶部“游戏仍在运行、blocked”是历史快照，不能作为当前暂停原因。
- 最后一次已存只读采集显示PPT120W、CO−50。上一个已完成会话的PPT为65W；最新诊断在候选启动前因差异停止。**无本轮硬件写入，不回写旧65W**。这些是最后证据值，不是本报告生成时重新读取的实时值。

## 2. 项目、架构与工作位置

| 项目 | 信息 |
|---|---|
| 产品 | XISURA／蛟龙控制中心，Windows桌面控制台 |
| 目标设备 | MRID6-23、Ryzen 7 7745HX、RTX 4070 Laptop；当前BIOS V35／EC0.35 |
| 工作树 | `C:/Users/Administrator/Documents/ChatGPT/蛟龙/.worktrees/release108` |
| 分支 | `codex/read-only-field-clarity-110` |
| 仓库发布目标 | `1145911974/XISURA`；本轮不提交、不推送、不安装、不发布 |
| 技术分层 | C#/.NET；WinUI桌面前端、服务会话/恢复与自动化层、硬件provider、共享Contracts、测试项目 |
| 硬件通路 | Windows电源计划/powercfg、MI/WMI原生模式、AMD SMU相关读取/控制、NVIDIA驱动接口、EC/PawnIO相关通路；不同字段支持程度不同 |
| 工作树状态 | 有大量既有已改/未跟踪文件；本次只核对分支和状态，不清空、不重置、不按文件数量估算进度 |
| 记录目录 | `docs/progress/`，页面条目、验收CSV、证据CSV及设计/执行书 |

界面草稿、已保存预设、当前实机读值、会话归属及退出目标各有不同含义。启动应读取当前电脑，不自动应用草稿/预设；可靠未知保持未知。仅收到成功回包或界面出现目标值，不足以证明硬件效果和恢复。

## 3. 必须保留的用户决定

1. 全部约定功能达标并经用户明确总验收后，才安装和发布。构建成功、模拟通过或部分实机通过均不能代替。
2. 禁止启动游戏、跑分、性能轨迹、卡顿复现、切换显示器/MUX、睡眠测试、自行重启；不启动109旧服务。禁测项保留状态，不能自动转成用户必测。
3. 每个数值测试点：准确捕获试前值及关联状态→小步测试→立即准确恢复→独立新鲜核验→下一点。失败/取消也先恢复。恢复异常停止扩展。默认值不能冒充准确原值。
4. 历史“AI不得调参、用户操作”已被后续用户授权AI完成可靠验收覆盖；这不等于任意硬件写入授权。当前只读诊断单元保持零控制写入，禁止项目不变。
5. 所有缓存、构建、证据及临时文件只在C盘；本机V35原包可从用户已有D盘文件只读分析，不在D盘生成工作目录。不得绕过曾被拒绝的清理操作。
6. 灯光仅常亮/渐变，循环已取消。“使用灯光预设”只应用灯光，不切整机模式。主页不再添加读回/验证提示文本；已认可的响应和动画不反复重测。
7. 关闭窗口留托盘不算完全退出。默认完全退出停止所有跟随和自动调度，包括灯光；早期“灯光退出后仍跟随”要求已被替代。
8. 默认退出恢复：GPU按官方复位规则；其他CPU/Windows/灯光按可靠会话基线；风扇交还固件自动。CO−30仅适用于本机明确设备绑定配置，绝不是其他电脑通用默认；已结束的测试绑定不能视为仍激活。数值测试结束仍必须恢复准确试前值，例如本机试前CO−50。
9. 用户已批准成熟项目的固件接管标准：恢复原性能模式、退出自定义控制、风扇交还固件，允许隐藏固件状态重新生成。**不得再把所有隐藏字节逐一恢复作为通用门槛**；可见已知数值、控制归属、实际交还效果仍需核对。
10. 均衡槽采用部分本机基准：只捕获可靠已知字段，使用时只恢复其中当前可写字段；未知保持未知/不改，不因一个未知字段阻止全部已知字段。
11. 用户主动设置的状态不能被旧测试快照覆盖。灯光曾由用户主动关闭，仅运行期间关闭、退出仍按原规则；当前新开关允许用户明确选择退出保留。
12. 使用 Karpathy、token-diet；必要改动保持局部。独立代理可并行搜索/编辑不同文件；硬件会话、最终调用边界复核和恢复由主对话统一。构建持 `Local\Xisura-release108-build` 锁，不能多个代理同时调参/构建。

## 4. 七阶段位置与阶段4明细

项目规划为七阶段。阶段1隔离生命周期、阶段2七页/托盘只读实窗、阶段3服务重启/旧会话/worker交接的规定门槛已有证据；它们不是“所有分支、所有硬件功能全部通过”。阶段5经用户允许已提前完成部分软件收尾，当前统一推进阶段仍为4。阶段6候选冻结及总验收、阶段7安装发布未执行。

**当前阶段完成数：1/6。** 下表只计阶段4六个正式任务。

| ID | 当前状态 | 已证范围 | 尚缺 |
|---|---|---|---|
| LIFE4-01 完整前检 | 部分完成 | 设备/候选/服务会话身份、新鲜读值、配置和日志边界多轮核对 | Fan/OEM可靠支持范围、全部跟随场景完整前检；基线变化要区分用户使用变化与未收尾会话 |
| LIFE4-02 本机退出目标 | 部分完成 | 本机绑定CO−30退出及立即恢复−50、多个CPU/GPU/灯光退出点 | Fan/OEM实际交还与其余目标；SET-06引入的保留分支；不能把测试绑定常驻化 |
| LIFE4-03 正式候选零启动写 | **完成** | 同候选重开、在线service/session/epoch绑定、启动不自动套预设、槽位解析包络 | 后续源码变化仅做受影响回归，不重复完整旧矩阵 |
| LIFE4-04 逐点测试立即恢复 | 部分完成 | CPU/Windows、GPU、灯光、部分主页和AUTO点已独立准确恢复；18槽Partial流程观察 | Turbo两子档、实际Fan/OEM、尚未通过的真实跟随/自然应用触发；18槽不能按全实效计算 |
| LIFE4-05 托盘/退出全部恢复 | 部分完成 | 多轮真实TrayExit、同会话Completed/Verified、独立后验及HostExit0；主模式退出缺陷已实机闭合 | 全部实际跟随停止、Fan交还；保留开关开启后的零恢复写入与准确保留态 |
| LIFE4-06 同候选重开/待办保护 | 部分完成 | 原Completed自然归档、新会话无旧批重放/未决为空、13组及配置边界多轮核对 | 剩余真实场景闭合后的最终重开；保留退出→新基线→普通退出路径 |

1/6不能推出83.3%代码没写，更不能用累计测试方法、附件数量代替阶段完成。需要新增中间进度时，应报告具体证据和剩余点，不人为拆小任务抬高比例。

## 5. 各页面进展摘要

验收清单含71个唯一功能ID：主页9、CPU22、GPU9、风扇7、灯光6、自动化12、设置6。它们是功能库存，**不作为阶段4进度分母**。附录逐项给出已有范围/剩余/下一动作，未将“读回”升级为实物效果。

### 主页与快捷菜单

主模式切换、Logo动画、键盘响应曾由用户多轮验收。模式按钮延迟已调整至用户可接受；原“退出操作未完成”已定位到模式副作用归属、ack及鲜读，并有同路径真实退出17/17、准确恢复和重开证据，不应再从头调试。

H08c最新18/18仅为Partial流程观察，很多槽未知字段按Keep处理、原生模式仍可能SubmittedUnverified。旧10/18不是当前队列。Turbo标准以外两子档、跨模式实际效果、Fan/OEM及部分实体快捷键仍待。Wi-Fi/蓝牙未为了验收而中断用户网络/设备。

### CPU／Windows

AC/DC频率、Boost、核心停泊、CO全核/首核编辑、PPT/TDC/EDC/MP1温限/PBO已有小步真实GUI、独立读回及立即/正式退出恢复证据。例：AC/DC4700→4600→4700；PPT120→119→120；温限99→98→99；CO首核−50→−49→−50。范围校验不等于已验证整个可调范围的稳定性。

OEM温度墙、SPL/SPPT、独立STAPM/Fast/Slow PPT/VRM/RSMU等仍存在独立活动值、单位或安全控制契约缺口；不能拿单PPT或MP1值填其他字段。部分CPU预设/Follow仅软件证明。Windows方案实机往返缺现存第二方案，不为凑验收创建方案。

### GPU

核心/显存偏移、127点V/F编辑、重置及官方退出复位已有实机证据；GPU Follow已有真实显存−1MHz单点及准确恢复。跨模式/多槽完整跟随与停止仍待。

锁频当前值、任意电压、可靠固定功率上限的协议不完整。某getter成功但原样返回预填包，不能证明真实未锁或默认值。MUX/显示切换禁测。基础频率随驱动运行动态变化，不能与可编程偏移混为一谈；FullGpuSnapshotEqual=false不能写成完整GPU快照相等。

### 风扇

七项均未有足够当前候选实际效果证据。已有软件/失败恢复/worker隔离证据和V35 EC静态分析，但92端口与I2EC相同84xx数字读取不一致；静态EC地址链不证明运行时映射，200D=C3等也不证明1060可写。未知映射不能靠扩大写入探测解决。

允许采用成熟项目固件交还标准，剩余应聚焦“实际目标是否生效、是否能可靠交还”，而不是继续追求所有隐藏状态逐字节相等。成熟项目路径仍需对应实际机型、固定版本和当前通路；不是复制地址即可开放全部功能。

### 灯光

常亮、亮度、颜色HEX/RGB/色环、Logo开关、预设保存不改当前实灯、仅使用灯光预设、随模式应用等有用户实际验收；原开关抖动、默认Logo跳闪、提示文字和跟随延迟已处理。当前生命周期仍需要最终同候选核对，不能因新需求反复重测已过的颜色入口。

渐变、速度及其他具体剩余以附录/CSV为准；退出停止所有跟随覆盖早期常驻灯光规则。SET-06开启时保留实机灯光，但后台调度仍停止。

### 自动化

AUTO真实启停及恢复已过；五映射在AUTO关闭下真实编辑已过；真实AC idle300与低负载Office:1事件已证，启动时Gaming:2配置重编译不能算闲置触发。

AUTO-11默认/非默认规则编辑、范围/目标/活动开关、草稿不落盘→保存→重开→删除已过。非默认记录为 `notepad.exe / ForegroundOnly=true / Office / RequireActivity=false`。这组是编辑证据；自然触发计划使用已有Explorer上下文，不启动新目标程序。

三策略完整真实行为、自然应用上下文、DC/温控/负载/Follow组合仍不完整；禁止制造游戏/压力/高温。温控持续计时和未知/过期样本已有隔离覆盖，不能当实机高温验收。

### 设置／诊断

自启任务UI开关、任务XML身份/路径及准确清理有证，未执行登录/重启；同DPI记尺寸、样式和托盘视觉、快捷菜单编辑、诊断导出已有证据。跨DPI、真实拖拽等仍有明确缺口，不切显示配置凑验收。

SET-06 `KeepChangesOnExit=false` 默认兼容旧文件。开启后正常完全退出：先停止调度/冻结写入，持久化原会话保留决定，再解除归属结束会话；CPU/GPU/灯光保留，GPU不执行官方复位，CO不应用退出默认。新启动捕获保留后的当前状态，之后关闭开关恢复新会话基线。未知/损坏/外改记录不可借开关抹掉，已开始的恢复不可撤销；未持久化决定的崩溃仍走旧恢复规则。真实设置页验证时最终开关已关，偏好原字节恢复。完全退出后无法继续执行仅由该进程提供的动态控制；保留选项不代表风扇软件曲线或后台跟随仍在运行，实际风扇保持能力须单独核实。

## 6. 最近执行链：哪里失败，哪些已恢复

证据根：`C:/Users/Administrator/AppData/Local/Temp/XisuraAutoApplicationContext-20261026`。下文相对 `candidate-admission/auto-toggle/`。

| 运行 | 结果及原因 | 收尾/边界 | 不能宣称 |
|---|---|---|---|
| 自然应用run1 | 监护合并断言拒绝；缺失败瞬间journal，不能定位具体分支 | 真TrayExit17/17、GPUready、HostExit0；13组和五配置/17文件边界通过 | 自然应用成功；未知记录一定是产品缺陷 |
| 自然应用run2 | 旧PPT120→新65，启动前拒绝；随后管理员两次只读确认65稳定 | 未写硬件，不覆盖新值 | 恢复失败或应用规则失败 |
| 自然应用run3 | 使用已确认65基线；10秒内没得到两份合格低负载样本；AUTO未启用/generation0 | TrayExit5/5、GPUready、HostExit0；13组准确原值、五配置原字节、17原件/副本SHA通过 | 应用规则触发通过；入口GPU45%代表全程45% |
| v5准备 | 只增加低负载拒绝逐样本证据，尚未执行 | 原门槛/等待时长不变 | 新增实机结论 |
| CPU只读诊断v1/run1 | 管理员执行，启动前 `Prior independent baseline13 changed`；旧65→新120，仅cpuTuning组PPT差异 | 候选/Host没启动，TrayAttempted=false；Restored=false因没有测试变更需恢复 | 传感器根因已查出；退出或恢复失败；应写回65 |

最新完整会话恢复权威仍是自然run3 `completed-boundary.json`，session `b397069d-521b-4676-b115-34403d45e7d0`；最新使用状态另见只读诊断run1 `fresh-before.json`。**已完成会话边界**与**下一会话新鲜基线**必须分开管理，旧会话记录不因采用当前基线被改写。

最后一次比较：除PPT65→120外，其余12组相同，TDC108000、EDC160001、温限99等保持；GPU82个节点基础频率不同，偏移/电压仍一致。还不能据此替代两次独立新鲜确认。此次报告没有再次访问硬件或检查实时进程。

CPU样本现状：异步采样首次可能返回旧/空；采样失败只写Debug级 `Sensor sampling unavailable`。源码复核尚未证明确定缺陷；`opened=False`只说明关闭时状态。诊断应捕获提供器类别 `Jiaolong.Service.Home.WindowsHomeHardwareProvider` 的Debug日志；这不是性能轨迹，不降低AUTO门槛，不绕过生命周期暂停保护。

## 7. 当前主要障碍与处理取舍

| 类别 | 实际问题 | 推荐处理 | 不再做 |
|---|---|---|---|
| 使用状态变化 | 已结束会话65W与后来只读120W不同 | 核旧会话确已Completed、记录未漂移；两次管理员只读确认当前13组，再建立新鲜基线 | 把旧65W当永恒目标反复写回；要求用户解释每次已结束会话后的变化 |
| 证据不足 | CPU占用未知，采样失败根因无日志 | 一次有界只读Debug诊断，保存每个失败样本和时间 | 先猜产品补丁；降低低负载门；无变化重跑同诊断 |
| 监护误报 | 合法AUTO revision推进/旧规则补默认/短暂WAL曾被误拒 | 留失败原案；取得确切失败journal后按身份/owner/epoch/目标严格识别 | 删除Unknown/未决检查；把所有在途记录一律放行 |
| 硬件协议 | Fan/OEM活动值/通路未证明 | 固定成熟项目版本和本机V35数据，选最小可观察操作及已证交还；主对话安全复核 | 反复查同仓库；盲写EC；用静态地址相似当运行时等价 |
| 产品范围 | 电压/锁频等界面承诺与可靠接口不匹配 | DeepSeek提出具体受支持实现，或列出需用户决定的支持范围调整 | 静默删功能、伪造当前值/成功；因禁测而擅自算完成 |
| 进度表达 | 大任务只1/6、历史顶部互相覆盖 | 保留正式分母；逐小项列已证/剩余/证据；单一当前摘要 | 用测试/附件数量刷百分比；把18个Partial算18个全通过 |

## 8. 主对话建议的执行计划（待联合讨论，不在本轮执行）

### P0：先统一状态，不重建

- 登记最新只读诊断run1准入停止事实：无Host/GUI、无写入、65→120；不改旧验收附件。
- 清除“当前仍因游戏等待blocked”的过时摘要；保留历史记录。更新H08c最新18/18 Partial、SET-06及AUTO-11编辑已过。原始CSV仍有历史下一动作，不能照单重跑。
- 将“已结束恢复会话边界”和“下次可接受新鲜基线”单独记录。确认没有未决原会话、没有第三方控制台争用、没有游戏，再进入硬件读取。
- 交付：一份当前状态记录和最小剩余队列。源码/产物一致就复用，不为报告重新构建。

### P1：一次只读CPU样本诊断

- 不覆盖旧文件；新建当前120W两次确认目录，只读验证13组稳定及相对旧边界仅PPT差异。冻结getter和脚本依赖SHA。
- 派生 `Test-ReadOnlySensors.v2.ps1`，只更新已证明的新鲜基线和新输出目录；原17边界、身份、未决/归属门均保持。原确认脚本硬编码120→65，**不能原样重跑**。
- 子进程环境只为提供器开启类别Debug；唯一读取operation是 `getDeviceState`。观察≤20秒；CPU usage范围0–100且单项时间戳age[-1,3]秒。正常托盘退出→HostExit0→13组及17边界/配置核对。
- 一次执行后必须得到可用新鲜样本或具体错误/缺失时间链。若样本正常，进入P2；若有具体缺陷，仅修该因果路径再做必要定向验证。若依然缺证，先给出可证结论和需要的下一证据，转移独立任务，避免无变化重试。

### P2：自然应用规则一个单点

- 复用v5观察与原等待参数：已有Explorer后台上下文→AC Office:1/Quiet，不启动目标应用，不伪造上下文。
- 准入前有两份合格低负载样本。原ApplicationSeconds5、Cooldown4、MinimumDwell8、OfficeSeconds20保持；闲置返回关，四Follow关，避免其他触发覆盖归因。
- 同service/session/epoch/revision，Candidate Office、Reason“应用规则活动已确认”、应用计时≥5才能计触发。采用已有 `exportDiagnostics` ZIP的 `service-health.json/controlPipeline.adaptive.decisions`，没有 `getDiagnostics` handler。
- 触发后只做一次有界导出（原计划≤2秒），立即禁用、退出、独立准确恢复和配置核验。若出现合并断言，先保存失败瞬间journal和分支再停止，不直接放宽。
- 一次自然上下文成功后不扩展成全组合矩阵；把策略/供电/跟随剩余逐项登记。

### P3：SET-06真实保留退出与重开

- 使用同一配套候选，新鲜捕获试前值；选一个已验证可小步控制、可独立读回和可准确恢复的字段。先离线确认完整恢复步骤，不依赖退出默认兜底。
- 开启保留→应用小变更→正常托盘退出。证明保留决定已持久化、会话正确结束、全部调度停止、没有恢复写入，硬件保持**预期修改后状态**。不能要求它与旧试前基线完全相等，否则测试逻辑自相矛盾。
- 重开不自动应用预设，应捕获保留后的状态。关闭保留后验证新会话正常退出语义；测试最后独立恢复用户准确试前值和偏好原字节，不因产品保留选项免除测试清理。
- Fan需要单独效果与交还证据，不能由CPU保留点推断。无可靠范式前先完成其他已证通路，不冒险扩大。

### P4：并行收尾剩余软件/协议，硬件单线程

- 主对话：P0～P3的因果诊断、跨文件归属复核、候选身份和实际会话；同期整合代理结果。
- Sol代理A：Fan/OEM最小成熟通路，对照已有固定来源，给出精确调用、单位、读回、固件交还以及当前实现差异；不写硬件，不重复全集搜索。
- Sol代理B：只审SET-06跨层持久化决定、停止调度、重开新基线与旧待办不被抹除；仅当发现具体缺陷才给最小补丁。不因没跑完整硬件而扩造恢复框架。
- Luna代理C：71项清单去除过时下一动作、归并已过重复点、附件路径/ID核对，输出独立文档；不做硬件安全结论，不与主对话同改文件。
- 任一代理交付必须是“发现/代码位置/证据/建议最小变更/验证”，不能泛泛要求继续调查。没有独立任务就不凑并发。最多三子代理+主对话；禁止子代理同时启Host、调参或重建共享产物。

### P5：闭合阶段4余项，再完成阶段5剩余

- Fan/OEM一条可靠通路先做到“可读→最小动作→可观测效果→固件交还”，再扩固定RPM/曲线/联动/强冷及Follow；每点立即恢复。
- Turbo两子档和CPU/GPU/Fan剩余Follow只补未证点，不重做18槽Partial流程观察及已过颜色/CO/显存往返。
- 将明确禁测项、需实体触感/实灯判断项、可自动核验项分开。可自动核验自主完成；无法可靠判断的留用户最终集中验收，不能把禁测改为必测。
- 若锁频/电压/Fan/OEM仍不能满足完整承诺，形成明确的功能范围/实现方案请求用户决策；不能通过不显示/禁用后直接宣称原完整目标实现。

### P6：冻结统一候选、集中验收；批准后才发布

- 输入/依赖/构建设置冻结；变化才重建受影响产物，记录源码和产物SHA。曾经通过的证据按代码影响范围复用。
- 必要定向回归、七页真实窗口、错误和保存路径、退出/重开与恢复证据汇总；每工作单元≤10个关键测试方法，避免无故扩矩阵。
- 输出逐ID最终支持范围、未验/禁测/需用户判断清单，由用户明确总验收。任何未解决缺口不能用“功能大体可用”结案。
- 用户明确全部达标后，才进入安装/发布阶段；本方案不提前授权这些动作。

## 9. 工作量与止损口径

当前没有可核实的整项目完成日期。剩余核心是证据和硬件通路，不是固定行数编码；直接承诺“几小时全好”或再给固定七个工作日都缺可靠依据。

建议以小单元预算管理：P0文档/基线边界0.5～1小时；P1一次诊断与结论1～2小时；P2自然触发单点1～2小时；P3保留退出/重开1～3小时；代理软件窄审可并行。**这些是讨论用工程预算，未经执行测量，不是交付承诺，也不包含协议缺陷修复、恢复异常或用户实物验收等待**。Fan/OEM在拿到可运行通路前不能可靠估时。

建议同一问题一个工作单元后须交付“新事实、最小补丁、或明确缺失证据”之一。无输入变化、无新证据，不再跑相同构建/审计/搜索。遇恢复未决先收尾；只是某支线暂时无证据时，继续可独立完成的工作。DeepSeek请优先评估这些预算和关键路径，而不是从1/6反推工期。

## 10. 请 DeepSeek 回答的问题

1. P0→P1→P2是否确为当前最短依赖链？能否在不削弱基线、未知记录及立即恢复约束下减少准入反复？请给具体状态模型或最小改动，不泛称“放宽安全检查”。
2. 已Completed会话后的使用状态变化，怎样与原恢复边界分离，既避免旧值误覆盖，又不新增一套复杂会话框架？
3. Fan/OEM采用成熟项目固件接管标准后，最少仍需哪些可靠读取/观察，哪些旧隐藏状态检查可撤销？请区分静态地址证据、运行时读回、实际交还效果。
4. SET-06保留退出是否有遗漏的持久化、崩溃时序或调度停止分支？怎样以最少且有效的测试证明“保留”和“普通恢复”共存？
5. 锁频、任意电压等未证功能，是能沿已有可追溯驱动接口补齐，还是需明确调整产品支持承诺？请列出具体证据，不以成功码或预填零代替协议语义。
6. 哪些工作可交Luna，哪些必须Sol/主对话？请按独立文件/输入/交付/依赖排列，避免多个代理竞争同一硬件或构建。
7. 下面71项哪些剩余描述已经被后证据淘汰？请指出ID和理由。怎样把阶段4六个门槛转成清晰可交付的小队列，同时保持正式完成口径？

希望返回：按优先级排序的问题清单；对本计划的保留/修改/删除项；最小代码变更点；必要验证；可并行执行表；仍需用户作出的产品决定。此次是联合分析，不要求DeepSeek在另一环境实际操作本机硬件。

## 11. 关键证据、候选与复用边界

| 入口 | 用途 |
|---|---|
| `docs/progress/CURRENT-ACCEPTANCE.csv` | 71个唯一ID完整历史已证范围/剩余/下一动作，含过时文字，须按本报告纠正 |
| `docs/progress/STAGE4-SUBTASKS.md`、`STAGE4-LIFECYCLE.md` | 阶段4六项原门槛和历史小任务 |
| `docs/progress/EXECUTION-RULES.md` | 每点立即恢复、用户后续授权、构建锁及并行规则 |
| `docs/verification/2026-10-26-keep-changes-on-exit.md` | SET-06实现、8+1方法、实际设置页及未验范围 |
| `docs/verification/2026-10-26-auto-application-options-save.md` | AUTO-11非默认保存链 |
| `docs/verification/2026-10-26-auto-application-context.md` | 自然上下文run1～3，恢复与失败边界 |
| `docs/verification/2026-10-26-native-slots-observation.md`、`2026-10-26-native-slots-final-reopen.md` | H08c最新18/18 Partial及最终重开，覆盖旧10/18 |
| `docs/verification/2026-10-26-readonly-sensor-preparation.md` | 只读诊断v1准备；其中游戏/未执行说法为该报告时点，后续准入停止见本报告 |
| `docs/verification/2026-10-25-mode-ack-freshness-lifecycle.md` | 主模式退出失败修复后真实用户切换/准确退出恢复 |
| `docs/progress/designs/2026-10-25-firmware-takeover-recovery.md` | 用户批准成熟项目固件接管标准 |

待复用候选：`artifacts/bin/Jiaolong.ControlCenter/debug_win-x64/Jiaolong.ControlCenter.exe` 与 `artifacts/bin/Jiaolong.Service/debug_win-x64/Jiaolong.Service.exe`。既有GUI SHA：`60E0B884892675D992CEFE7D0CF6BC652452C17092360DD16B094B37F931DD31`。此值来自既有记录；恢复执行前以实际清单复核为准，本报告不重新构建或核验产物。

已有1326源码输入、1008产物清单多轮核零差异；只可用于其冻结输入一致的候选，不代表后续任意修改仍通过。证据CSV最后既有编号E-12574；最新只读诊断run1原始文件尚未补入原证据流水。本报告是计划整理，不新增测试通过编号。

可复用脚本位于上述Temp证据根 `candidate-admission/auto-toggle/`：

- `Test-ReadOnlySensors.v1.ps1`：SHA `C8EDF7F7172375BE2F934BB6BC2831196A1A73B711CB69CC6B66C6363D798E0C`；只读、≤20秒、原13/17边界。run1准入停止，不重跑旧wrapper/PID。
- `Test-AutoApplicationContext.v5.ps1`：SHA `A902E7BB1EE38EF7957BE1635910CED175B6797DEBE71165D19533FF9CB7C32C`；只补拒绝逐样本证据，尚未执行。
- `Confirm-CurrentBaseline.ps1`：旧方向120→65和旧run1绑定，不能直接用作65→120确认；派生新版本、新输出目录，不覆盖旧证据。
- `readonly-sensors-run1/result.json`、`fresh-before.json`、`prelaunch-comparison.json`：最新启动前停止事实；`run3/completed-boundary.json`、`fresh-after.json`：最新完整会话收尾事实。

管理员后台可通过正常Windows RunAs启动；普通Codex shell不等于管理员。过去曾有审批拒绝和后来正常成功，是不同时点，不应把旧失败当成现在永久权限阻断。本轮仅文档，不拉起UAC。历史一次性Record脚本不可重跑，它们可能重复登记/覆盖旧报告。

## 12. 附录阅读说明

下方71项按现有CSV导出完整“剩余、下一动作”和证据索引，并加入精简已证说明。**原台账文字是历史快照，不覆盖第1、5、6节的最新事实**。特别是旧10/18、AUTO规则下拉待验、逐字节隐藏固件逆操作以及游戏blocked等，不能重新变成当前任务。

同目录另存原始CSV字节副本与SHA清单，供DeepSeek需要完整历史“已证范围”时对照。副本不修改原始验收清单，不把部分完成算为整项完成。本报告本身没有建立新对话目标或自动续跑指令。

## 附录A：71项功能逐项明细

已证说明为本报告摘要；剩余/下一动作逐字取自原台账，包含已在正文明确纠正的历史条目，不是新的执行指令。每项证据路径保留于下方及CSV快照。

### HOME-01 · 主页：办公、游戏、狂飙主模式

- 已证/限定：用户已确认主模式、键盘响应和动画；内存读值已修。整体页面及冻结候选总验收待。
- 原台账剩余：主页与Logo整体同步仍按整页验收；持续性能属于禁测限制，不是待验任务。
- 原台账下一动作：复用已认可切换/响应及17:03准确恢复证据，不重做模式/动画；整体同步留在主页整页验收。
- 门槛标签：`live;prohibited;final`
- 原证据索引：`docs/progress/pages/01-home.md`；`docs/progress/parallel/luna-max/feature-evidence.csv`；`docs/progress/parallel/luna-max-stage5/home-software-review.md`；`docs/verification/2026-10-21-current-candidate-live-lifecycle.md`；`docs/progress/parallel/luna-max-stage4/current-acceptance-map.csv`；`docs/verification/2026-10-24-physical-memory-readout.md`

### HOME-02 · 主页：狂飙标准/安静/极限子档

- 已证/限定：子档控件及失败续跑软件链已验；Turbo额外子档实际应用/效果未闭合。
- 原台账剩余：实际主页子档应用、效果及准确恢复仍未验；禁测负载项目不列普通必测。
- 原台账下一动作：H08c剩余8跨native槽先核副作用及准确恢复合同：native隐藏写集合、Fan保存/生效关系、STSM逆入口、CMEN/FNQS恢复保证；另2 Turbo子档不计18分母。准入研究不算硬件通过，不重复CO/四槽/只读重开。
- 门槛标签：`physical;window;final`
- 原证据索引：`docs/progress/pages/01-home.md`；`docs/progress/parallel/luna-max/feature-evidence.csv`；`docs/progress/parallel/luna-max-stage5/home-software-review.md`；`docs/verification/2026-10-12-capability-closure/field-acceptance-ledger.md`；`docs/verification/2026-10-24-home-advanced-baseline.md`；`docs/verification/2026-10-24-home-partial-release.md`；`docs/verification/2026-10-24-home-field-release.md`；`docs/verification/2026-10-24-home-skipped-retry.md`；`docs/verification/2026-10-24-home-read-loss.md`；`docs/verification/2026-10-24-home-post-write.md`；`docs/verification/2026-10-24-home-readonly-integration.md`；`docs/verification/2026-10-24-home-live-contract.md`；`docs/verification/2026-10-24-turbo-session-restart.md`；`docs/progress/STAGE4-SUBTASKS.md`；`docs/verification/2026-10-24-compound-fan-confirmation.md`；`docs/progress/STAGE4-SUBTASKS.md`；`docs/verification/2026-10-24-v35-elevated-snapshot.md`；`docs/verification/2026-10-24-v35-formal-host-session-handoff.md`；`docs/verification/2026-10-24-explicit-session-handoff.md`；`docs/verification/2026-10-25-legacy-empty-completion.md`；`docs/verification/2026-10-25-current-host-retention.md`；`docs/verification/2026-10-25-original-session-restored-completed.md`；`docs/verification/2026-10-25-latest-gui-lifecycle.md`；`docs/verification/2026-10-25-home-online-presets-admission.md`；`docs/verification/2026-10-25-home-custom3-slot2-same-value.md`；`docs/verification/2026-10-25-home-custom-slot2-same-value-followup.md`；`docs/verification/2026-10-25-home-baseline-slot2-same-value.md`；`docs/verification/2026-10-25-remaining-native-recovery-contract.md`

### HOME-03 · 主页：自定义档及槽位

- 已证/限定：槽记忆/部分基准已有证据；最新18/18仅Partial流程观察，覆盖下方原台账10/18。
- 原台账剩余：H08c累计10/18流程观察；余8跨native槽/Turbo子档及跟随，Fan/OEM和完整恢复仍待；native mode效果未确认。Office preference记忆延迟恢复偏差保留。本机当前epoch CO−30退出后1.7569秒内立即独立恢复八核−50；CO后只读重开40/40、batch自然null且无重放。CO HostExitCode未观测；本次重开Host exit 0不回填。
- 原台账下一动作：先核实native完整隐藏写集合、Fan保存态/生效态、STSM逆入口、CMEN/FNQS原配置恢复保证；剩余8槽=4 Quiet+4 Turbo，另2 Turbo子档不计18分母。研究不计硬件通过，不重复CO/四槽/重开。
- 门槛标签：`physical;window;final`
- 原证据索引：`docs/progress/pages/01-home.md`；`docs/progress/parallel/luna-max/feature-evidence.csv`；`docs/progress/parallel/luna-max-stage5/home-software-review.md`；`docs/verification/2026-10-12-capability-closure/field-acceptance-ledger.md`；`docs/verification/2026-10-24-home-advanced-baseline.md`；`docs/verification/2026-10-24-home-slot-reply.md`；`docs/verification/2026-10-24-home-late-reply.md`；`docs/verification/2026-10-24-home-readonly-integration.md`；`docs/verification/2026-10-24-home-live-contract.md`；`docs/verification/2026-10-24-home-selected-presets.md`；`docs/verification/2026-10-24-home-effective-presets.md`；`docs/verification/2026-10-24-scheduling-baseline-invalid-file.md`；`docs/verification/2026-10-24-partial-scheduling-baseline.md`；`docs/verification/2026-10-24-preset-page-commit.md`；`docs/verification/2026-10-24-home-online-admission.md`；`docs/verification/2026-10-24-v35-partial-capture.md`；`docs/verification/2026-10-24-v35-elevated-snapshot.md`；`docs/verification/2026-10-24-v35-formal-host-session-handoff.md`；`docs/verification/2026-10-24-explicit-session-handoff.md`；`docs/verification/2026-10-25-legacy-empty-completion.md`；`docs/verification/2026-10-25-current-host-retention.md`；`docs/verification/2026-10-25-original-session-restored-completed.md`；`docs/verification/2026-10-25-latest-gui-lifecycle.md`；`docs/verification/2026-10-25-home-online-presets-admission.md`；`docs/verification/2026-10-25-home-custom3-slot2-same-value.md`；`docs/verification/2026-10-25-home-custom-slot2-same-value-followup.md`；`docs/verification/2026-10-25-home-baseline-slot2-same-value.md`；`docs/verification/2026-10-25-balanced-official-slots.md`；`docs/verification/2026-10-25-v35-staged-exit-defaults.md`；`docs/verification/2026-10-25-v35-current-co-exit-default.md`；`docs/verification/2026-10-25-remaining-native-recovery-contract.md`

### HOME-04 · 快捷：Wi-Fi

- 已证/限定：只读适配器状态已得；没有中断当前网络验开关。
- 原台账剩余：实际无线适配器开关/恢复未验，当前不能安全中断网络。
- 原台账下一动作：当前不切换；待有不影响联网的验收窗口，再按基线做开关往返并立即恢复。
- 门槛标签：`physical;window;prohibited`
- 原证据索引：`docs/progress/pages/01-home.md`；`docs/progress/parallel/luna-max/feature-evidence.csv`；`docs/progress/parallel/luna-max-stage5/home-software-review.md`；`docs/verification/2026-10-24-home-advanced-baseline.md`

### HOME-05 · 快捷：蓝牙

- 已证/限定：只读蓝牙枚举已得；不能据此认为设备空闲。
- 原台账剩余：实际无线电开关/恢复未验；当前不切换在用设备。
- 原台账下一动作：保持不切换；待能确认蓝牙空闲的验收窗口，再按基线做开关往返并恢复。
- 门槛标签：`physical;window;prohibited`
- 原证据索引：`docs/progress/pages/01-home.md`；`docs/progress/parallel/luna-max/feature-evidence.csv`；`docs/progress/parallel/luna-max-stage5/home-software-review.md`；`docs/verification/2026-10-24-home-advanced-baseline.md`

### HOME-06 · 快捷：触控板

- 已证/限定：GUI反向往返、独立CIM和原byte立即恢复已过；实体触控效果待。
- 原台账剩余：实体触控效果、最终候选/用户总验收未验。反向GUI往返已通过；不据此推定实体效果或整项完成。 8帧7组controls保持；WindowsSchemes为空、OEM为null，均未采集，不能证明该域保持。
- 原台账下一动作：集中验收实体触控效果与最终用户总验收；复用已过反向GUI证据，不重复该GUI流程。
- 门槛标签：`physical;window;final`
- 原证据索引：`docs/progress/pages/01-home.md`；`docs/progress/parallel/luna-max/feature-evidence.csv`；`docs/progress/parallel/luna-max-stage5/home-software-review.md`；`docs/verification/2026-10-24-home-quick-readonly.md`；`docs/verification/2026-10-24-touchpad-gui-roundtrip.md`；`docs/verification/2026-10-25-quick-reverse-gui.md`；`docs/verification/2026-10-25-snapshot-evidence-scope-correction.md`

### HOME-07 · 快捷：Fn Lock

- 已证/限定：GUI反向往返、独立CIM和原byte立即恢复已过；实体Fn组合键效果待。
- 原台账剩余：实体Fn组合键效果、最终候选/用户总验收未验。反向GUI往返已通过；不据此推定实体效果或整项完成。 8帧7组controls保持；WindowsSchemes为空、OEM为null，均未采集，不能证明该域保持。
- 原台账下一动作：集中验收实体Fn组合键效果与最终用户总验收；复用已过反向GUI证据，不重复该GUI流程。
- 门槛标签：`physical;window;final`
- 原证据索引：`docs/progress/pages/01-home.md`；`docs/progress/parallel/luna-max/feature-evidence.csv`；`docs/progress/parallel/luna-max-stage5/home-software-review.md`；`docs/verification/2026-10-24-home-quick-readonly.md`；`docs/verification/2026-10-24-fn-lock-gui-roundtrip.md`；`docs/verification/2026-10-25-quick-reverse-gui.md`；`docs/verification/2026-10-25-snapshot-evidence-scope-correction.md`

### HOME-08 · 快捷：背板 Logo 灯

- 已证/限定：用户实灯关→开通过；最终冻结候选/总验收待。
- 原台账剩余：最终安装版/总验收待；已过候选入口不重排。
- 原台账下一动作：总验收后仅随最终安装版核对，不重复候选开关往返。
- 门槛标签：`final`
- 原证据索引：`docs/progress/pages/01-home.md`；`docs/progress/parallel/luna-max/feature-evidence.csv`；`docs/verification/2026-10-16-basic-quick-controls.md`

### HOME-09 · 快捷：Win键

- 已证/限定：用户实体Win键关闭/恢复通过；当前候选关联及总验收待。
- 原台账剩余：当前候选对应行为/身份关联及最终安装版尚未确认。
- 原台账下一动作：不扰动正常使用；待总验收时确认候选身份与最终版本范围，不重测已确认的Win键效果。
- 门槛标签：`final`
- 原证据索引：`docs/progress/pages/01-home.md`；`docs/progress/parallel/luna-max/feature-evidence.csv`；`docs/verification/2026-10-12-capability-closure/field-acceptance-ledger.md`

### CPU-01 · CPU：温度墙

- 已证/限定：当前候选OEM独立活动值与通路未闭合；负载温控禁测。隐藏状态按已批准固件接管标准处理。
- 原台账剩余：OEM活动值/保存字节、CMEN/ITSM/STSM准确逆操作未闭；本入口实际写入、GUI及退出恢复均未通过。负载温控/稳定性属禁测。
- 原台账下一动作：已有手册和实际模块未建立翻译；需新的可验证合同再推进OEM独立见证、保存/活动值单位及逆操作。不猜地址、不试93或重跑80/1060。
- 门槛标签：`live;window;prohibited;final`
- 原证据索引：`docs/progress/pages/02-cpu.md`；`docs/verification/2026-10-22-v35-mp1-roundtrip.md`；`docs/verification/2026-10-22-v35-scalar-ui.md`；`docs/verification/2026-10-23-v35-recovery-contract-followup.md`；`docs/verification/2026-10-24-gpu-preset-display-roundtrip.md`；`docs/verification/2026-10-24-v35-new-source-contracts.md`；`docs/verification/2026-10-24-v35-local-package.md`；`docs/verification/2026-10-24-v35-read-crosscheck.md`；`docs/verification/2026-10-24-v35-extended-state.md`；`docs/verification/2026-10-24-v35-dual-read.md`；`docs/verification/2026-10-24-v35-i2ec-mutex.md`

### CPU-02 · CPU：持续功耗 SPL

- 已证/限定：SPL活动值/单位/可靠控制仍缺；不能把其他PPT读数借作本值。隐藏逐字节恢复不再作通用门。
- 原台账剩余：三路有效原值/单位/独立逆操作、F6保存字节及CMEN精确恢复合同未闭合。
- 原台账下一动作：已有手册和实际模块未建立翻译；需新的可验证合同再推进OEM独立见证、保存/活动值单位及逆操作。不猜地址、不试93或重跑80/1060。
- 门槛标签：`protocol;live;final`
- 原证据索引：`docs/progress/pages/02-cpu.md`；`docs/verification/2026-10-23-v35-spl-fan-contract.md`；`docs/verification/2026-10-23-spl-auto-thermal-unit.md`；`docs/verification/2026-10-23-v35-recovery-contract-followup.md`；`docs/verification/2026-10-24-v35-new-source-contracts.md`；`docs/verification/2026-10-24-v35-local-package.md`；`docs/verification/2026-10-24-v35-read-crosscheck.md`；`docs/verification/2026-10-24-v35-extended-state.md`；`docs/verification/2026-10-24-v35-dual-read.md`；`docs/verification/2026-10-24-v35-i2ec-mutex.md`

### CPU-03 · CPU：短时功耗 SPPT

- 已证/限定：SPPT独立值、写入副作用和可观察恢复未证；不与SPL/PPT混填。
- 原台账剩余：独立有效值/单位、任意写入、副作用及准确恢复未证。
- 原台账下一动作：已有手册和实际模块未建立翻译；需新的可验证合同再推进OEM独立见证、保存/活动值单位及逆操作。不猜地址、不试93或重跑80/1060。
- 门槛标签：`protocol;live;final`
- 原证据索引：`docs/progress/pages/02-cpu.md`；`docs/verification/2026-10-23-v35-spl-fan-contract.md`；`docs/verification/2026-10-23-v35-recovery-contract-followup.md`；`docs/verification/2026-10-24-v35-local-package.md`；`docs/verification/2026-10-24-v35-read-crosscheck.md`；`docs/verification/2026-10-24-v35-extended-state.md`；`docs/verification/2026-10-24-v35-dual-read.md`；`docs/verification/2026-10-24-v35-i2ec-mutex.md`

### CPU-04 · CPU：AC 频率上限

- 已证/限定：真实AC4700→4600→4700、对侧保持及独立powercfg/退出已证。
- 原台账剩余：已证数值入口与恢复无已知缺口；快输入修复仅证250ms提交前离线缓存，不扩大为联网快输入实机已过。DC索引不等于电池运行效果。
- 原台账下一动作：不重做4700/4600点或选择器修复；最终整页仅复核受影响入口及总验收。
- 门槛标签：`final`
- 原证据索引：`docs/progress/pages/02-cpu.md`；`docs/verification/2026-10-20-cpu-partial-live-edit.md`；`docs/verification/2026-10-20-selector-and-follow-software.md`

### CPU-05 · CPU：DC 频率上限

- 已证/限定：真实DC4700→4600→4700、对侧保持及独立powercfg/退出已证；不等于电池实效。
- 原台账剩余：已证数值入口与恢复无已知缺口；快输入修复仅证250ms提交前离线缓存，不扩大为联网快输入实机已过。DC索引不等于电池运行效果。
- 原台账下一动作：不重做4700/4600点或选择器修复；最终整页仅复核受影响入口及总验收。
- 门槛标签：`final`
- 原证据索引：`docs/progress/pages/02-cpu.md`；`docs/verification/2026-10-20-cpu-dc-live-edit.md`；`docs/verification/2026-10-20-selector-and-follow-software.md`

### CPU-06 · CPU：Boost

- 已证/限定：真实Boost2/2→0/0→2/2、独立后验已证；性能/续航禁测。
- 原台账剩余：功能/恢复无已知缺口；负载性能/续航不在已证范围且属禁测。
- 原台账下一动作：复用已过单点，保留最终整页/总验收。
- 门槛标签：`prohibited;final`
- 原证据索引：`docs/progress/pages/02-cpu.md`；`docs/verification/2026-10-20-cpu-boost-parking-live-edit.md`

### CPU-07 · CPU：Windows 电源计划

- 已证/限定：方案读取/单字段软件链已证；现存仅一个方案，未制造第二方案验切换。
- 原台账剩余：实机GUI方案往返及准确恢复仍未验；当前无现存不同方案，不以新建方案制造验收目标。
- 原台账下一动作：自然具备第二既存不同方案且跟随/自动化/自适应全关、无Turbo子档或pending时，fresh A/B GUID与各六索引，当前电脑仅方案A→B确认→立即A确认；不创建方案或同GUID重复。
- 门槛标签：`live;window;final`
- 原证据索引：`docs/progress/pages/02-cpu.md`；`docs/verification/2026-10-20-cpu-partial-live-edit.md`；`docs/verification/2026-10-23-mode-windows-drift-containment.md`；`docs/verification/2026-10-23-windows-scheme-readonly-admission.md`；`C:/Users/Administrator/AppData/Local/Temp/XisuraGpuTargetedGetter-20261024/backlog-software-next.md`

### CPU-08 · CPU：曲线优化沿用 BIOS/全核/逐核

- 已证/限定：全核/逐核编辑及恢复已有证；冻结回归/总验收待，不重做CO单点。
- 原台账剩余：既有全核/逐核数值与编辑方式证据沿用；冻结候选回归及用户总验收待。最新正式GUI生命周期已实际通过，不代表需重做CO。负载稳定性禁测，−30仅限本机隔离配置。
- 原台账下一动作：不重做已验CPU数值点；主队列下一H08c逐槽/子档效果与立即恢复，其他受限项按授权/基线推进。
- 门槛标签：`prohibited;final`
- 原证据索引：`docs/progress/pages/02-cpu.md`；`docs/verification/2026-10-20-live-co-roundtrip-and-exit-default.md`；`docs/verification/2026-10-19-stage5-co-and-startup.md`；`docs/verification/2026-10-20-cpu-partial-live-edit.md`；`docs/verification/2026-10-23-co-editor-mode-gui.md`；`docs/verification/2026-10-24-co-percore-gui-lifecycle.md`；`docs/verification/2026-10-24-curve-preset-bios-intent.md`；`docs/verification/2026-10-24-curve-preset-gui-roundtrip.md`；`docs/verification/2026-10-25-v35-staged-exit-defaults.md`；`docs/verification/2026-10-25-original-session-restored-completed.md`；`docs/verification/2026-10-25-latest-gui-lifecycle.md`

### CPU-09 · 高级 CPU：STAPM

- 已证/限定：独立STAPM值/写恢复未证，不借SPL/PPT填值。
- 原台账剩余：STAPM独立有效值、可靠写入及准确恢复合同未完整证明。
- 原台账下一动作：按字段补可靠协议/独立恢复依据；无新增事实不解除只读，不重跑已有PM采样。
- 门槛标签：`protocol;live;final`
- 原证据索引：`docs/progress/pages/02-cpu.md`；`docs/verification/2026-10-22-v35-pm-prefix.md`；`docs/verification/2026-10-22-v35-direct-limits.md`

### CPU-10 · 高级 CPU：Fast PPT

- 已证/限定：独立Fast PPT值/写恢复未证，不借单PPT填值。
- 原台账剩余：Fast PPT独立有效值、可靠写入及准确恢复合同未完整证明。
- 原台账下一动作：按字段补可靠协议/独立恢复依据；无新增事实不解除只读，不重跑已有PM采样。
- 门槛标签：`protocol;live;final`
- 原证据索引：`docs/progress/pages/02-cpu.md`；`docs/verification/2026-10-22-v35-pm-prefix.md`；`docs/verification/2026-10-22-v35-direct-limits.md`

### CPU-11 · 高级 CPU：Slow PPT

- 已证/限定：独立Slow PPT值/写恢复未证，不借单PPT填值。
- 原台账剩余：Slow PPT独立有效值、可靠写入及准确恢复合同未完整证明。
- 原台账下一动作：按字段补可靠协议/独立恢复依据；无新增事实不解除只读，不重跑已有PM采样。
- 门槛标签：`protocol;live;final`
- 原证据索引：`docs/progress/pages/02-cpu.md`；`docs/verification/2026-10-22-v35-pm-prefix.md`；`docs/verification/2026-10-22-v35-direct-limits.md`

### CPU-12 · 高级 CPU：PPT

- 已证/限定：GUI120→119→120及非原值正常退出恢复已证；旧值不能跨会话盲写。
- 原台账剩余：当前GUI/归属/正常退出恢复闭合；最终候选/用户总验收待，负载效果/稳定性禁测。旧PPT120→65及后续fresh120之间无归属证据，不据此盲写历史值。
- 原台账下一动作：复用现有寄存器/本轮GUI与退出证据，不重复；推进SPL/OEM/CMEN及Fan恢复合同。
- 门槛标签：`prohibited;final`
- 原证据索引：`docs/progress/pages/02-cpu.md`；`docs/verification/2026-10-23-v35-ppt-admission.md`；`docs/verification/2026-10-23-v35-ppt-roundtrip.md`；`docs/verification/2026-10-23-pbo-visible-readonly-runtime.md`；`docs/verification/2026-10-23-smu-pci-mutex.md`；`docs/verification/2026-10-23-pbo-gui-lifecycle.md`；`docs/verification/2026-10-23-ppt-mp1-gui-lifecycle.md`

### CPU-13 · 高级 CPU：VRM

- 已证/限定：独立VRM值/写恢复未证，不借TDC填值。
- 原台账剩余：VRM独立有效值、可靠写入及准确恢复合同未完整证明。
- 原台账下一动作：按字段补可靠协议/独立恢复依据；无新增事实不解除只读，不重跑已有PM采样。
- 门槛标签：`protocol;live;final`
- 原证据索引：`docs/progress/pages/02-cpu.md`；`docs/verification/2026-10-22-v35-pm-prefix.md`；`docs/verification/2026-10-22-v35-direct-limits.md`

### CPU-14 · 高级 CPU：TDC

- 已证/限定：108000→107999→108000及非原值退出独立恢复已证。
- 原台账剩余：当前TDC配置入口、每点立即恢复及非原值退出已证；最终候选/用户总验收待。未做负载或全范围稳定性测试。旧aggregate Conflict仅静态审核；旧含VRM预设继续受aggregate权限。
- 原台账下一动作：复用本轮当前入口/恢复证据，不重复TDC；下一EDC原始PM精度/单位/逆值准入，最终冻结候选另做必要受影响回归。
- 门槛标签：`final`
- 原证据索引：`docs/progress/pages/02-cpu.md`；`docs/verification/2026-10-22-v35-pm-prefix.md`；`docs/verification/2026-10-22-v35-direct-limits.md`；`docs/verification/2026-10-23-tdc-direct-scalar.md`；`docs/verification/2026-10-23-tdc-gui-lifecycle.md`

### CPU-15 · 高级 CPU：EDC

- 已证/限定：160000→159999→160000及非原值退出独立恢复已证；后续160001属最新捕获，不写旧值。
- 原台账剩余：当前EDC配置入口、逐点立即恢复及非原值正式退出已证；最终候选/用户总验收待。未做负载或全范围稳定性测试；旧aggregate仅静态审核，真实热拒绝未做端到端验证。
- 原台账下一动作：复用本轮EDC入口及恢复证据，不重复；下一SPL准确活动值/保存状态/逆操作，最终冻结候选另做必要受影响回归。
- 门槛标签：`final`
- 原证据索引：`docs/progress/pages/02-cpu.md`；`docs/verification/2026-10-22-v35-pm-prefix.md`；`docs/verification/2026-10-22-v35-direct-limits.md`；`docs/verification/2026-10-24-edc-direct-scalar.md`；`docs/verification/2026-10-24-edc-gui-lifecycle.md`

### CPU-16 · 高级 CPU：MP1 温限

- 已证/限定：MP1温限99→98→99及正常退出恢复已证，不代替RSMU。
- 原台账剩余：当前GUI/归属/正常退出恢复闭合；最终候选/用户总验收待，负载效果/稳定性禁测。RSMU独立温限继续未知，不能用MP1替代。
- 原台账下一动作：复用现有寄存器/本轮GUI与退出证据，不重复；推进SPL/OEM/CMEN及Fan恢复合同。
- 门槛标签：`prohibited;final`
- 原证据索引：`docs/progress/pages/02-cpu.md`；`docs/verification/2026-10-22-v35-mp1-roundtrip.md`；`docs/verification/2026-10-22-v35-scalar-ui.md`；`docs/verification/2026-10-23-ppt-mp1-gui-lifecycle.md`

### CPU-17 · 高级 CPU：RSMU 温限

- 已证/限定：RSMU独立温限/写恢复未证，不借MP1填值。
- 原台账剩余：RSMU温限独立有效值、可靠写入及准确恢复合同未完整证明。
- 原台账下一动作：按字段补可靠协议/独立恢复依据；无新增事实不解除只读，不重跑已有PM采样。
- 门槛标签：`protocol;live;final`
- 原证据索引：`docs/progress/pages/02-cpu.md`；`docs/verification/2026-10-22-v35-pm-prefix.md`；`docs/verification/2026-10-22-v35-direct-limits.md`

### CPU-18 · 高级 CPU：AC 核心停泊

- 已证/限定：AC停泊100→99→100、对侧保持及独立powercfg已证。
- 原台账剩余：数值入口与恢复无已知缺口；负载/电池续航不在已证范围且禁测。
- 原台账下一动作：复用已过单点，不为补性能效果制造负载；保留最终整页/总验收。
- 门槛标签：`prohibited;final`
- 原证据索引：`docs/progress/pages/02-cpu.md`；`docs/verification/2026-10-20-cpu-boost-parking-live-edit.md`

### CPU-19 · 高级 CPU：DC 核心停泊

- 已证/限定：DC停泊17→18→17、对侧保持及独立powercfg已证。
- 原台账剩余：数值入口与恢复无已知缺口；负载/电池续航不在已证范围且禁测。
- 原台账下一动作：复用已过单点，不为补性能效果制造负载；保留最终整页/总验收。
- 门槛标签：`prohibited;final`
- 原证据索引：`docs/progress/pages/02-cpu.md`；`docs/verification/2026-10-20-cpu-boost-parking-live-edit.md`

### CPU-20 · 高级 CPU：PBO Scalar

- 已证/限定：PBO Scalar1→2→1及非原值退出恢复已证；不扩为负载稳定性。
- 原台账剩余：当前入口及正常退出恢复已闭合；最终候选/用户总验收待。负载稳定性禁测；旧PPT120→65未归属，本轮fresh120→120不解释历史变化。
- 原台账下一动作：复用已通过PBO GUI/正常退出证据；PPT/MP1当前GUI也已闭合，推进可靠恢复合同/最终验收。
- 门槛标签：`final`
- 原证据索引：`docs/progress/pages/02-cpu.md`；`docs/verification/2026-10-21-pbo-advanced-readonly.md`；`docs/verification/2026-10-23-pbo-current-callsite-admission.md`；`docs/verification/2026-10-23-pbo-visible-readonly-runtime.md`；`docs/verification/2026-10-23-smu-pci-mutex.md`；`docs/verification/2026-10-23-pbo-gui-lifecycle.md`

### CPU-21 · 高级 CPU：逐核 CO 编辑

- 已证/限定：首核−50→−49→−50，其他七核保持；不称八核逐一实写矩阵。
- 原台账剩余：其余七核未逐一编辑；不将首核扩写为所有核实机矩阵通过。
- 原台账下一动作：复用首核与8核保持证据，仅在具体差异/受影响入口出现时补点，不制造重复八核矩阵。
- 门槛标签：`final`
- 原证据索引：`docs/progress/pages/02-cpu.md`；`docs/verification/2026-10-20-cpu-per-core-live-edit.md`

### CPU-22 · 性能页预设：保存/使用/跟随

- 已证/限定：预设软件链/未知拒写已证；最新18/18 Partial覆盖旧10/18，CPU Follow等真实效果仍缺。
- 原台账剩余：余8项跨native槽/Turbo子档及跟随；Fan/OEM与完整恢复仍待。第三单元Office preference记忆3→2在退出后恢复原SHA、晚于单点的偏差保留。
- 原台账下一动作：先核实native完整隐藏写集合、Fan保存态/生效态关系、STSM逆入口、CMEN/FNQS原配置恢复保证。剩余8跨native槽=4 Quiet+4 Turbo；另2 Turbo子档不计18分母。研究不计硬件通过；CO退出/恢复、四槽、只读重开不重复，CO Host ExitCode仍未知。
- 门槛标签：`live;protocol;window;final`
- 原证据索引：`docs/progress/pages/02-cpu.md`；`docs/verification/2026-10-22-page-mode-follow-unit.md`；`docs/verification/2026-10-23-v35-recovery-contract-followup.md`；`docs/verification/2026-10-25-home-custom3-slot2-same-value.md`；`docs/verification/2026-10-25-home-custom-slot2-same-value-followup.md`；`docs/verification/2026-10-25-home-baseline-slot2-same-value.md`；`docs/verification/2026-10-25-balanced-official-slots.md`；`docs/verification/2026-10-25-v35-staged-exit-defaults.md`；`docs/verification/2026-10-25-v35-current-co-exit-default.md`；`docs/verification/2026-10-25-remaining-native-recovery-contract.md`

### GPU-01 · GPU：混合/独显直连

- 已证/限定：当前Hybrid只读可见；MUX/显示路由/重启恢复禁测，不算通过。
- 原台账剩余：MUX/显示路由切换和重启恢复明确禁测，不能记通过或转用户执行。
- 原台账下一动作：保持Hybrid只读；不切MUX/显示、不重启。等待禁测范围改变或可信的非侵入验证依据；遵守阶段4/7和总验收门槛。
- 门槛标签：`prohibited;final`
- 原证据索引：`docs/progress/pages/03-gpu.md`；`docs/progress/parallel/luna-max-stage4/current-acceptance-map.md`；`docs/progress/parallel/luna-max/feature-evidence.csv`；`docs/progress/REMAINING-ACCEPTANCE.md`；`docs/progress/STAGE4-LIFECYCLE.md`；`docs/verification/2026-10-20-gpu-ui-exit.md`；`docs/progress/parallel/luna-max-stage4/current-acceptance-map.csv`

### GPU-02 · GPU：核心频率上限

- 已证/限定：未知锁频显示/草稿往返已证；getter回包不证明真实锁定值与可恢复控制。
- 原台账剩余：真实锁定值getter/安全写入及精确恢复未证；支持包络不等于当前锁频。首帧视觉未验；预设编辑往返已通过。 预填零原样返回不能证明真实未锁/复位语义；完整原表恢复仍缺。
- 原台账下一动作：仅在新增真实锁状态、未锁语义及完整恢复合同成立后开放写入；不重跑既有VF/偏移点。
- 门槛标签：`live;protocol;final`
- 原证据索引：`docs/progress/pages/03-gpu.md`；`docs/progress/parallel/luna-max-stage4/current-acceptance-map.md`；`docs/progress/parallel/luna-max/feature-evidence.csv`；`docs/progress/REMAINING-ACCEPTANCE.md`；`docs/progress/STAGE4-LIFECYCLE.md`；`docs/verification/2026-10-20-gpu-ui-exit.md`；`docs/verification/2026-10-21-gpu-locktable-readonly-probe.md`；`docs/verification/2026-10-21-gpu-lock-semantics-next.md`；`docs/progress/parallel/luna-max-stage4/current-acceptance-map.csv`；`docs/verification/2026-10-24-gpu-clock-range-display.md`；`docs/verification/2026-10-24-gpu-preset-display-roundtrip.md`；`docs/verification/2026-10-24-gpu-targeted-getter.md`

### GPU-03 · GPU：核心频率偏移

- 已证/限定：核心偏移小步与正常退出/127点恢复已证；冻结候选总验收待。
- 原台账剩余：已证单点与恢复闭合；负载稳定性属禁测，不是功能失败。仅V35最终候选/用户总验收门仍未过。
- 原台账下一动作：复用现有往返和退出报告，不重跑核心点；禁测的显示/MUX、睡眠、游戏、跑分、轨迹不转为用户动作；总验收前不安装发布。
- 门槛标签：`prohibited;final`
- 原证据索引：`docs/progress/pages/03-gpu.md`；`docs/progress/parallel/luna-max-stage4/current-acceptance-map.md`；`docs/progress/parallel/luna-max/feature-evidence.csv`；`docs/progress/REMAINING-ACCEPTANCE.md`；`docs/progress/STAGE4-LIFECYCLE.md`；`docs/verification/2026-10-16-candidate-gpu-core-roundtrip.md`；`docs/verification/2026-10-20-gpu-ui-exit.md`；`docs/progress/parallel/luna-max-stage4/current-acceptance-map.csv`

### GPU-04 · GPU：显存偏移

- 已证/限定：显存偏移小步与正常退出已证；另有真实Follow−1MHz和准确恢复，不重复往返。
- 原台账剩余：已证范围与小步恢复闭合；高偏移/负载稳定性属禁测；无须重复显存往返。仅V35最终候选/用户总验收门仍未过。
- 原台账下一动作：复用现有独立读回与GPU-09跟随证据，不重跑显存点；禁测项目不转用户动作；总验收前不安装发布。
- 门槛标签：`prohibited;final`
- 原证据索引：`docs/progress/pages/03-gpu.md`；`docs/progress/parallel/luna-max-stage4/current-acceptance-map.md`；`docs/progress/parallel/luna-max/feature-evidence.csv`；`docs/progress/REMAINING-ACCEPTANCE.md`；`docs/progress/STAGE4-LIFECYCLE.md`；`docs/verification/2026-10-16-candidate-gpu-memory-roundtrip.md`；`docs/verification/2026-10-20-gpu-memory-ui-exit.md`；`docs/verification/2026-10-21-gpu-bound-target-unit.md`；`docs/progress/parallel/luna-max-stage4/current-acceptance-map.csv`

### GPU-05 · GPU：127 点 V/F 曲线

- 已证/限定：127点编辑、950mV单点及退出整表恢复已证；负载稳定性禁测。
- 原台账剩余：单点编辑、完整曲线恢复已闭合；负载稳定性属禁测。最终候选/用户总验收仍待。
- 原台账下一动作：复用已有编辑、读回和退出报告，不重复曲线点；显示/MUX、睡眠、游戏、跑分、轨迹禁测且不转用户动作；总验收前不安装发布。
- 门槛标签：`prohibited;final`
- 原证据索引：`docs/progress/pages/03-gpu.md`；`docs/progress/parallel/luna-max-stage4/current-acceptance-map.md`；`docs/progress/parallel/luna-max/feature-evidence.csv`；`docs/progress/REMAINING-ACCEPTANCE.md`；`docs/progress/STAGE4-LIFECYCLE.md`；`docs/verification/2026-10-16-candidate-gpu-vf-roundtrip.md`；`docs/verification/2026-10-16-gpu-curve-editor-ui.md`；`docs/verification/2026-10-16-gpu-curve-apply-ui.md`；`docs/verification/2026-10-20-gpu-vf-ui-exit.md`；`docs/progress/parallel/luna-max-stage4/current-acceptance-map.csv`

### GPU-06 · GPU：V/F 曲线重置

- 已证/限定：非零节点后真实恢复默认、127点全零独立读回和退出已证。
- 原台账剩余：重置行为及恢复已闭合；负载稳定性属禁测。只剩V35最终候选/用户总验收门。
- 原台账下一动作：复用GPU-05/06报告，不重复重置；禁测项目不转用户动作；总验收前不安装发布。
- 门槛标签：`prohibited;final`
- 原证据索引：`docs/progress/pages/03-gpu.md`；`docs/progress/parallel/luna-max-stage4/current-acceptance-map.md`；`docs/progress/parallel/luna-max/feature-evidence.csv`；`docs/progress/REMAINING-ACCEPTANCE.md`；`docs/progress/STAGE4-LIFECYCLE.md`；`docs/verification/2026-10-20-gpu-vf-ui-exit.md`；`docs/progress/parallel/luna-max-stage4/current-acceptance-map.csv`

### GPU-07 · GPU：功率上限显示

- 已证/限定：动态只读功率显示已有；可靠固定功率限制契约未闭合。
- 原台账剩余：当前/最高值的独立功率限制契约与可靠固定上限读回仍缺；不能把显示值当作可写上限或恢复目标。
- 原台账下一动作：保持只读显示，等待可靠驱动/厂商语义；不添加功率写入或伪造恢复基线。未达全部ID和总验收前不安装发布。
- 门槛标签：`protocol;final`
- 原证据索引：`docs/progress/pages/03-gpu.md`；`docs/progress/parallel/luna-max-stage4/current-acceptance-map.md`；`docs/progress/parallel/luna-max/feature-evidence.csv`；`docs/progress/REMAINING-ACCEPTANCE.md`；`docs/progress/STAGE4-LIFECYCLE.md`；`docs/verification/2026-10-20-gpu-ui-exit.md`；`docs/progress/parallel/luna-max-stage4/current-acceptance-map.csv`

### GPU-08 · GPU：任意电压控制

- 已证/限定：没有可靠安全任意电压可写协议；预填零原样返回不作证据。
- 原台账剩余：可靠厂商协议/明确产品支持决策缺失；电压功能不能标通过。 预填零原样返回不能证明真实未锁/复位语义；完整原表恢复仍缺。
- 原台账下一动作：仅在新增真实锁状态、未锁语义及完整恢复合同成立后开放写入；不重跑既有VF/偏移点。
- 门槛标签：`protocol;prohibited;final`
- 原证据索引：`docs/progress/pages/03-gpu.md`；`docs/progress/parallel/luna-max-stage4/current-acceptance-map.md`；`docs/progress/parallel/luna-max/feature-evidence.csv`；`docs/progress/REMAINING-ACCEPTANCE.md`；`docs/progress/STAGE4-LIFECYCLE.md`；`docs/verification/2026-10-21-sol-gpu-protocol.md`；`docs/verification/2026-10-21-gpu-locktable-readonly-probe.md`；`docs/verification/2026-10-21-gpu-lock-semantics-next.md`；`docs/progress/parallel/luna-max-stage4/current-acceptance-map.csv`；`docs/verification/2026-10-24-gpu-targeted-getter.md`

### GPU-09 · GPU 页预设：保存/使用/跟随

- 已证/限定：预设保存/使用及真实单点ModeFollow已证；键盘跨模式/多槽与完整停止仍缺。
- 原台账剩余：物理键盘跨模式/多槽同步及完整调度退出停止边界仍未证；旧journal错选目标和退出观察脚本失败保留，38个基础频率差异不能称全快照一致。
- 原台账下一动作：不重复显存单点或同模式退出；仅在未来获准的安全候选窗口核真实键盘模式事件、GPU唯一目标及完整退出停止/恢复。禁测项目不转用户动作；阶段4/7及总验收前不安装发布。
- 门槛标签：`physical;window;final`
- 原证据索引：`docs/progress/pages/03-gpu.md`；`docs/progress/parallel/luna-max-stage4/current-acceptance-map.md`；`docs/progress/parallel/luna-max/feature-evidence.csv`；`docs/progress/REMAINING-ACCEPTANCE.md`；`docs/progress/STAGE4-LIFECYCLE.md`；`docs/verification/2026-10-16-gpu-preset-ui.md`；`docs/verification/2026-10-16-gpu-follow-enable.md`；`docs/verification/2026-10-21-follow-enable-guard-unit.md`；`docs/verification/2026-10-21-gpu-follow-single-point-unit.md`；`docs/verification/2026-10-21-gpu-bound-target-unit.md`；`docs/verification/2026-10-22-page-mode-follow-unit.md`；`docs/progress/parallel/luna-max-stage4/current-acceptance-map.csv`；`docs/verification/2026-10-24-gpu-preset-display-roundtrip.md`

### FAN-01 · 风扇：EC 自动

- 已证/限定：静态协议/隔离恢复已有；当前EC自动交还实际效果未证。
- 原台账剩余：当前候选EC自动交还实际效果、归属与退出仍待；200D=C3/C3及模块无值过滤不证明1060可写，109历史单点不算当前通过。
- 原台账下一动作：F01/F02静态分支已收束；仅取得新适用的运行时映射/恢复合同才重开F03，再按准入验F04效果及立即恢复。不重抓同源、不猜地址、不重试1060或未知写。
- 门槛标签：`protocol;live;physical;final`
- 原证据索引：`docs/progress/pages/04-fan.md`；`docs/verification/2026-10-23-fan-live-admission.md`；`docs/verification/2026-10-23-fan-mapping-transport-integration.md`；`docs/verification/2026-10-23-fan-target-write-stage.md`；`docs/verification/2026-10-23-fan-module-policy-rollback.md`；`docs/verification/2026-10-23-i2ec-permission-readonly.md`；`docs/verification/2026-10-22-page-mode-follow-unit.md`；`docs/verification/2026-10-24-v35-new-source-contracts.md`；`docs/verification/2026-10-24-v35-local-package.md`；`docs/verification/2026-10-24-v35-dual-read.md`；`docs/verification/2026-10-24-v35-i2ec-mutex.md`；`docs/verification/2026-10-24-v35-mapping-review.md`

### FAN-02 · 风扇：固定目标 RPM

- 已证/限定：当前固定RPM控制/实际效果/交还未证；不以109旧单点代替。
- 原台账剩余：当前候选固定目标RPM实际效果、归属与退出仍待；200D=C3/C3及模块无值过滤不证明1060可写，109历史单点不算当前通过。
- 原台账下一动作：F01/F02静态分支已收束；仅取得新适用的运行时映射/恢复合同才重开F03，再按准入验F04效果及立即恢复。不重抓同源、不猜地址、不重试1060或未知写。
- 门槛标签：`protocol;live;physical;final`
- 原证据索引：`docs/progress/pages/04-fan.md`；`docs/verification/2026-10-23-fan-live-admission.md`；`docs/verification/2026-10-23-fan-mapping-transport-integration.md`；`docs/verification/2026-10-23-fan-target-write-stage.md`；`docs/verification/2026-10-23-fan-module-policy-rollback.md`；`docs/verification/2026-10-23-i2ec-permission-readonly.md`；`docs/verification/2026-10-22-page-mode-follow-unit.md`；`docs/verification/2026-10-24-v35-local-package.md`；`docs/verification/2026-10-24-v35-dual-read.md`；`docs/verification/2026-10-24-v35-i2ec-mutex.md`；`docs/verification/2026-10-24-v35-mapping-review.md`

### FAN-03 · 风扇：CPU/GPU 曲线

- 已证/限定：曲线编辑/恢复隔离有证；CPU/GPU曲线实际控制/交还未证。
- 原台账剩余：当前候选CPU/GPU曲线实际效果、归属与退出仍待；200D=C3/C3及模块无值过滤不证明1060可写，109历史单点不算当前通过。
- 原台账下一动作：F01/F02静态分支已收束；仅取得新适用的运行时映射/恢复合同才重开F03，再按准入验F04效果及立即恢复。不重抓同源、不猜地址、不重试1060或未知写。
- 门槛标签：`protocol;live;physical;final`
- 原证据索引：`docs/progress/pages/04-fan.md`；`docs/verification/2026-10-23-fan-live-admission.md`；`docs/verification/2026-10-23-fan-mapping-transport-integration.md`；`docs/verification/2026-10-23-fan-target-write-stage.md`；`docs/verification/2026-10-23-fan-module-policy-rollback.md`；`docs/verification/2026-10-23-i2ec-permission-readonly.md`；`docs/verification/2026-10-22-page-mode-follow-unit.md`；`docs/verification/2026-10-24-v35-local-package.md`；`docs/verification/2026-10-24-v35-dual-read.md`；`docs/verification/2026-10-24-v35-i2ec-mutex.md`；`docs/verification/2026-10-24-v35-mapping-review.md`

### FAN-04 · 风扇：双通道联动

- 已证/限定：双通道联动实际控制/交还未证；共享映射问题与其他Fan项共因处理。
- 原台账剩余：当前候选双通道联动实际效果、归属与退出仍待；200D=C3/C3及模块无值过滤不证明1060可写，109历史单点不算当前通过。
- 原台账下一动作：F01/F02静态分支已收束；仅取得新适用的运行时映射/恢复合同才重开F03，再按准入验F04效果及立即恢复。不重抓同源、不猜地址、不重试1060或未知写。
- 门槛标签：`protocol;live;physical;final`
- 原证据索引：`docs/progress/pages/04-fan.md`；`docs/verification/2026-10-23-fan-live-admission.md`；`docs/verification/2026-10-23-fan-mapping-transport-integration.md`；`docs/verification/2026-10-23-fan-target-write-stage.md`；`docs/verification/2026-10-23-fan-module-policy-rollback.md`；`docs/verification/2026-10-23-i2ec-permission-readonly.md`；`docs/verification/2026-10-22-page-mode-follow-unit.md`；`docs/verification/2026-10-24-v35-local-package.md`；`docs/verification/2026-10-24-v35-dual-read.md`；`docs/verification/2026-10-24-v35-i2ec-mutex.md`；`docs/verification/2026-10-24-v35-mapping-review.md`

### FAN-05 · 风扇：自动最大目标

- 已证/限定：自动最大目标实际控制/交还未证，不制造负载/高温。
- 原台账剩余：当前候选自动最大目标实际效果、归属与退出仍待；200D=C3/C3及模块无值过滤不证明1060可写，109历史单点不算当前通过。
- 原台账下一动作：F01/F02静态分支已收束；仅取得新适用的运行时映射/恢复合同才重开F03，再按准入验F04效果及立即恢复。不重抓同源、不猜地址、不重试1060或未知写。
- 门槛标签：`protocol;live;physical;final`
- 原证据索引：`docs/progress/pages/04-fan.md`；`docs/verification/2026-10-23-fan-live-admission.md`；`docs/verification/2026-10-23-fan-mapping-transport-integration.md`；`docs/verification/2026-10-23-fan-target-write-stage.md`；`docs/verification/2026-10-23-fan-module-policy-rollback.md`；`docs/verification/2026-10-23-i2ec-permission-readonly.md`；`docs/verification/2026-10-22-page-mode-follow-unit.md`；`docs/verification/2026-10-24-v35-local-package.md`；`docs/verification/2026-10-24-v35-dual-read.md`；`docs/verification/2026-10-24-v35-i2ec-mutex.md`；`docs/verification/2026-10-24-v35-mapping-review.md`

### FAN-06 · 风扇：强冷

- 已证/限定：强冷实际控制/交还未证；不能在未知EC映射上试写。
- 原台账剩余：当前候选强冷实际效果、归属与退出仍待；200D=C3/C3及模块无值过滤不证明1060可写，109历史单点不算当前通过。
- 原台账下一动作：F01/F02静态分支已收束；仅取得新适用的运行时映射/恢复合同才重开F03，再按准入验F04效果及立即恢复。不重抓同源、不猜地址、不重试1060或未知写。
- 门槛标签：`protocol;live;physical;final`
- 原证据索引：`docs/progress/pages/04-fan.md`；`docs/verification/2026-10-23-fan-live-admission.md`；`docs/verification/2026-10-23-fan-mapping-transport-integration.md`；`docs/verification/2026-10-23-fan-target-write-stage.md`；`docs/verification/2026-10-23-fan-module-policy-rollback.md`；`docs/verification/2026-10-23-i2ec-permission-readonly.md`；`docs/verification/2026-10-22-page-mode-follow-unit.md`；`docs/verification/2026-10-24-v35-local-package.md`；`docs/verification/2026-10-24-v35-dual-read.md`；`docs/verification/2026-10-24-v35-i2ec-mutex.md`；`docs/verification/2026-10-24-v35-mapping-review.md`

### FAN-07 · 风扇页预设：保存/使用/跟随

- 已证/限定：预设软件链已有；当前实际使用/Follow/退出效果仍缺。
- 原台账剩余：当前候选预设应用/外部跟随实际效果、归属与退出仍待；200D=C3/C3及模块无值过滤不证明1060可写，109历史单点不算当前通过。
- 原台账下一动作：F01/F02静态分支已收束；仅取得新适用的运行时映射/恢复合同才重开F03，再按准入验F04效果及立即恢复。不重抓同源、不猜地址、不重试1060或未知写。
- 门槛标签：`protocol;live;physical;final`
- 原证据索引：`docs/progress/pages/04-fan.md`；`docs/verification/2026-10-23-fan-live-admission.md`；`docs/verification/2026-10-23-fan-mapping-transport-integration.md`；`docs/verification/2026-10-23-fan-target-write-stage.md`；`docs/verification/2026-10-23-fan-module-policy-rollback.md`；`docs/verification/2026-10-23-i2ec-permission-readonly.md`；`docs/verification/2026-10-22-page-mode-follow-unit.md`；`docs/verification/2026-10-24-v35-local-package.md`；`docs/verification/2026-10-24-v35-dual-read.md`；`docs/verification/2026-10-24-v35-i2ec-mutex.md`；`docs/verification/2026-10-24-v35-mapping-review.md`

### LIGHT-01 · 灯光：常亮/渐变

- 已证/限定：常亮有用户实灯证据；渐变和当前生命周期剩余严格按原台账。
- 原台账剩余：V35最终候选仍需确认范围仅为常亮/渐变；循环已取消，不是待修项。
- 原台账下一动作：只在最终候选范围确认常亮/渐变，不重做旧颜色/恢复点；禁测项目不转用户动作；阶段4/7和用户总验收前不安装发布。
- 门槛标签：`physical;final`
- 原证据索引：`docs/progress/pages/05-lighting.md`；`docs/progress/parallel/luna-max-stage4/current-acceptance-map.md`；`docs/progress/parallel/luna-max/feature-evidence.csv`；`docs/progress/REMAINING-ACCEPTANCE.md`；`docs/progress/STAGE4-LIFECYCLE.md`；`docs/verification/2026-10-16-manual-lighting-acceptance.md`；`docs/verification/2026-10-20-gradient-ui-exit.md`；`docs/verification/2026-10-20-gradient-ownership-guard.md`；`docs/progress/parallel/luna-max-stage4/current-acceptance-map.csv`

### LIGHT-02 · 灯光：亮度

- 已证/限定：亮度3保持、预设/跟随后恢复有用户反馈；最终候选验收待。
- 原台账剩余：本项功能/恢复无已知缺口；仅等待V35最终候选及用户总验收。
- 原台账下一动作：复用亮度与跟随退出证据，不重复亮度点；禁测项目不转用户动作；总验收前不安装发布。
- 门槛标签：`final`
- 原证据索引：`docs/progress/pages/05-lighting.md`；`docs/progress/parallel/luna-max-stage4/current-acceptance-map.md`；`docs/progress/parallel/luna-max/feature-evidence.csv`；`docs/progress/REMAINING-ACCEPTANCE.md`；`docs/progress/STAGE4-LIFECYCLE.md`；`docs/verification/2026-10-20-lighting-ui-exit.md`；`docs/verification/2026-10-20-lighting-follow-full-exit.md`；`docs/progress/parallel/luna-max-stage4/current-acceptance-map.csv`

### LIGHT-03 · 灯光：颜色/HEX

- 已证/限定：RGB/色环/HEX实灯和恢复用户确认通过，不重复颜色入口。
- 原台账剩余：颜色入口及退出恢复无已知功能缺口；不重复入口。仅最终候选/用户总验收门未过。
- 原台账下一动作：沿用现有用户确认与独立读回；禁测项目不转用户动作；总验收前不安装发布。
- 门槛标签：`final`
- 原证据索引：`docs/progress/pages/05-lighting.md`；`docs/progress/parallel/luna-max-stage4/current-acceptance-map.md`；`docs/progress/parallel/luna-max/feature-evidence.csv`；`docs/progress/REMAINING-ACCEPTANCE.md`；`docs/progress/STAGE4-LIFECYCLE.md`；`docs/verification/2026-10-16-lighting-input-acceptance.md`；`docs/verification/2026-10-20-lighting-follow-full-exit.md`；`docs/progress/parallel/luna-max-stage4/current-acceptance-map.csv`

### LIGHT-04 · 灯光：速度

- 已证/限定：速度配置与生命周期有部分证据；实际渐变速度范围按原台账保留。
- 原台账剩余：已证范围没有功能缺口；灯效帧/性能轨迹明确禁测，不是待测项。
- 原台账下一动作：复用既有速度与保护证据，不重复测速度或帧轨迹；禁测项不转用户动作；总验收前不安装发布。
- 门槛标签：`prohibited;final`
- 原证据索引：`docs/progress/pages/05-lighting.md`；`docs/progress/parallel/luna-max-stage4/current-acceptance-map.md`；`docs/progress/parallel/luna-max/feature-evidence.csv`；`docs/progress/REMAINING-ACCEPTANCE.md`；`docs/progress/STAGE4-LIFECYCLE.md`；`docs/verification/2026-10-20-gradient-ui-exit.md`；`docs/verification/2026-10-20-gradient-ownership-guard.md`；`docs/progress/parallel/luna-max-stage4/current-acceptance-map.csv`

### LIGHT-05 · 灯光：Logo 开关

- 已证/限定：Logo实灯及开关无抖动通过；用户主动关闭不能当误操作恢复。
- 原台账剩余：Logo操作及恢复无独立新缺陷；旧快捷菜单待办已被较晚记录覆盖。仅V35最终候选/用户总验收。
- 原台账下一动作：不重测Logo或颜色入口，复用主页快捷菜单及独立读回证据；禁测项目不转用户动作；总验收前不安装发布。
- 门槛标签：`final`
- 原证据索引：`docs/progress/pages/05-lighting.md`；`docs/progress/parallel/luna-max-stage4/current-acceptance-map.md`；`docs/progress/parallel/luna-max/feature-evidence.csv`；`docs/progress/REMAINING-ACCEPTANCE.md`；`docs/progress/STAGE4-LIFECYCLE.md`；`docs/verification/2026-10-16-lighting-input-acceptance.md`；`docs/verification/2026-10-20-lighting-follow-full-exit.md`；`docs/progress/parallel/luna-max-stage4/current-acceptance-map.csv`

### LIGHT-06 · 灯光页预设：保存/使用/跟随

- 已证/限定：保存不改当前灯、使用仅灯光、模式跟随有用户反馈；最新退出停止规则覆盖旧后台常驻。
- 原台账剩余：基本灯光跟随退出及恢复已过，不重复；物理键盘模式事件最终同步及事件后完整退出停止全部跟随(含灯光)仍未证，3.2秒静止观察不外推。
- 原台账下一动作：不重跑普通Follow退出/槽位回归；仅待获准安全候选窗口核一个真实键盘模式事件及之后完全退出停跟随/恢复。禁测项目不转用户动作；阶段4/7、全ID及总验收前不安装发布。
- 门槛标签：`physical;window;final`
- 原证据索引：`docs/progress/pages/05-lighting.md`；`docs/progress/parallel/luna-max-stage4/current-acceptance-map.md`；`docs/progress/parallel/luna-max/feature-evidence.csv`；`docs/progress/REMAINING-ACCEPTANCE.md`；`docs/progress/STAGE4-LIFECYCLE.md`；`docs/verification/2026-10-16-background-lighting-follow.md`；`docs/verification/2026-10-20-lighting-follow-full-exit.md`；`docs/verification/2026-10-20-preset-slot-commit.md`；`docs/progress/parallel/luna-max-stage4/current-acceptance-map.csv`

### AUTO-01 · 自动：启用/关闭

- 已证/限定：真实GUI启用/关闭、退出恢复已证，不代表所有触发场景已过。
- 原台账剩余：真实idle/负载/温控/应用触发及全部Follow仍待；本次只验启停及退出恢复，不证明模式或全部GPU快照实效。完整最终候选及用户总验收未闭合。
- 原台账下一动作：复用已过启停；按真实输入闲置、有效目标和小步准入补单个非游戏触发→关闭→立即退出/独立原值及原配置核对。成熟固件接管标准已获用户批准，隐藏状态逐字节旧门槛不再阻断；Fan/OEM未知协议仍不写，禁睡眠/跑分/性能轨迹保持。
- 门槛标签：`live;prohibited;final`
- 原证据索引：`docs/progress/pages/06-automation.md`；`docs/verification/2026-10-23-mode-windows-drift-containment.md`；`docs/verification/2026-10-23-auto-thermal-readonly-integration.md`；`docs/verification/2026-10-23-spl-auto-thermal-unit.md`；`docs/verification/2026-10-22-auto-worker-lifecycle-unit.md`；`docs/progress/EXECUTION-RULES.md`；`docs/verification/2026-10-19-stage5-automation-intent.md`；`docs/verification/2026-10-23-v35-recovery-contract-followup.md`；`docs/verification/2026-10-24-v35-new-source-contracts.md`；`docs/verification/2026-10-24-v35-local-package.md`；`docs/verification/2026-10-26-auto-baseline-validation.md`

### AUTO-02 · 自动：安静优先策略

- 已证/限定：策略入口/隔离规则已有；完整安静优先真实调度仍缺。
- 原台账剩余：开启后的真实负载/空闲/温控/应用/电池触发和实体效果仍待；本次关闭状态入口不证明调度行为。
- 原台账下一动作：复用已过编辑/使用/恢复；真实闲置达到原300秒等有效准入后单点真实触发、立即准确恢复，不生成负载或伪造上下文。
- 门槛标签：`live;protocol;window;physical;prohibited;final`
- 原证据索引：`docs/progress/pages/06-automation.md`；`docs/verification/2026-10-23-mode-windows-drift-containment.md`；`docs/verification/2026-10-23-auto-thermal-readonly-integration.md`；`docs/verification/2026-10-23-spl-auto-thermal-unit.md`；`docs/verification/2026-10-22-auto-worker-lifecycle-unit.md`；`docs/progress/EXECUTION-RULES.md`；`docs/verification/2026-10-23-v35-recovery-contract-followup.md`；`docs/verification/2026-10-24-v35-local-package.md`；`docs/verification/2026-10-26-auto-idle-and-disabled-strategy.md`

### AUTO-03 · 自动：均衡自适应策略

- 已证/限定：策略软件/worker已有；完整均衡真实调度未证；旧隐藏状态逐字节门已替换。
- 原台账剩余：均衡自适应真实策略保存、持续条件响应、停止与恢复待；未验证真实负载效果。 真实自动切档准入仍缺SPL三路活动值/单位/独立逆操作、OEM保存字节及CMEN准确恢复合同；Windows索引副作用归属假设已撤回，不另设该阻断，也不代表永久禁用自动化。 阶段4/7保持；完整功能、最终候选/安装及用户总验收未闭合。
- 原台账下一动作：准入后补BalancedAdaptive可安全形成的非游戏候选/响应和退出恢复；负载效果继续按禁测保留。 先闭合SPL三路/OEM保存字节/CMEN准确恢复合同，再按新鲜原值、有效准入与每点立即恢复规则补真实非游戏验证；复用已过fake与只读窗口，不运行游戏/负载/睡眠等禁测。
- 门槛标签：`live;protocol;window;physical;prohibited;final`
- 原证据索引：`docs/progress/pages/06-automation.md`；`docs/verification/2026-10-23-mode-windows-drift-containment.md`；`docs/verification/2026-10-23-auto-thermal-readonly-integration.md`；`docs/verification/2026-10-23-spl-auto-thermal-unit.md`；`docs/verification/2026-10-22-auto-worker-lifecycle-unit.md`；`docs/progress/EXECUTION-RULES.md`；`docs/verification/2026-10-23-v35-recovery-contract-followup.md`；`docs/verification/2026-10-24-v35-local-package.md`

### AUTO-04 · 自动：响应优先策略

- 已证/限定：策略入口/隔离规则已有；响应优先实际调度仍缺。
- 原台账剩余：开启后的真实负载/空闲/温控/应用/电池触发和实体效果仍待；本次关闭状态入口不证明调度行为。
- 原台账下一动作：复用已过编辑/使用/恢复；真实闲置达到原300秒等有效准入后单点真实触发、立即准确恢复，不生成负载或伪造上下文。
- 门槛标签：`live;protocol;window;physical;prohibited;final`
- 原证据索引：`docs/progress/pages/06-automation.md`；`docs/verification/2026-10-23-mode-windows-drift-containment.md`；`docs/verification/2026-10-23-auto-thermal-readonly-integration.md`；`docs/verification/2026-10-23-spl-auto-thermal-unit.md`；`docs/verification/2026-10-22-auto-worker-lifecycle-unit.md`；`docs/progress/EXECUTION-RULES.md`；`docs/verification/2026-10-23-v35-recovery-contract-followup.md`；`docs/verification/2026-10-24-v35-local-package.md`；`docs/verification/2026-10-26-auto-idle-and-disabled-strategy.md`

### AUTO-05 · 自动：AC 办公目标映射

- 已证/限定：关闭状态映射编辑、AC闲置/低负载Office:1单点已证；Follow组合未证。
- 原台账剩余：本轮仅AC原生模式、四Follow关闭的单点；负载/温度/应用/电池及Follow组合、实物效果和最终用户验收仍待。
- 原台账下一动作：不重复已过闲置/关闭状态映射入口；先AUTO-11应用规则关闭状态编辑/保存/恢复，再评估自然上下文低风险实机单点。每点结束立即准确恢复，不造负载或改变供电。
- 门槛标签：`live;protocol;window;physical;prohibited;final`
- 原证据索引：`docs/progress/pages/06-automation.md`；`docs/verification/2026-10-23-mode-windows-drift-containment.md`；`docs/verification/2026-10-23-auto-thermal-readonly-integration.md`；`docs/verification/2026-10-23-spl-auto-thermal-unit.md`；`docs/verification/2026-10-22-auto-worker-lifecycle-unit.md`；`docs/progress/EXECUTION-RULES.md`；`docs/verification/2026-10-19-stage5-automation-intent.md`；`docs/verification/2026-10-23-v35-recovery-contract-followup.md`；`docs/verification/2026-10-24-v35-local-package.md`；`docs/verification/2026-10-26-auto-disabled-mappings.md`；`docs/verification/2026-10-26-auto-real-idle-retry.md`

### AUTO-06 · 自动：AC 游戏目标映射

- 已证/限定：关闭状态AC游戏映射编辑通过；不启动游戏凑触发。
- 原台账剩余：AC游戏真实调度、目标应用、停止与恢复仍待；不运行游戏或造负载，编辑通过不代替场景触发。 隐藏固件状态按用户已批准的成熟项目固件接管标准处理，不再沿用旧逐字节恢复门；Fan/OEM独立问题及用户总验收仍待。
- 原台账下一动作：先完成原计划300秒真实闲置/低负载AC单点；各点立即恢复准确试前值。电池、游戏、高温及Follow效果按有效边界分别保留，不重复本轮编辑验收。
- 门槛标签：`live;protocol;window;physical;prohibited;final`
- 原证据索引：`docs/progress/pages/06-automation.md`；`docs/verification/2026-10-23-mode-windows-drift-containment.md`；`docs/verification/2026-10-23-auto-thermal-readonly-integration.md`；`docs/verification/2026-10-23-spl-auto-thermal-unit.md`；`docs/verification/2026-10-22-auto-worker-lifecycle-unit.md`；`docs/progress/EXECUTION-RULES.md`；`docs/verification/2026-10-19-stage5-automation-intent.md`；`docs/verification/2026-10-23-v35-recovery-contract-followup.md`；`docs/verification/2026-10-24-v35-local-package.md`；`docs/verification/2026-10-26-auto-disabled-mappings.md`

### AUTO-07 · 自动：AC 狂飙目标映射

- 已证/限定：关闭状态AC狂飙映射编辑通过；不制造高温或负载凑触发。
- 原台账剩余：AC狂飙真实调度、温控降档、EC交还和恢复仍待；不造负载或高温。 隐藏固件状态按用户已批准的成熟项目固件接管标准处理，不再沿用旧逐字节恢复门；Fan/OEM独立问题及用户总验收仍待。
- 原台账下一动作：先完成原计划300秒真实闲置/低负载AC单点；各点立即恢复准确试前值。电池、游戏、高温及Follow效果按有效边界分别保留，不重复本轮编辑验收。
- 门槛标签：`live;protocol;window;physical;prohibited;final`
- 原证据索引：`docs/progress/pages/06-automation.md`；`docs/verification/2026-10-23-mode-windows-drift-containment.md`；`docs/verification/2026-10-23-auto-thermal-readonly-integration.md`；`docs/verification/2026-10-23-spl-auto-thermal-unit.md`；`docs/verification/2026-10-22-auto-worker-lifecycle-unit.md`；`docs/progress/EXECUTION-RULES.md`；`docs/verification/2026-10-19-stage5-automation-intent.md`；`docs/verification/2026-10-23-v35-recovery-contract-followup.md`；`docs/verification/2026-10-24-v35-local-package.md`；`docs/verification/2026-10-26-auto-disabled-mappings.md`

### AUTO-08 · 自动：DC 办公目标映射

- 已证/限定：关闭状态DC办公映射编辑通过；真实供电识别/调度不由编辑替代。
- 原台账剩余：DC办公实际电池供电识别、调度、目标应用及恢复仍待；本轮仅编辑DC配置，没有改变供电。 隐藏固件状态按用户已批准的成熟项目固件接管标准处理，不再沿用旧逐字节恢复门；Fan/OEM独立问题及用户总验收仍待。
- 原台账下一动作：先完成原计划300秒真实闲置/低负载AC单点；各点立即恢复准确试前值。电池、游戏、高温及Follow效果按有效边界分别保留，不重复本轮编辑验收。
- 门槛标签：`live;protocol;window;physical;prohibited;final`
- 原证据索引：`docs/progress/pages/06-automation.md`；`docs/verification/2026-10-23-mode-windows-drift-containment.md`；`docs/verification/2026-10-23-auto-thermal-readonly-integration.md`；`docs/verification/2026-10-23-spl-auto-thermal-unit.md`；`docs/verification/2026-10-22-auto-worker-lifecycle-unit.md`；`docs/progress/EXECUTION-RULES.md`；`docs/verification/2026-10-19-stage5-automation-intent.md`；`docs/verification/2026-10-23-v35-recovery-contract-followup.md`；`docs/verification/2026-10-24-v35-local-package.md`；`docs/verification/2026-10-26-auto-disabled-mappings.md`

### AUTO-09 · 自动：DC 游戏目标映射

- 已证/限定：DC游戏映射编辑通过；历史退出失败/重试码未知保留，游戏触发禁测。
- 原台账剩余：DC游戏实际供电与调度、停止/恢复仍待；首次正常退出失败，重试准确恢复且后台退出码未知。游戏触发继续禁测。 隐藏固件状态按用户已批准的成熟项目固件接管标准处理，不再沿用旧逐字节恢复门；Fan/OEM独立问题及用户总验收仍待。
- 原台账下一动作：先完成原计划300秒真实闲置/低负载AC单点；各点立即恢复准确试前值。电池、游戏、高温及Follow效果按有效边界分别保留，不重复本轮编辑验收。
- 门槛标签：`live;protocol;window;physical;prohibited;final`
- 原证据索引：`docs/progress/pages/06-automation.md`；`docs/verification/2026-10-23-mode-windows-drift-containment.md`；`docs/verification/2026-10-23-auto-thermal-readonly-integration.md`；`docs/verification/2026-10-23-spl-auto-thermal-unit.md`；`docs/verification/2026-10-22-auto-worker-lifecycle-unit.md`；`docs/progress/EXECUTION-RULES.md`；`docs/verification/2026-10-19-stage5-automation-intent.md`；`docs/verification/2026-10-23-v35-recovery-contract-followup.md`；`docs/verification/2026-10-24-v35-local-package.md`；`docs/verification/2026-10-26-auto-disabled-mappings.md`

### AUTO-10 · 自动：候选条件

- 已证/限定：候选条件有隔离链及AC闲置单点；完整真实组合未证。
- 原台账剩余：本轮仅AC原生模式、四Follow关闭的单点；负载/温度/应用/电池及Follow组合、实物效果和最终用户验收仍待。
- 原台账下一动作：不重复已过闲置/关闭状态映射入口；先AUTO-11应用规则关闭状态编辑/保存/恢复，再评估自然上下文低风险实机单点。每点结束立即准确恢复，不造负载或改变供电。
- 门槛标签：`live;protocol;physical;prohibited;final`
- 原证据索引：`docs/progress/pages/06-automation.md`；`docs/verification/2026-10-23-mode-windows-drift-containment.md`；`docs/verification/2026-10-23-auto-thermal-readonly-integration.md`；`docs/verification/2026-10-23-spl-auto-thermal-unit.md`；`docs/verification/2026-10-22-auto-worker-lifecycle-unit.md`；`docs/progress/EXECUTION-RULES.md`；`docs/verification/2026-10-23-v35-recovery-contract-followup.md`；`docs/verification/2026-10-24-v35-local-package.md`；`docs/verification/2026-10-26-auto-real-idle-retry.md`

### AUTO-11 · 自动：应用规则

- 已证/限定：默认/非默认下拉、草稿/保存/重开/删除通过；自然run1/2/3均未算触发成功。
- 原台账剩余：自然应用上下文实际触发及目标应用启动/停止组合仍待；实物及用户总验收仍待。非默认选项保存已过；run1旧记录默认字段的监护误判及准确恢复留证。 自然run1监护拒绝，run2准入漂移停止，run3低负载门拒绝/AUTO未启；均未算通过。
- 原台账下一动作：游戏进程活动期间仅离线。结束后先类别Debug日志零控制写取证CPU样本缺失，再在真实低负载门满足时运行v5；未决/归属检查不放宽，每点立即准确恢复。
- 门槛标签：`live;protocol;window;prohibited;final`
- 原证据索引：`docs/progress/pages/06-automation.md`；`docs/verification/2026-10-23-mode-windows-drift-containment.md`；`docs/verification/2026-10-23-auto-thermal-readonly-integration.md`；`docs/verification/2026-10-23-spl-auto-thermal-unit.md`；`docs/verification/2026-10-22-auto-worker-lifecycle-unit.md`；`docs/progress/EXECUTION-RULES.md`；`docs/verification/2026-10-23-v35-recovery-contract-followup.md`；`docs/verification/2026-10-24-v35-local-package.md`；`docs/verification/2026-10-26-auto-application-rule-editor.md`；`docs/verification/2026-10-26-auto-application-options.md`；`docs/verification/2026-10-26-auto-application-options-save.md`；`docs/verification/2026-10-26-auto-application-context.md`；`docs/verification/2026-10-26-auto-game-defer.md`

### AUTO-12 · 自动：空闲计时

- 已证/限定：真实AC idle300+低负载触发已证；启动重编译不计事件，完整组合待。
- 原台账剩余：本轮仅AC原生模式、四Follow关闭的单点；负载/温度/应用/电池及Follow组合、实物效果和最终用户验收仍待。
- 原台账下一动作：不重复已过闲置/关闭状态映射入口；先AUTO-11应用规则关闭状态编辑/保存/恢复，再评估自然上下文低风险实机单点。每点结束立即准确恢复，不造负载或改变供电。
- 门槛标签：`live;protocol;window;physical;prohibited;final`
- 原证据索引：`docs/progress/pages/06-automation.md`；`docs/verification/2026-10-23-mode-windows-drift-containment.md`；`docs/verification/2026-10-23-auto-thermal-readonly-integration.md`；`docs/verification/2026-10-23-spl-auto-thermal-unit.md`；`docs/verification/2026-10-22-auto-worker-lifecycle-unit.md`；`docs/progress/EXECUTION-RULES.md`；`docs/verification/2026-10-23-v35-recovery-contract-followup.md`；`docs/verification/2026-10-24-v35-local-package.md`；`docs/verification/2026-10-26-auto-real-idle-retry.md`

### SET-01 · 设置：开机自启

- 已证/限定：实际自启开关/任务XML及原task/Run恢复已证；未执行登录/任务。
- 原台账剩余：Release安装、真实登录执行、既有任务/Run迁移及最终安装版未验；候选任务未执行。
- 原台账下一动作：保留主动开关往返已通过；总验收准入最终安装后核真实登录、既有任务/Run迁移与恢复，不重做UI开关。
- 门槛标签：`live;final`
- 原证据索引：`docs/progress/pages/07-settings.md`；`docs/progress/parallel/luna-max/feature-evidence.csv`；`docs/verification/2026-10-23-startup-registration-roundtrip.md`；`docs/verification/2026-10-12-capability-closure/installation-startup-readonly.md`

### SET-02 · 设置：记住窗口大小

- 已证/限定：同DPI1477×923保存/重开已证；跨DPI不切显示配置验。
- 原台账剩余：手动拖拽缩放及跨DPI未实机证明；不得为此切换显示配置；最终版待。
- 原台账下一动作：不重做已过的同DPI保存/重开及10方法；跨DPI不改显示配置，手动拖拽不单独重排；仅随总验收核最终版范围。
- 门槛标签：`window;final`
- 原证据索引：`docs/progress/pages/07-settings.md`；`docs/progress/parallel/luna-max/feature-evidence.csv`；`docs/verification/2026-10-12-capability-closure/settings-preferences-ui.md`

### SET-03 · 设置：Logo 样式

- 已证/限定：Explore/classic主页/托盘及精确恢复已证；不同模式/最终版剩余按台账。
- 原台账剩余：Office、各DPI及最终安装版未验；本轮主页转场截图不新增稳定Hero结论，既有主页证据保持。
- 原台账下一动作：复用Gaming及Turbo实际托盘外观证据；仅自然处于Office且有准入时补其缺口，不为验收切模式/DPI；最终候选/用户总验收保留。
- 门槛标签：`window;final`
- 原证据索引：`docs/progress/pages/07-settings.md`；`docs/progress/parallel/luna-max/feature-evidence.csv`；`docs/verification/2026-10-12-capability-closure/settings-preferences-ui.md`；`docs/verification/2026-10-21-tray-visible-identity-unit.md`；`docs/verification/2026-10-24-turbo-logo-style.md`

### SET-04 · 设置：快捷菜单编辑

- 已证/限定：编辑器入口/保存/取消/顺序持久化已证；真实拖拽及准确反向恢复待。
- 原台账剩余：真实拖拽排序/立即反向恢复及最终安装版仍待；本轮未建立稳定前台/输入隔离，不重复注入试错。
- 原台账下一动作：留最终用户真实拖拽验收；仅出现新的可靠目标隔离事实时重新准入，不改产品逻辑迎合观察器。
- 门槛标签：`window;final`
- 原证据索引：`docs/progress/pages/07-settings.md`；`docs/progress/parallel/luna-max/feature-evidence.csv`；`docs/verification/2026-10-20-set04-save-feedback.md`；`docs/verification/2026-10-12-capability-closure/quick-menu-ui.md`；`docs/verification/2026-10-23-settings-pointer-runtime-admission.md`

### SET-05 · 设置：导出诊断包

- 已证/限定：导出保存/取消、ZIP及后台退出后可读已证；最终候选总验收待。
- 原台账剩余：仅最终安装版/总验收待。
- 原台账下一动作：不重测离线GUI、109 IPC或服务留存；总验收后只核最终安装版范围。
- 门槛标签：`final`
- 原证据索引：`docs/progress/pages/07-settings.md`；`docs/progress/parallel/luna-max/feature-evidence.csv`；`docs/verification/2026-10-21-service-diagnostic-retention.md`；`docs/verification/2026-10-16-offline-diagnostics-core.md`

### SET-06 · 设置：退出后保留配置修改

- 已证/限定：默认关；8+1隔离方法、真实设置页开/关保存与退出通过；连后台保留/重开待。
- 原台账剩余：同一配套候选的连后台实机保留退出、重开及用户最终验收待；旧后台会话失效无保留决定时拒绝，不静默恢复。
- 原台账下一动作：集中实机验收保留退出/重开；每点准确立即恢复原使用值。原AUTO-11队列继续。
- 门槛标签：`isolated;window;live;final`
- 原证据索引：`docs/verification/2026-10-26-keep-changes-on-exit.md`；`docs/progress/pages/07-settings.md`
