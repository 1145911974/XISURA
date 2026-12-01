# AUTO-11：真实应用上下文单点

承接非默认保存链，不重测五映射、idle、默认/非默认编辑。候选复用 `XisuraKeepExit-20261026`；最新硬件边界见[保存链报告](../../verification/2026-10-26-auto-application-options-save.md)。本计划不代表已执行/通过。

1. 新鲜验证原Completed、候选输入/产物、17文件/副本、13组原值；无其他控制台/后台、无未决、退出默认未启、退出保留与四Follow关闭。不匹配先处理，不覆盖当前状态。
2. 使用本会话已有 `C:\Windows\explorer.exe`；只读记录PID、出生时间、路径及会话。无需新应用、前台操作或合成上下文。不能把此点外推为应用启动/退出/前台限定已验。
3. AUTO关闭时用实际GUI把AC办公映射设Office:1、加入Explorer后台可命中/不要求活动规则；其他映射、ApplicationSeconds、Cooldown、Dwell、阈值保持原值。精确核完整偏好/服务配置、generation0和13组保持，保存配置状态供CAS。
4. 连续新鲜AC/低负载/温度正常且初始Balanced/Gaming:2、无强冷/风扇计划，才在GUI显式启用；仅允许Game:2→Office:1，其他目标/热保护/供电变化立即关闭并恢复。观察窗口最长45秒，不造负载。
5. 归因必须同时包含：同service/session/epoch/revision的初始Game与独立Quiet、新鲜实际Office目标，以及决策 `Candidate=Office`、`Reason=应用规则活动已确认`、`conditionSeconds.application≥原ApplicationSeconds`。普通idle/低负载或配置重编译不算应用触发。
6. 现有 `getDiagnostics` 无实际处理分支；采用正式 `exportDiagnostics` 的 `service-health.json/controlPipeline.adaptive.decisions`。禁用会更新revision并过滤旧决策，触发后仅一次有界导出；随后立刻禁用、独立读Quiet、真TrayExit准确恢复。导出已有诊断环形数据，不开启性能轨迹或新监控。
7. 成功或失败都立即收尾：原会话Completed/全部步骤Verified/GPUready、真实GUI退出、HostExit实测0、13组准确原值，再五配置独占CAS原字节与17文件/副本核验。不伪称完整GPU快照相等；无法确认则保留原进程/会话/日志并优先恢复。

Stage4仍1/6；SET-06实机保留退出、Fan/OEM、Turbo子档、AUTO其余场景及实物/用户总验收保留。不安装发布。
