# GPU 曲线编辑器实窗草稿验收（2026-10-16 21:58）

- 当前候选实窗，UI Automation 定向操作，无全局按键/鼠标注入。源码确认曲线修改调用 `MarkPresetDirty(submitLive: false)`；本轮在“当前电脑”编辑内存草稿，未保存、应用或恢复默认，无产品源码变更。
- 手动：选中节点偏移75→76→75MHz；输入201MHz被拒，保留76MHz。线性：控制点偏移0→1→0MHz。基础：可用目标2610～2750MHz，2625→2626MHz保持，状态为待应用。每次失焦提交并等待900ms后读取实际输入框值。
- 三入口与数值提交通过；基础编辑可能改变整段平台，因此未用“输入原频率”冒充完整曲线恢复。重开客户端丢弃所有未应用草稿，未重启后台或硬件。
- 21:58最终新鲜读回：127点原曲线完全一致，核心/显存0/0；CPU参数与测试前一致（CO八核-50、AC/DC4700），游戏/Balanced、Hybrid及原灯光常亮/#CCFF00/亮度3/Logo开/速度1保持。10份原配置哈希一致，后台硬件命令0，持久恢复Fields空/Unresolved空，109服务Stopped/Disabled。
- 临时最终核对脚本初次把模式证据的采集时间当配置比较，且空JSON对象`.Count`不等于字段数，误报失败；修正为比较实际模式字段、排除采集时间并计数PSObject.Properties后通过。该错误未产生硬件操作，非产品故障。
- 证据：`C:/Users/Administrator/AppData/Local/Temp/XisuraGpuCurveEditorUi-20261016/`，`draft-results.json`、`before.json`、`after-draft.json`、`final.json`、`final-result.json`、`final-config-hashes.json`；脚本/快照保留供当前验收复核。未生成构建、安装包或截图，无新增待清构建物。
- 当前host40284，路径仍GpuPresetModeFixRestoredHost原out；客户端已由41320换为**13028**，路径仍GpuRangeFinalCandidate原bin。持久journal仍复用GpuJournalHost原隔离会话，未清空/换新。
- 不代替实窗“应用调整”、曲线重置/预设跟随、负载稳定性或最终安装服务验收。用户禁止的游戏/跑分/轨迹/显示切换/睡眠均未执行；不安装发布，完整目标仍active。
