# CPU预设同模式免重发

问题：H08c线上Complete已确认Custom1/2/3槽2恢复8个已知字段，未知温限/SPL/SPPT为Keep；但Performance PresetUse仍重发相同native mode，可能覆盖PPT65等独立设置。

设计：扩展现有单GPU页PresetUse免重发分支至单Performance页。要求当前模式及fresh raw/parsed evidence均等于目标、年龄0～1秒、持续FreshAsync。仅免native命令，不设置nativeConfirmed、不补native owner或lastSubmittedMode，不替代参数实效验证。跨模式、ManualMode、TurboBranch、Adaptive、多页流程不变；已有恢复归属不清空。

备选：继续重发会引入无必要固件副作用；去掉全部模式步骤会破坏跨模式。采用现有窄分支扩展。用户已授权本目标常规问题自主解决、无需逐项申请；不新增未知协议授权。

顺序与验收：
1. RED：同模式CPU预设实际参数变化/同值零写；unknown/stale/future/changed保留模式路径；ManualMode/多页不扩大；真实会话页写后End恢复且无native归属。
2. 最小修改Control.cs，保留GPU已有语义；≤10关键方法，包含GPU旧回归及会话恢复。
3. 受影响host构建；GUI依赖输入变时重建。冻结来源/产物后真实启动，H08c单槽准入、每点立即准确恢复、正常退出及独立后验。

本计划不证明实机槽效果；当前阶段1/6，仅LIFE4-03完成。权威边界：XisuraV35LifecycleAdmission-20261024/latest-gui-reopen-admission/completed-boundary.json。
