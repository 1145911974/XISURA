# 默认 CPU 预设安全修复

- 分支：`codex/read-only-field-clarity-110`；仅源码改动，未安装/发布。
- v5 默认性能预设对 CO、Windows AC/DC 最大频率使用 `Keep`；不自动写入 -30 或槽位频率上限。编辑器频率占位值不代表硬件当前值。
- v4 未修改工厂预设迁移到新意图；保留名称、修订号。用户修改预设及显式调参继续保留，不改已安装配置文件。
- 回归：修改前新增用例 2 失败/1 通过；修改后 `PassiveCpuPresetTests`、`DefaultPerformancePresetTests` 共 6 项通过。依赖模拟/临时配置目录，无硬件性能测试。
- 构建：客户端、服务 `Release / XisuraBuildChannel=Candidate / --no-restore` 均成功，分别 0 警告/0 错误。保留两项目 `bin/Release` 候选编译输出供后续审阅；清理本轮 Debug 测试编译产物。
- 本轮不启动客户端/服务、不安装、不切屏、不跑分、不构建正式安装包、不写硬件参数、不进行睡眠测试。现有 `JiaolongControlService` 仍为 Stopped/Disabled。
- 此修复消除默认预设的一条隐式调参路径，不证明卡顿根因或全部功能实机验收。当前已有硬件 CO/功耗值不会被本轮源码修改恢复。
- 原有 `tools/Verify-WinRingFan-Ipc.ps1` 未提交修改保留，本轮未执行。

## 安装包交付（后续完成）

- 版本更新到 1.0.110；Candidate 通道。MSI 版本只读核对 `1.0.110.0`。
- 交付：`release/1.0.110-candidate/XISURA-1.0.110-candidate-x64.msi`，182758920 字节。
- SHA-256：`6128EC9474047D9DAE7E13F61F64C286A08F3CF02F30869F315542E183740A3A`。
- 安装包构建成功，0 错误/3 警告：WIX1149 原生 ServiceConfig；2 条 WIX1076/ICE03 为 Microsoft.UI.Xaml.dll、Microsoft.UI.Xaml.Phone.dll 多语言列表超列宽。未隐藏警告。
- 4 项安装包检查通过：离线运行库、x64/整机范围及无 OEM/防火墙载荷、修复条件、升级/回滚声明。读取 MSI 数据库，不执行安装。
- 未验证本机安装、修复、卸载、升级生命周期；未执行硬件调参。现有服务仍停用。可安装候选包不等同于已达到全功能正式版标准。
- MSI、校验和、说明保留用于用户交付；原候选编译输出经 `dotnet clean` 清理。自动审批拒绝删除 `.publish/payload`，仅返回 `blocked by policy`，该中间载荷保留，未绕过拒绝。

## 用户发布门槛（2026-10-14）

用户明确选择：全部功能可用后才更新本机、发布 GitHub；不接受先安装或发布候选版。1.0.110 保持本地，未安装、未上传、未创建 Release。GitHub Latest 仍为 v1.0.109，本机服务仍 Stopped/Disabled。

源码与既有实机证据复核：
- CPU 温限/SPL/SPPT 已有 WMI 编码、SMU 读回与自定义模式恢复代码；门禁缺口是任意写入后的模式副作用和独立恢复证据，不能直接改 Available。
- 高级 SMU 的 Fast PPT/PPT、VRM/TDC、MP1/RSMU 仍共用读回索引，不能据同一读数证明各字段可分别写入和恢复。
- GPU 绝对锁频/功率/电压仍缺本机请求值读回及安全恢复证据；原厂 KaronOC 仅提供核心/显存偏移，不能补足这些能力。
- 模式子档、逐核 CO、显存偏移、MUX 等仍有实际效果验收缺口。禁止自行调参与睡眠测试继续有效；软件回归不能替代这些验收。

因此当前包不满足全功能正式版标准。后续按原能力台账补协议与实现；设备写入及效果验收须由用户操作，未知协议不得解锁。升级、发布均受此门槛约束。
