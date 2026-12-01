# Fan 默认 PawnIO 准入单元

2026-10-23最新：[Fan默认PawnIO准入](../verification/2026-10-23-fan-pawn-admission.md)：默认PawnIO工厂与板级门隔离的软件检查完成；最终10/10、786测试输入，host/GUI输入789、19产品。只读173请求全getDeviceState，17项原件与上次PPT完成边界After一致；其中3项journal已在该历史边界前进，本单元未再改journal。IPC为0并已正式TrayExit。新鲜只读快照确认V35且fanControl/strongCooling可用，fan EC control/mapping未观测；PowerShell反射因System.Management版本冲突失败；独立驱动身份和Fresh .NET候选检查通过，已验证依赖可信。Fan实机未做、未验收，阶段4仍4/7；下一实机前promotion-WAL准入、独立只读1060/RPM及恢复预检，再Fixed小步→立即Release/Finish确认；SPL与自动化仍待。

RED编译失败、RED2三项失败均留存；GREEN为9/10，最终GREEN2为10/10且零跳过。 测试输入786项；host/GUI各789项输入稳定，产物为11+8项。173个GUI请求均为只读，候选0、IPC0，正式退出已确认。17项与上次PPT完成边界After一致；3项journal前进属于该历史边界，本单元未再改journal。实机写入未执行，Fan及阶段4不记通过。

PowerShell反射因System.Management 10.0.0.10 manifest mismatch失败（Direct reflection invocation of ReadRunningDriver; ReadEmbeddedModule returned17172）；替代证据：独立驱动Running、SHA固定值匹配、Authenticode Valid；Fresh .NET能力诊断所用共享HasTrustedDependency检查通过。该harness失败不表示PawnIO不可信；独立依赖检查未打开device；本单元没有EC控制值写入或硬件控制命令。

只读停止脚本首次因非管理员进程无法读取管理员host路径失败；之后RunAs重跑身份检查并停止成功，TrayExit码0、PipeLive=false。

新鲜只读快照识别MRID6-23 / MRID6_23_P_V35，fanControl与strongCooling可用；fan EC control/mapping均未观测，EC mapping及风扇实际效果未验，且快照不证明恢复能力。
