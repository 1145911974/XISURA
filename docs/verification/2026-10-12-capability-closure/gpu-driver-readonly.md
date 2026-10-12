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
