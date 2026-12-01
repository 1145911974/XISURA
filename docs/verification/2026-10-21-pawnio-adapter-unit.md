# FAN-P02适配与CPU调用集成

2026-10-21；唯一阶段4、完整目标未完成。root＋三路6.1 Sol并行：端口层、Blding事务接入、CPU调用复核；root统一构建/测试、代码复核、实际只读调用和证据。Karpathy；没有性能值或EC数据值写入、负载、显示/MUX切换、睡眠、重启、驱动安装、产品安装/发布、提交/推送。

## 交付与验收界线

| 项目 | 已完成 | 尚未完成 |
|---|---|---|
| CPU调用 | 真实transport→controller单字段与批量OEM请求原先零写却RecoveryRequired，并触发Windows恢复；现Capture首部预检，在清旧快照和任何硬件调用前Rejected。原Windows快照/准确恢复与取消仍有效。 | OEM保持模式的可写实现、可靠固件镜像/getter及SPL复合恢复。 |
| Pawn端口层 | 固定现有签名模块、驱动Running/路径/SHA/Authenticode，只开放slot1/4E/4F三类函数；严格输出长度，私有句柄与ISA租约，失败/abandoned释放。未改CO/MSR原生API。 | 不等于风扇寄存器语义、调速效果或退出恢复通过。 |
| Blding接入 | 真正未初始化生产构造；ISA→EC内Open、chip、mapping、WAL；复用原所有权/恢复，无测试ready旁路。只读依赖诊断接入原Service。 | 默认生产控制factory未切换；未开放fanControl或绕过缺证门禁。 |
| 本机只读 | 新后端诊断退出0，Pawn依赖trusted/protocolUnverified；实际新端口/Blding Open通过芯片路径，映射关闭时拒绝，值写尝试0、HasWritten=false、正常Dispose。 | 本机仍无法建立可信风扇目标基线；拒绝不算控制、转速或交还通过。 |

详细：[CPU调用](2026-10-21-cpu-fan-callsite-integration.md)、[端口](2026-10-21-pawnio-lpc-ports.md)、[事务接入](2026-10-21-blding-port-integration.md)。没有减少原70ID范围。

## 构建／测试／实际运行

缓存：`C:/Users/Administrator/AppData/Local/Temp/XisuraPawnIoAdapter-20261021`。

- CPU RED：旧两方法1通过/1失败，真实复现单字段RecoveryRequired/RollbackFailed；GREEN三方法3/3、零跳过，覆盖单字段/native batch零调用拒绝、Windows暂停/续跑、被拒OEM不清原快照及准确AC/DC恢复。
- Fan RED：新六方法在可编译空壳上6失败；首次实现7方法4通过/3失败，问题为fake使用Task.Run同步等待可在原线程内联，Mutex递归取得导致假阴性。改显式不同Thread并传回异常后，同七方法7/7、零跳过；生产锁未为观察器失败改变。原失败TRX/源码事实留存。
- 本单元10个不同关键方法；最终CPU3＋Fan7。没有运行全套矩阵。Fractional两个fixture更新并编译、保留独立PM解码/读回，但未另运行，不扩记通过。
- 所有构建持`Local\Xisura-release108-build`。705最终输入运行中/结束后零变化；9个产物SHA独立登记，相对上一单元4项改变。当前构建已运行不等于完整GUI会话已重验。
- 当前Service DLL=`670B9E6A2F7B6EF9DF12B4941E27C854DFB7B9FF4E7369F7E3A1277799DC7173`，其Hardware DLL=`D32CD0F8966AE14A0E4850931CFE38C33C7BD4B995D079C11B4BE4EAFFE8EFC4`。`--print-home-state`实际退出0；无SCM服务启动、控制会话或自动化worker。Fan能力仍Unavailable，诊断新增Pawn可信但协议未证。
- 首端口观察器在反射JIT前因ServiceController runtime程序集选择错误失败，未取得实际端口结果；已保留`native-port-readonly.json`及原helper。修用独立AssemblyDependencyResolver后，只续验端口，不重复已成功后端读取。`native-port-readonly-resume.json`记录`bldingFanBaselineMappingUnavailable`、ValueWriteAttempts=0、HasWritten=false、Disposed=true。不是加载失败后重启产品或调硬件试探。
- 原14配置＋3权威共17项SHA不变，未创建或替换原恢复会话。最终705输入零变化、后台/客户端0；`unit-verification.json`、`final-build-inputs.csv`、`current-products.csv`保留依据。

## 清理与接续

重复的生成备份和空stderr按确切路径/哈希精确清理；当前构建、原生产快照、失败观察器/TRX和读回证据用于下一集成/回退保留。没有删除未知目录或重试旧被拒清理。

下一先用本轮最新依赖完成只读客户端的CPU/风扇相关入口、退出与原权威连续性集成；仅复验受影响入口，不重复旧七页矩阵或已过数值点。随后在本阶段继续核对V39可信风扇自动态/映射与B20/释放语义、CPU原配置读取、GPU私有条目身份与恢复；缺证保持待办。不能为读基线先写1060、安装旧Blding驱动、把新空日志当原恢复证据或开放未知控件。完整阶段4、全部功能效果/准确恢复及最终用户总验收仍未通过，不安装发布。
