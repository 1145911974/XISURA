# SMU PCI 互斥修复

阶段4；用户已授权自主修复、隔离验收，不提交、不安装发布。

依据：固定 `XisuraV35Resume-20261022/pm-metadata/RyzenSMU.p` 的 resolve/update/read/write SMU 接口要求 `\BaseNamedObjects\Access_PCI`。现 transport 仅实例锁，未满足跨进程合同；不据此归因 PPT120→65。

设计：保留实例锁；每个 CO/PBO/高级限值逻辑操作在实例锁内持有 `Global\Access_PCI`，覆盖 PM resolve→refresh→read、邮箱命令及 CO 失败原值恢复。命名锁 200ms 有界等待；取消、超时、遗弃拒绝访问；finally 同线程释放。无 async/await 持锁，不锁无关 MSR 读。仅内部 fake 构造支持测试锁名。

顺序与验收：
1. 新增 fake transport 争用测试；真实命名互斥、无硬件调用；先证 RED。
2. 只改 `PawnIoCurveOptimizerTransport.cs`，增加上述锁合同。
3. ≤10方法验证 PM/PBO/CO锁范围、争用/取消/遗弃/失败释放及既有暂停生命周期。隔离输出，构建锁 `Local\Xisura-release108-build`。
4. root 核调用点与嵌套顺序，独立代理审查；冻结新输入/输出、登记证据和待验范围。

不改变解码/协议/参数，不回写120，不重跑旧实机往返。软件通过后仍需新候选只读集成及 fresh 准入；PBO可写/退出、PPT归属、SPL/Fan/AUTO保留待验。
