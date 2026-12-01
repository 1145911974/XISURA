# PawnIO具体访问权限：普通令牌实测

2026-10-20 21:16，主对话；恢复后第1目标轮。上一目标轮仅复核/登记阻断，无新增验收；本轮取得直接改变权限诊断的证据，计进展。目标工具实读active；阶段4及完整产品仍未通过。

- 21:15系统驱动查询：PawnIO Running/Manual，109服务Stopped/Disabled。未启动或安装驱动。
- `PawnIoCurveOptimizerTransport.cs:98..106`生产OpenModule以`CreateFile`打开`\\?\GLOBALROOT\Device\PawnIO`，desiredAccess=`0xC0000000`，share=3，OPEN_EXISTING=3；成功后才加载模块。捕获工具Program.cs:9..35入口本身未直接强制管理员。
- 21:16用当前普通令牌仅执行同路径、同访问标志的CreateFile，失败时立即取GetLastWin32Error；如成功则立即关闭句柄。不包含DeviceIoControl、模块加载或硬件命令。
- 实际Opened=false、Win32Error=5、系统消息“拒绝访问”、CurrentAdministrator=false。这明确证明当前令牌不能通过生产所需的这个句柄打开步骤；不再仅凭管理员令牌为false推测整条硬件链必败。
- 不据此推定设备DACL的具体内容、管理员一定能成功、所有驱动/全部UI都需管理员或原自动审批拒绝由该错误触发。模块加载、SMU访问、完整基线及实际候选集成都未执行；本次不是产品实际效果或退出恢复通过证据。
- 所需权限范围应限于执行硬件读取/恢复的后台，不能把GPT永久管理员作为唯一前提。允许执行且具备设备访问权的后台环境，仍须新鲜基线、原日志和准确恢复门槛；原提权启动审批及生成文件删除拒绝不绕过。
- 无候选启动、产品构建、性能调整、系统安全/驱动/配置修改、清理重试、安装或发布。未重新采样硬件数值，不更新旧硬件基线时间。现有13隔离目录179生成文件继续保留。

原始结果：`C:\Users\Administrator\AppData\Local\Temp\XisuraGuiHarnessRecovery-20261020\pawnio-access-check-2116.json`。诊断代码完整留在本聊天工具调用；附件E-1278/1279绑定本报告和原始结果。完整70ID、当前Service集成、PBO/跟随/物理/OEM协议/历史恢复及最终用户验收仍待。
