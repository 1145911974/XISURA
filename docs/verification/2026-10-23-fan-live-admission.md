# Fan 首次实机准入与安全退出

2026-10-23最新：[Fan首次实机准入](../verification/2026-10-23-fan-live-admission.md)：验收宿主7/7＋独立reader及合同2项，共9方法通过；789输入稳定、885执行项、两版各79冻结。实机2300RPM请求在1060映射确认处失败：写80后读0，targetsCaptured/TargetWritesStarted均false，尚未写目标；普通Release被pending拒绝，正式End成功，独立1060=0→0、Completed、未决0、后台/IPC0。8组控制/Windows/OEM与14配置不变，3日志正常前进；Fan效果未通过、阶段仍4/7。最新准确17项边界改用XisuraFanLiveAdmission-20261023/boundary.json；严禁回填旧journal。下一仅定位成熟V35映射写入/确认语义，不盲加重试或弱化读回，不重测已过项；总验收前不安装发布。

## 已证实

- 产品源码未改；临时宿主沿用真实provider、WAL、IPC及全部worker。guard包装真实writer，不以预检替代Open可信检查。
- promotion真实落盘后、首目标写前才批准；拒绝非零原目标或B20归属。拒绝后target-start在真实writer前拦截；清理通路保留。
- 单owner/单会话/一次Fixed原子限制，同请求重试缓存响应；configure只准DeviceDefaults=null。审计失败不持续阻断恢复。
- 生产transport模拟证明：外部目标保留、批准目标释放、原映射恢复；默认factory真实非null writer构造成功且不打开硬件。
- 独立reader固定可信driver/module、slot1、ISA→EC、IOCTL精确0/8字节。只写读取selector，不写EC值；map0目标未知。MI method13提供独立RPM。

## 实机失败与恢复

新鲜V35、Balanced、CPU55°C/GPU45°C附近，双扇约1996/1969RPM；1060=0，无自动化/跟随/退出覆盖。目标取新鲜最大RPM上调约300并100量化为2300。生产映射WAL记录0→80，现场确认仍0，抛bldingFanMappingNotConfirmed；随后rollback报告bldingFanBaselineMappingUnavailable。无首次目标捕获、无target-start；仅有一次映射值写尝试，不等于风扇目标已写或调速成功。

finally首先尝试Release，因persistedRecoveryRequired返回RecoveryRequired；独立End清理仍执行并Applied。独立reader确认1060=0→0、双扇1996/1969RPM，原session Completed，unresolved/current.fields/pending均空；正常stop-file退出，无强杀。8组控制/Windows/OEM对比一致，14非journal配置SHA保持，3journal允许正常前进。第一次后验比较仅因OEM capturedAtUtc不同报错；保留失败记录，排除采样时间后逐值比较通过，不修改实机。

## 留存失败与适用范围

- 宿主初始构建配置/警告错误及行为RED均保留；新增边界RED为4/6，最终7/7。
- reader最初把Boolean true当整数非零拒绝；CimClass证实返回Boolean，实际true/Reserved0/0080000D后修正。
- reader反射自测最初PowerShell异常unwrap错误，保留失败；修正后4个非法调用在native I/O前拒绝。
- 第一次runner因空presets数组的StrictMode检查失败，尚未启动host/Begin；第二次修正并重新冻结后实测。
- Fan实际调速、曲线/自动/最大/强冷效果及恢复均不据本次记通过。未启动GUI；本单元无UI改动，沿用上一单元只读实窗证据。
- 保留两版冻结产物和候选bin/obj，供精确重放证据、定位映射问题；不重复删除此前被拒的目录。

缓存：`C:/Users/Administrator/AppData/Local/Temp/XisuraFanLiveAdmission-20261023`。下一先对照固定V35来源，确认1060写序列、slot/通道及是否有明确等待要求，再做最小修复；当前不能凭相同BIOS推断映射写必生效。
