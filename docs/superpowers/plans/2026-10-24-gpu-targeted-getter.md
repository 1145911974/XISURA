# GPU：目标域 getter 只读准入

依据新固定 LLT wrapper 源码，getter预填count1/domain0或6；不是未知命令试探。生产门禁不变，不写锁、不reset、不以返回值零宣称解锁。

- [x] 原只读helper复制至新cache；RED新请求形状，GREEN验证完整780字节、失败原包/清理及未知域零调用，最多3分组测试。
- [x] 同System32签名/PCI/UUID/PNP单卡身份约束；只4接口白名单，每域单次getter，保存请求及返回全字节；失败不重试。
- [x] root核新源码commit/tree/blob、当前17边界/811输入，登记具体域返回与限制。无产品改动/构建或硬件setter，保留当前锁状态未知，除非新增证据足以证明语义。

执行源冻结见XisuraGpuTargetedGetter-20261024/plan-executed.md；实际仅三组测试、每域一次只读查询，恢复/写入语义未通过。
