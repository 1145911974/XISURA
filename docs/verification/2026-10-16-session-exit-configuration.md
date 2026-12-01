# 退出目标绑定与字段会话归属

- 强制会话模式下，Begin捕获后为Preparing，普通/自动写入均拒绝；可信`configureClientSession`（协议1.1）先校验并落盘目标，才转Active。CO覆盖只接受schema1、当前设备键、null或−50..0；其他机器不继承−30，null保留自身基线。激活后仅相同目标可重试，不能替换；Closing不重开。
- ClientControlSessionStore只允许新增Preparing/Active、Preparing→Active配置、Preparing/Active→Closing；捕获内容保持。Active后发现快照不可读、丢失/变化或设备键验证失败，立即阻止后续写入；Preparing失败保持关闭，可在条件修复后重试。Freeze在门内刷新当前快照，避免丢掉并发完成的退出目标。
- OwnedField/FieldExecutionState新增nullable ClientSessionId，手动及编译预设三个建归属处均写入；原值延续须同一会话。日志保留会话/原值/最近写入值供后续CAS；本轮还未执行恢复比较或写回。启动快照补QuickSettings（未知不猜）。旧journal仍有字段归属而会话文件缺失时，拒绝重采调节后值；未清空原日志。
- 5项新测试先红后绿；复查增加Active会话的配置重试/Begin读失败后继续写入场景，先失败再修复。最终组合**10/10通过**（新5+会话校验/冻结/快照/旧精确boost恢复5）；Contracts/Service编译成功、diff --check通过。模拟AC4700→4600→4500验证原值不漂移、归属/最近值落盘；模拟他机CO−17验证不套−30；无实机写。
- 证据：`C:/Users/Administrator/AppData/Local/Temp/XisuraCpuProtocolAudit-20261016/session-exit-configuration-{red,green,final,active-failure-red}.log`、`session-exit-configuration-stage-final{,-summary}.json`、`session-exit-configuration-stage-boundaries.json`。实机仍3704/8180、109停止禁用；CO−50/PBO1/AC/DC4700，10配置哈希一致，真实exit-defaults不存在，累计硬件6/禁用元数据2、原journal未决0/归属0。测试GUID目录已释放，父目录空；C:构建留作接续联调，无新清理拒绝。
- 尚未在Program开启强制开关/客户端调用新协议，真实候选仍旧规则。下一步直接实现End的逐项恢复/比较/持久失败记录、模式归属与完成会话归档，然后进程保护/PrototypeWindow；GPU键盘跟随及其他总账继续。CO本机目标/GPU复位不因本轮未改而直接跳过；其他字段目标取启动快照，不能被后采的OwnedField.Baseline替代。已有GPU默认算法在客户端`Services/GpuCurveFactoryDefaults.cs`：带全表预期的核心偏移归零→曲线127点归零，失败可恢复原核心；显存需单独处理。服务不能引用UI层或绕开原GPU持久恢复日志。全部验收前不安装发布。
