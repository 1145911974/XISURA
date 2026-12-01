# CPU／Fan 外部模式跟随：软件与只读集成

本单元软件接线完成；CPU-22／FAN-07 实际键盘跟随、硬件效果及恢复未通过。完整目标继续唯一阶段4，不安装、不发布。

## 实现

- `PageModeFollowObserver` 按 Performance／GPU／Fan 各自能力、首次基线和两次新鲜读回观察模式；GPU关闭或无GPU能力不阻断另外两页。
- `PresetCatalogController.ObserveModeAsync` 收集各页独立槽位及revision，串行派发严格单页ModeFollow；服务仍复核真实模式，不写整机模式。
- 入口开关代次、连接、自动化、恢复就绪、手动请求及退出守卫跨等待持续有效。关闭／完全退出使排队意图失效，排空全部页；两处正式退出接入 `StopModeFollowAsync`。
- 同模式晚到enable不得覆盖新手动请求；gate判定异常仍释放；旧batch fault不阻断以后请求。Sol独立最终复核确认三项must-fix已修，未报告新增must-fix。未放松CPU／Fan协议准入或恢复合同。

## 验证

缓存：`C:\Users\Administrator\AppData\Local\Temp\XisuraPageModeFollow-20261022`。

| 证据 | 结果及边界 |
|---|---|
| `tests/page-red` | 原producer测试真实失败；runner路径 `/` 与 `\` 不同误报输入漂移。原输出保留，`normalized-input-comparison.json` 独立证明710项SHA相同；未修改原失败结果。 |
| `tests/page-cancel-red`、`page-green` | 排队关闭／退出RED，初始4方法GREEN。 |
| `tests/review-red`、`review-green` | 同模式enable覆盖及gate泄漏真实RED，修后2/2。 |
| `tests/final` | 00:26:42–00:27:10，10/10、0失败／跳过，exit0，710个总输入（670 C#）前后无增删／SHA漂移。 |
| 产物 | 重算9路径SHA，仅ControlCenter.dll和ControlCenter.Tests.dll改变；Service／Contracts／Hardware未变。只读host三依赖与当前产品一致。 |
| 受影响实际窗口 | 普通strict只读host与当前候选启动；CPU高级、Fan、GPU页UIA记录；root已检查Fan／GPU截图。原生读失败仍显示未知／禁用，不将参考值作为可靠实机值。不要求额外管理员轮。 |
| IPC与退出 | 104次请求均 `getDeviceState`；无控制请求。正式TrayExit观察器exit0，客户端退出后host正常停止，候选／host均0。 |
| 原件 | 启动前鲜核17原件（14配置＋3恢复权威），退出后全SHA相同；原f7694fad会话仍Completed、5步Verified、未决及归属0。 |

最终恰10个不同关键方法：CPU/Fan独立触发、双页单页派发、关闭丢弃、退出丢弃、enable让位手动、fault释放gate、旧开关代次、连接替换、基线与实时槽、原GPU轮询。Fake记录不代表硬件执行。当前710输入在启动前再次核对相同；未为本轮UI重新构建相同代码。

三份空生成日志经精确路径及长度检查后删除；源码快照、RED、原runner误报、最终TRX、产物清单、UI与退出证据保留，供验收和回退。未改动已冻结E-1802..2545附件。

## 剩余与下一

- CPU／Fan可信原值、V39／rev02协议映射及准确恢复仍待；不开放未知控制，不尝试未知协议写入。
- GPU已证Gaming:1/rev2 memory-only实际点及恢复继续复用；完整键盘／跨模式事件未因此全部通过。
- 下一审计AUTO-01／AUTO-12旧producer及原件边界，区分旧恢复记录与当前新会话可验范围；不为缺历史原件直接认定当前生产缺陷。不重复已证GPU、灯光或托盘点。
- 70ID、阶段4整体及用户总验收未完成。所有数值测试仍须鲜核前值、小步、立即精确恢复并独立确认。
