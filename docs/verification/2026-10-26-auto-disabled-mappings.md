# AUTO关闭状态：五个目标映射入口（2026-10-26）

阶段4仍 **1/6**：03完成；01/02/04/05/06部分完成。复用已冻结Service/GUI及原JournalRoot；本轮无产品源码/构建变更，不安装、不发布。

| 单点 | 实际范围 | 证据目录 |
|---|---|---|
| AUTO-05 AC办公 | 2→1→2，AUTO全程关闭；草稿不落盘，保存后服务配置与完整偏好精确一致。 | run1 |
| AUTO-06 AC游戏 | 2→1→2，AUTO全程关闭；草稿不落盘，保存后服务配置与完整偏好精确一致。 | acgame1 |
| AUTO-07 AC狂飙 | 2→1→2，AUTO全程关闭；草稿不落盘，保存后服务配置与完整偏好精确一致。 | acturbo1 |
| AUTO-08 DC办公 | 1→2→1，AUTO全程关闭；草稿不落盘，保存后服务配置与完整偏好精确一致。 | dcoffice2 |
| AUTO-09 DC游戏 | 2→1→2，AUTO全程关闭；草稿不落盘，保存后服务配置与完整偏好精确一致。 | dcgame1 |

各点保存、GUI恢复和最终独立核对均为13组可编程控制相等；generation0，pending/owner/batch/proof为空。四Follow=false；未切供电、未启用自动化，未触发性能模式。FullGpuSnapshotEqual=false，不宣称完整GPU快照相等。

## 失败、恢复和精确边界

- dcoffice1：保存后辅助记录读取屏幕外ServiceControlStatusText失败，Accepted=false保留；正常退出、13组及五份配置原字节恢复。监护v2移除该辅助文字的可见性门，保留服务禁用状态、完整配置/偏好、journal及独立硬件核对；dcoffice2通过。产品未改。
- dcgame1：映射编辑/保存/GUI恢复已通过；首次TrayExit因Owned exit menu missing失败，Restored=false原记录保留。同一session正常退出重试后Completed5/5、GPUready、客户端/后台均结束；Get-Process取得的后台ExitCode未知，保持null，不回填0，也不将首次退出记通过。
- 随后finalize1独立确认13组原值，按已冻结五目标exclusive CAS恢复主配置、三备份及preferences原字节；root确认17文件/快照SHA一致、五配置原SHA一致、无候选、正式服务Stopped。第一次finalizer因动态脚本PSScriptRoot为空在创建恢复目录前退出；原件/错误保留，v2绑定真实脚本目录后完成，不绕过CAS或硬件检查。
- 映射单元最后恢复权威：`C:\Users\Administrator\AppData\Local\Temp\XisuraDisabledMapping-20261026\candidate-admission\auto-toggle\dcgame1\finalize1\completed-boundary.json`；session `4b45513b-85cc-4aaa-9773-e48ec37324b9`，HostExit未知。之后新单元可产生新权威，应以CURRENT-TASK顶部为准。
- 冻结脚本：AC办公A380FC9FCF7B42E9A37473CCBE8D5022C48D755780927E19E3059340579F88A1；其余初版670F122830E406FD1D188D6E88BEEFCF0DC107CE6FF6DF7525CC6CF3C9DF232B；v2 DA6224DC933CB5EE1D92229D0AF321BA0124B29DA4BB50C186D2E1EF0F6AF8CE。

## 仍未通过

本轮只闭合关闭状态编辑/保存入口；真实idle/负载/温度/应用/电池调度、Follow及实物效果另验，禁止以这些入口结果代替。下一回到300秒真实闲置与低负载单点；不缩短时长、不注入上下文、不造负载。Fan/OEM、Turbo子档和用户总验收保留。

证据根保留用于失败审计、准确恢复及后续会话准入；不删除既有被策略拒绝清理的生成目录。

附件：E-11069–E-11599，共531项；附件数量不作功能完成率。
