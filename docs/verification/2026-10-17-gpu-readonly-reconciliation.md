# GPU恢复状态只读核对（08:30）

源码接入，未部署/实机验收；本功能不写GPU。

- GPU写前持久化成功时，provider同时绑定最近一步的operation/service session/epoch/SID、设备身份及adapter；原父journal仍保留第一份基线。恢复未完成时，只接受原scope且原journal admission仍有效。
- ReconcileGpuRecoveryAsync读取原adapter、127点偏移及完整P0，与内存最近步骤快照逐项比较；强制完整状态刷新、再次核对P0/曲线/adapter、完成native context释放和生命周期检查后，才清本地错误旗标/快照。任何不符、缺快照、未知身份、暂停或读失败保留；不回写首份父快照、不清原journal、不跨服务重启自动解锁。
- End在原恢复admission内绑定原GPU父操作，执行前/完成前只读核对；ExitPlan持久GpuRecoveryReady，未就绪时即使页面数值均到目标也不Completed、不清原记录。完成归档同样校验。Adaptive明确转发；Readonly provider拒绝转发该状态变更入口。

验证：新3方法中2先红，最终10/10（新3+旧7/含两项转发/只读门禁扩充），服务编译/diffcheck通过。真实provider+fake NVAPI覆盖scope/owner/session/epoch、adapter前后变化、P0/曲线/header外改、暂停零读取、exact最近快照核对零写；先恢复显存后核心失败时，保持当前已恢复的显存0，不按父基线写回1000。原journal保留。End模拟覆盖已达数值但provider未就绪、同父scope重试/零写。其余退出检查点、原NVAPI日志/刷新失败回归通过。所有MI/GPU数据均注入接口，无实机参数读写。

证据C:\Users\Administrator\AppData\Local\Temp\CpuProtocolAudit\gpu-reconcile-{red,green,final}.log及gpu-reconcile-boundaries.json。08:30文件/进程核对10原配置未改、候选/host0、109停禁用、旧GPU journal时间及fields/unresolved不变。测试自建目录/空会话根清除；必要C:构建/日志保留供后续集成。

仍待：真实部分写后硬件不等于最近步骤原值的受控恢复；服务重启丢内存快照；普通手动GPU未决操作先于End时的原operation恢复（不能改绑新End）；模式中断、其他并发、客户端重连、完整实机退出及全功能总账。不安装、不发布。
