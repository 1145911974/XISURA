# CPU曲线优化协议只读复核（2026-10-16 22:44）

- 当前host3704/客户端8180，正常IPC新鲜读回CO八核-50、PBO1×、AC/DC4700。独立进程加载当前host同版DLL，构造PawnIoCurveOptimizerTransport(8, writeAllowed:false, readAllowed:true)，仅TryInitialize/ReadPerCore/Dispose，8核仍全部-50。独立于host缓存，解析代码共用，不宣称第二厂商验证。
- 现场字段门禁：negativeCurveOptimizer可读写、范围-50..0/步进1，hardwareReadback；PBO1..10。温度墙/SPL/SPPT仍readOnly，source=oemModeSideEffectUnknown、NativeModeSideEffect=Unknown；未把缓存包络或可读值当可写协议证据。实际功耗读数会变化，不把历史45/55W或重启前值当恢复目标。
- 源码确认全核写复用逐核写，既有逐核指令0x06、读回D5；拓扑完整、请求范围-50..0、写前全核快照、仅改不同目标核、逐核读回及异常全快照恢复保留。RestorePerCore要求完整0..N-1及既有读回合同范围-50..30，恢复后复读。此为代码核对，**未实机发送0x06/CO/PBO写入**，不替代实际往返或稳定性验收。
- 10原配置哈希一致；累计硬件指令仍为此前6条（4VF/2显存），本轮0新增；109Stopped/Disabled。证据 `C:/Users/Administrator/AppData/Local/Temp/XisuraCpuProtocolAudit-20261016/`：current-readonly、field-gates、summary、independent-co-readonly、boundaries及只读脚本；无构建/安装包。
- 用户已明确GPU随模式只需客户端运行期间，完全退出后无需。现有键盘外部模式路径只更新/失效界面和归属，没有GPU跟随提交。客户端触发、服务拒绝过期/变更且不重写原生模式的提案被用户回复“需要调整方案”；已询问具体调整，**尚无批准，不实现该新路径**。原功能和已通过证据保留。
