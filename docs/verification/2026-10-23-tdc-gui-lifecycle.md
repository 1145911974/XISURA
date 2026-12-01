# TDC 实际界面：小步调节、立即恢复与正式退出

阶段4/7；CPU-14当前TDC入口的配置写入、立即恢复及非原值正式退出两点通过。复用[TDC软件单元](2026-10-23-tdc-direct-scalar.md)的新GUI/host；无生产修改、无重建、无新增测试方法。未跑负载、游戏、跑分或性能轨迹，不宣称TDC全范围/稳定性已验或全软件完成。

## 实际两点

| 点 | 新鲜基线与界面操作 | 独立读回 | 立即恢复及确认 |
|---|---|---|---|
| A，当前电脑编辑 | Turbo，TDC108000mA；输入107.999A | 107999mA，23:42:55 | 同一入口立即输入108A；108000mA，23:42:59；随后正式退出/完整独立后验通过 |
| B，新会话正式退出 | A全部后验通过后重新捕获Turbo/TDC108000mA；输入107.999A | 107999mA，23:45:06 | 立即TrayExit；108000mA，23:45:07；同session Completed、6步Verified、完整独立后验通过 |

时间为2026-10-23 Asia/Shanghai。A、B各自独立会话，第二点不复用过期基线。每点准入检查：原会话Completed、无owner/pending/unresolved，自动化及全部跟随关闭、exitDefaults=null；fresh GPU127点零偏移、八核CO−50、CPU温度≤75°C，为恢复提高限值保留余量；无其他候选/IPC。标准Windows RunAs，不启动109旧服务，不更改UAC。

两点各自journal均只有`performance.tdcCurrentMilliamps`一个字段owner，基线108000、目标107999；CPU批只有Advanced.TdcCurrentMilliamps，NativeMode=null，不含VRM、EDC、PPT、CO或OEM调节。通过独立新建PawnIO读取器刷新PM540105核目标/原值，不能仅凭Applied或界面回显结案。

PointA的try/finally紧接准确恢复；确认实机已恢复后才记录完成，正式退出再做完整独立后验。仅A后验通过才准备B的新会话。PointB目标确认后立即正式退出，非原值退出是该点的恢复动作。异常finally保留正常退出和同session归属核对；独立值或owner不符不覆盖外部变更。应急恢复仅固定MP1 0x3C/mA无fallback；本轮没有进入应急分支。

## 完整后验与范围

两轮均独立比较全部controls、Windows六索引、OEM配置，除GPU观测时间及modeEvidence采集时间外与各轮新鲜基线完全相等；包括TDC108000、PPT120W、EDC160000、MP1 99°C、八核CO−50及Turbo。14配置SHA不变；3真实journal按会话前进，不回填历史字节。

B退出恢复步骤：TDC、negativeCurveOptimizer、GPU core/VF/memory及lighting全部Verified；同会话Completed，字段owner/原生模式owner/pending/unresolved为空。两轮结束候选/IPC0；109旧服务Stopped/Disabled。A与B分别972运行依赖、819/821执行输入逐项SHA保持。root已查看两张基线界面截图；图只证明入口可见，目标与恢复依据为journal及独立硬件PM读取。无窗口截图冒充负载效果。

Sol仅只读审查A执行脚本的单位/归属/立即恢复路径，未发现must-fix；root执行所有硬件/GUI及完整后验。B由root单独准备和核验，无并行硬件控制。

最新准确17原件边界：`C:/Users/Administrator/AppData/Local/Temp/XisuraTdcGuiLifecycle-20261023/exit-point/final-boundary.json`；旧TDC只读及CO边界均属历史。两轮没有失败结果、没有遗留恢复；前一软件单元的RED/夹具错误/观察脚本错误及11方法偏差继续保留，不改写成全程无误。

## 接续

CPU-14当前配置入口及恢复切片已过，不重复；最终候选/用户总验收待。下一CPU-15 EDC：先固定MP1 3D/mA与PM540105 slot61来源，fresh原始float/整数mA一致性准入；不把历史160001自动改成160000，不用界面四舍五入值当恢复原值。EDC仍只读，未给未知字段授权。SPL保存字节/CMEN完整逆操作、Fan1060、相关AUTO仍待且AUTO关闭；SET04用户实拖/逐核数值等未缩减。

附件：`C:/Users/Administrator/AppData/Local/Temp/XisuraTdcGuiLifecycle-20261023`，保留两轮原始journal/独立状态、必要截图及脚本；复用的软件产物留在XisuraTdcDirect-20261023。没有新构建中间物；此前清理自动拒绝的目录未重试。不安装、不发布。
