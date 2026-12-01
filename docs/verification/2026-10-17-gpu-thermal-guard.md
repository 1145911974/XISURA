# GPU非有限温度/供电变化门禁（11:34）

源码修复，未部署/实机验收。

根因：普通GPU路径仅用temperature<0或>=75，NaN两项都不成立，会放行；采集驱动状态期间供电/温度变化也没有首次值写前复核，V/F写后未统一检查条件。

- 共用IsSafeGpuTuningTemperature：必须有限且0≤温度<75，阈值未变。普通VF/core/memory在入口、首次值写前及完整写后核对AC/温度/生命周期；受控恢复复用同一检查，保留独立设备/范围/原journal守卫。
- 写前不可信则NoMutation；写后失去可信读回走已有回滚，只有完整原P0/曲线/状态刷新通过才RolledBack。原状态刷新仍失败则RecoveryRequired、保留快照并封锁后续调节。未改GPU范围、驱动协议、回滚目标或模式按钮路径。

新增3方法先红，最终10/10（GpuVfLifecycle8+原journal受控恢复2），服务编译/diffcheck通过。覆盖NaN/±Infinity、采集期间AC/温度变化零值写、三类GPU写后NaN完整回滚、回滚刷新失败保留；原暂停/写权限/普通失败/原journal部分恢复与外改保护回归。均真实provider+内存NVAPI，供电/温度注入，不访问实机传感器/参数。

证据C:\Users\Administrator\AppData\Local\Temp\CpuProtocolAudit\gpu-thermal-{red,green,final}.log及gpu-thermal-boundaries.json。11:34文件/进程核对10原配置不变、候选/host0、109停禁用，旧GPU journal时间/fields/unresolved不变；无实机参数读写。测试自建目录自动清除，无新增待清理测试根；必要C:构建/日志留作后续集成证据。

接续：模式确实改变CPU/灯光等参数的可归属副作用恢复，复合预设/CPU未决，旧服务epoch/客户端重连、并发及完整候选正常/异常退出实机验收/全功能总账。不安装、不发布。
