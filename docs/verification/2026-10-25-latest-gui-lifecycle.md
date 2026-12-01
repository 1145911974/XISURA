# 最新正式 GUI 生命周期观察（2026-10-25）

## 结果

最新正式 `Jiaolong.Service.exe`（PID 27932）与 `Jiaolong.ControlCenter.exe`（PID 10872）已在无启动参数、无 acceptance preview 下真实启动。新会话 `a2f5e2de-4a44-47bb-87ad-f1f781efa59c` 的 `exitDefaults=null`；Observe 和真实 TrayExit 均 `Verified=true`、`Error=null`。GUI 已正常 Exited；匹配 worker 会话为 Completed、全部步骤 Verified，Host 以 exit 0 正常停止。

正式 host 来源 1319 项输入及 GUI 来源 1196 项输出均核 SHA 后复用，未修改/重建产品。启动前、启动后、退出前 fresh capture 的 10 组控制一致；最终退出后 capture 与前值完整一致，包含 CO 八核 −50、PPT 65 W、灯光 `#FF7F00`、GPU core/memory 0 与 VF 点 127 全零。Follow/AUTO 关闭，14 项配置保持不变。UIA/截图显示主页游戏模式已选，未见禁止提示。

17 项受保护文件中只有新会话正常收尾所需的 current capture、recovery plan 与 journal 三项合法变化；旧 session 收尾阶段的两个预期归档变化已有独立报告，不混入本次计数。14项配置文件均未变化。初次 Observe helper 将历史 Fan complete 记录误判为当前阻断并拒绝运行，未触碰硬件；按生产合同核清 pages 数组、epoch 0 和同历史 guard 后重试通过，首轮拒绝记录保留。源码和产品二进制均未变更或重建。

## 边界与下一步

旧 GUI PID 42220 的 RM flags=0 请求返回 351，随后在用户授权下精确终止；该进程终止不作为正常退出证据。本报告的最新 GUI TrayExit 是独立、真实的正常退出通过。此次只读生命周期未做逐槽/子档数值效果测试，也未完成 H08c；阶段 4 仍为 0/6。下一步按每个允许项单独核准准确基线，逐槽/子档观察后立即精确恢复；CO −30 退出绑定及 Fan/OEM 仍待。禁测及全功能验收前不安装/发布保持。

原始记录：`C:\Users\Administrator\AppData\Local\Temp\XisuraV35LifecycleAdmission-20261024\latest-gui-admission`，包括 `result.json`、`Observe-result.json`、`TrayExit-result.json`、`fresh-before.json`、`Observe-fresh.json`、`TrayExit-fresh.json`、`fresh-after.json` 和 `root-confirmed-exit.stop`。最终阶段证据由 root 另行登记。
