# 模式展示同步顺序（2026-10-16）

用户确认主按钮已能切换实际模式，但模式/Logo和页面效果不同步，键盘切换后界面跟随仍慢。未把这条反馈当作所有切换及恢复通过；此前图标不再回默认、主页提示消失的验收保留。

## 原因与修改

- `PreviewModeVisuals` 原先先画用户选择，随后 `RefreshReadbackBranding` 又按旧读回画页面/Logo；此时 `isModeCommandPending` 尚未设置，新预览可以立即被覆盖。
- 结束路径原先先画 `state.Mode`，再按读回画另一模式；接口回执不等于独立确认时，`state.Mode` 仍可能是旧值。
- 新增仅供展示的 `requestedDisplayMode`，主页面效果/选中项/Logo/系统图标共用同一次模式解析。请求开始只调用共享刷新；结束清除待展示模式后也只调用共享刷新。未改变服务执行归属、验证等级、保存基准或任何硬件写入规则。
- 控制状态到达后，模式展示先于其他工作区重画，外部模式直接同步、不额外等待模式过渡；遥测回调不再独立更新主模式图标。现有鼠标过渡及减少动态效果设置继续沿用，不新增动画系统。
- 串行状态轮询节拍从500缩短到250毫秒；仍沿用控制门控，不并行叠加读取。完整硬件读取的耗时仍可能延长实际响应，不用隔离期限冒充实机延迟。

## 失败复现

- 待完成Office选择遭旧Turbo读回覆盖：预期Office、实际Turbo。
- 隔离命名管道的外部模式变化400毫秒期限未得到更新。该用例只改变假服务状态，未切换本机模式，也未记录性能轨迹。

原始只读现场基线：13:42:11为balanced（游戏）、Logo开。保留当前现场模式，不自动恢复早先Turbo。证据目录 `C:/Users/Administrator/AppData/Local/Temp/XisuraModePresentation-20261016/`。

## 验证与接续

- 两项复现修复前失败，修复后6/6通过、0跳过（约1.24秒）：待展示选择/完成后实际读回、展示优先于页面刷新接线、400毫秒隔离外部变化同步、250毫秒节拍、读回缺失时保留图标、主模式与均衡预设区分。共8项次。接线检查为源码合同，不冒充实窗动画证据；隔离更新期限不代表实机完整延迟。
- Release独立候选构建0警告0错误（约1分48秒）；Debug初次资源生成仍有既有PRI257/PRI263警告。测试Debug输出已clean；独立候选及证据供用户复验保留，未重试此前被拒的递归清理。
- 当前客户端PID **6624**：`C:/Users/Administrator/AppData/Local/Temp/XisuraModePresentationCandidate-20261016/bin/Jiaolong.ControlCenter/release_win-x64/Jiaolong.ControlCenter.exe`。旧PID9156核实完整路径后退出，后台PID27284保持，109服务仍停止/禁用。
- 13:46:48只读验证：balanced、Logo开，24份用户配置及指令日志哈希一致，新增硬件命令0，主页相关读回提示0项。没有自行切模式或恢复Turbo。
- 已请求用户本轮游戏→办公→游戏，观察选中项/Logo/页面是否同步；再看键盘响应，最后回到本轮游戏。早先原Turbo恢复仍未获确认，不将本轮游戏基线伪装为原始Turbo恢复。用户实窗同步和键盘延迟反馈仍待；异常即停止切换。

## 快捷键动画接续（13:55，以上状态由本节更新）

- 用户确认键盘切换界面几乎立即响应；同时报告快捷键无过渡动画、界面按钮切换实机约半秒延迟。按钮延迟仍未闭合。
- 原因：上一轮外部状态调用 `ReconcileConfirmedBranding(..., animate: false)`。仅改为 `true`，沿用统一展示入口、250毫秒串行轮询、现有过渡及减少动态效果设置；没有增加硬件写入或新动画系统。
- 修复前源码合同复现失败；修复后4/4通过：外部动画接线/页面刷新顺序、待切换模式共享、过渡中断及减少动态效果、减少动态效果不启动故事板。源码及隔离测试不能替代用户实窗验收。测试资源生成仍有既有PRI257/PRI263警告；Release构建0警告0错误，Debug输出已clean。
- 新候选PID **10848**：`C:/Users/Administrator/AppData/Local/Temp/XisuraHotkeyMotionCandidate-20261016/bin/Jiaolong.ControlCenter/release_win-x64/Jiaolong.ControlCenter.exe`。旧PID6624核实路径后退出，后台27284不变；109服务停止/禁用，未安装发布。
- 13:54:28新鲜只读快照：balanced（游戏）、Logo开；24份配置及指令日志哈希不变，`executeCommand`保持23，主页读回提示0。没有代操作硬件或自行恢复Turbo。
- 原始证据 `C:/Users/Administrator/AppData/Local/Temp/XisuraHotkeyMotion-20261016/`；候选及证据供继续验收保留。待用户确认键盘动画与响应；半秒实机延迟、早先Turbo恢复及总账其余未完成事项继续保留。
