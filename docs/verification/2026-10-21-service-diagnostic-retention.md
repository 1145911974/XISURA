# 当前服务：诊断请求进程退出后的ZIP留存及精确清理

## 实际结果

- 使用现有候选Service及正式exportDiagnostics/deleteDiagnosticExport接口；不启动GUI、不Begin新控制会话。原会话378fb1ca-10cf-415b-840e-821b58fbca63及三份恢复文件全程保持原哈希。
- 普通PowerShell请求进程生成两个GUID包后正常退出。首次独立校验器缺少Jiaolong.Diagnostics.dll显式加载而失败；该失败及原结果保留，不算通过。
- 首轮后台已正常停止且独立后验零差异。两包仍在磁盘，包字节哈希在后续独立读取中一致，证明请求进程及原Service退出后仍留存。
- 修正校验器程序集加载，绑定实际Service目录的DLL路径/SHA256，并规范时间戳比较和已验证路径残留记录。只续验原两包，不重新导出；新后台仅提供现有删除API。
- 两包各7条目，6个数据SHA256均匹配checksums.sha256及原响应；5份JSON可解析。已有普通遥测样本各3条，未订阅遥测、启动性能轨迹或冒充60秒满采样。
- 删除A后B的整个ZIP字节SHA256不变；随后删除B。本轮两包均已清理，原有1个包的目录记录（名称/长度/修改时间）保持不变，未删除/改写未知旧包。
- root标准提权自主启动/正常停止后台。两轮独立硬件前后差异0、14配置不变；最终45源码/8产物/14配置共67文件哈希匹配，三份原权威未变、未决/字段归属未增加，所有本轮后台/请求进程结束。

## 包与清理依据

| 本轮生成包 | 删除前SHA256 | 结果 |
|---|---|---|
| f325e26b-e841-4866-a197-c9c7bfb56f44.zip | 3F6CC0C7DF11C26214E26DB6F9D9D28A4EE50FDAAF997881C17EB18BB98D0830 | 校验后仅通过服务GUID删除 |
| f1b7e9de-1eaa-4ac3-a9b0-f1f504ee3f43.zip | 9552CCD901411BB88378AE0F3ECEBAD6FFACA43D35187E477B8655310718FCE8 | A删除后哈希仍一致，随后同API清理 |

只接受C:\ProgramData\JiaolongControlCenter\Diagnostics\Exports内新GUID.zip，且不能属于试前目录；未对未知目录执行删除或通过替代通道重试旧拒绝。首个失败观察器的OwnPackagesRemaining空数组是类型构建前未登记路径造成的观察缺陷，不能用它证明当时文件已清理；后续按原两包实际存在、哈希核对及服务精确删除闭合。

## 证据与范围

目录C:\Users\Administrator\AppData\Local\Temp\XisuraLegacyAdmission-20261020\diagnostic-retention-20261021保留首轮请求、原包元数据及失败/零差异后验；diagnostic-retention-resume-20261021保留实际独立校验/删除/后验、completion-checkpoint.json和逐附件索引。保留这些C盘附件用于审阅/追溯；原始临时ZIP均已清理，未保存包内日志副本，无重建/新截图缓存。

SET-05服务端ZIP独立留存和精确清理范围已有当前真实证据；旧导出GUI/离线保存不重测，最终安装版范围仍待。并非阶段4或全功能完成；未知FanEC/OEM协议、性能控制实际归属、其他条件触发及最终实物验收仍保留，不安装发布。

下一步核对既有FanEC依赖/协议证据的当前读取条件；仅使用可靠只读入口，不加载/安装旧驱动或猜测协议，不重复本轮诊断包矩阵。
