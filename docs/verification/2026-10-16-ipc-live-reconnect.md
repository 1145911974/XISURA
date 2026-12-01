# 候选客户端现场只读重连（2026-10-16）

范围：临时验收后台受控停启、候选客户端自动恢复；不代表全功能通过。全部硬件写入继续由用户操作，未安装或发布。

## 结果

- 原独立候选已能自动重连，但断线通知进入“操作未完成”模态框，恢复后仍驻留。现场读回恢复、弹窗不消失同时存在，不能只凭成功回包记整项通过。
- `HomeControlSession.ConsumeTelemetryAsync` 删除自动重试中的操作失败通知；页面继续显示连接状态，手动操作失败仍保留通知。未更改硬件命令、预设或跟随行为。
- 最终候选 PID **4808** 跨后台停启保持存活。后台 **27860→25672**；12:34:51 请求停止，12:34:54 请求重启，12:35:02 已写出第三次新鲜 `getDeviceState` 成功回包。期间未重开客户端。
- 修复后窗口由离线状态恢复到“接口读回 · 实际效果待验证”；UIA 未见“操作未完成”“硬件遥测连接中断”或“服务未连接”残留。
- 截至 12:35:05：IPC 只有 `getDeviceState`、`subscribeTelemetry`，无 `executeCommand`；23 份用户配置与一份指令日志 SHA256 全部相同。模式、强冷、快捷状态、MUX、CPU 调节、灯光及 GPU 偏移/曲线共 7 组读回一致。
- 新鲜读回：模式 turbo；灯光 Fixed、亮度3、#CCFF00、速度1、Logo开。保留现场原值，不据此定义出厂值。全部跟随、自适应及启动/唤醒灯光恢复继续关闭；安装服务仍停止/禁用。

## 测试与构建

1. 修改现有 `Session_reconnects_after_service_restart_without_replaying_saved_mode`，要求自动重连不产生操作失败通知，同时确认 `ReportOperationFailure` 仍通知用户。修复前该断言失败；删除自动重试通知后通过。
2. 重连、断开后原生句柄释放、静默握手超时、调用方取消共 **4/4** 通过，0 跳过（约11.45秒）。
3. Pkcs 更新后的有效签名、篡改内容拒绝、非受信签名拒绝共 **3/3** 通过（约2.27秒），仅隔离夹具，不写本机硬件。合计执行8项次，含一次预期失败。
4. 独立 Release 候选构建 **0警告、0错误**（约1分36秒）；临时后台重建 **0警告、0错误**（约12.46秒）。测试初次 Debug 资源生成仍有既有 PRI257/PRI263 警告，不能称全部构建无警告。

最终候选：`C:/Users/Administrator/AppData/Local/Temp/XisuraReconnectVerified-20261016/bin/Jiaolong.ControlCenter/release_win-x64/Jiaolong.ControlCenter.exe`。这是未安装候选；原 `release/1.0.110-candidate` MSI 仍不得使用。

## 依赖风险

`System.Security.Cryptography.Pkcs` 从10.0.10更新至10.0.13，保持 NuGet 审计开启。两份 Microsoft 公告均列出10.0.13为修复版本：[GHSA-2fmv-rv2c-59x7](https://github.com/advisories/GHSA-2fmv-rv2c-59x7)、[GHSA-846f-f764-76mx](https://github.com/advisories/GHSA-846f-f764-76mx)。

解决方案 `dotnet restore --force-evaluate` 成功、无警告；服务 `dotnet list ... package --vulnerable --include-transitive --no-restore --format json` 未列出已知漏洞。临时后台实际 DLL ProductVersion 为 `10.0.13+4099f83977f4d29604a9aeb971fb0a7bc1d5f699`。这只关闭上述应用依赖缺口，不声称本机全部软件无漏洞。

14份锁文件同步了该依赖及既有候选版本1.0.110的项目引用；未主动升级其他外部包。未更新系统运行时或已安装应用。

## 证据与接续

- 原始回执、控制快照、配置哈希、进程路径及 UIA：`C:/Users/Administrator/AppData/Local/Temp/XisuraReconnectAudit-20261016/round2/`。`before.json`、`after.json` 与 `receipt-after-restart.json` 对应上述验收窗口；后续用户手动写入不得混算为该窗口的自动重放。
- 临时后台 `SESSION/Program.cs` 仅增加 `IFrameCodec` 委托观察器：覆盖单一 JSON 回执，计数请求与成功状态回包，不生成遥测轨迹或硬件指令。原程序备份在审计目录 `Program.before.cs`，22份原配置备份继续保留。
- 下一项：用户手动验收灯光 Logo 开→关→开；尚未收到目视及恢复反馈。其他 CPU/GPU/风扇/自动化/UI/安装缺口沿用主账本，不扩大已通过范围。
- 全部达标且用户验收前，不安装、不发布。此前清理被策略拒绝的旧候选目录未触碰。
- 两个测试项目的 Debug 输出已通过 `dotnet clean` 清理。尝试清理本轮新候选的已确认生成 `obj` 及重复项目输出时，自动审批返回 `blocked by policy`，未给详细原因；整条命令未执行，未换方式绕过。新候选目录暂留，主客户端输出用于后续手动验收；审计证据、临时后台、原配置备份用于复核及恢复而保留。
