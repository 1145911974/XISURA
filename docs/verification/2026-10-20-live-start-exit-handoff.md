# 正式候选启动、退出及重开交接

**已完成未调参数分支；阶段4整体未通过。** 当前产物 `C:/Users/Administrator/AppData/Local/Temp/XisuraLifecycle-20261020/build.json`；本轮服务4方法，客户端沿用CPU范围9方法及SET-04实际UI证据。实际启动生产Service/ControlCenter，没有安装服务或切换显示配置。

## 实际执行与发现

证据目录同上。原恢复权威始终为原 `20261016-memory-roundtrip` 目录，无新空日志或替代epoch。

1. 新鲜只读基线→正式host PID26432，Ready→客户端18992，Active会话 `61b72d32-1a8c-47a9-881e-55db12e279fe`。Turbo、8核CO−50、GPU核心/显存0及VF127全零、Fixed橙色亮度3/速度1；所有跟随/自动化关闭、退出−30文件不存在。
2. 正式X隐藏、托盘“打开客户端”恢复同一窗口及同一capture哈希；正式托盘退出，Completed，CO/GPU三项/灯光共5步Verified。
3. 正常停止host暴露缺陷：仅因读到原有StrongCooling=true，生命周期误派发ReleaseFan；provider已暂停，在 `ReleaseFanLocked:188` 首个检查抛 `hardwareAccessPaused`，尚未执行硬件写，原日志产生未决 `d4ac9473-c011-44de-a26f-9c0dcadffc80`。
4. 修正生命周期门槛：活跃本地风扇计划/owner/owned fan字段才触发释放；外部强冷标志单独存在不授予归属。原有已归属计划清理路径保留。红跑1失败→最终新1＋原3方法共4/4通过；原串行/重复/生命周期未决场景同测，未运行真实睡眠。
5. 只读诊断原未决，CPU完整调节状态、Windows各方案、模式、GPU偏移、灯光、强冷/MUX与试前无差异；FanEC仍未知。保留原失败JSON/日志/原基线，以源代码首行拒绝栈、无风扇归属/恢复收据、已完成会话和新鲜读回证明该单条操作NoMutation。一次性 `Correct-NoMutation.ps1` 先dry-run，后调用生产公开 `ControlExecutionJournal.SaveAsync(...pending:false,noMutation:true)`，只纠正此精确操作及误生fan页面状态；保留原epoch/generation/恢复作用域。未下硬件命令、未批量清未决、未恢复成空日志。
6. 修复后同目录重启正式host PID1180/Ready→客户端新会话 `ac64b9e9-ff61-4547-85a1-093386914412`；旧Completed由生产路径归档，当前新Active，设备键一致、默认覆盖仍null。实际七页导航均响应，无操作失败弹窗。
7. 再正式托盘退出：Completed、5步Verified→正常stop/exit0；原日志Unresolved0、Fields0、无NativeModeOwner/WindowsScope。停止后独立管理员只读采集再确认上述状态无差异、十配置未变；无残留候选/host，109服务仍停用禁用。

## 附件与限制

| 附件 | 作用 |
|---|---|
| before.json、control-execution.before.json、baseline-before*.json | 原配置/原日志及两次启动前新鲜基线 |
| host*-process*.json、host*.stdout/stderr.log、host-exit*.json、processes*.json | 进程身份/出生时间、实际Ready、故障栈及正常停止 |
| home.png、home-uia.json、home-verification.json、connected-*-uia.json、connected-pages.json | 实际连接窗口、7页仅导航；没有调参点击或预览数据 |
| tray-result.json、exit-*.json、session-active/completed*.json、exit-plan-*.json、completed-session-archive-1.json | 同会话托盘保持、完整退出及旧Completed归档/新会话交接 |
| shutdown-red/green/final.log、probe-build*.log、build.json、sources-final.csv、probe-inputs*.csv | 关键回归及必要构建；sources-final为构建后/第二次实机前冻结，不冒称构建前全量快照 |
| control-execution-failed-stop.json、diagnosis-result.json、baseline-diagnosis.json、correction-*.json、control-execution-corrected.json | 原失败不删；只读原未决诊断与单条NoMutation纠正链 |
| round-*-result.json、after-result-2.json、baseline-after-2.json、capture-after-2.log | 最终Completed/零未决和退出后独立只读一致性 |
| final-boundary.json、final-preflight.json/log | 同原权威路径的最新合法日志哈希（会话/归档已使旧哈希过期）、十配置保持、8产物/原权威/只读预检通过；冻结源码未变、候选进程0、109停禁用 |

`--capture-baseline` 原拒绝门槛保留。工具新增 `--capture-current-state` 只读诊断已有历史/未决，不创建会话、不调用恢复/命令，输出原未决ID并明确不认证恢复；不能用它绕过生产入场。正常后验调用另核Completed、匹配退出计划/Verified、所有归属及未决清空。故障期间诊断允许保留原单条未决读状态，未把可读当可接管。

临时UI检查器首次沿用离线断言而失败、后验脚本一次括号解析失败，均在实际动作前修正，不算产品故障或通过证据。首次后验拒绝“原权威未清”则是真实发现上述停止缺陷，保留失败文件。

本轮没有数值调节，准确原值保持；没有验证非零GPU官方复位、本机CO退出−30、已归属风扇在暂停后的释放、强制进程结束或全部跟随退出。风扇EC/基础SPL未知继续未知，实物/稳定性不可独立证明者留用户终验。下一步先确认CO/Windows数值点的准确恢复接口，再逐点小步/立即恢复；不重复本轮4方法及既过范围/设置矩阵。保留必要候选、日志、截图、备份及停止标记用于后续验收/回退。
