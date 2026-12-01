# CPU OEM单字段发送：手动线路

用户授权参考同款不同BIOS成熟实现，先接通可调候选，再补本机实效。手动单字段线路已接服务/IPC/GUI；预设与跟随未接，CPU-01/02/03暂保持Missing，不宣称本机可用。

## 实现

`WindowsCpuTuningTransport.SubmitOemLimitUnverifiedAsync`复用现有`MiCpuPowerCodec.Encode`及`MiCommonInterfaceClient.WriteOnceAsync`：温度 selector 4、SPL selector 2、SPPT selector 3，WMI method 23、写类型251。关联MIT参考 [JiaolongControl CpuController](https://github.com/GaoXanSheng/JiaolongControl/blob/0e5504769aa3f57fb6c5642802db40938b7b0125/JiaoLongControl/Server/Core/Controllers/CpuController.cs)。源码只调用本项目已存在的编码与传输，没有复制第三方代码。

限制：单字段、合同温度40–100°C（界面45–100°C）或功率45–75W；不写CMEN、不捕获/伪造原值、不自动回滚、不触发模式切换。`MiReadResult.Quality=Good`仅表示WMI返回非null响应，不证明接受、实际效果或读回。发送后异常或生命周期中断按Unknown持久保存。普通批处理及恢复原有守卫未放宽。

## 软件验证

测试及临时输出位于`D:/Workspace/Builds/Xisura/release108/test-results/`：

- `oem-submission-red.trx`：5/5因方法缺失失败，原始红灯保留；`oem-submission-green.trx`：8/8通过（含既有守卫）。
- 独立窄审发现写后硬件访问暂停可能丢失尝试标志；`oem-pause-red.trx`两例复现；修复后`oem-hardware-final.trx`全硬件项目142/142通过，零跳过。`oem-submission-reviewed.trx`定向10/10通过；定向属于全量子集，不相加。
- 覆盖3字段的具体32字节包、边界拒绝、发送前取消、空响应、发送后取消、发送后生命周期暂停、无附加读写及原普通恢复守卫。测试使用内存fake，没有操作本机硬件。
- `oem-contracts-full.trx` 19/19，`oem-service-final.trx` 635/635，`oem-gui-final.trx` 607/607，`exit-oem-green.trx` 3/3；服务完整回归在管理员进程运行。GUI/服务完整回归覆盖隔离代码，不证明本机WMI效果。
- `oem-result-protection.trx` 1/1：真实客户端与模拟管道分别返回SubmittedUnverified和Unknown，服务配置为后续读取即断开；结果保留且各仅发送一次。源码检索显示专用命令由手动字段路径创建，预设编辑路径不发送；尚未做真实窗口交互验证。

## 必须继续接通

专用单字段命令经IPC身份/会话与硬件门禁，发送前持久化Pending；返回SubmittedUnverified或Unknown，不自动重发或无原值逆写。还需审查生产链及退出恢复，补结果/编辑保护的针对性回归，确认预设/跟随边界；五项SMU直接setter另需授权及记录路径。全部生产线路与实际运行未完成前不改台账；测试程序集不是正式候选或安装包。
