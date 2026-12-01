# DIAG-CPU-USAGE-01：离线准备，无实机执行

阶段4仍1/6。当前ZenlessZoneZero PID42416出生2026-10-26 14:51:52仍在运行；候选/后台保持关闭，完整目标active。上一轮有实际取证/准确恢复，本轮有可复用诊断脚本及静态校验，不算CPU采样或AUTO实机通过。

- 脚本：`C:/Users/Administrator/AppData/Local/Temp/XisuraAutoApplicationContext-20261026/candidate-admission/auto-toggle/Test-ReadOnlySensors.v1.ps1`。
- 从已冻结v5保留正式候选身份、当前边界、13组读回、真实TrayExit/HostExit与17文件核对；移除映射、规则、AUTO启停和应用归因代码。配置函数只核SHA，不能CAS回写。
- Host仅子进程环境设置`Logging__LogLevel__Jiaolong.Service.Home.WindowsHomeHardwareProvider=Debug`，不改父进程环境/产品日志设置；用于现有`Sensor sampling unavailable`异常。不启动性能轨迹。
- 只读`getDeviceState`观察最多20秒；判断CPU占用0–100及单项时间戳新鲜，不把首包/默认时间当成功。成功和失败均执行正式退出与准确原值核对；若恢复不确定，保留原会话/进程，主对话优先收尾。
- 游戏检查在启动准入、Host启动前及每次观察执行；当前只准备，不以游戏运行中试脚本。无新增单元测试/构建/窗口或硬件操作。
- Parser0；DryRun已执行（未传Execute）；最终AST请求仅`getDeviceState`，无AUTO/UI toggle/配置写入helper；236冻结输入SHA零差异。最终清单见`readonly-sensors-final-review.json`，初版`readonly-sensors-static-review.json`已被最终审查替代，未对应实机执行。
- 独立只读源审：logger类别与DI匹配；Initialize/getDeviceState可排队sampler，无需UI切换；首次返回空快照可能正常，现有源码不足以断言缺陷。不删除生命周期/暂停保护。

下一步须先确认游戏结束、无其他控制台竞争，再核最新状态。沿用自然run3 `completed-boundary.json`和`fresh-after.json`；新鲜值不匹配先只读核实，不覆盖用户当前配置。游戏结束前不运行Execute。

SET-06实机保留退出/重开、自然应用触发、Fan/OEM、Turbo子档及其余AUTO/用户总验收仍待；不安装发布。诊断脚本、冻结清单及恢复证据保留供下一次准入复用。
