# GPU预设相同模式不再重复写入

- 21:30实窗GPU预设应用暴露：原生Balanced已选中，但服务仍先下发同模式再调显存。根因CanReuseNativeConfirmation只允许3秒内的独立有效性能确认；本机模式读回RequestStateUnverified，不满足该条件。这份确认标准不能因避免重写而放松。
- 最小修复仅HomeServiceRuntime.Control：Origin=PresetUse、编译后仅GPU页、未已有有效确认时，额外调用已有轻量ReadNativeModeEvidenceAsync；基线模式和新鲜原生解析都匹配目标、有原始值、时间非未来且≤1秒，省略该模式写入。重新检查generation/catalog/lifecycle守卫。nativeConfirmed保持原语义，未把已选择模式升级为有效性能确认。未知/过期/变化读回保留原流程；主模式、性能页、多页/自动化不走此分支。
- 先修正新测试不完整payload夹具（被目录验证正确拒绝），之后真正红灯为旧实现未读新鲜原生状态/仍重复写。五项针对性回归通过：同模式GPU零模式写/正常GPU字段应用/不宣称确认；未知/过期/未来/切变读回不跳过模式；已有GPU组合恢复、精确Boost恢复、串行幂等/未确认模式仍需请求。仅假设备测试，无负载。
- Release临时host构建0警告0错误。实机用上一轮UI生成的Gaming:1测试配置（显存1000kHz、核心0、原VF表、锁频null、其他高影响字段Keep）重现同一“使用预设”入口；只两条显存Applied（使用与1000→0恢复），**SetPerformanceModeCommand为0**。中间GPU页Confirmed、memory归属PresetUse，NativeModeApplyState仍SubmittedUnverified；原厂DLL独立确认1000→0、核心0，原曲线/CPU/模式/灯光保持。
- UI异步应用快照早于指令完成，初次立刻读取日志未出现文件；未重启/重复下发，后续同一操作的pre-restore状态确认完成。另一次helper因新host尚无readback文件在预检失败，修正Test-Path守卫后才触发UI；不是产品错误，不混算实际操作。
- 已受控停客户端/host，恢复被测试改动的GPU JSON与preferences；10份原JSON/BAK哈希全部一致。冷启动清掉测试目录缓存，复用原隔离journal前验证身份、Current.Fields空/Unresolved空，无重放。21:48新鲜GPU0/0、CO=-50/原曲线，其他配置无差异、新host命令0，109Stopped/Disabled，全follow/adaptive关。
- 当前host40284：`C:/Users/Administrator/AppData/Local/Temp/XisuraGpuPresetModeFixRestoredHost-20261016/bin/ManualHost/release_win-x64/ManualHost.exe`；客户端41320：GpuRangeFinalCandidate原路径。隔离持久日志仍在GpuJournalHost原out/gpu-recovery-session/20261016-memory-roundtrip，未删除/换空。
- 证据 `C:/Users/Administrator/AppData/Local/Temp/XisuraGpuPresetModeFix-20261016/`：candidate-start、UI操作、before-use、ui-pre-restore及-oem、ui-hardware-restoration、original-config-restored、final-restored-readback/verification。原配置副本及测试配置保留供复核；当前host/完整构建为后续验收回退保留，历史被拒清理未重试。未安装发布；GPU随模式/节点实窗编辑、负载稳定性及总账其他缺口继承。
