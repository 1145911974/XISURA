# CO 单点及本机退出目标实机验收

阶段4 LIFE4-02/04/05/06、CPU-08/21 的设定值与恢复证据；不代表稳定性/负载收益或整个CPU页通过。

当前产物复用 `XisuraLifecycle-20261020/build.json`（8产物），无源码修改或重建。证据目录：`C:/Users/Administrator/AppData/Local/Temp/XisuraCoLifecycle-20261020/`。原恢复目录始终不变，旧Completed由生产Begin正式归档，无清空日志或替代epoch。

## 两个实际测试点

| 测试点 | 试前→测试→立即恢复 | 证据/结果 |
|---|---|---|
| 正式IPC全核单点 | 8核−50→−49→8核−50 | `Test-CoRoundTrip.ps1`、`point-result.json`、`target/restore/end-result.json`；真实客户端库/管道/托管会话，命令Applied；独立getter分别确认−49、恢复−50、End后−50。检测结束至独立恢复确认约383ms |
| 实际GUI按设备退出 | 8核−50→完整退出目标−30→8核−50 | `Test-CoExitDefault.ps1`、`exit-default-result.json`；公开Store临时保存本机设备键−30，实际GUI Begin/Configure捕获−30，正式托盘退出Completed/5步Verified，独立getter确认−30；随即通过正式IPC恢复准确原−50，再结束清理会话，独立复核−50，约1694ms |

设备键 `46D5E620BA1DC0E490276400611EF4C302DAEE5609D132AAE74CCA8878DEAEB8`，没有按型号或全局硬编码−30。测试配置文件原不存在；GUI捕获目标后即按自己保存的精确哈希撤销，最终仍不存在。清理会话仅在该设备本轮会话内显式配置退出−50，避免清理会话自身退出又回到其启动时−30；没有生成长期−50默认文件。

独立读回使用**当前**Service/Hardware DLL，新建只读 `PawnIoCurveOptimizerTransport`（write=false/read=true），直接读取八核SMU getter 0xD5；写入走正式IPC→生产控制器/0x06，不用私有写接口或旧ManualHost DLL。每点首次前值由服务耐久capture与独立八核向量共同确认；finally只在仍为本轮原值/目标值集合时写回准确原值，外改不覆盖，失败继续End原会话恢复而不另开会话逃避原未决。

GUI由管理员控制器启动（普通权限七页/托盘生命周期沿用前一单元）；没有点击性能页编辑器。−30退出后清理会话是合法Completed归档后的新会话，原GUI基线/退出计划均保留。当前完成证明的是SMU设定值及准确恢复，未运行负载、游戏、跑分或稳定性测试。

## 关联状态与文件恢复

- 正常停止正式host PID5048，exit0；退出/恢复记录Completed、五步Verified、Unresolved0/Fields0；无仍在调节的点。
- 首次完整后验因 `last-applied-controls.json` 改变而主动拒绝继续；这是实际GUI将旧Balanced模式缓存同步为当前Turbo，变化只有confirmedMode、mode命令及operationId，没有实际切模式。保留变化后的文件与逐字段差异。
- 使用已有、SHA256恰等于试前 `0CB8B533...80AEC0FF84E` 的原文件备份，在确认当前仍为本轮 `36ED6231...118CA665` 后，同目录临时文件原子替换回准确原字节；十配置最终哈希全部等于试前。首次File.Replace空备份参数在PowerShell绑定失败，原文件未变；随后校验同一个自有临时文件并Move覆盖，临时文件已消费，无未清理恢复文件。
- `baseline-after-2.json`、`after-result-2.json`：正常停host后管理员新鲜只读采集，CPU全调节状态/CO、Windows各方案、GPU完整偏移、灯光、模式、强冷/MUX与试前无差异。FanEC及基础SPL仍未知，不填默认。
- 配置、日志及原失败/恢复附件保留；当前候选供后续验收复用，不删除共享/未知继承产物。两个控制器、GUI与host均结束，109停禁用，未安装发布。

## 附件

- `before.json`、`control-execution.before.json`、`baseline-before.json`、`build.json`、`preflight.json/log`、`probe-inputs.csv`：原边界、可复用产物与入场。
- `host*-process.json`、`host-exit.json`、`host.stdout/stderr.log`、控制器进程/脚本哈希：真实Ready、PID/出生时间及正常停止。
- `session-before-point.json`、`begin/configure/target/restore/end-result.json`、`independent-*.json`、`point-timing/result.json`：第一点完整链。
- `exit-default-generated.json`、`exit-default-gui-active/completed/plan.json`、`exit-default-cleanup-*.json`、`exit-default-independent-*.json`、`exit-default-timing/result.json`：本机绑定、实际GUI退出及准确原值清理链。
- `last-applied-controls-after-gui.json`、`associated-config-differences/restored.json`、`capture-after-1-failure.json`、最终后验：关联文件变化、拒绝与准确恢复，不能略去首次失败。

新确证软件阻断：性能页 `OnLiveEditTimerTick/TryCreateDraft` 因SPL读数缺失整体返回失败，连已知CO/频率也不能独立编辑。不能用推荐值冒充当前值；Luna交付 `cpu-partial-readback-proposal.md`，尚未实现。下一步修此门槛、按字段显式Keep/Set验证，再实际界面验证；不重跑已过CO往返/绑定点。常驻−30配置仍未激活，最终启用另行登记；其他硬件/实物待验范围不缩小。
