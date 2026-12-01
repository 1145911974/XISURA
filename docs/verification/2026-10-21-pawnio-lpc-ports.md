# FAN-P02：PawnIO LPC 端口层

2026-10-21；仅软件适配及 fake 验证。端口后端不授权风扇控制；现有映射/转速及 B20/释放语义证据仍未闭合。

范围：新增 `Home/PawnIoLpcEcPorts.cs`、`PawnIoLpcEcPortsTests.cs`；复用 `IPawnIoDeviceApi` 边界，独立设备句柄，不改 CO/MSR 原生调用。

约束：固定 LHM `LibreHardwareMonitor.Resources.PawnIo.LpcIO.bin`，17172 字节、SHA256 `3DCF8B2BC80FF642D97C4608511A818642B5BF315FF53DF3DF393D043E71D101`；slot1；仅 4E/4F；只允许 select_slot/inb/outb 及固定参数个数。原生 Execute 仅完整返回 `output.Length*8` 字节才接受，短读、超长和失败不复制结果。

只读可信门禁：现有 PawnIO 服务须 Running；规范化绝对 `.sys` 路径；SHA256 `FCA6E7D58B0CF38DBB913A2B9E532F48629145D395F454B16A9F58E97B8D3940`；复用 Blding Authenticode 校验返回 valid。不安装、启动或停止任何服务。诊断复用同一门禁与资源核验，无设备打开、加载或端口 I/O。

锁/生命周期：ISA `Global\Access_ISABUS.HTP.Method` 在 Blding EC 锁外持有；超时及 abandoned 均拒绝，abandoned 释放已取得所有权。Open 必须持租约；候选句柄加载/选槽前后检查 access，失败只关候选。字节操作不检查生命周期，由 Blding 完整寄存器边界负责；Dispose 等本对象事务结束，仅关自己句柄。

验证由 root 统一执行：3 个测试方法覆盖可信/资源拒绝、slot/端口/参数、失败与非法读值、ISA 超时/abandoned、加载阶段暂停与完整字节事务、原生请求布局及完整/短/超长输出。最小空壳编译成功，包含本文件 3 例的 FAN 6 例均因未实现行为失败，零 skip（新缓存 `tests/fan-red`）；最终联合7/7通过、零skip（`tests/fan-regression`），本层3/3。中间fake锁观察器失败保留，不当成生产锁缺陷。

root已实际调用本次生产端口及Blding Open：可信驱动/module/slot和chip检查通过，随后因映射关闭返回`bldingFanBaselineMappingUnavailable`；值写尝试0、HasWritten=false、正常关闭私有句柄。新后端诊断实际显示trusted/protocolUnverified。证据位于`C:/Users/Administrator/AppData/Local/Temp/XisuraPawnIoAdapter-20261021/native-port-readonly-resume.json`及`current-backend-readonly`。首轮观察器依赖加载失败原件保留；修为独立AssemblyDependencyResolver后只续验端口，未重跑后端诊断。不是风扇控制或交还验收；未安装驱动/发布。
