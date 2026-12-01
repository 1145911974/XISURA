# V35 PPT 实机单点与立即准确恢复

通过范围：同一最新生产候选真实IPC单PPT **120→119→立即120W→正式End后120W**。只证明有效寄存器往返、立即准确恢复与正常End，不证明负载功耗效果、稳定性、可写GUI或非零PPT退出恢复。完整阶段4／70ID／用户总验收继续待，不安装发布。

- 设备MRID6-23／V35／7745HX／PM540105。试前新鲜状态为Balanced／PPT120W／温限99°C／八核CO−50／GPU全127点及core、memory偏移0；这些仅是本次前值，不是未来固定基线，不强制回到历史Balanced65。
- 复用[PPT准入候选](2026-10-23-v35-ppt-admission.md)，无新生产改动、构建或测试方法。准备脚本默认dry无连接／硬件，单PPT119W；813预执行项绑定783输入、13产物、10源码冻结、脚本及原边界，全部核验。
- 原目录Begin／配置本轮租约／发布仅内存的PPT Official恢复设置；逻辑Gaming、原生Balanced。恢复请求用ModeFollow，生产关闭applyNativeMode，不写整机模式。继承预设payload不参与此单字段恢复，CO保持−50，未激活本机−30退出默认。
- 独立SMU快照确认120→119；检测结束直接进入finally，同会话Official恢复120／独立确认，然后才做OEM后验及End。其他PM字段在四个独立时点一致；OEM保存值不变，无CMEN／OEM setter、无fallback RSMU。
- session `fb6d3b21-f638-4110-b75d-685ac5b98eda`，runner32536／Service正常退出0。正式End后同会话Completed、5步Verified／GpuReady，owner／pending／unresolved清零。独立完成采集再次确认11组控制、Windows方案及14份配置一致，候选／host／IPC0。
- 目标Applied、恢复Applied、End Applied均有独立读回补证。检测文件至独立恢复文件间隔0.217秒，仅为落盘观察间隔，不是硬件延迟测量。
- 原3份journal合法前移，保留新Completed与原Completed归档，不回滚／清空。已检查并删除1份零字节生成日志；必要脚本、前后快照、原journal备份、当前候选与回退证据保留。

证据：`C:/Users/Administrator/AppData/Local/Temp/XisuraV35PptRoundtrip-20261023`，其中`independent-{before,target,restored,after-end}.json`、`{target,restore,end}-result.json`、`point-result.json`、`root-final-verification.json`；独立完成采集在相邻`-completion`目录。

**下一唯一准确边界：**`C:/Users/Administrator/AppData/Local/Temp/XisuraV35PptRoundtrip-20261023-completion/boundary.json`（17原件／14配置＋3合法前移journal）。旧retry4边界仅作历史，不再用它检查当前journal。下一SPL三路有效限制／保存值／CMEN恢复合同→Fan→自动化；CPU-12部分通过，不重做本单点。每个新数值点仍fresh→小步→检测完立即准确恢复→独立确认。
