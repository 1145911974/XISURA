# RTX 4070 Laptop 驱动只读能力核对

本机 2026-10-12 20:38（北京时间），只运行 `nvidia-smi --query-gpu=timestamp,name,driver_version,gpu.power.requested_limit,gpu.power.current_limit,gpu.power.default_limit,gpu.power.min_limit,gpu.power.max_limit,clocks.gr,clocks.max.gr --format=csv,noheader,nounits` 和 `nvidia-smi -q -d POWER,CLOCK`，无 GPU 写入：

| 字段 | 本机结果 | 解释边界 |
|---|---:|---|
| GPU / 驱动 | RTX 4070 Laptop / 617.14 | 本机目标 |
| 软件请求功率上限 `gpu.power.requested_limit` | N/A | 没有可捕获并精确恢复的用户请求上限值 |
| 当前算法功率上限 `gpu.power.current_limit` | 106.58–107.37 W（三次只读查询） | 动态值；不是软件请求上限，不能当成写入后精确恢复基线 |
| 默认 / 最小 / 最大功率上限 | 80 / 5 / 140 W | 范围存在不证明此设备支持设置 |
| 当前 / 最大图形频率 | 1980 / 3105 MHz | 运行频率及设备上限不是当前锁频范围的读回 |
| Applications Clocks | `Requested functionality has been deprecated` | 不能替代当前锁频状态 |

字段定义见 [NVIDIA-SMI 官方指南](https://docs.nvidia.com/deploy/nvidia-smi/index.html)；[NVML 查询](https://docs.nvidia.com/deploy/nvml-api/latest/api/group__nvmlDeviceQueries.html)与[锁频命令](https://docs.nvidia.com/deploy/nvml-api/latest/api/group__nvmlDeviceCommands.html)是通用 API，可能返回 `NOT_SUPPORTED`。本机尚无 GPU 功率软件请求上限或当前锁频范围的可用读回，不能据默认/最大范围或瞬时频率解锁写入。既有 GPU 偏移/VF 独立能力不受此结论替代。

原厂程序只读静态核对：本机签名有效的 `蛟龙游戏控制中心.dll`（SHA-256 `9CF8AA88492862C55A2918B59C95C26A7A675CC547BAC3C43B1FB6878E347A79`）的 `MainWindow.Set_GPUCoreClock` 将滑杆值交给 `KaronOC.dll` 的 `ChangePstatesLevel0Settings(grClockOffset, memClockOffset)`；先调用 `GetPstatesLevel0Settings` 读取两个偏移，再保留原显存偏移写入核心偏移，最后写本地 `AppMachineInfo`。签名有效的 `KaronOC.dll`（SHA-256 `6EDFBF9B35FAAA3187F30085C8DAA20A4CB3D682E273C5190F709ACCC058DEE6`）的导出表只有上述两个 P-state 0 偏移函数。使用本机 `ildasm.exe` 和 `dumpbin.exe /exports`；未加载 DLL、启动原厂程序或发送 GPU 写入。此原厂路径仅补强**核心频率偏移**接口证据，不提供绝对锁频、功率上限或电压控制及其恢复读回；不能由“GPU 时钟”滑杆名称推断成绝对锁频。

本机只读交叉核对（2026-10-12 22:36–22:40 北京时间）：已安装 1.0.109 服务进程继续运行；通过只读 IPC `getDeviceState` 取得 MRID6-23 / RTX 4070 Laptop、GPU 核心/显存偏移 `0/0 kHz`、127 个 V/F 节点、GPU V/F 错误为空，遥测时间 `22:39:00+08:00`；另起已安装服务可执行文件的 `--print-home-state` 诊断也读到 `0/0 kHz`。独立加载上述签名原厂 `KaronOC.dll`，只调用 `GetPstatesLevel0Settings`，返回码 `0`、核心/显存原始偏移 `0/0`（`14:40:17.9807162 UTC`）。两套实现的零基线相符；原厂返回值单位尚未由非零值核定，也没有执行写入、非零效果读回或恢复，不能据此判 GPU 偏移完整验收。
