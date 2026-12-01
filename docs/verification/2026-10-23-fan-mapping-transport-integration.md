# Fan 映射租约集成

当前阶段4/7；本单元软件通过，Fan实机控制与阶段4未通过。

- transport获取原1060→空目标WAL→映射开启WAL/确认→稳定映射下首次目标捕获→独立持久化→目标写前sticky。普通Clear交还目标/控制但保留映射、首次基线、writer与runtime归属；同会话复用最近确认值。
- 最终SessionEnded/ServiceStopping/SystemSuspend及Dispose先释放/确认目标、清Pending，再恢复原bit7且保留现场低7位；只独立读1060确认最终状态，map0不读目标、不伪造目标0。无目标写阶段保持首次外部目标。
- HomeControlState新增FanEcMapping；退出计划绑定同scope原完整字节、写入阶段、dispatch前时间；陈旧、错误原值/阶段、缺释放证据均拒绝。普通释放同步strongCooling归属读回；原pending恢复后可只读复验并继续End。新会话归档后才重建writer。
- 首次目标WAL失败不推进本地sticky、不碰外部目标；已落盘再抛时拒绝阶段降级，保留原Pending给恢复。legacy map1合同保留，legacy map0拒绝；旧门禁测试预期同步，未额外运行这两项旧方法。

验证：固定10不同方法（5 transport＋1 legacy＋2 provider＋2 runtime），RED 9失败/1通过；最终10/10、零跳过，785测试构建输入无变。编译失败与中间行为失败全部留存；后补同进程恢复、完成后再验证、首次目标WAL失败均在相同10方法内。

最新host与GUI重建：788输入稳定、19产物，GUI零警告/错误。实际启动严格只读候选，CPU高级/Fan页面已检查；205请求全为getDeviceState，正式托盘退出成功，17原件哈希保持、候选/服务/host/IPC均0。风扇页未知转速保持`--`、控制禁用，未把只读窗口当作实际调速通过。

证据根：`C:/Users/Administrator/AppData/Local/Temp/XisuraFanMappingTransport-20261023`。保留测试各轮、源码/DLL冻结、最新候选、必要host回退产物、UI截图及原件边界供后续准入；不重新执行旧Finalize脚本。

下一：接可信既有PawnIO factory与只读依赖准入，解除当前默认Blding文件依赖限制；重建对应产物及执行清单后，再按V35实际准入做Fan小步/立即准确恢复。SPL三路原值/CMEN合同仍待，已通过PPT/MP1及GPU/灯光单点不重复。最新17原件边界仍`XisuraV35PptRoundtrip-20261023-completion/boundary.json`；旧813执行清单失效。全部达标且用户总验收前不安装、不发布。

此前16个生成Debug目录清理被自动审批拒绝，目录保留且复用，未换路径或工具重试删除。
