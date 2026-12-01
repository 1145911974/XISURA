# 协议实施单元：CPU／风扇保护与GPU锁表只读

2026-10-21；唯一阶段4，完整目标未完成。root＋三路6.1 Sol分工实现，随后三路独立复核；root负责红绿测试、实际只读调用、恢复边界和整合。使用Karpathy；未调性能值、写EC数据、启动负载、切显示/MUX、睡眠、安装、发布、提交或推送。

## 实际交付

| 项目 | 本轮结果 | 仍缺 |
|---|---|---|
| CPU-P01 | 切断prepare、OEM字段写和事务恢复中的未证协议通路；删除强制Enable helper，拒绝前零MI写。不再把拒绝标成已尝试写入；保留原捕获与未恢复状态。 | 保持模式的真实可写实现未完成。原CTCL/FPPT镜像不能用PM生效值代替；缺可靠ECF2＋ECAV读取，SPL另缺MP1 60状态及恢复。 |
| FAN-P01 | 新租约先核对1060.bit7，关闭时不读目标、不保存基线、不写值；旧off基线不导入为完成；丢映射保留待办；不再写1060。 | bit7开启仍不是完整协议证明；本机风扇控制与交还未验，PawnIO尚未接入生产。 |
| GPU-P01 | root实际读取本机V2锁表：780字节、count7，前后设备及DLL身份一致，init/enum/get/unload均0，DLL释放成功。 | 0..6是原数值，域/槽语义未证；不等于电压、锁频写入或恢复通过。 |

详细：[CPU](2026-10-21-cpu-mode-independent-write.md)、[风扇保护](2026-10-21-fan-baseline-validity-guard.md)、[GPU原始表](2026-10-21-gpu-locktable-readonly-probe.md)、[端口接线复核](2026-10-21-fan-pawnio-adapter-review.md)。所有原功能仍保留在逐页账本，不用保护性拒绝替代功能完成。

## 验证与产物

缓存：`C:/Users/Administrator/AppData/Local/Temp/XisuraProtocolImplementation-20261021`。

- RED：原生产CPU两方法实际断言失败；风扇三方法实际断言失败，均编译成功、零跳过。原始TRX/日志保留。
- GREEN：CPU三方法、风扇五方法全部通过、零跳过。覆盖拒写及恢复旁路、取消、无效映射/旧记录、映射丢失、清理中断与WAL保存失败。GPU另两项离线方法通过；本单元共10个不同关键方法，没有运行全套测试。
- 两次GREEN均持`Local\Xisura-release108-build`；构建输入702项在运行中及结束后零变化。完整输入与9个产物SHA在`final-build-inputs.csv`、`current-products.csv`；旧8产物中3项因本次源码变化而改变，不能再声称旧输入整组不变。
- 原14配置＋3权威共17项SHA全部不变；原70个只读探针依赖也不变。`unit-verification.json`记录新旧差异，未改旧清单或旧证据。
- 最新实际后端以`--print-home-state`独立运行，退出0；Service DLL=`0A8E0ABFB2984336009C68E03FFB7B83820AC37FF30548F0190F6A3D25A5275E`，其Hardware DLL=`C693CEB550C5A60D1FFF3B58C81E0D9DC5CCE1B0976127A25402650C09AB38AA`。仅诊断分支，无控制会话、worker或GUI；不算完整窗口或调参恢复验收。当前后台/客户端均结束。
- 新鲜后端只读：Balanced、CO八核−50、AC/DC4700、PBO1，灯光Fixed #FF3F00／亮度3／速度1／Logo开；未把这些读数设为恢复目标或执行任何参数写入。Fan仍unknown，CPU高级SMU仍readOnly。
- GPU实际结果：`gpu/20261021-134146-825-0210e10487994b5a878dabfe53daf904/result.json`，SHA=`71FCD06EACBFAABD888FEDC54DE23BFF90C0B6616E359F5CD164DED7F0A2EB62`。PCI `00000000:01:00.0`，UUID `GPU-603acbd9-d976-5cbc-9f78-1516fd0e4dc8`，完整32槽/unknown/raw保留。

本轮调整的旧CPU protocol/lifecycle fixture已编译但未单独重验；不能沿用旧“开启CMEN”回归结论。下一集成单元优先验证这些受影响调用及仍有效的非OEM路径，不重复已有实机数值点。

## 留存与下一步

已核对并删除完全相同的生成备份23816字节及空stderr；必要原生产备份、测试前快照、TRX、来源、原始GPU表和当前构建输出保留供追溯、回退与下一集成。未删除未知目录或重试历史被拒清理。

下一按同一阶段推进：先闭合本次CPU调用方/Windows恢复和风扇既有归属分支的必要集成；随后按端口复核方案接入受信任PawnIO，只读先行并保留写门禁。CPU继续寻找可信原配置getter，GPU继续保留语义与恢复缺证，不猜协议开放控件。后端输入发生变化，下一真实客户端集成必须使用本轮产物及新清单；历史七页可视验收不扩大到本轮新输入。完整70ID、全部实机效果/精确恢复与最终用户总验收仍待，不安装发布。
