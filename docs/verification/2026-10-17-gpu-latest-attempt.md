# GPU最近步骤的持久恢复依据（08:36）

源码接入，未部署/实机验收；本轮未增加恢复写入。

- 原ControlExecutionJournal同一未决父记录新增GpuAttempt：StepId、vf/core/memory类型、最近步骤写前完整曲线/P0/身份/adapter、尝试目标曲线/P0。父GpuRecovery首份快照仍不可被后续步骤替换。Save进度保留两者。
- provider在三类首次NVAPI值写前持久化；持久化/身份校验失败不进入驱动写。目标校验保持P0原有范围/header/电压，V/F127点、已知范围及只读第0点；core核对目标曲线与偏移增量一致，memory保持曲线和核心，vf保持P0。未知类型/身份不符/不一致拒绝，损坏文件留存。

新增3方法先红，最终10/10（新3+旧7），服务编译/diffcheck通过。真实provider+内存NVAPI在BeforeWrite回调重新从磁盘读取并断言最近目标；跨多个步骤及父进度更新后重新加载证明首份显存1000与最近显存0分别保留。异常类型/步骤ID/SID/adapter/表尺寸/增量/第0点/电压等拒绝原文不变。原持久化、scope/epoch、只读核对和End就绪回归通过。全部GPU操作模拟，无实机读写。

证据C:\Users\Administrator\AppData\Local\Temp\CpuProtocolAudit\gpu-attempt-{red,green,final}.log及gpu-attempt-boundaries.json。08:37文件/进程核对10配置不变、候选/host0、109停禁用，旧GPU journal时间/fields/unresolved不变。测试目录自行清理、空会话测试根清除；必要C:构建与日志保留供后续集成。

接续必须使用这份依据实现真正部分写后的受控恢复：在原scope核对实际adapter/P0/完整表及当前硬件范围，只接受写前/目标/已知P0重建曲线等可解释状态，再恢复最近步骤原值；不能裸清flag或回写父旧值。恢复自身部分失败也需保留原记录/重试。普通手动未决操作先于End、跨服务重启/epoch、原生模式中断、并发/客户端重连、实机退出及全功能总账继续。不安装、不发布。
