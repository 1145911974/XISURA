# V35 TDC 独立标量：实现、隔离验证与实际只读界面

阶段4/7；CPU-14软件合同和当前候选界面已验证。**未进行本轮TDC实机数值写入，未证明实机调节/恢复完成。**

## 实现范围

固定zenthusiast `42d3419dfa645db27e3136e288fabc5e71269235`，`chips/raphael.h:99–110,152–153`：Raphael MP1命令3C为TDC，单位mA；邮箱03B10530/03B1057C/03B109C4。仅已验证V35/7745HX/fresh PM540105独立授权，slot8以A读取，恢复要求整数mA误差不超过2个float ULP；不将旧RSMU57映射用于该平台的新写入或恢复。

14份生产源码最小修改：新键`tdcCurrentMilliamps`及owner `performance.tdcCurrentMilliamps`，移出ResidualSmu；transport在写入和恢复均传PM版本，固定MP1 3C、无fallback；单字段编译/能力/验证/读回/首基线WAL/未决续接/正式退出复用现有direct scalar合同。1000..200000mA、步长1为既有软件边界，非硬件安全评级。提高限值需实际CPU温度<80°C；批次基于前序目标判断。

当前电脑live编辑TDC不会自动修改或捎带VRM。预设仍保存完整草稿：旧预设含VRM时，整份预设应用继续受aggregate权限校验，无权限则拒绝；不能宣称所有预设均只发TDC。VRM、EDC、其他未证SMU和OEM字段不因TDC授权开放。PM540108原行为保留。

旧aggregate日志不迁移、不拆归属、不覆盖；静态复核LiveState比较和旧Exit目标/expected不符时保留Conflict。**本轮没有专门旧aggregate夹具，不把静态审核写成动态测试通过。**

## 隔离结果与失败保留

| 层 | 最终方法数 | 证明范围 |
|---|---:|---|
| Hardware | 2/2 | 整数mA/精度拒绝、3C写入/恢复、写后异常立即回滚、PPT原路由保持 |
| Service | 5/5 | 独立权限/新鲜度/profile/热门槛、单字段Set/Official/读回、首基线、重复目标、正式退出、重启未决、外部变更拒绝、恢复失败父记录保留/续跑 |
| UI | 3/3 | 单独TDC命令、未改值不写、缺失/陈旧/不可写权限拒绝、未知VRM/EDC残余保护 |

真实RED：Hardware1失败、Service5失败、UI1失败；修复后第一GREEN为2/2、5/5、2/3。UI剩余失败来自夹具缺少VRM/EDC原值，Prepare正确返回null；补准确夹具基线并断言非null，重跑受影响UI3/3，生产无需适配错误夹具。保留初始RED、失败GREEN源码/程序集/TRX及最终结果。

**测试数量偏差：** 初始RED过滤器误选UI4方法，实际共11个不同方法，超出10上限；保留事实。GREEN收窄为10，后续只重跑同3个UI方法，未新增方法；不宣称本单元全程满足数量上限。

全程使用`Local\Xisura-release108-build`，810最终源码/构建输入SHA保持。GUI由受影响UI测试项目新建；之后新建ReadOnlyHost，0警告/0错误，使用本轮新Service及GUI，不复用源码过期的旧候选。972当前运行依赖与818执行输入均在两轮实际窗口前后逐项核SHA。

Sol只读恢复调用边界复核未发现must-fix；Luna只读UI复核确认live独立及旧预设边界。Luna后续整理任务因额度失败，由root继续；构建、GUI、硬件只读和最终确认均root执行。

## 实际窗口与完整后验

普通Windows RunAs启动新后台/候选；fresh原会话Completed、无owner/pending/unresolved，自动化/所有跟随关闭，exitDefaults=null，GPU127点零偏移后准入。未启动109旧服务。

首轮脚本未展开高级区域，UIA无TDC编辑框，正确停止；不是产品权限失败。正式退出并独立确认全部控制/Windows/OEM相等、14配置不变，原始result保留。仅修改观察脚本为先展开高级CPU，无生产变化或重建。

第二轮实际展开并滚动：TDC显示108A、编辑框Enabled=true；VRM未知空框、EDC显示160A，两者Enabled=false。root已查看`gui-retry/tdc-current.png`，只观察，无数值输入。独立逐核CO仍八核−50，执行日志无CPU字段、原生模式owner或未决。

正式TrayExit，同一session `80f95e77-5c82-436a-a903-ade421ccfcb2` Completed；独立完整controls、Windows六索引、OEM与fresh试前一致，仅排除GPU观测时间和modeEvidence采集时间。14配置SHA不变，3真实恢复journal按会话前进，不回填历史字节。候选/IPC0，109服务Stopped/Disabled。

最新准确17原件边界：`C:/Users/Administrator/AppData/Local/Temp/XisuraTdcDirect-20261023/gui-retry/final-boundary.json`。此前CO单元边界仅为历史。

## 下一动作与附件

CPU-14接续：以本轮新GUI/host准备TDC单字段数值点；须fresh准确基线、独立当前读回及可恢复性准入→最小降值→立即恢复原值→独立完整后验；正式非原值退出另列一小点。不能由fake、界面可编辑或Applied推定实机通过。EDC仍待原始slot61/整数setter一致性依据；历史160001不能简单当160000的float存储误差。

PBO/PPT/MP1和CO编辑方式已过有效点不重复。SPL保存字节/CMEN完整逆操作、Fan1060写80读0及相关AUTO实机待，AUTO关闭；SET04用户实拖、逐核数值、最终候选和用户总验收保留。不运行游戏/跑分/性能轨迹/睡眠/显示切换/重启/驱动安装，不安装发布。

缓存：`C:/Users/Administrator/AppData/Local/Temp/XisuraTdcDirect-20261023`。保留源字节、RED/失败GREEN/最终程序集、TRX、两轮后验及截图；新GUI/host依赖供后续验收复用。已检查11个生成目录、拟清理442704687字节，但自动审批以`blocked by policy`拒绝，未执行删除、不得换通道重试；`cleanup-plan.json`/`cleanup-rejected.json`记录原因。旧已拒绝目录同样不重试。
