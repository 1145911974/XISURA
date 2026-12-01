# 灯光亮度实际UI与完全退出恢复

阶段4本测点通过；不代表全部跟随、渐变退出、实物亮度或整页最终验收通过。历史用户实物验收继续沿用，不重测颜色/Logo。没有安装、发布或驱动改动。

- 原失败目录：`C:/Users/Administrator/AppData/Local/Temp/XisuraLightingExit-20261020/`；最终确认：其 `confirmation/`。恢复权威始终沿用原20261016-memory-roundtrip目录，没有清日志、换epoch或未决时另开会话。
- 独立读数：验证当前嵌入清单签名、实际板号/BIOS及唯一WMI实例，独立进程用CIM和已签名协议read type250读取模式/RGB/亮度/Logo，不使用服务提交缓存。首次PowerShell程序集加载冲突属于观察脚本问题，未启动候选或写硬件；改用CIM后读数正常。
- 首次实际UI已设亮度2，但常亮请求Static与硬件Fixed不相等；恢复计划还把等级2编成百分比66，实际为67。退出误判Conflict，留在Closing，未通过。正常退出及finally重试先后超时，恢复出现延迟。04:05:50优先用已签名协议仅把亮度准确恢复3，独立确认模式2/RGB255,165,0/Logo1；原日志原样保留。随后同GUI正常退出重试成功，原会话6c2527df-73cd-4806-b998-770c22e2e149 Completed、5步Verified，host正常停止；完整后验零差异。
- 修复仅在服务比较边界统一Static/Fixed；已有有效BrightnessLevel决定冗余百分比，编译时与UI一致四舍五入。未知等级不补值；颜色、等级、速度、Logo仍精确比较；真实外部改变继续拒绝覆盖。
- 回归：新2方法，含等级1/2硬件读回及退出、外部颜色/等级冲突；已有灯光归属/整会话退出2方法、原灯光未决4方法，共8通过。红测先复现别名未确认；首版测试含全写计数/缺speed能力的假设，修正为只禁止灯光覆盖并补齐fake已支持能力。原红/中间失败均保留，不记为产品通过。
- 最终实际GUI25696，会话b074fdb7-e825-47b1-963c-02e4e6b1b44b。新鲜独立原值：Fixed、#FFA500、亮度3、Logo开；实际BrightnessSlider→2。04:17:54.991独立确认2，立即正常托盘退出，04:17:57.352确认原3，其他灯光字段保持。恢复由产品完成，确认轮未调用紧急恢复写入。
- 同会话Completed、5步Verified、未决0/字段0、host exit0。仅本点引起的IndependentLighting与last-applied记录按匹配原哈希备份恢复，改后文件及差异审计保留；04:18:11完整只读后验零差异、十配置原哈希一致。CO8核−50、GPU核心/显存0及VF127全零、模式/Windows/原强冷保持；FanEC仍未知。
- 本次服务源码改变后测试构建产生最新服务，其他产物复用；当前8产物见confirmation/build.json，10份源码绑定见sources.csv。后续保留必要运行产物、原失败、配置备份和恢复证据；没有额外打包。

主要附件：`lighting-{red-confirmed,final}.trx`（根目录）；confirmation下`build.json`、`sources.csv`、`lighting-independent-{before,target,restored}.json`、`lighting-exit-result.json`、`lighting-exit-client-session-recovery.json`、`configuration-restoration.json`、`stages-result.json`、`after-result-1.json`、`baseline-after-1.json`、`host-exit.json`。首次失败及emergency-lighting-restored.json位于根目录。

下一步：DC频率等独立可恢复点；全部跟随停止、渐变退出和未知风扇继续保留，阶段4整体未通过。
