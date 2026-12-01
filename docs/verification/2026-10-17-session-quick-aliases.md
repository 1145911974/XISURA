# 退出恢复：快捷别名及PBO（07:58）

已修源码，未部署/实机验收。

根因：主页背板灯发送SetQuickSettingCommand(LidLogo)，不属于managed命令，实际写入却没有lighting.logo归属，退出可能将其误判为外改。现在服务Execute入口在身份校验、幂等和调度前转为SetLidLogoCommand；StrongCooling同样转为已有强冷命令，保留OperationId/ClientSessionId，复用原有硬件路径和恢复逻辑。没有放开新硬件协议。

3个别名测试先红；最终10/10（新4+回归6），服务编译/diffcheck通过。覆盖背板灯/强冷归属和退出恢复、别名与直接命令幂等、进程出生时间不符/冻结后零写、外部灯光变化保留，以及PBO10→启动1且不抢回外部活动Windows方案；回归含跨方案/预设、整体恢复、外改、身份/epoch和进程退出。全部模拟provider；PBO只是模拟数值，未调实机。

恢复范围仍为用户明确的CPU/GPU/风扇/灯光。Win键锁随本进程hook释放；未擅自把Wi-Fi/蓝牙、Fn/触控板及Num/Caps/息屏等日常操作改成退出撤销。CPU温度/SPL/SPPT/未知高级协议和GPU不可独立读回的限制继续禁写；未为恢复绕过门禁。CO精确逐核、boost逐索引沿用已有路径，PBO补专项证据。

证据：C:\Users\Administrator\AppData\Local\Temp\CpuProtocolAudit\session-quick-{red,final}.log及session-quick-boundaries.json。10原配置哈希一致，候选/host0、109停禁用，旧GPU journal时间/fields/unresolved不变。仅文件/进程核对，无本轮实机参数读取或写入。测试临时GUID目录及空根已清；C:构建/证据保留供后续集成。

接续：原GPU/模式中断、并发及风扇租约、服务重启旧会话/客户端重连、完整候选正常/异常退出实机验收，以及全功能总账其他项。不安装、不发布。
