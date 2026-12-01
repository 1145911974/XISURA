# SET-01 主动自启任务往返

阶段4/7，完整目标 active。本轮实际启动最新候选设置页并正常托盘退出；未安装发布、未执行登录任务、未重启、未启动硬件后台或调节性能参数。

## 已证明范围

- 正常 Windows RunAs 下使用既有 GUI 8产物，生产源码／产物未变。与前轮相同19份冻结及818项清单保持；本轮增加1份测试源码＋3脚本，执行清单822项全部核SHA。
- 每轮先鲜读当前用户 `XISURA Startup <SID>` 任务、`HKCU/Software/Microsoft/Windows/CurrentVersion/Run/JiaolongControlCenter` 和对应 `StartupApproved/Run` 项，均不存在；17准确原件匹配 FanLiveAdmission/boundary.json 的 After。
- 实际设置页 `SettingsStartupToggle` 原 Off，候选启动未自动登记。UI开→任务创建且 UI On；独立 Task Scheduler COM 核 XML：程序路径为本轮候选、当前用户 SID、InteractiveToken、HighestAvailable；任务 Enabled／Ready，LastRunTime=1999-11-30，未执行。
- UI立即关→任务删除、UI Off；task／Run／Approved恢复原null。root实际查看恢复后的本程序截图，再通过正式 TrayExit 正常退出；独立后验任务不存在、17原件无差、候选及IPC0。
- 无新构建或测试方法；保留既有源码、GUI与只读host冻结，不重跑已过范围。

## 失败与恢复

首轮校验严格比较触发器 UserId 与 SID，返回 `Startup logon SID mismatch`；该轮 finally 只删除身份／候选路径匹配的本次任务并正式退出，恢复已确认。首轮未保存失败前完整 XML；不能补写或冒用重试 XML。

重试将 Windows 返回的触发器账户名经 `NTAccount.Translate(SecurityIdentifier)` 独立对齐SID，保存完整 XML后核验；可见 Windows 规范化为账户名，主体仍为SID。重试成功，未修改产品代码或放宽身份相等条件。两轮失败／成功和各自脚本均留证，不能把首轮记为通过。

## 未证明范围与接续

只闭合管理员候选的**主动开启／关闭与准确恢复**；不证明 Release安装包、真实登录执行、已有任务／旧Run迁移或最终安装版通过。自动启动修复在候选仍跳过。

只读准入已确认：HOME-04的WLAN为当前默认IPv4路由、有线断开；HOME-05枚举存在蓝牙HID／音频设备，PresentOnly不足以证明空闲。两项均不切换，保留待验。下一归并70稳定ID最新页面增量与旧CSV剩余项，形成集中验收清单，不重复已过入口。SPL三路／OEM保存字节／CMEN、Fan实机、AUTO真实调度及最终用户总验收继续保留。

缓存：`C:/Users/Administrator/AppData/Local/Temp/XisuraStartupRoundtrip-20261023`。仅保留两轮脚本／状态／必要本程序截图／正式退出与校验附件，供失败追溯和验收；无新发布包或下载，不重试已被拒清理。
