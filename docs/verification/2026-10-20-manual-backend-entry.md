# 替代入口：用户手动启动候选后台

## 已确认与边界

- 上游 PawnIO INF 的设备权限为 `D:P(A;;GA;;;SY)(A;;GA;;;BA)`，仅系统和管理员；官方库使用读写句柄。普通用户只读句柄不是有官方依据的解决方案，不修改生产访问标志或设备权限。上游源码不替代本机设备 ACL 实测；本机已证的是原访问标志打开返回错误5。
- 来源：[PawnIO INF](https://github.com/namazso/PawnIO/blob/master/PawnIO/PawnIO.inf.in)、[官方库](https://github.com/namazso/PawnIO/blob/master/PawnIOLib/PawnIOLib.cpp)、[微软设备 SDDL 解释](https://learn.microsoft.com/en-us/windows-hardware/drivers/kernel/sddl-for-device-objects)。
- 现成 `Start-Host.ps1` 已检查：配置、源码、产物和探针输入校验；原日志及空闲状态检查；独立新鲜硬件读取；灯光/GPU/CO基线门槛；通过后才启动候选后台，保留正常停止入口。不是安装服务，不操作109旧服务。
- PowerShell 7.6.5解析通过，错误数组为空。入口SHA256：`20AF2DEB4102C5F2647C9EFA28C52E20ECE7833850FB43612A277C36E2765EB2`。仅静态核对，未运行后台或发送硬件命令。

## 用户执行一次

开始菜单打开“终端（管理员）”或“Windows PowerShell（管理员）”，粘贴以下命令。保持终端打开；失败时保留原错误，不修改配置来迎合门槛。

```powershell
& 'C:\Users\Administrator\.cache\codex-runtimes\codex-primary-runtime\dependencies\native\powershell\pwsh.exe' -NoProfile -File 'C:\Users\Administrator\AppData\Local\Temp\XisuraLegacyAdmission-20261020\gui-smoke\Start-Host.ps1'
```

此步骤由用户通过Windows正常管理员入口执行，不由工具换API或其他启动通道重试原拒绝。Codex及界面无需永久管理员。当前仅准备入口，未证明管理员后台可运行或普通权限界面能连通。

## 后续顺序

1. 核对本次入口结果、后台身份、原日志和新鲜读回。未通过先停，不调性能值。
2. 执行策略允许后，进行当前候选普通界面只读跨页和正式退出集成；结果及恢复独立核对后再推进其他验收。
3. 阶段4、完整70ID及物理/协议/恢复/最终用户验收保留；此入口不算新硬件验收、完成、安装或发布。目标工具既有blocked状态不自行改为完成。

原工具提权启动及另一次生成文件清理均被自动审批以 `blocked by policy` 拒绝，没有更细原因；本轮未重试被拒动作，也未删除原保留附件。
