# GPU退出依赖与中间状态（08:23）

源码修复，未部署/实机验收。

- 原End核心复位失败后仍执行V/F清零，破坏下一次核心重试所需的曲线比较值；现在核心未Verified或实际核心未达目标时，曲线持久化Deferred，显存等独立恢复继续。
- 硬件已完成核心复位但响应失败时，下次可依据事先持久化IntermediateVf核对并推进曲线期望值，不再仅接受Applying。中间表不符则Conflict并保留，不能覆盖外部曲线。
- 核对原GPU journal代码已保留同一父操作首份基线。新增真实Windows provider配fake NVAPI的核心→曲线→更换provider重试显存测试，证明同一原journal/admission/adapter/session下多步仍保留第一份曲线/P0快照、邻接表修复和最终清理；没有创建替代恢复日志。

新增4方法：2项先红、外改保护及原provider日志序列原本通过。最终10/10（新4+旧6），服务编译/diffcheck通过。覆盖核心拒绝/延后曲线/独立显存/重试、核心已生效丢确认、外改零新写、原NVAPI父journal首次快照、整体退出/核心正偏移/外改/失败重试及原GPU写前持久化。Runtime故障测试使用fake provider；NVAPI序列使用真实provider+内存接口。均不访问实机GPU。

证据C:\Users\Administrator\AppData\Local\Temp\CpuProtocolAudit\gpu-exit-checkpoint-{red,final}.log及gpu-exit-checkpoint-boundaries.json。10原配置未改、候选/host0、109停禁用，旧GPU journal时间及fields/unresolved不变，无实机参数读写。测试自建目录自行清除，空会话测试根已清；必要C:构建及日志保留供后续集成。

仍待：真实provider进入gpuVf/Memory/CoreRecoveryRequired后的同会话恢复入口；部分P0/相邻曲线中断及第一份父快照与最近步骤快照的区别。现有ValidateGpuTuning会封锁后续写，不能把本轮fake已生效重试等同该路径已通。原生模式中断、其他并发、旧服务会话/客户端重连、完整实机退出及全功能总账继续。不安装、不发布。
