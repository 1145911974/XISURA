# 基础快捷项验收

用户最新授权：基础项由AI使用不影响正常使用的方式自行验收，不再逐项请求人工。优先只读、隔离及不打断使用的可恢复验证；性能写入、睡眠、显示切换、游戏/跑分/轨迹等原禁止项不变。不在用户使用期间中断网络、屏蔽实际输入或禁用正在用的指针；未测实物不能用纯逻辑测试冒充通过。

## 已有实物证据

- 主页快捷菜单“背板灯”：用户关→开回复“无问题”。本轮SetQuickSettingCommand日志均Applied，19:28:26新鲜读回Logo开，Balanced/Fixed/#CCFF00/亮度3/速度1保持，两份原配置与原备份哈希一致。按用户反馈及最终读回通过，不将缺参数的通用日志逐条推定为特定开关。
- 主页“Win键”：用户确认关闭时单按左Win不打开开始菜单、开启后可打开、Esc收起且最终开启。该路径使用客户端本地键盘锁，不发服务硬件请求；用户实物通过，后续只读检查最终UI状态。
- 当前客户端17380：`C:/Users/Administrator/AppData/Local/Temp/XisuraLightingRevisionCandidate-20261016/bin/Jiaolong.ControlCenter/release_win-x64/Jiaolong.ControlCenter.exe`。临时host30076：`C:/Users/Administrator/AppData/Local/Temp/XisuraLightingNativeReadHost-20261016/bin/ManualHost/release_win-x64/ManualHost.exe`；109停止/禁用，全部跟随/调度关，无安装发布。

## 自主检查范围

- 已检查现有测试：触控板/Fn位反转、无线直接语义、旧快照与新请求顺序、Win键安装/卸载委托、Caps/Num虚拟键映射。Win测试注入假委托，其余纯状态/映射；不安装真实钩子，不注入按键，不切无线或硬件锁定位。
- 上述4组10/10既有离线回归通过，无新增测试或业务代码。命令：`dotnet test tests/Jiaolong.ControlCenter.Tests/Jiaolong.ControlCenter.Tests.csproj --no-restore -m:2 --filter 'FullyQualifiedName~HomeQuickSettingSemanticsTests|FullyQualifiedName~PendingQuickSettingStatesTests|FullyQualifiedName~WindowsKeyLockControllerTests|FullyQualifiedName~KeyboardIndicatorServiceTests' --logger 'console;verbosity=normal' --verbosity quiet`。既有PRI257/PRI263资源警告仍有，Debug输出已clean。
- 受进程路径保护的后台UIA只读快照显示Win键开、背板灯开、触控板开、Fn开、CapsLock关；未切前台或点击控件。前后命令日志、preferences.json、灯光存档哈希均不变。证据 `C:/Users/Administrator/AppData/Local/Temp/XisuraBasicQuickAcceptance-20261016/`；快捷Logo实物日志/快照在 `XisuraQuickLogoAcceptance-20261016/`。
- Fn/触控板真实行为、无线真实开关、Caps/Num实际输入等尚无本轮实物往返证据，继续留在总账，不因基础自验授权或离线绿色而提前关闭。
