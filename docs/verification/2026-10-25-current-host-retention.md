# 当前正式 Host 存活观察（2026-10-25）

## 结论

这是在旧 GUI 仍运行、没有有效新 session 的条件下，对原会话保护行为的现场证据。它证明当前正式 `Jiaolong.Service.exe` 能启动并 Ready、完成真实 IPC 握手及只读 `getDeviceState`，在 12 秒观察窗内与旧 GUI 共存，随后经 stop marker 正常退出（exit 0）；不证明强制只读、底层零写入、托盘退出完成或旧状态恢复。

## 观察记录

首轮 `host-retention` 的观察器用未排序 hashtable 组成 IPC frame，导致 `kind` 未作为首属性，System.Text.Json 无法识别判别符并读到流末尾。该错误来自观察脚本，不是产品缺陷。Host 仍经正常 stop marker 退出 0；前后 17 个受保护文件及 CPU、灯光、模式、Quick Settings 对比均一致。修正版使用有序字典后，`host-retention-corrected` 完成目标观察：

- 正式服务进程 `Jiaolong.Service.exe` 实际启动，日志报告 Homepage hardware state `Ready`；Hello ACK 返回真实 service instance ID `5fbe3012-1159-4845-ae98-3bfa0c24c3f3`。`getDeviceState` 返回 `success`。
- 旧 GUI PID 42220（出生时间戳 `134373220231064555`）在观察期保持运行；查询后继续观察 12.013 秒。期间无 control request；未启动新 GUI、未发 Begin/Configure/End 或 RM shutdown。随后只写 stop marker，Host exit 0。
- 前后两次新鲜只读 capture 的比较：CPU 完整对象、灯光、模式、Quick Settings 均相等；PPT 前后均为 120，GPU core/memory offset 均为 0，VF 点 127 为 0；17/17 个受保护文件哈希匹配。
- 当前观察值仍为 PPT 120、键盘灯 `#7200FF`；与旧 capture 的 65、`#FF7F00` 不同，尚未处理差异。观察证明共存期间值未变，不证明恢复到旧 capture。

原始记录位于 `C:\Users\Administrator\AppData\Local\Temp\XisuraV35LifecycleAdmission-20261024\host-retention` 和 `...\host-retention-corrected`；观察器源脚本为同一目录的 `Observe-CurrentHostRetention.ps1`。记录包括两轮 `result.json`、`comparison.json`、修正版 `hello-ack.json`、`home-state-response.json`、`live-result.json`、`host-process.json` 与 `host.stdout.log`。

## 边界与未完成项

本次没有硬件写命令，也没有新 GUI、Begin、Configure、End 或 RM 关闭请求。只能据此报告已观察到的原会话保护行为，不能声称启用了强制只读、证明零底层 IO 写入、完成托盘退出或完成状态恢复。

源代码和二进制未变；未重建，也未重跑已通过的 10 项方法。整阶段 4 仍为 0/6：旧 Active 收尾、最新 GUI 实际运行及逐槽效果恢复仍未完成。
