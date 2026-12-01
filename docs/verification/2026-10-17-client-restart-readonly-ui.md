# 服务重启后的界面禁写（11:52）

源码及模拟管道验证，未部署或进行实机写入。

- ControlCenterClient向托管Home会话公开当前连接是否仍属于原服务实例，写帧校验复用同一判断。原实例绑定仍不因断线重置；实例变化/缺失时不自动Begin、不重放旧设置。
- RefreshState将这类连接中原Ready快照转为ReadOnly，禁用服务端可写能力及字段；保留模式、参数、监控、身份、AC状态、字段范围/来源/时间，保留本地Wi-Fi/蓝牙能力及原Unavailable原因。不修改接收快照，不回退默认模式。原服务非Ready状态及其通知行为保持。
- 既有主页/参数页/托盘通过状态和能力禁用控件；本轮未改XAML。抑制仅由实例失效引起的自动只读通知，不添加主页常驻提示；主动提交失效命令仍返回失败。传输层禁写继续防御刷新前的点击竞态。

扩充重启测试、新增缺标识快照测试先红，最终10/10：上述两项、主/peer实例绑定、旧协议只读、同实例重连、配置失败、生命周期启动/排空/退出重试和legacy重连不重放。使用真实临时命名管道+fake服务，无实机控制。WinUI及依赖编译、diffcheck通过；未启动候选做视觉/实机退出验收。

证据：C:\Users\Administrator\AppData\Local\Temp\CpuProtocolAudit\client-restart-readonly-{red,green,final}.log及client-restart-readonly-boundaries.json。11:52核对10原配置哈希不变、候选/host0、109停禁用，原GPU journal fields0/unresolved0/修改时间不变。修正边界脚本的JSON层级/空集合计数；未改原日志。测试GUID目录自行清理，删除已检查的空测试根被自动审批拒绝（blocked by policy），保留且不重试；必要C:构建/证据供后续候选集成保留。

仍待服务重启后的旧epoch恢复/新会话交接、模式副作用归属、复合预设/CPU未决、并发及完整候选正常/异常退出和全部用户验收。只读禁写不等于恢复完成；不安装、不发布。
