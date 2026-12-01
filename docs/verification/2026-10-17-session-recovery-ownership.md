# 退出恢复所需的连带字段与模式归属

- 接入End时发现原日志缺少核心偏移引起的整表变化、灯光HEX目标及模式会话归属。已用失败测试确认；本轮修补这些必要数据，**End执行器仍未实现**。
- TrackedCommandFields将核心偏移的127点V/F连带变化纳入同一会话/父操作。手动、编译预设均使用本条命令的中间目标；依赖字段不扩大控件或改变原写门禁。核心→曲线编辑→核心连续操作保留完整原表与最新表，便于退出时检查外部变更。
- 灯光RGB目标记录为HEX并按读回确认；恢复原值后释放已确认的灯光字段归属。NativeModeOwnerClientSessionId只在已提交模式操作后持久化，模式单独有归属但会话文件丢失时也拒绝重采。
- 新3项先红；首次MSTEST0017断言顺序、实现后同名switch变量CS0136均已修正，不把编译错误算行为红。组合10方法9通过/1发现灯光回原值仍残留归属；修正后该项单测通过。最终10个不同方法均有通过记录；涵盖新3、GPU预设/外部变更/归属释放3、精确boost1、会话字段1、GPU范围2。Contracts/Service编译成功、diff --check通过。未跑全套，未操作实机参数。
- 证据：`C:/Users/Administrator/AppData/Local/Temp/XisuraCpuProtocolAudit-20261016/recovery-ownership-{red,final,lighting-final}.log`、`recovery-ownership-stage-final{,-summary}.json`、`recovery-ownership-stage-boundaries.json`。仍3704/8180、109停止禁用，CO−50/PBO1/AC/DC4700，10原配置一致，硬件6/禁用元数据2、原journal未决0/字段0、真实exit-defaults不存在。测试GUID目录已释放、父目录空；构建保留C:联调，历史被拒清理不重试。
- 恢复通路已定位：WindowsHomeHardwareProvider.CpuRestore只接受内部捕获的精确AC/DC boost和逐核CO（CO需hardwareReadback标记与完整拓扑）；其余CPU字段复用现有计划/能力门禁。GPU以可信父Admission绑定原ControlExecutionJournal，多个子步骤保留首次基线，只有整个父操作核对完成才消除未决；内存快照清除不等于持久日志闭合。风扇生命周期已有串行释放/读回入口，连接租约不能当通用会话身份。
- 接续直接实现End：冻结→可信内部Admission→服务保存原目标/最近值及每项写前标记→逐项比较/恢复/读回→失败保留→全部核对后清同会话归属并完成归档，再接真实退出和进程保护。需处理模式先后与Windows方案归属（频率/驻留/boost属于具体方案，不能把启动方案值写入其他方案）；CPU退出目标用启动快照，同一会话其他方案先撤销其已管理值。CO本机覆盖/GPU官方复位保持例外；QS尚需识别程序管理的变化。强制开关/客户端仍未接，GPU键盘跟随和其他总账继续，不安装发布。
