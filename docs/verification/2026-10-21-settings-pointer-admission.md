# SET-04／SET-02 指针验收准入

2026-10-21；只读源码／历史附件与微软文档审计。未运行GUI、鼠标、候选进程、硬件、构建或测试；只新增本说明，未改生产及原配置。

结论：**SET-04尚未找到可证明区别于旧失败方法的新可靠指针通路。SET-02的SendInput与旧程序设尺寸确实不同，但只是待验证候选；在当前共享桌面无法保证输入始终只落到自有HWND时同样不准入。当前两项均不执行，保留用户末验。UIA不能替代真实拖动证据。** 不将方法候选记为已通过，不修改集合或合成业务事件冒充拖拽。

## 旧证据与失败边界

| 项目 | 已定位原件 | 能得出的结论 |
| --- | --- | --- |
| SET-04 | `docs/verification/2026-10-12-capability-closure/quick-menu-ui.md:13` | 注入拖拽未改变排序，同一输入方式点击勾选框也未生效。说明该轮输入链未获有效证据，不能断言产品拖拽坏了；报告没注明具体注入API、前台、完整性或坐标，因此不能认定根因是UIPI／DPI／WinUI不接受。 |
| SET-04原脚本追溯 | 检索当前项目／验收脚本、C: Temp、相关Codex历史会话引用；未找到可绑定该轮拖拽的原脚本。 | 当前 `tools/Capture-ExistingWindow.ps1:32..33,83..94` 使用 `SetCursorPos+mouse_event`，但没有证据将它绑定旧拖拽。不能据此声称旧轮没用SendInput；也不推断原件不存在。不得用“换成SendInput”包装成已证新方案。 |
| SET-02 | `C:/Users/Administrator/AppData/Local/Temp/XisuraWindowSizeReopen-20261020/confirmation-menu-ready/Test-SizeReopen.ps1:19..20,50..52` | 原轮通过 `SendMessage(WM_SIZING=0x214)` 约束RECT，再 `SetWindowPos` 调整外框；没有鼠标边沿拖动。原保存／重开已通过，无需重跑此方法。 |

## 当前WinUI实际路径

- `QuickMenuEditor.xaml:28..37` 的ListView设置 `CanDragItems=true`、`CanReorderItems=true`、`AllowDrop=true`，绑定 `DragItemsCompleted`。`.xaml.cs:103` 从 `PreviewItems` 计算布局，再 `WithReorderedEnabled` 保留隐藏项位置。必须由真实输入触发原生重排；直接改集合、调用该handler或UIA改Value均不等价。
- `PrototypeWindow.xaml.cs:314` 的原生 `WM_SIZING` 钩子约束比例；`:504` 在正常保存时按当前窗口DPI将客户区转换为DIP。要补的是按下边沿→连续移动→释放的系统resize过程；UIA `Transform.Resize`、SetWindowPos或手工发WM_SIZING都只重复已证程序尺寸路径。
- 微软 [UIA DragPattern](https://learn.microsoft.com/en-us/windows/win32/api/uiautomationclient/nn-uiautomationclient-iuiautomationdragpattern) 只提供IsGrabbed／DropEffect／GrabbedItems查询，没有BeginDrag／Drop方法；可辅助观察，不能启动拖拽。[TransformPattern](https://learn.microsoft.com/en-us/windows/win32/api/uiautomationclient/nn-uiautomationclient-iuiautomationtransformpattern) 的Resize也不能补真实边沿手势。

## SendInput最小候选及硬门槛

这不是可直接运行的验收脚本。root若将来取得旧SET-04输入原件并证实它不是SendInput，或仅处理SET-02，可在以下门槛全部成立后评估单次受控试验；不以反复变换坐标／延迟试错。

1. 只接入root独占候选。绑定已知exe路径、PID、出生FILETIME、自有顶层HWND及UIA根ProcessId；每次取元素都从该根搜索。`IsWindow`、`GetWindowThreadProcessId`、进程出生、可见／非最小化、`GetForegroundWindow`均须仍匹配；不按窗口标题或“首个同名进程”猜测。前台不符即停，不改前台锁策略、不点外部桌面、不用第三方窗口激活。
2. 保留原偏好字节／SHA及准确窗口外框、客户区、DPI、工作区、记忆开关和布局。仅同一显示器／DPI，目标及整条路径在自有可见窗口／工作区内，无遮挡／其它进程popup；每个目标点 `WindowFromPoint` 必须归属该PID并回溯到约定HWND。SET-02按下点还须用只发往该HWND的 `WM_NCHITTEST` 读到约定resize边沿，不能靠边框偏移猜测；目标向内小幅移动，避免吸附／越屏。
3. 控制器与目标处于允许的完整性关系、同交互桌面，当前没有用户按下的鼠标／修饰键。微软 [SendInput](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-sendinput) 受UIPI约束；失败返回值不能单独证明UIPI。它没有目标HWND参数，**前台／命中预检不能消除检查后焦点改变的竞争**。若root无法保证本点期间桌面独占及无外部前台变化，不发任何输入，保留末验；不以这些检查宣称绝对隔离。
4. 概念最小序列：`MOVE(source)` → `LEFTDOWN` → 超过系统拖动阈值的若干连续 `MOVE` → `LEFTUP(target)`。使用正确本机位数的 `INPUT/MOUSEINPUT`、`cbSize=sizeof(INPUT)`；屏幕物理坐标按虚拟桌面归一化为0..65535，移动带 `MOVE|ABSOLUTE|VIRTUALDESK`，不混用DIP、相对加速度或 `SetCursorPos+mouse_event`。需要保留每段move时可用 `MOVE_NOCOALESCE`；不是只在首末点跳转。每批 `SendInput` 返回数须等于请求数；完整返回仍不代表WinUI已成功处理。依据 [MOUSEINPUT](https://learn.microsoft.com/en-us/windows/win32/api/winuser/ns-winuser-mouseinput)。
5. 全程监测同一PID／出生／HWND／DPI及前台；失配、输入未全接受或出现外部交互就停，不继续目标点击。不能将无条件全局LEFTUP／ESC作为安全finally：它也可能落到外部窗口。开始前必须已有能确认释放只作用于该受控交互桌面的清理条件，否则不开始按下。禁止为规避此门槛禁用用户输入、锁光标、改系统桌面／DPI／窗口策略。

## 单点验收与准确恢复

- SET-04仅在新输入方案获准后：原布局快照→UIA在自有编辑器隐藏一项→真实拖动其余一项→重新显示→核对可见顺序、隐藏项原位置、保存／正常重开；随后用原UI／可靠原配置恢复并独立核SHA，主菜单与快捷台不得相互污染。勾选／保存本身已有证据，不重复旧矩阵；拖动无效果即保留待验，不改生产重排实现来配合观察器。
- SET-02只补真实边沿手势：开启原记忆选项→在原屏幕小幅拖动→独立取外框／客户区和DPI→正常退出／重开核对尺寸。核完立即恢复原开关、原准确尺寸、原偏好字节；若不能保证回退或存在当前未决会话，先停。配置恢复不能在活跃客户端随后覆盖写回的情况下仅比较瞬时SHA。
- 默认优先使用不连接硬件控制的候选环境，普通启动、真实页面入口；不得为了设置页指针验收新建硬件恢复负担。若使用root已有真实会话，先满足其正式退出全部恢复门槛。仅保留本点必要证据在C:，删除自建无用临时文件，不触碰旧附件／原件。

本轮未解决的依赖是SET-04旧输入原件及两项严格目标隔离的实际执行条件，不是新确证生产缺陷。没有这些条件就由用户最终确认真实拖动，不再复跑旧失败方法。
