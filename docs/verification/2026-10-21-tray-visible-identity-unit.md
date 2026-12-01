# SET-03：真实托盘图标样式与恢复

结论：当前Gaming／NativeBalanced下，探索→经典→探索的实际托盘图标已由root看图确认，偏好原字节恢复。只关闭SET-03此前“截到上箭头、无法观察应用图标”的缺口，不代表其它模式／DPI／最终安装版或完整阶段4通过。无生产代码修改、构建、模式切换或参数调节。

缓存：`C:/Users/Administrator/AppData/Local/Temp/XisuraTrayIdentity-20261021`；最终实际轮为`connected/`。此前错误截图与[旧结论](2026-10-20-tray-style-scope-assessment.md)不改判。

## 真实观察方法及结果

旧Shell_NotifyIconGetRect可返回系统任务栏上箭头的位置，不能据有矩形／SHA不同称已验图标。本次在当前可见overflow窗口中定位唯一UIA `Name=蛟龙控制中心`、`AutomationId=NotifyItemIcon`、`Class=SystemTray.NormalButton`的按钮，从该按钮实际边界捕获；每次记录GUI进程路径／birth、元素RuntimeId和可见边界。最终三图均60×60，root已直接查看：

| 图片 | 实际所见 |
|---|---|
| connected/style-before-named-tray.png | 原explore，橙色波形 |
| connected/style-other-named-tray.png | classic，橙色盾形 |
| connected/style-restored-confirmation-named-tray.png | 恢复explore，橙色波形 |

单次往返后立即恢复原样式，偏好文件SHA与`preferences.before.json`相同。截图存在背景／绘制差异，整图及中心像素不完全相同；`tray-pixel-comparison.json`原样保留，未把整图SHA相等当恢复结论。依据是准确样式偏好、真实命名图标可视形状／颜色及独立后验。

## 观察器失败保留

1. 初轮用固定overflow窗口类名未找到图标。改为枚举当前可见overflow窗口后定位命名按钮；原零匹配JSON保留。
2. 普通只读host的模式读取ReadFailed；管理员只读host虽能读Balanced，客户端ReadOnly状态仍按既有逻辑显示固定品牌。两轮未改样式，均正式退出、17原件不变，不作为模式样式验收。
3. 正式候选往返中，恢复截图正遇到系统面板收起，`Test-Style.ps1`报 `Expected one named tray icon, got 0`。原`style-result.json`仍Failure非空；当时样式与偏好已恢复。只重新打开面板、补拍恢复图，不再次切换样式，不能称原观察脚本通过。
4. 普通令牌查询管理员只读host时Path为空而birth一致，停止helper保守拒绝；随后标准RunAs在原PID／birth／path匹配后正常停止，未放宽身份检查。

## 正式候选与后验

- 新鲜独立试前：Balanced，8核CO−50，GPU core／memory／VF127均0，OEM core／memory0，灯光Fixed／#FF3F00／亮度3／速度1；无设备退出覆盖、跟随／自动化关闭。原值与退出目标一致才进入正式候选。
- host40396，GUI24804，原session `f7694fad-b4bb-4e83-8847-2ce54bb9bbf2`。只切本地LogoStyle，读回原生模式前后Balanced；正式退出前current字段／未决／native与Windows owner均空。
- 正式托盘退出observer exit0，GUI消失；同session Completed，原baseline／设备／进程身份保持，5非空步骤Verified／gpuReady，归属与未决0；原host正常停止。
- 独立后验exit0：CPU完整状态／8CO、模式、灯光、strongCooling、fan plan与quickSettings相同，Windows方案相同；GPU可编程偏移／电压节点／其余字段相同，签名OEM稳定字段相同。
- GPU snapshot仍有6个节点baseFrequencyMhz与时间1项变化，原差异留存；不称全snapshot零差异、不写硬件补偿。风扇未知字段不据此称通过。
- 最终离线`Verify-Offline.py`：709输入、9产物、14原配置、E-1802..2414共613旧冻结证据SHA零错；该脚本不启动进程／访问设备。全部候选／后台与后验进程已结束。

用户随后要求不影响正在玩的游戏：已写EXECUTION-RULES，停止后续候选／GUI／硬件／构建及高负载测试，仅做本轮轻量离线比对、记录和附件登记。V39来源清单已去重：现有目录两包是已证V33，不重下，不宣称新V39材料。无安装发布。

清理仅本轮无用参考渲染、非必要系统UI节点、重复目录HTML和空stderr，精确路径见`cleanup-result.json`；保留实际截图、失败与恢复、原文件／权威副本供验收及回退。附件索引在同cache。
