# 当前风扇依赖：实际诊断证据

- 复用本轮独立管理员前后快照，未重复启动候选/采集硬件：两份 `hardware.capabilities.items[fanControl]` 均返回 `bldingDependencyDiagnosis`，DLL、SYS、服务注册均为 `missing`，握手明确 `notAttempted(readOnlyDiagnosisDoesNotInitializeEC)`。并非仅静态推断，也不是提权失败。
- 当前候选 `Drivers/Blding/JiaoLongDriver64.dll/.sys` 实际均不存在；只读系统驱动枚举仅见现存 `WinRing0_1_2_0`，无 `JiaoLongDriver64/Blding`。未操作该旧驱动、读取其文件或将它当替代。
- `BldingFanEcTransport.cs:76` 要求注册 ImagePath 精确指向候选固定目录，DLL/SYS 各自符合固定 SHA；`:93` 的诊断不初始化 EC。不能通过放宽路径/哈希或换用 WinRing0 解锁。
- 风扇实际控制、EC 交还、手动/曲线效果仍未通过；有管理员权限不能补出缺失组件或可靠协议。遵守总验收前不安装，未安装/加载驱动、未握手、未写值、未重建。

证据：`C:/Users/Administrator/AppData/Local/Temp/XisuraLegacyAdmission-20261020/fan-dependency-readonly-20261021/dependency-evidence.json`，含原两快照路径/SHA、设备身份、实际诊断、当前驱动元数据及源码哈希。原两快照已登记于 SET-05 证据索引；不重复导出。

下一：核对官方同机 SDK/协议来源，及剩余无硬件写入的 GUI 验收；缺证项保留，不重复已过风扇/灯光/GPU矩阵。阶段4及完整产品未通过，不安装发布。
