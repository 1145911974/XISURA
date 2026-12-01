# 候选版 AC 频率设置往返：Windows 配置与进程归属恢复通过

- 19:51只读基线：MRID6-23/V39、接通电源、Balanced。Windows平衡方案381b4222-f694-41f0-9685-ff5bb260df2e，AC/DC均4700MHz；powercfg /qh独立读回均0x0000125c。CPU当前99°C温限、SPL54W/SPPT108W等是读回配置，不作出厂/推荐值，也不改回历史3200或45/55。
- AC/DC字段windowsPowerApi可读写，epoch已验证；OEM功耗字段仍只读，CO不可用，不解锁。源码确认实时编辑排除未变OEM字段及Windows策略；频率以AC/DC成对计划保留另一侧，同模式Windows-only批次仅核对原生模式，不重写相同模式。
- 已请求用户在性能页“当前电脑”只选AC：4.7→4.6GHz，停约10秒，再回4.7；DC保持4.7，不使用均衡/预设/跟随、不调其他参数。此项是性能数值写入，仍由用户亲自操作；基础项自验授权不扩展至此。页面值不同、模式变化或报错即停止反馈。
- 只读PowerShell观察器PID14640，19:57:18启动，最多15分钟、每2秒查询已配置频率索引；只在首次AC4600时保存一份中间值及DC核对。没有运行频率/负载采样或性能轨迹，无任何powercfg写入命令。启动时再次核对AC/DC4700及原方案，不符立即退出；进程/超时以实际状态判断，不因一次读超时重启。
- 证据 `C:/Users/Administrator/AppData/Local/Temp/XisuraCandidateCpuFrequency-20261016/`：baseline-readback、powercfg-frequency-before、before-case-hashes、只读脚本与ready/PID；last-applied-controls.before.json在确认其时间早于观察器后备份。当前harness无持久执行日志，后续归属清理仅可证明本进程状态，不能冒充正式安装服务跨重启恢复。
- 20:01:05独立捕获AC4600/DC4700，20:01:26第二次批次完成，20:01:54及后续powercfg /qh均恢复4700/4700。两次SetCpuTuningBatchCommand均Applied、planCount1、无错误。用户确认已按指示操作，但表示看不到具体对应值；不能把界面数值可见性列为通过。
- 最终Balanced；CPU温限99/SPL54/SPPT108、Boost2/2、核心停放100/17、平衡方案及PBO1与基线相同，Execution.Fields为空。本进程配置往返与字段归属释放通过；模式仍submittedUnverified，不冒充有效性能证据。两份原配置哈希不变，日志仅新增上述两批；观察器已结束，勿按旧PID重启。证据intermediate.json、latest-readback.json、after-case-verification.json、powercfg-frequency-final.txt。
- 用户最新授权同类小幅可恢复调节由AI操作，覆盖原先必须用户亲手调频的对应限制；不扩展为未知硬件协议、盲调CO/PBO或任意扩大硬件边界。禁止负载/轨迹/睡眠/显示切换等不变。CO本轮仅只读诊断，详见曲线范围报告。109停止/禁用，未安装发布。
