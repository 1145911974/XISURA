# V35 MP1实机单点与立即准确恢复

阶段4；本报告仅证明独立有效限制寄存器单点及立即恢复，不证明负载稳定性、可写GUI操作或非零温限退出恢复。未安装／发布。

## 本轮结果

- 源码／产物沿用[能力反馈修复](2026-10-22-v35-mp1-capability.md)，无新代码、构建或MSTest方法。
- `C:/Users/Administrator/AppData/Local/Temp/XisuraV35Mp1Roundtrip-20261022-retry3`：新鲜读回已变为Balanced／PPT65W，与脚本限定Turbo／120W不一致，在Begin／服务启动／target之前拒绝；没有控制写入，17原件不变。保留原失败，不恢复成历史Turbo。
- `...-retry4`改为当前Balanced／65W夹具：内存恢复预设Gaming:3，ControlRequest逻辑Gaming／原生Balanced。ModeFollow不派发整机模式命令；其他独立OEM getter、fresh前值、finally立即Official恢复与外改拒绝条件保持。首次dry把原生枚举误写Gaming被类型系统拒绝，无连接／硬件；修正Balanced后dry通过，原因保留于reuse-verification。
- 每次执行前均逐项核811份冻结输入／脚本／产品；783源码、13产物、22既有冻结最终仍一致，未重复构建。

## 实机证据

| 步骤 | 独立读回 | 证据（retry4目录） |
|---|---|---|
| fresh准确试前 | MP1 99°C，PPT65W，Balanced；CO八核−50、GPU127点／核心／显存偏移均0 | `baseline-before.json`、`independent-before.json`、`session-before-point.json` |
| 唯一目标 | 请求Applied，独立MP1 98°C | `target-result.json`、`independent-target.json` |
| 检测结束立即恢复 | 同会话仅MP1 Official应用Applied，独立MP1回99°C | `detection-finished.json`、`restore-result.json`、`independent-restored.json` |
| 正式退出 | End Applied、host退出0，独立MP1仍99°C | `end-result.json`、`host-exit.json`、`independent-after-end.json` |
| 完整独立后验 | 10控制组一致、14用户配置SHA不变、17原件核验；Completed／5Verified／GPUReady，归属／未决／pending清零，后台0 | `...-retry4-completion/boundary.json`、`state-after.json` |

- 会话：`0e7d07af-f076-4200-928e-8813f4865c09`；原journal合法前移为新Completed，未回滚或清空。
- 检测结束记录19:11:43.115，独立恢复记录19:11:43.448，文件落盘间隔0.333秒；这是观察记录间隔，不是硬件切换延迟测量。OEM后验在99确认后执行，没有插在98检测与恢复之间。
- 四次独立PM结果99／98／99／99，其他有效限制保持PPT65W／TDC108000mA／EDC160001mA；不写历史EDC160000。
- 游戏模式和Windows／CO／灯光原值保持；GPU原偏移均0，产品官方复位未改变试前偏移。无exit-defaults覆盖；本次不证明CO−30设备默认退出行为。
- root独立核`root-final-verification.json`：783输入／13产品／22冻结／811执行项、17原件／14配置／10控制组通过。
- 仅精确删除4份零字节生成日志；保留脚本、失败原因、试前／目标／恢复、原journal备份及必要验收附件。没有游戏、跑分、性能轨迹、显示／MUX切换、睡眠、重启或驱动安装。

## 当前接续

- 后续准确原件边界改用`C:/Users/Administrator/AppData/Local/Temp/XisuraV35Mp1Roundtrip-20261022-retry4-completion/boundary.json`，不能退回retry2或旧CPU事务边界。
- 下一PPT范围依据／SPL附加状态，再Fan映射与准确恢复；完整阶段4、CPU-01..03、70ID及用户总验收未全部通过。已证温限单点和GPU／灯光点不重复。
