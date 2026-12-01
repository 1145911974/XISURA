# 原始基线恢复与旧会话收尾（2026-10-25）

## 结果

用户确认第三方导致设置变化，并明确要求恢复原 capture 的 PPT 65 W 与橙色 `#FF7F00`；两项恢复收据均记录已写入并独立读回验证。综合验证确认 CPU 完整对象、灯光、性能模式、强冷、Quick Settings、MUX、风扇控制计划及 GPU VF/core/memory 共 10 组控制与原 capture 一致。物理灯光未作视觉确认。

旧 GUI PID 42220、出生时间戳 `134373220231064555` 的 RM flags=0 请求返回 351，进程未退出；这不构成产品托盘退出验收。用户随后授权结束该旧 GUI 及之后同类明确旧进程，无需重复申请。按精确 PID 和出生时间终止后，该进程已 Exited；记录明确 `ProductTrayExitVerified=false`、`RecoveryCompleted=false`，故只记为授权的旧进程收尾。

随后当前正式 Host 的真实 worker 完成原会话 `e7ddb8e4-516a-4f48-8178-d5c5c665624f`：阶段 `Completed`、5/5 步骤 `Verified`，包含 `LegacyEmptyProof`，GPU recovery ready，Host 正常 stop 并以 0 退出。控制前后 10 组均匹配。17 个受保护文件中仅原 capture 的 phase 标记和 recovery plan 两项按完成流程预期改变；`control-execution.json` journal 保持原哈希不变。

## 执行偏差与范围

我曾误将 `RvControlSvc` 当作硬件控制服务而临时停止。路径核实其属于 Radmin VPN 后已恢复为 `Running`、启动类型 `Auto`；恢复验证记录了 Radmin VPN 服务状态。该服务不属于硬件控制服务。

本次只记录用户授权的 65 W/灯光恢复和旧会话收尾，不代表全功能验收。阶段 4 仍为 0/6；最新 GUI 实际运行及逐槽效果恢复等仍未完成。全功能达标前不发布。最新 GUI 的后续运行另行取证。

原始证据位于 `C:\Users\Administrator\AppData\Local\Temp\XisuraV35LifecycleAdmission-20261024`：`restoration-verification.json`、`requested-baseline-restoration\{ppt,lighting}-receipt.json`、`requested-baseline-restoration\unrelated-service-restored.json`、`legacy-cooperative-close.jsonl`、`approved-stale-client-end\result.json`、`legacy-real-completion\result.json` 与 `legacy-real-completion\root-verification.json`。
