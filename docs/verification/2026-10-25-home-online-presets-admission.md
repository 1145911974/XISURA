# HOME 在线自定义预设准入（2026-10-25）

## 结果

以最新 GUI 生命周期后保留的同一候选重新打开正式 GUI。会话 `a1701a07-1106-4e3c-b607-feb20662e55d` 正常 TrayExit，worker session Completed、5/5 Verified，GPU recovery ready，Host exit 0、剩余候选 0。root 独立核验确认控制组前中后匹配，14 项配置不变；17 项边界中仅 current capture、recovery plan、journal 按本会话正常收尾合法变化。前轮归档 SHA 与本次记录绑定且原 session/plan 保留。

在线 IPC 对该会话返回 `hello` 与 `getDeviceState`；`Verified=true`，service instance `5e47e581-e4b3-40a7-a80a-f48b9a4a7b0c`，hardware epoch `639284975010093612`。结果提供了当前真实在线设备状态，不以离线 epoch 0 结果代替。

正式在线解析包络：Custom1、Custom2、Custom3 的槽 2 均解析为 Balanced，含 8 个 `Set` 字段；温度、SPL、SPPT 为 `Keep`。没有 Fan、GPU 或灯光目标。故本包络只界定允许申请的当前模式字段，不授权把保留字段扩成写目标。

## 边界

本轮仅完成重开、会话/epoch 绑定和在线解析准入。没有点击 `Use`，没有应用任何槽位，也没有数值效果或恢复证据；H08c 仍待逐项效果核验与立即精确恢复。CO −30 退出绑定、Fan/OEM 合同继续待验。阶段4仅 LIFE4-03 计为完成（1/6）；本报告不扩写 LIFE4-04～06。

## 原始记录

`C:\Users\Administrator\AppData\Local\Temp\XisuraV35LifecycleAdmission-20261024\latest-gui-reopen-admission`：`root-verification.json`、`online-state-result.json`、`online-state-response.json`、`runtime/home-online.png`。旧 GUI/PID 的强制终止记录不作为正常退出证据；权威边界目录为本 `latest-gui-reopen-admission`，不使用旧会话的 `completed-boundary`。
