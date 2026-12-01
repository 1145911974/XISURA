# 阶段4新鲜只读基线：部分可读

2026-10-19 19:04:50实读，身份MRID6-23 / MRID6_23_P_V39 / Ryzen 7 7745HX / RTX 4070 Laptop。阶段4准备继续，**未满足开始调节/退出恢复的基线条件**。

已读：当前Windows平衡方案381b4222-f694-41f0-9685-ff5bb260df2e，AC/DC频率4700/4700 MHz、Boost2/2、停泊100/17。GPU核心/显存偏移0/0，完整127 VF点含57个非零点，原点逐一保存在baseline.json；不能误报GPU已为出厂全零或用全零替代普通测试恢复目标。

未知：整机模式/原生模式（MICommonInterface读失败）、逐核CO、PBO、键盘灯光、固件强冷；风扇依赖诊断显示当前探针目录缺DLL/driver，未初始化EC。未知不是实际值为0，也不能据历史−50/#3FFF00等填充。需要核对正式候选依赖与当前WMI读取；没有可靠全基线前不启动可写会话或调整值。

准确设备键两次只读一致。已生成本机−30退出目标候选文件device-exit-defaults-proposed.json，键绑定本次实读身份；只存在C:证据目录，未写入用户exit-defaults、未激活、未改变当前CO。其他设备仍不得使用此目标。

复用ReadOnlyHomeHardwareProvider，给Xisura.ReadOnlyHost新增一次性--capture-baseline入口；只Diagnose/ReadControlBaseline(includeCpuAdvanced)/ReadNativeMode/ReadWindowsPowerScheme/ReadDeviceRecoveryKey，不启动IPC、worker或会话，不调用Execute/恢复。输出CreateNew不覆盖；原日志有未决/字段或真实会话时拒绝。未知保留null。构建仅工具项目、现有已验Service依赖，不重复构建产品或新增测试矩阵；实际一次性采集完成是工具本次验证。

证据目录`C:/Users/Administrator/AppData/Local/Temp/XisuraStage4-20261019-1902/`：baseline.json、preflight.json、capture-process.json、capture.ndjson、before/after-boundary.json、设备绑定候选。工具构建日志在CpuProtocolAudit/stage4-baseline-host-build.log，0警告0错误。正式host仍未准备/启动。十原配置/原GPU日志哈希不变、无真实会话/候选/host、109停止且禁用。

执行错误如实保留：会话默认TEMP指向D:，首次启动材料落错盘，采集器C:路径守卫拒绝且未输出基线；本次精确生成的4个启动文件迁留C:后逐件删除，原D:任务目录非递归移除。随后发现PowerShell参数数组引号拼接拆项，第二次同样被入口拒绝；加括号固定4参数后只读采集成功。失败日志在C:目录wrong-temp-*与argument-failed-*，不冒充产品硬件故障。以后显式C:临时路径且进程TEMP/TMP固定C:，不依赖会话默认值。

下一步仅查只读访问/依赖缺口，补齐新鲜基线并验证准确恢复能力。实机写入仍由用户操作，现有读取不新增调参权限，不安装发布。
