# 原生模式写入的持久依据（11:24）

源码接入，未部署/实机验收；未新增自动模式恢复写入。

- 原ControlExecutionJournal未决记录新增NativeModeAttempt，含可信应用会话/service session/epoch/SID/identity、最近step、Before/Target/Observed及父操作OriginalBefore。Save进度保留；父重试更新最近step但保留首次模式，旧step的写后更新不得覆盖新step。
- Runtime在直接模式及可能内含原生模式的CPU命令分发时绑定可信scope，适用于编译预设子命令与End。Windows provider利用已有MI写前/写后或回滚读回，在首次驱动写前存盘、读回后更新Observed；未增加MI查询。存盘/身份/epoch/未知原模式失败在写前拒绝；原日志缺失或与缓存不符不重建。
- 模式写后存盘失败保留写前记录并返回RecoveryRequired；坏枚举/会话/身份等记录重载拒绝，原文件留存。Observed是接口标志观察，不是独立性能效果验证，也没有CPU/灯光副作用依据。

验证：provider新接口集成前的2项测试先红；日志损坏分组先暴露枚举JsonException与InvalidDataException分类差异，断言现接受两种拒绝并仍验证原文不变。最终10/10（新3+旧7），服务编译/diffcheck通过。真实provider+fake MI证明驱动写前磁盘已有Before/Target、空响应留未决、正常请求仅原有1+1次读；缺scope/owner/epoch/application/存储和删除原日志零驱动写。另覆盖父重试/进度/坏记录，Runtime fake核对正常模式和End scope均绑定原应用会话；其余模式结果/退出/GPU日志回归。全部模拟，无实机模式/参数读写。

证据C:\Users\Administrator\AppData\Local\Temp\CpuProtocolAudit\native-mode-journal-{red,green,final}.log及native-mode-journal-boundaries.json。11:24文件/进程核对10配置未改、候选/host0、109停禁用，旧GPU journal时间/fields/unresolved不变。测试GUID目录/两个空根清除；必要C:构建/日志留作后续集成证据。

接续：以该原op证据及新鲜原生读回处理未确认模式操作，先核对CPU/灯光等副作用再解决记录，不能只看模式标志就宣称整机已恢复。复合预设/CPU未决、旧服务epoch/客户端重连、GPU非有限温度守卫、并发和完整候选正常/异常退出实机验收及全功能总账继续。不安装、不发布。
