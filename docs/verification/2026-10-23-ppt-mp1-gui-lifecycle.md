# PPT / MP1 当前电脑 GUI 与非零退出恢复

阶段4/7，CPU-12、CPU-16本轮可写GUI、归属及正常退出恢复通过；未做负载/稳定性，不安装发布。

## 范围

无新生产改动、构建或测试；复用PBO单元已通过9/9及实际启动的完整GUI、当前SMU互斥Service。启动前和事后核972依赖文件、823执行输入。仅在fresh Balanced、PPT120W、MP1温限99°C、CO八核−50、GPU127节点全零偏移、自动化/跟随全关、退出defaults=null、无未决且实际CPU温度≤75°C时准入。温限99不是实温；普通GUI提高参数仍遵守生产＜80°C门槛。

| 项 | 点A：GUI写入与立即准确恢复 | 点B：非原值正式退出 |
|---|---|---|
| PPT | 120→119、独立119后立即GUI120、独立120 | GUI119、独立119后立即TrayExit，End恢复120、独立120 |
| MP1 | 99→98、独立98后立即GUI99、独立99 | GUI98、独立98后立即TrayExit，End恢复99、独立99 |

两成功轮均按精确Name+Edit绑定可见可写输入，截图已查看。共6份GUI批journal：各仅对应Advanced.PptWatts或Advanced.Mp1TemperatureC，NativeMode=null，无基本温度墙/OEM/CO等额外字段；唯一owner为本session对应字段。每轮End同session Completed、6步骤全Verified、expected为119/98及target为120/99；模式owner/fields/未决/pending清空。没有触发EmergencyRestore，不扩大为故障fallback验证。

每轮独立完整前后controls、现存平衡Windows方案六索引、OEM配置相等，仅排除GPU观测时间与模式证据时间。PPT120、MP199、PBO1、八核CO−50、AC/DC4700、GPU零偏移、灯光#FF3F00/亮度3及其他设定保持。14用户配置字节不变、3恢复journal按正常链前进；准确17文件后边界保存，不回填历史journal。全部候选与IPC0，stop marker正常停服务。

## 保留的失败

- PPT首轮：脚本字符串替换误将复用GUI路径改为不存在的新目录。GUI未启动、无控制写；host正常停、独立前后保持。retry修正绝对路径，未重建候选。
- MP1首轮：目标写入后UI重排让观察器即时Find-Edit失败，未取得目标98的独立证据，不能算通过。finally GUI回99并独立确认，正式退出/完整后验通过。retry仅修观察脚本的有限等待/重新滚动，不弱化唯一Name+Edit、可见、可写、owner或独立值断言；正式成功点另有独立98证据。

父失败与retry原始日志、截图、journal、完整快照均保留；恢复和14配置保持已分别核验。无游戏/跑分/性能轨迹/睡眠/显示切换/安装/发布。旧PPT120→65及后续fresh120无中间归属证据，本轮未尝试解释或写回历史值。

## 剩余顺序

CPU-12、CPU-16和CPU-20当前GUI/归属/正常退出缺口已闭合，复用本轮证据，不重复。下一阶段4仅查能新增证据的SPL/OEM保存字节/CMEN准确恢复合同、Fan1060映射语义，再决定AUTO真实触发准入。独立复核确认Adaptive请求默认可能写原生模式，“只灯光/同模式”不足以开放真实触发；自动化保持关闭。SET04真实系统拖拽留用户，最终候选总验收及阶段6/7未完成。

缓存：`C:/Users/Administrator/AppData/Local/Temp/XisuraPptGuiLifecycle-20261023`、`.../XisuraMp1GuiLifecycle-20261023`。无本轮新编译输出需要清理；PBO/SMU此前自动策略拒绝的生成目录保留，不重试。index.csv为本单元附件SHA；previous-progress保存变更前快照。
