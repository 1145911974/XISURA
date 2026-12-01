# GPU 电压锁：仅离线候选

不是任意 mV 支持。生产 provider、公开命令、可写能力、自动跟随均未接入。内部 setter/restore 仅接受注入 transport；真实 DLL transport 在调用前拒绝 `gpuVoltageLockCandidateHardwareUnverified`。

## 固定来源与许可

- [vuplea/simple-nvidia-undervolt](https://github.com/vuplea/simple-nvidia-undervolt/tree/beace06d9b17d0e614d0925360f84456d1320d2a)，MIT。`src/NvApi.cs` 仅诊断调用 getter `0xE440B867`、V2、780 字节；没有绝对电压 setter。
- [falahati/NvAPIWrapper](https://github.com/falahati/NvAPIWrapper/tree/2a41eb4d6b1bceff5dbb33a3b5ea70bd582214a7)，LGPL-3.0。`PrivateClockBoostLockV2.cs`、`ClockFrequenciesV1.cs` 提供 V2 布局事实；`GPUApi.Performance.cs`/`FunctionId.cs` 提供 setter 标识 `0x39442CFB`。仅研究协议，不复制源码、类型或序列化实现。
- [JL16ProAiFan](https://github.com/dfwsbylwy/JL16ProAiFan_MRID6-23/blob/ce1bfa5973cff70199b98a328f7f8e11b5b742f9/JL16ProAiFan/NvApiOC.cpp)，AGPL-3.0。其 V1/index6 与 V2 域含义不一致；不移植代码，不据此推断 ID6 是本机电压域。

## 候选线格式

小端 780 字节：version@0=`780|(2<<16)`；未知头@4；count@8（0–32）；条目从12开始，32×24字节。条目 ID@+0、未知@+4、mode@+8、未知@+12、候选微伏@+16、未知@+20。字段均4字节，数组无额外指针或填充。

保持 ID 不透明，不将0/6命名为Graphics或特定电压轨。写候选要求唯一已存在条目、已知 mode0/3、非零微伏、明确风险确认；只改该条目的mode3与微伏。没有经过验证的物理范围；参数可编码不等于硬件可用。

完整原始表作为expected；写前整表CAS，写后整表独立Get比较。恢复使用原始表及当前expected，保留所有未知字节。setter报错、读回差异、外部变化均报错；不生成默认原值、不自动补偿、不删除恢复证据。该层没有会话WAL，故禁止生产写。

## 上线仍缺的证据

本机ID/域映射、V1/V2驱动接受性、允许范围/单位、实际mV效果、跨模式与驱动重启行为，以及完整原始表的会话WAL/退出恢复。不能用Boost百分比、瞬时电压或V/F节点坐标代替这些证据。

验证范围：仅注入假NVAPI覆盖V2请求、字节保留、原始恢复、非法布局/重复条目、CAS、setter丢回复和读回差异；未构建、未加载驱动或访问硬件。
