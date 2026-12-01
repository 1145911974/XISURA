# Blding 端口后端集成

root最终联合7/7通过、零skip：本文件3方法＋端口3方法＋原pending/Unchanged恢复1方法；统一mutex、705输入运行中零变化。首轮联合4/7，3失败来自Task.Run锁观察器可能同线程内联；已换显式独立Thread并检查线程ID，生产锁实现未为此改变。全部原始结果保留在新缓存`tests/fan-red`、`fan-green`、`fan-regression`。

root真实端口Open已进入原芯片/基线验证，在映射关闭时正确拒绝，ValueWriteAttempts=0、HasWritten=false且Disposed=true；未调用SetTargets/Clear。实际最新后台诊断运行退出0，Pawn依赖trusted但protocolUnverified。见`XisuraPawnIoAdapter-20261021/native-port-readonly-resume.json`；观察器首次程序集加载失败也保留。生产默认factory保持原样，没有将新适配器假称为已可写产品。

2026-10-21；纯代码与 fake 验证范围。没有硬件、驱动、服务、GUI、构建、安装、发布或提交操作。生产风扇写门未开放；provider 接线保持不变。

- 新 `IFanEcPortAccess` 构造没有端口 I/O，也不预置 initialized/ready/signatureVerified。`OpenCore` 的独立分支在 ISA→EC 锁内执行后端 Open、`2000 == 55`、既有 `1060.bit7` 基线守卫和 checkpoint，再置 ready；不进入旧 Blding 文件、服务启动或 DLL 加载分支。
- 原七处 EC 事务统一经过实例包装，先 AcquireBus，再取原 EC 锁，等待后检查许可；Open 与后端 Dispose 同序。原静态 EC 锁接受 abandoned 的行为保持不变。字节端口转发不加入取消检查；单个寄存器仍在原边界与 finally 检查，避免留下半个索引协议。
- 无 HasWritten 的 Open 失败，在尚持两把锁时关闭自身后端，即使许可已过期；标记关闭，禁止静默重连。有 HasWritten 的恢复失败保留后端与证据；Dispose 仍拒绝未决恢复。WAL、pending 候选、掩码、归属检查、Clear、数据值与 1060 写行为均沿用原逻辑。
- `VerifyAuthenticode` 仅从 private 改 internal 供固定依赖守卫复用。既有诊断 JSON 新增 `pawnIoLpc` 子对象；旧属性保留，新诊断只读校验依赖，不加载模块或执行 EC 握手。

新增 `BldingPawnIoIntegrationTests` 三组：生产握手/映射拒绝及 WAL 失败零值写；ISA→EC 覆盖 Open/完整事务及等待失败/取消；归档 pending 恢复、release checkpoint 失败保留、独立后端关闭及 Open 失败清理。fake 通过另一线程探测实际命名 EC mutex 的持有状态。

root 统一 RED 已确认三组编译成功并以 `pawnIoFanNotImplemented` 构造拒绝失败；不是缺 API 编译错误。实现后 GREEN 由 root 统一执行，本代理未运行构建或测试。备份保留于 `C:/Users/Administrator/AppData/Local/Temp/XisuraPawnIoAdapter-20261021/sol-fan-port-integration/BldingFanEcTransport.before.cs`，用于审核原有 dirty 差异与回退；不动旧研究 cache。

第一次统一 GREEN 中本文件三组因 fake Mutex 探测假阴性失败：`Task.Run` 的阻塞等待可能在原线程内联执行，递归取得 Windows Mutex。已改为显式 Thread.Start/Join 并断言 ManagedThreadId 不同；异常跨线程原样传回，abandoned 所有权在 finally 释放后仍抛出。生产逻辑未因 fake 失败调整。旧 `tests/fan-green` 证据保留，修后重跑由 root 记录。

本结果不证明真实设备的 V39 通道、tach、B20 请求或释放语义，也不把当前映射关闭的零值当恢复基线。后续硬件门槛仍见 `2026-10-21-fan-pawnio-adapter-review.md`。
