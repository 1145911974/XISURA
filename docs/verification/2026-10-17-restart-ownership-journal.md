# 服务重启恢复的归属元数据（11:59）

补齐原journal中的内存归属证据；尚未授权新服务接手恢复，无部署/实机控制。

- ControlJournalSnapshot新增可选RecoveryScope：原ServiceSessionId、逐字段OwnerSid/HardwareEpoch/WindowsPowerSchemeId/Generation、原生模式最近目标及epoch、风扇客户端会话归属。原Current.Fields继续保留操作ID/客户端ID/首次基线/最近目标/精确CPU恢复值，不复制或改写启动capture。
- Runtime统一PersistExecution传入元数据，和原Current/未决父操作在同一AtomicJsonStore写入；NoMutation归属回退也同步更新。GPU/原生模式子步骤沿用原父记录，首次GPU基线不变。元数据属于本地服务日志，未新增外部IPC或调节能力。
- 保存及重新加载校验字段集合一致、服务标识非空、字段epoch/代次/方案/客户端/SID及模式归属有效。可选字段兼容旧日志读取；缺元数据的旧记录不因此取得新服务写入权限。旧epoch门禁保持。

新3先红，最终10/10：实际Runtime+fake硬件验证CPU/模式/强冷模拟派发前原父记录及Scope已落盘、重开日志保留归属/启动capture不变、退出失败保留/验证完成清空、损坏记录拒绝且原文保留；回归CO/GPU整体退出、失败重试、外来身份/旧epoch零写、Completed跨服务重启、Windows编译/NoMutation，以及GPU首次父基线和最新步骤持久性。服务/依赖编译和diffcheck通过。

证据：C:\Users\Administrator\AppData\Local\Temp\CpuProtocolAudit\restart-ownership-{red,green,final}.log及restart-ownership-boundaries.json。11:59核对10原配置哈希不变、候选/host0、109停止禁用；原实机GPU journal fields0/unresolved0/修改时间仍为2026-10-16 22:28:10。测试GUID目录自行清理；C:必要构建/证据保留，历史被拒清理不重试。

接续：恢复授权须校验原capture/deviceKey/进程出生时间与硬件新鲜读回，解决同次Windows启动证明、风扇EC原生基线持久化和旧未决操作/副作用归属；不得改写原capture的服务/硬件epoch来绕过门禁。然后实现内部接手及客户端新会话交接。当前元数据仅是证据，不能声称跨服务恢复已完成。复合预设/CPU未决、并发、完整候选正常/异常退出实机及全部用户验收仍待；不安装、不发布。
