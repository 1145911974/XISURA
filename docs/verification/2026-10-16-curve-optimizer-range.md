# CO 当前值与负向输入范围修复

- 本机MRID6-23/V39/7745HX，2026-10-16 20:09。原host新鲜状态CO unavailable；独立进程加载同一host实际DLL，写权限委托始终false、只读权限true，初始化成功。既有ReadPerCore抛curveOptimizerReadbackInvalid。
- 随后只调用同一传输已有D5读路径，8核原始值均0xFFFFFFCE，有符号偏移均**-50步**。未发送CO/其他性能写命令；不是历史-30、草稿、默认值或毫伏数，不证明长期稳定性。当前PBO Scalar另为1×。
- 根因：传输读值、完整快照判定均硬编码±30，拒绝实际-50；原负向编辑/协议/保存/恢复边界也为-30，不能仅改滑块。
- 最小方案：现有负向软件边界统一扩至-50；正常写入仍只接受-50..0，保留DragonRange初始化/兼容性、完整拓扑、读回和恢复门禁。原跨平台合同/读回可表达的+30上界保留，不开放正向写入；新范围不是所有CPU的硬件保证或稳定性保证。旧未使用原型页面不改。
- 21处源文件只替换CO下界文字/数值，编码公式及硬件命令ID不变；源码改前副本和逐文件精确替换核对保留供回退。涉及全核/逐核UI及clamp、草稿/预设/命令合同、实时/预设/自动化门禁、基线捕获和恢复。默认Keep/跟随关闭策略不变。
- 先红：两项服务用例分别在旧readback范围/Controller范围失败；客户端读回转草稿得到null失败。修复后三项服务/两项客户端用例通过，覆盖-50完整快照/草稿/预设/命令、-51及正向写入拒绝、只读零写、部分失败恢复-50及原自动计划门禁。所有写入测试均假传输，未实机写CO。20:20修复后实际DLL独立只读ReadPerCore亦成功返回8核-50（curve-fixed-read-only.json）；helper首轮JSON字典整数键序列化失败已改为Core/Value数组，不是产品读回失败。
- 证据 `C:/Users/Administrator/AppData/Local/Temp/XisuraCandidateCpuFrequency-20261016/`：curve-read-only.json、curve-raw-read-only.json、Read-CurveOptimizer*.ps1、co-range-source-review.json与co-range-source-before。后者保留作脏工作树精确回退，不可用git整文件恢复覆盖继承改动。
- 参考核对：[AMD Curve Optimizer说明](https://docs.amd.com/r/en-US/68886-ryzen-master-user-guide/Curve-Optimizer)、[7745HX规格](https://www.amd.com/en/products/processors/laptop/ryzen/7000-series/amd-ryzen-7-7745hx.html)。这些页面未给出本机CO数值边界；本次-50依据是本机既有只读命令响应，不能引用AMD网页冒充范围认证。
- 用户已授权同类小幅可恢复参数调节由AI操作；本轮仍未改变CO/PBO，未开展负载/轨迹/睡眠/显示切换测试，109停止/禁用。全功能目标未完成，不安装发布。其他参数范围继续按实际协议及本机能力核对，不凭界面旧常量判定硬件极限。

## 新候选现场闭合（20:28）

- Release客户端/临时host均构建0警告0错误。新根目录 `C:/Users/Administrator/AppData/Local/Temp/XisuraCurveRangeCandidate-20261016/`；客户端33048（bin/Jiaolong.ControlCenter/release_win-x64），host44232（bin/ManualHost/release_win-x64）。旧17380/30076已受控退出；新host无自适应性能worker、无持久日志重放，仍隔离空配置。
- 新host正常状态接口CO hardwareReadback、全核-50、逐核8核-50；字段available/readable/writable，软件范围-50..0。20:28新鲜读回其他CPU字段与调频前基线完全相同，游戏、灯光常亮/#CCFF00/亮度3/Logo开/速度1保持；两原配置及旧指令日志哈希不变。
- 实窗UIA：性能页当前电脑，CO ValueBox启用/可见/-50，全核负偏移；频率ValueBox启用/可见/4.7。仅导航，未改输入；新host硬件指令日志0条，IPC仅getDeviceState/subscribeTelemetry，所有跟随/调度偏好仍false。安装版109仍Stopped/Disabled。证据range-candidate-start.json、range-uia-performance.json、range-final-readback.json、range-final-verification.json。
- UIA helper首次无窗口未产出结果（候选留托盘），后通过同exe单实例激活窗口再导航成功；非提权试运行仅触发身份检查拒绝，无交互。新候选已打开性能页供查看。不得把实际-50读回及假传输恢复测试当作本轮实机CO往返或长期稳定性通过。
- 清理自动审批返回blocked by policy，整条未执行，无细化理由；不重试或绕过。暂留新根obj、7个非运行项目bin副本及本轮Service/ControlCenter测试Debug输出；精确生成路径清单generated-cleanup-targets.json。两运行候选目录、证据及21文件改前副本另为继续验收/精确回退必要保留。历史被拒的诊断helper清理也未重试。
