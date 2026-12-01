# EDC 实际界面：立即恢复及正式退出

2026-10-24 Asia/Shanghai，阶段4/7。CPU-15当前入口两点通过；复用[EDC软件单元](2026-10-24-edc-direct-scalar.md)同一最新GUI/host，无生产改动、重建或新增测试方法。不代表负载、全范围稳定性或全软件完成；不安装发布。

| 点 | 新鲜基线及操作 | 目标确认 | 立即恢复 |
|---|---|---|---|
| A | Turbo/EDC160000mA，GUI输入159.999A | 独立PM159999mA，唯一EDC字段owner | 同入口立即160A，独立160000mA，随后正式退出及完整后验通过 |
| B，A完整后验通过后的独立新会话 | fresh Turbo/160000mA，GUI159.999A | 独立PM159999mA，唯一EDC字段owner | 立即正式TrayExit，独立160000mA；同会话Completed，6步骤Verified |

每点准入均确认CPU≤75°C、八核CO−50、GPU127节点零偏移、全部跟随/自动化关闭、exitDefaults=null、无遗留owner/pending/unresolved、无其他候选/IPC。正常Windows RunAs，109旧服务未启动。每次独立新建读取器、检查PM540105，并读取EDC limit；不以界面或Applied证明硬件值。

每点CPU批仅`Advanced.EdcCurrentMilliamps`，owner仅`performance.edcCurrentMilliamps`，baseline160000/lastWritten159999；NativeMode=null，无TDC/VRM/PPT/CO/OEM别名写。A以try/finally立即准确恢复；B以立即正式退出作为此点恢复动作。异常路径仅允许同session owner/lastWritten及fresh目标匹配后的原值恢复；紧急路由MP1 decimal61=0x3D、整数mA、无fallback，两点均未进入应急分支。外部变化不覆盖。

两点各自完整独立controls、Windows方案/六索引及OEM前后完全相等，仅排除GPU及模式观察时间戳。14配置SHA保持，3原journal正常前进，不回填历史字节。B退出恢复EDC、CO、GPU核心/VF/显存及灯光6步全部Verified；session Completed，fields/native owner/pending/unresolved清空。候选/IPC为0。

972运行依赖、A821/B822执行输入逐项SHA保持。Root已查看A入口截图，EDC160A可见且启用；目标和恢复以journal及独立PM为证。Sol静态复核A/B执行与准备脚本，无must-fix；root统一硬件/GUI及完整后验。两点无报错；软件轮原RED及历史其他失败仍保留。

附件 `C:/Users/Administrator/AppData/Local/Temp/XisuraEdcGuiLifecycle-20261024`，每点原始目标/恢复时间戳、journal、独立完整状态、脚本、清单及root核验均冻结。最新17原件准确边界为其中 `exit-point/final-boundary.json`，不得再用软件轮或TDC边界回填。软件轮二进制仍保留供最终候选及必要回退。新EDC `artifacts/obj` 已检查为生成目录；删除请求被自动审批以 `blocked by policy` 拒绝，整条命令未执行，文件保留，禁止换工具/命令重试。

EDC/TDC当前入口不重复。下一SPL活动值/单位、保存F6及CMEN/ITSM/STSM完整逆操作，仅沿新增明确入口；未知6B不试调用、1060不无据重写。Fan、相关AUTO、SET04真实拖拽、逐核数值及70ID最终用户总验收仍待。
