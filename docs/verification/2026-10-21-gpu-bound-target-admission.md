# GPU 单点：实时目标读取准入

2026-10-21；仅当前源码只读审计，未运行目标工具、产品、GUI、硬件、测试或构建；仅新增本报告。缓存：`C:/Users/Administrator/AppData/Local/Temp/XisuraGpuFollowBoundTarget-20261021`。既有GPU恢复边界不重审，不把本报告计为实机通过。

## 客户端调用范围

`src/Jiaolong.ControlCenter/Services/ControlCenterClient.cs` 当前路径：

- `:34` 构造仅选择pipe名称；`:49-78` Connect发送Hello、接收HelloAck并启动响应readloop，不发送控制命令。
- `:101-102` GetHomeState只调用 `getDeviceState`；`:190-218` 连接后发送该request并解析snapshot，不调用Begin／Configure／End或executeCommand。
- `:175-187,286-305` Dispose仅取消本readloop／关闭本pipe与同步原语，没有控制会话退出或硬件恢复调用。
- Begin另有显式入口`:121-122`，本方案不调用；不构造HomeControlSession，因而没有其Start／自动恢复／基线存储／Begin行为。

服务 `RequestDispatcher.cs:80-83` 把 `getDeviceState` 派发给GetHomeState。它仍包含硬件读取、诊断及外部模式观察，后台worker也独立运行；“只读request”不等于全服务零文件更新。只有原authority idle、自动化disabled／无recovery、无其它活动控制者的前提下，才可用它做本单元读取，不得用新probe掩盖后台旧恢复。

## 程序集与静态resolver

生产 `PresetCatalogController.cs:452-454` 的私有静态 `CurrentLogicalMode(HomeStateSnapshot)` 只解析传入snapshot：Confirmed execution取LogicalMode，否则Quiet→Office、Turbo→Turbo、其余→Gaming。该方法不实例化controller／session、不读写store、不调用UI。

当前该类型无静态构造／静态实例初始化；源代码搜索未发现本项目ModuleInitializer。仅加载已验证程序集、取得类型／方法并 `Invoke(null, snapshot参数)` 不构造App／Window或运行InitializeComponent。ControlCenterClient自身静态JsonOptions初始化是普通序列化选项，不初始化UI。

最小加载约束：

1. 新x64 PowerShell进程；从同一已验证产品目录按清单加载Contracts及ControlCenter，依赖解析使用本轮同目录已验证版本。保留各文件绝对路径／SHA；已加载同名不同路径／版本即拒绝，不用另一个旧bin的依赖补齐。
2. 反射同时限定 `Static|NonPublic`、方法名及唯一 `HomeStateSnapshot` 参数类型；有同名public实例重载，不能只按名字取method。method缺失／签名不符／TypeLoad失败即停止，不用复制resolver公式或new controller补救。
3. 只new ControlCenterClient；不new HomeControlSession／PresetCatalogController／UserPreferencesStore，不加载并实例化App，不执行旧Co/Gpu脚本顶层初始化。Dispose放finally，取消／超时／协议异常即失败，不把空snapshot当Gaming。

## 必须拒绝的目标状态

- snapshot或native未知，native非Quiet／Balanced／Turbo；ModeEvidence缺失、raw缺失、ParsedMode与controls不一致、证据时间不在0–1秒内。resolver的default Gaming仅是既有映射，不能把缺证据时返回的Gaming当准入。
- 非Ready、GPU调节能力不可用／只读、自动化Enabled或有未决恢复；已有native／fan／performance／lighting／Windows owner或旧未决，不属于本次干净单点。
- Confirmed execution的native与实际controls／新鲜证据不一致；错误／旧epoch execution不能用来保留旧logical身份。若服务随后把execution标Superseded而resolver目标改变，按新目标重新准备，不能沿用原槽。
- preferences缺失／不可解析／被并发改写；初始GpuFollow非false、其它已禁启动动作又开启。GPU槽按生产规则取 `GpuPresetSlots[logicalMode.ToString()]` 的1–3，否则2；不能从UI性能页槽、旧journal或旧静态配置猜槽。
- 最终GPU key／slot／schema／UserModified／revision／完整Payload或非空Settings与本轮准备文件不符。最终只允许memory Set−1000、其它6字段Keep；factory回填或旧baseline VF不得被认作等效隔离预设。读文件字节hash需与准备结果一致，读取前后变化即停。

## 停host／重启后的绑定规则

第一轮无GUI读取只决定待准备的logical槽，不提供最终写入租约。正常停止无控制会话host时，原authority必须仍idle；不能因probe Dispose就调用End／写Completed或改旧session。重启同一产品后 **ServiceInstanceId与硬件epoch变化是预期**，须记录新的HostPath／hash／birth／PID、握手身份和实时snapshot，不能拿第一轮epoch硬套新进程，也不能把不同client的ConnectionGeneration数字相等当同一连接。

普通GUI启动并建立真实Active session后，最后一次getter必须确认：

1. 当前host与预定产品／root一致，GUI session确属当前host／epoch／设备及该GUI进程；取getter请求前后同一握手ServiceInstanceId、同一ConnectionGeneration。GetHomeState可内部重连，代次改变即重新绑定，不能接受跨连接拼接的snapshot／preset。
2. 同一次有效snapshot经生产resolver所得logical及native，与已准备GPU key一致；真实prefs对应slot、准备文件revision／Settings全匹配。后来的实际GUI会话模式发生变化、连接重握、设备／epoch／power continuity变化、自动化启用或任何目标不一致，均拒绝点开follow。
3. 关闭探测连接与最后UI动作之间仍可能发生变化；执行前再核当前绑定，不把探测结果作为持久授权。产品已有enable代次／native／logical／连接守卫仍必须开启，不能通过工具直接Apply或改journal来绕过。

如果重启后live resolver与第一轮不同，停止并重新准备正确槽；不切整机模式来匹配预设，不复用旧Office/Balanced日志。若最后读取至UI动作无法保持目标一致，本单点不执行；保留失败证据、原配置与既有恢复约束。

结论限于客户端只发送读取协议、静态resolver不实例化UI及目标绑定准入。实际启用、GPU字段效果、正式退出及独立恢复仍需root本次真实证据；本审计没有调用setter或创建控制会话。
