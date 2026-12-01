# 候选客户端只读现场重连（07:30）

**本项通过；不是调节或退出恢复验收。** 最新Debug候选PID34788/出生FILETIME134366668352155332，原进程跨只读后台17460→30336持续存活并重新连接。后台1收到该客户端124次读请求，后台2为227次；写入类请求0。候选正常响应，未检查可见页面/动画/按钮实物效果（窗口未作为可见主窗口呈现），不能扩大验收范围。

安全入口：新`tools/Xisura.ReadOnlyHost`直接使用Windows provider和**原**GPU journal；不注册自适应/灯光/进程恢复worker。外层只放行getDeviceState/getCapabilities/getSnapshot/getDiagnostics/subscribeTelemetry，拒绝写入、Begin/Configure/End。`ReadOnlyHomeHardwareProvider`再封锁所有Execute/internal CPU restore，mask全部Writable为false；Reinitialize只诊断，不调用真实repair。保留实时读值和身份。主程序原安装保持Stopped/Disabled；工具不是安装包。

本轮新鲜身份：MRID6-23 / MRID6_23_P_V39 / Ryzen7 7745HX / RTX4070 Laptop。07:26与07:27两次：

|字段|读回|
|---|---|
|模式 / MUX|Turbo / **Discrete（独显直连）**|
|CO|8核各−50，hardwareReadback|
|AC/DC频率上限|4700/4700 MHz|
|Boost / 停放 / PBO|2/2；100/17%；1|
|Windows方案|平衡381b4222-f694-41f0-9685-ff5bb260df2e|
|灯光|Fixed、#3FFF00、亮度3、Logo开、速度1|
|GPU核心/显存|0/0 kHz|
|GPU V/F|127点：70点0、57点75000 kHz；**不是全零曲线/未认定官方默认**|

两次CPU完整调节读回、灯光、模式/MUX、GPU偏移及127点偏移完全一致；不比较动态基频。以上覆盖旧Hybrid/#3F00FF等旧“当前”状态，后续仍须按时效重新读。未切换模式/MUX/显示器、未写性能参数、未游戏/跑分/轨迹/睡眠。本机CO−30恢复配置尚不存在，未创建。

证据C: Temp `XisuraReadOnlyReconnect-20261017`：stage1/2-state.json、stage1/2-host.ndjson（含内核核验客户端PID）、client-process.json、reconnect-gap.json（旧host确实退出、同client出生时间）、reconnect-summary.json、final-boundaries.json。原GPU journal仍Fields0/Unresolved0，LastWrite22:28:10、会话文件不存在；原10配置哈希全部未变，不需恢复副本。

收尾：仅结束本轮创建、路径/PID/出生时间核验后的只读候选进程；只读后台经stop文件正常退出，三类候选/host剩余0。这是只读测试清理，**不是异常退出恢复实机测试**。安装前置仍未完成，禁止安装/发布。

离线：ReadOnlyHomeHardwareProviderTests 3/3，覆盖cap mask/实时读不变、直接及内部恢复零转发、取消、Runtime拒绝会话/写且不创建journal文件。工具构建0警告/0错误；diffcheck通过。证据CpuProtocolAudit根readonly-host-tests.log/readonly-host-build.log。

清理：工具bin/obj已确认是本轮新建生成目录且路径在项目内，删除被工具策略拦截，保留，未重试/绕过。读取证据及10份原配置副本留C:用于后续恢复验证/回滚；产品构建继续联调用，未知用户日志不删。

接续：跨Windows方案/特殊字段QS、原GPU/模式中断恢复、并发/风扇租约、服务重启旧会话与客户端重连状态；补齐后才以强制会话/进程worker候选实测正常/异常退出。全部功能总账继承，目标active。
