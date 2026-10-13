# 设置页诊断包实窗验收（候选 UI + 已安装 1.0.109 服务）

2026-10-13 13:43–13:51 北京时间，MRID6-23 / V39，仅主屏，客户端原先未运行。候选 UI 从 `codex/read-only-field-clarity-110` Debug 构建（0 警告/0 错误）并以 `--accept-page=Settings` 启动；服务仍为已安装 1.0.109，PID 5468。启动前只读检查旧 `last-applied-controls.json`：保存的灯光与当前值不同，但启动恢复仅允许已确认的模式命令，旧记录没有模式确认字段。实机启动后模式、灯光、GPU 偏移与曲线、偏好/恢复文件哈希和服务 PID 均未变化。

通过 UI Automation 展开“设备与服务”，点击“导出诊断包”，在 Windows `FileSavePicker` 指定 C: 用户 Temp 新文件并保存。界面显示“诊断日志已导出”，按钮重新启用。生成的 ZIP 为 88,627 字节，SHA-256 `D147450966F1E82467F440B563397F66BD77D4C1FEA854510BA1D3A07325813B`；16 个条目可打开，除校验表本身外 15 个条目的 SHA-256 全部匹配，所有 JSON 条目可解析。导出后未发现本轮新增的客户端组合临时 ZIP 或服务暂存 ZIP。

包内 `service/telemetry-60s.json` 含 54 个样本，跨度 58.04 秒，最大间隔 1,237 毫秒，无超过 2 秒间隔。**这只证明客户端连接期间的已安装 1.0.109 采样**；客户端关闭时的独立留存修复仍只在候选源码，未安装实测。内容扫描未发现当前用户 SID 或 `C:\Users\` 路径；`support.json` 有一次 `Administrator`，位于 OEM 模块版本字符串 `ContainerAdministrator`，不是当前用户路径。该扫描不构成全面隐私审计。

客户端通过托盘“退出”正常关闭。退出后模式安静、自适应关闭、GPU 核心/显存偏移 0/0、GPU 曲线哈希 `8D01F6D05CFF5B89868521B6C4CB00FC7A47F4FB804E556E296F7BFC63975027`、灯光值、偏好/恢复文件哈希和服务 PID 均与启动前相同。未做游戏、睡眠或灯光目视测试。

本轮 ZIP 位于 `C:\Users\Administrator\AppData\Local\Temp\XISURA-acceptance-b7471e38b29049c2a6c5a1c70c4e04f1.zip`。自动审批审查以“blocked by policy”拒绝删除该已核验的生成文件，故暂留 C: Temp；不要将其提交到仓库。覆盖已有目标文件的**实窗**行为、服务断开时的离线完整包、候选服务独立留存和最终安装版导出仍待验收。
