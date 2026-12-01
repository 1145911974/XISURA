# 小数功耗读回与均衡基准

问题依据：昨日原始 PM 表曾读到 SPL=40.5W、短时功耗58.5W；`DecodeSnapshot` 对 SPL 强制整数导致 `advancedCpuIntegralLimitReadInvalid`，整组温限/功耗读数丢失。旧记录的60/120W不能据此当作当前出厂默认。

## 改动

- `CpuSmuLimitSnapshot.OemSplWatts` 保留解码后的 double；`CpuTuningState.ObservedSplWatts` 传递观察值。整数命令字段仅在整数读回时填入，绝不将40.5写成40或41。
- 界面值、帮助及模式观察日志显示小数；SPL/SPPT字段可读，仍不可写，模式副作用保持Unknown。
- 首次本机基准可保存已验证的小数读数，并原样重载。均衡生成不再对空整数值取Value；不能恢复的功耗字段保持Keep，编辑占位值不代表当前硬件。
- OEM事务捕获要求SPL与短时功耗原值均可由整数接口精确表示；否则在访问WMI/写入之前报`oemCpuLimitOriginalNotRestorable`。独立写入范围与未知协议门禁未放宽。

## 验证

- 先复现失败：解码40.5W、恢复前错误分类、缺少小数基准、均衡生成空值异常、字段仍报不可读。
- 10项针对性模拟测试通过：Hardware `FractionalCpuReadbackTests` 4项；客户端基准小数持久化/均衡Keep、原基准不被替换、缺失读回/不同设备拒绝及`ManualStartupBaselineTests`共5项；Service小数可读但不授予写权限1项。
- Release Candidate源码构建：客户端、服务均0警告/0错误。Debug客户端测试首次构建出现既有MSTest资源PRI257/PRI263警告，未计为Release构建结果。
- `git diff --check`通过。只运行模拟组件，不启动客户端/服务，不修改本机参数，不运行游戏、跑分、性能轨迹、切屏、重启或睡眠测试。

## 交付边界

本轮仅源码与模拟验证，不是安装包或全功能完成版，不安装、不发布。任意CPU功耗/温限、别名高级SMU、GPU绝对锁频/功率/电压及其他尚缺本机实际效果与恢复证据的项目仍未验收；用户实际写入验收仍待安排。旧1.0.110候选MSI不含本轮修复。

清理：3个Debug测试项目、客户端/服务Release均完成`dotnet clean`。本轮9个已核实的纯模拟测试目录（9个JSON，共23499字节）删除被自动审批以`blocked by policy`拒绝，整条删除命令未执行；文件保留在C盘临时目录，未换工具绕过删除限制。既有用户脚本`tools/Verify-WinRingFan-Ipc.ps1`未改动。
