# CO 逐核数值：实际入口与退出恢复

2026-10-24，阶段4/7。CPU-08此前未验的逐核数值入口两点通过；复用当前EDC候选，无生产修改/构建/新增测试方法，不重复全核或编辑方式单点。不代表负载稳定性、BIOS旧值恢复或整机全部通过。不安装发布。

| 点 | 新鲜基线/目标 | 立即恢复及独立证明 |
|---|---|---|
| A | Turbo，八核−50；GUI逐核设置→核心1→核心偏移−49 | 仅core0−49、其余7核−50；立即同入口−50，独立八核−50。恢复试前编辑方式后正式退出、完整后验通过 |
| B，新会话 | A完整后验通过后fresh八核−50；同入口核心1−49 | 确认目标后立即正式TrayExit，独立八核−50；同session Completed，5步骤Verified，完整后验通过 |

每点均确认温度≤75°C、AC、完整8核硬件基线、exitDefaults=null、GPU127点零偏移、全部跟随/自动化关闭、旧会话Completed/无归属未决/无其他候选IPC。实际当前电脑入口，非预设编辑；曲线方式选择不写硬件。Root已查看真实逐核入口截图。

实际CPU batch只有一个Advanced.PerCoreCurveOptimizer计划，目标字典严格`{0:-49}`；无全核值、其他高级字段或NativeMode。唯一owner `performance.negativeCurveOptimizer`，BaselineDetails完整8核−50，LastWrittenDetails完整core0−49/其余−50。独立新建读取器的逐核getter核全部核心；恢复亦核八核，不以界面回显或Applied代替。

A try/finally紧接原值恢复。B退出是该点的立即恢复动作：CO、GPU核心/VF/显存及灯光5步Verified；会话Completed，fields/native owner/pending/unresolved清空。异常路径仅在同session、已知lastWritten及完整fresh目标匹配时允许恢复所测核，外变拒写；本轮未使用应急分支。两点运行结果均无Failure/RecoveryFailure。

完整独立controls、Windows方案/六索引与OEM前后相等，仅排除GPU/mode观察时间戳。14配置SHA保持；3真实journal正常前进，不回填历史字节。每点972依赖/822执行输入SHA保持；源811构建输入复用未改。结束候选/IPC0，109服务Stopped/Disabled。

Sol仅只读复核派发/首基线/恢复源码及A/B脚本，无must-fix；root执行所有硬件及后验。初次纯文本准备因缩进锚点不匹配ValueError，发生于runner生成/启动之前，未接触硬件；失败记录保留，修正后冻结脚本清单。未把准备错误改写为全程无误。

附件：`C:/Users/Administrator/AppData/Local/Temp/XisuraCoPerCoreGui-20261024`，保留每点目标/恢复时间、journal、独立状态、截图、脚本及root核验。最新17原件边界为 `exit-point/final-boundary.json`；旧EDC边界仅历史。未产生新build/obj；当前EDC二进制及冻结证据保留供最终候选/回退。此前EDC obj清理自动拒绝，未重试。

并行SPL来源查新限4个网络请求：RyzenAdj固定`5775fc3e…`和ZenStates-Core固定`869b7e8…`对默认master均identical/ahead_by0；无新增单位/getter/逆操作。结果来自子代理，未冻结原始HTTP返回，非默认分支未查；不将负搜索当成协议不存在。未知6B不调用、1060不无据重写，SPL/Fan/相关AUTO保持待验。

下一按70ID补GPU-02当前驱动支持范围显示的只读准入，复用既有偏移/恢复结果，不扩大滑杆或重复调偏移；再核HOME-06/07可独立验收范围。SET04真实拖拽、最终候选及用户总验收保留；禁止项目不转交用户执行。
