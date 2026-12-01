# Boost与双侧核心停泊实际UI往返

CPU-06/18/19及LIFE4-04三个配置测点通过；不证明负载性能、续航、稳定性或电池供电运行效果。未运行负载、性能轨迹、睡眠或切换电源/模式；无新构建、安装或发布。

- 证据目录 `C:/Users/Administrator/AppData/Local/Temp/XisuraCpuWindowsLive-20261020/`。复用灯光修复后8产物和10源码绑定；仍为原20261016-memory-roundtrip恢复权威，前一会话Completed后才正常新捕获。
- 同一实际GUI30460，会话7e017ac0-6878-4262-9f5b-4fbdd7422bcb。每点重新独立powercfg读取当前方案及频率/Boost/停泊六索引，确认原值再写；每点独立确认并立即恢复，未积累改动。

| 测点 | 独立目标确认（本地时间） | 立即恢复确认 | 同时保持 |
|---|---|---|---|
| Boost UI开→关→开，双侧2/2→0/0→2/2 | 04:33:21.790 | 04:33:23.698 | 频率4700/4700、停泊100/17、方案 |
| AC停泊UI100→99→100 | 04:33:31.123 | 04:33:34.223 | DC17、频率4700/4700、Boost2/2、方案 |
| DC停泊UI17→18→17 | 04:33:43.207 | 04:33:46.656 | AC100、频率4700/4700、Boost2/2、方案 |

- 三点一次通过，无失败或退出兜底写入。最后正常托盘退出，原会话Completed、5步Verified、未决0/字段0；host正常停止exit0。
- 04:34:01完整独立只读后验零差异、十配置原哈希一致；CO8核−50、GPU核心/显存0/VF127全零、灯光Fixed橙/亮度3、模式及固件强冷保持，FanEC仍未知。全部候选/控制器结束。
- 入口：性能页BoostToggle；高级调校按需展开，两个停泊输入按独立名称匹配并滚动到可见位置。只输入本点数值，不使用预设或“使用均衡”。异常路径先同UI准确恢复，必要时同GUI正常退出恢复启动基线；本轮未触发该路径。

主要附件：`build.json`、`sources.csv`、`baseline-before.json`、`{Boost,AcParking,DcParking}-{before,target,restored,result}.json`、`exit-result.json`、`host-exit.json`、`stages-result.json`、`baseline-after-1.json`、`after-result-1.json`。

剩余：逐核非对称CO、其他已读CPU高级数值、全部跟随停止、灯光渐变/常亮继承速度退出、未知风扇；禁止项继续留用户最终确认。阶段4整体未通过。
