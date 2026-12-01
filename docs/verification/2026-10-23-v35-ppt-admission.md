# V35 独立PPT准入与45–120W范围

结论：阶段4的软件准入与严格只读实窗完成，PPT实机写入／立即恢复尚未执行。整体阶段4／70ID／用户总验收未过，不安装发布。

- 复用MP1 `0x3E`，仅MRID6-23／V35／7745HX／PM540105开放独立PPT。保留1秒fresh、sensor access、生命周期、AC、风险确认、原父权限与epoch；单／批每次重新读取，不使用显示缓存授权。
- 普通PPT输入45–120W，步长0.001W；120取自本机V35原生档实读（[原证据](2026-10-22-v35-mp1-admission.md)），不是额定或稳定上限。恢复仍接受可靠捕获的1–250W整数mW，不把恢复域当输入依据，不截断120.125等原值。540108普通域与BuildSingle未改。
- 升功耗须CPU温度低于80°C；批内保留PPT／MP1各自前缀，例如65→60→64仍属升功耗。PPT／MP1单字段能力可保留原Available父摘要，原ReadOnly／Unavailable不升级；aggregate、OEM、其他高级限制不开放。
- 预设／客户端计划／V2刻度和帮助同步。SPL selector会涉及三路有效限制、F6/F7/F8保存值及F0/CMEN，另按[既有AML证据](2026-10-22-v35-resume-unit.md)处理，不经PPT入口夹带修改。

验证：

- RED保留：Service 3失败／1通过（独立PPT权限、父摘要反馈、缺少新headroom helper）；Hardware 1失败／1通过（120W被旧域拒）；UI 1失败／1通过（旧45–75提示）。均非编译失败。
- 最终Service6＋Hardware2＋UI2＝**10个不同方法**通过，覆盖单／批fresh拒写、暂停／恢复／销毁、精度、profile、父摘要、超75目标、540108拒绝、Official／首基线和部分失败续跑。相同方法重复RED／GREEN不新增计数。精确名单在root-final-verification.json。
- 最新host重建，783输入稳定；13集成产物校验。候选实际打开CPU高级页，PPT当前120W、刻度45／120，已由root看图；严格只读host下控件禁用，不冒称可写GUI通过。
- 正式托盘退出成功；439请求全部getDeviceState，无控制会话／性能写入。独立前后11组控制（含Windows方案）一致，17原件／14用户配置SHA未变；GUI／host／IPC均0。本次模式Balanced、PPT120，不沿用历史Balanced65作强制恢复目标。
- 既有22冻结项与本轮10份源码冻结核验。两代理分别只读核范围与安全，关键调用由root复核；无新驱动／安装／发布。

证据根：`C:/Users/Administrator/AppData/Local/Temp/XisuraV35PptAdmission-20261022`。保留RED、3轮最终测试、7生产／3测试试前备份、源码冻结、13产物清单、必要host回退产物、实窗截图及独立读回，供验收与回退。空日志按精确路径清理；有效候选与回退文件因下一实机单点继续需要而保留。

直接下一：鲜读当前精确PPT及其他状态，先核同会话Official准确恢复，再只改PPT一个小步、检测结束立即恢复／独立确认；原权威仍是retry4-completion/boundary.json，不能清空或回退日志。之后SPL→Fan→自动化。CPU-12部分通过；CPU-16复用已通过的MP1单点，不重复。
