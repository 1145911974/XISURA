# GPU 外部模式跟随：生产触发链与只读实窗

2026-10-21，root＋三路6.1 Sol。唯一阶段4 active；未安装发布，未改本机性能数值。此前ModeFollow服务分流证据E-1961..2056保留，本单元补齐客户端真实轮询触发入口，不重复旧协议研究。

## 缺口与修改

键盘／外部模式变化此前只更新界面，没有发出GPU跟随请求。旧测试手动调用Apply或注入ManualMode不能证明生产触发。

- `GpuModeFollowObserver`首个有效模式仅建立基线；两个时间递增、不同且不超过1秒的新鲜证据确认新模式后只触发一次。未知模式、断连、重连、关闭跟随、自动化开启和手动请求期间不重放。客户端不重复解码厂商raw，raw=0不自动视为无效。
- `ControlCenterClient`在实际新握手安装连接时增加代次；`HomeControlSession.ModeReadbackObserved`每次成功刷新均发出观察，不依赖按值去重的UI事件。
- `PresetCatalogController`按当前模式记忆槽提交`ModeFollow`且仅GPU页；提交前复核当前快照、连接代次、恢复状态、偏好与退出门。新任务取消旧目标并排空完整任务链。手动目标仅在成功应用后保留，失败／取消清除并用版本防旧请求误清新目标。
- 窗口关闭到托盘继续观察；两个正式退出路径先关入口，再停止／排空跟随任务，随后Flush和End，最后解绑事件。

设计：[外部模式跟随](../superpowers/specs/2026-10-21-gpu-external-mode-follow.md)。三路独立结果：[触发审计](2026-10-21-gpu-follow-producer-audit.md)、[退出准入](2026-10-21-gpu-follow-restore-admission.md)、[独立读回复用边界](2026-10-21-gpu-independent-reuse-map.md)。静态复核不替代硬件效果。

## 验证

缓存：`C:\Users\Administrator\AppData\Local\Temp\XisuraGpuFollowLive-20261021`。名称含Live，但本单元没有新控制会话或性能写入。

| 证据 | 结果与边界 |
|---|---|
| tests/ui-red | 4项执行失败，定位缺失策略 |
| tests/ui-automation-red | 编译失败，不能算已执行RED；保留失败日志 |
| tests/ui-poll-red | 修测试骨架后2项执行失败，定位生产轮询事件缺失 |
| tests/ui-green | 首轮8/8，非最终证据 |
| tests/ui-regression | 扩展原方法后执行失败，证明失败手动目标会吞掉下一次真实变化 |
| tests/ui-final | 修复手动目标、任务排空与退出竞态后8/8 |
| tests/ui-confirmation | 最终10/10，0skip，Exit0；18:06:23–18:07:18，708输入执行期间零变化 |

10个不同方法包括4组纯观察策略、2个真实Session轮询→观察→发布→ModeFollow集成、旧跟随开关、受管End及2个重连回归。使用临时store与fake硬件，不落本机配置。最终验证后生产／测试输入未变，无理由重复构建。

## 实际候选窗口

复用已验证且依赖逐一同SHA的strict readonly host，不重建未变Service／Contracts／Hardware。原已结算journal沿用，未用空journal、accept-page或pending-session模拟。

- 后台PID26376；普通无参GUI PID36472。初始隐藏后核验原PID／路径／出生时间，再普通单实例激活原进程。
- root导航GPU页，检查UIA及自有HWND的PrintWindow截图`gpu-window.png`。未点击模式、跟随、预设、MUX或数值控件。
- 原托盘菜单正式退出成功，stop标记正常结束后台。193请求全部allowed `getDeviceState`，其他／拒绝0；结束时候选0。
- 708最终输入不变；相对前单元8个源／测试输入变化、2个产物变化。17原件及E-1802..2056共255已登记附件SHA不变。
- 空host stderr已确认是本次生成且为0字节后删除。失败测试、源码快照、最终输入／产物、截图和原始日志为验收与回退保留。

## 硬件边界与下一步

17:42只读准入快照：Balanced、GPU core/memory=0、127点VF均0，OEM独立getter同为0；CO八核−50，灯光常亮#FF3F00／亮度3／速度1／Logo开，未决0。设备绑定−30退出默认文件当时不存在。这不是后续数值测试的新鲜原值。

实际键盘跟随、GPU单页调节及其退出恢复未在本单元执行，不能升级GPU-09、AUTO或整个生命周期为硬件通过。数值点须重新读取完整准确前值／VoltageDelta／所有VF／真实自动化配置，先证明立即精确恢复。不能整份复用旧getter脚本或硬编码全零恢复。

本单元软件与只读实窗收口后，按70ID剩余清单推进有新验收方法的设置项；未知协议、实物效果和禁测项保留最终用户验收。完整阶段4及70ID未通过，目标保持active。

登记观察器修正：首次更新source-state时相对路径误按外层cwd解析，导致新加708条错误路径／Size为空；已剔除错误增量并用明确worktree绝对路径重建，生产／测试／原证据未变。该次非终止错误不计验证成功。

并行去重结果：70ID地图已按原证据闭合SET-05连接态诊断留存／清理，仅最终安装版路径待；GPU-09只升级软件触发链证据。SET-02／04真实指针与SET-03托盘外观仍无新的可靠观察方法，见[设置指针准入](2026-10-21-settings-pointer-admission.md)，不重复旧注入／截图，也不改集合冒充拖拽。
