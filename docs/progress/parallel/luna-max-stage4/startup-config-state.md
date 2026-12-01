# 启动配置只读核对

2026-10-19 21:50主线程接手额度失败任务；未调用产品配置写入接口、未启动实际后台。
- 实际preferences.json：LightingRestoreAtStartup/LightingRestoreAfterWake=false；Performance/Gpu/Fan/LightingFollowPreset=false；AdaptiveModeEnabled=false；MinimizeToTrayOnClose=true。
- 十份配置与上一权威边界逐份SHA256相同，见CpuProtocolAudit/candidate-stop-boundaries.json。预设文件存在不代表启动会套用。
- 实际程序数据路径：C:/ProgramData/JiaolongControlCenter/adaptive-automation.json；configuration.enabled=false、recovery=null、ownerSid=null；不记录应用规则及用户进程内容。
- 上述自动化文件SHA256：852EFA95C13D0EA736A5095476A4D6A1ADFC49A2D667AF8DB55CAFDFC3BDF04F。
- ExitDeviceDefaultsStore读取LocalAppData/Jiaolong Control Center/exit-defaults/<设备键>.json；当前已知本机键46D5E620BA1DC0E490276400611EF4C302DAEE5609D132AAE74CCA8878DEAEB8对应文件不存在，−30覆盖未激活。
- ClientControlSessionLifecycle.StartAsync先Begin，再按返回设备键Load并Configure；未据此实际启动或确认硬件数值。身份、配置及参数在下一次实机操作前仍须鲜读。
