# GPU 剩余协议：静态源码与官方定义核对

2026-10-21；仅源码、公开文档研究。未调用硬件 API，未启动第三方程序、GUI、服务、驱动或构建，未写频率、电压、功率或显示模式。使用 token-diet、Karpathy 技能；jCodemunch `local/release108-58694532` 只作导航，产品结论均核对当前磁盘片段。

## 结论与边界

| 待项 | 新证据 | 本机结论 |
|---|---|---|
| GPU-02 核心频率上限 | NVML 有 Set/ResetGpuLockedClocks；本轮固定官方头没有 GetGpuLockedClocks | 仍缺当前锁定区间/是否未锁定的独立读回与原状态恢复证据，不能解锁 |
| GPU-07 功率上限显示 | NVML current/default/constraints 可分别取；第三方 NVAPI PCM 值不能当瓦数 | 保留当前只读范围；没有新增本机写入/恢复证据 |
| GPU-08 任意电压 | 找到私有 NVAPI 电压锁候选 Get/SetClockBoostLock，但第三方版本、域解释有差异 | 候选协议不等于安全可写能力；仍缺本机语义、范围、读回及恢复证据 |

原 GPU 核心/显存/Pstate/VF127 点往返及实际退出证据保留；本轮不重复、不升级负载稳定性、预设跟随或跨重启验收。`docs/progress/CURRENT-TASK.md` 本轮精确查询未命中电压/锁频/功率专门条目，缺口依据 `docs/progress/pages/03-gpu.md` GPU-02/07/08。

## 固定来源与许可

现有来源沿用研究根 `source-manifest.csv`，不修改它：

- [GaoXanSheng/JiaolongControl](https://github.com/GaoXanSheng/JiaolongControl/tree/73f2ae839c323c3756337f9a3ffed641070fd618)，提交 `73f2ae839c323c3756337f9a3ffed641070fd618`，MIT；`NvidiaGpuController.cs`、`GpuCurveTuning.cs`。
- [dfwsbylwy/JL16ProAiFan_MRID6-23](https://github.com/dfwsbylwy/JL16ProAiFan_MRID6-23/blob/ce1bfa5973cff70199b98a328f7f8e11b5b742f9/JL16ProAiFan/NvApiOC.cpp)，提交 `ce1bfa5973cff70199b98a328f7f8e11b5b742f9`，AGPL-3.0；`NvApiOC.cpp`。仅研究，不移植其代码。

新增材料全部在 `C:/Users/Administrator/AppData/Local/Temp/XisuraProtocolResearch-20261021/sol-gpu/`；每文件 URL、SHA256、许可和用途记录于该目录独立 `source-manifest.csv`：

| 来源 | 固定提交 | 保留文件 | 许可 |
|---|---|---|---|
| [NVIDIA/nvapi](https://github.com/NVIDIA/nvapi/tree/70d337db9186e968eab622f7e786de7e437faf3d) | `70d337db9186e968eab622f7e786de7e437faf3d` | `nvapi.h`, `License.txt` | nvapi.h SPDX MIT |
| [NVIDIA/go-nvml](https://github.com/NVIDIA/go-nvml/tree/1a1e86da474d340d7cf58274588f4a4afc8772e7) | `1a1e86da474d340d7cf58274588f4a4afc8772e7` | `pkg/nvml/nvml.h`, `LICENSE` | 仓库 Apache-2.0；头文件另附 NVIDIA 使用/声明保留条款 |
| [vuplea/simple-nvidia-undervolt](https://github.com/vuplea/simple-nvidia-undervolt/tree/beace06d9b17d0e614d0925360f84456d1320d2a) | `beace06d9b17d0e614d0925360f84456d1320d2a` | `src/NvApi.cs`, `src/NvApiStructs.cs`, `src/GpuTuning.cs`, `src/TuningSnapshot.cs`, `README.md`, `LICENSE` | MIT |
| [falahati/NvAPIWrapper](https://github.com/falahati/NvAPIWrapper/tree/2a41eb4d6b1bceff5dbb33a3b5ea70bd582214a7) | `2a41eb4d6b1bceff5dbb33a3b5ea70bd582214a7` | `PrivateClockBoostLockV2.cs`, `PrivatePowerPoliciesInfoV1.cs`, `GPUApi.cs`, `GPUApi.Performance.cs`, `FunctionId.cs`, `ClockLockMode.cs`, `PublicClockDomain.cs`, `LICENSE` | LGPL-3.0；仅研究，不复制产品实现 |

## 锁频：setter 成功不补独立 getter

官方 [NVML Device Commands](https://docs.nvidia.com/deploy/nvml-api/latest/api/group__nvmlDeviceCommands.html) 和固定 `nvml.h`（版本13.4.92，9558–9642行）提供锁区间与默认复位；默认复位不保证恢复调用前的外部自定义锁。本轮头文件检索 `nvmlDeviceGetGpuLockedClocks` 为0，不能据此断言任何私有接口都不存在。

[NVML Device Queries](https://docs.nvidia.com/deploy/nvml-api/latest/api/group__nvmlDeviceQueries.html) 的 `GetClockInfo` 是瞬时频率；`GetSupportedGraphicsClocks`、`GetMinMaxClockOfPState` 是支持值/性能态边界；`GetClockOffsets` 是偏移。它们都不能直接替代“用户当前锁定的最小/最大值及解锁状态”。`GetApplicationsClocks` 也不能冒充 GPU locked clocks getter。

Gao 控制台 `NvidiaGpuController.cs:248–283` 只包装 NVML Set/Reset，未独立核验设置后的锁区间。当前产品 `NvidiaClockLimitTransport.cs:18–44` 仅取支持范围、构造 `-lgc 0,max` 或 `-rgc`；`WindowsHomeHardwareProvider.GpuClock.cs:48` 有读回门禁。`WindowsHomeHardwareProvider.FieldCapabilities.cs:38` 明确标记范围只读、不可写，保持此门禁正确。私有 NVAPI voltage-lock 表的 getter 也不能未经证明就当 NVML 频率上限 getter。

## 电压：存在候选，但尚不具备本机恢复合同

JL16 `NvApiOC.cpp:84–99,381–382,582–610` 使用：

- getter `0xE440B867`，setter `0x39442CFB`；780字节结构（12字节头+32×24字节条目），结构版本1。
- 先 Get，再只对 `index == 6` 设置 `mode = 3`、`voltageUV`；零值改 mode0。它清零一个 unknown 字段，并不做写后 Get/整表恢复；不存在 index6 时也会提交原表，不能据返回0证明电压已变。
- CLI `-CVOLT` 与 `-MVOLT` 在 NVIDIA 分支都调用同一个 `NvApiSetVoltageLock`，不能据名称宣称显存电压可调。

独立项目 NvAPIWrapper `PrivateClockBoostLockV2.cs:15–25,61–104`、`GPUApi.Performance.cs:102,437` 同时提供 Get/Set，但使用版本2；其条目首字段解释为 `PublicClockDomain`，`Graphics=0, Memory=4, Processor=7, Video=8`，没有 index6 定义；`ClockLockMode.Manual=3`。`FunctionId.cs:529,605` 还注明这些名称未知。故版本1→2、index6→域枚举都不能直接类推。

专门项目 simple-nvidia-undervolt `NvApi.cs:29,688` 只把同 getter 用于诊断（版本2、780字节），未提供该 setter。其 `GpuTuning.cs:289–320` 通过曲线频率偏移/拉平影响 Boost 选点，仍由驱动选择运行状态；不是把 VF 电压坐标改成任意值，更不是固定电压协议。

另两种易混淆项：

- `Get/SetCoreVoltageBoostPercent`（`0x9DF23CA1`/`0xB9306D9B`）设置百分比 Boost 控制；百分比不是绝对电压。
- Pstate20 的 `coreVoltageDeltaUv` 是标称电压偏移。官方 [Pstate20 voltage entry](https://docs.nvidia.com/nvapi/struct_n_v___g_p_u___p_s_t_a_t_e20___b_a_s_e___v_o_l_t_a_g_e___e_n_t_r_y___v1.html) 区分 `volt_uV` 与 `voltDelta_uV`，另有 editable/范围；存在字段、可读范围甚至 setter 成功都不证明本机可设任意绝对电压。Gao `GpuCurveTuning.cs:40–41,204,221` 的调用将 delta/Boost设0，不能提供非零写入证据。

## 功率单位与恢复

JL16 `NvApiOC.cpp:613–629` 写 `power * 1000` 到私有 power policy；NvAPIWrapper `PrivatePowerPoliciesInfoV1.cs:59–78` 将相应范围明确定义为 per cent mille（100000=100%）。Gao `NvidiaGpuController.cs:231–241` 将 `MinimumPowerInPCM/1000` 标成 W，并在失败时返回50..175 fallback，不能用作本机瓦数范围。其另一个 NVML SetPowerLimit 路径才将瓦转毫瓦。

固定官方头 `nvmlDeviceGetPowerManagementLimit`（7014行）与 constraints/default 查询可区分当前值、允许范围、默认值。当前产品 `NvidiaClockLimitTransport.cs:46–71` 已用 nvidia-smi `power.min_limit,power.max_limit,power.default_limit,power.limit` 并校验，只读可保留。动态上限不能自动作为原状态恢复证据；本轮没有运行这些查询。

## 可实施最小后续点；本轮不改生产

1. GPU-02 保留 `coreFrequencyLimitMhz` 不可写。只有找到且证明能区分当前区间/解锁状态的 getter，才能修改 `NvidiaClockLimitTransport`、`GpuClockLimitState`、服务读回/恢复门禁；不新增“已提交值就是当前值”的回退。
2. GPU-08 可独立准备**只读**私有锁表诊断契约：固定已知结构版本/780字节、拒绝 count>32、保留整表和所有未知字段、记录 GPU 身份与原始状态。此次未实现、未执行；不能加入写控件。先补本机 Get 支持、字段/域语义、合法电压集合，再设计按原快照恢复和写后独立读回；任一步缺证继续禁用。即使锁表完整可读，也仍需证明对应 setter 的实际状态及安全恢复，不能以版本接受或返回码代替。
3. GPU-07 已有合法只读实现，无必要补丁。若后续范围明确要求功率写入，另建当前值快照→驱动约束→独立读回→恢复合同；不复制 PCM→W 或固定 fallback。

## 核验与附件

`sol-gpu/static-verification.json`：18个固定来源文件，SHA256复核0差异；官方头上述两项检索均0匹配。仅运行文件/网络只读与文档写入，无产品构建/测试或硬件验收，不能标实机通过。

保留本报告，以及 `sol-gpu/` 的18份源码/许可、独立 `source-manifest.csv`、`static-verification.json`；保留原因是协议、提交与许可复核。未产生构建目录、二进制、截图、运行日志或需清理的下载包。未改生产文件、共享进度或共享 manifest。
