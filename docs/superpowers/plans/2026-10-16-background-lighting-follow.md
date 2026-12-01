# Background Lighting Follow Implementation Plan

> **For agentic workers:** Use executing-plans task-by-task; correctness-sensitive execution/owner checks remain on the primary agent.

**Goal:** 客户端完全退出后，用户已开启的灯光跟随仍响应键盘原生模式变化，只应用灯光。

**Architecture:** 专用服务worker读取可信配置和模式，调用受revision/SID/模式约束的内部灯光单页执行入口。复用统一目录编译和执行代际，明确跳过原生模式写入；自适应调度仍独立关闭。

**Tech Stack:** 现有.NET 10、BackgroundService、MSTest、既有IPC/JSON配置；无新依赖或新协议命令。

## Global Constraints

- 继承当前交接全部边界：AI不改性能值，不启游戏/跑分/轨迹/显示切换/睡眠/旧109服务；全达标且用户验收前不安装发布。
- 原始配置备份：`C:/Users/Administrator/AppData/Local/Temp/XisuraLightingPreset-20261016/preferences-backup/`；目前仅LightingPresetSlots和Office:1两项测试差异待回滚。
- C:临时文件；测试≤10项次，本次4个关键分组先红后绿，避免矩阵扩张。

## Tasks

- [x] **1. 锁定隔离回归。** 新增 `tests/Jiaolong.Service.Tests/NativeModeLightingFollowTests.cs`：临时AtomicJsonStore及可变假原生模式，断言启动/epoch无写、无客户端跟随只写灯光、排队取消/所有者切换、主流程不重复。客户端现有快照测试补调度关闭但灯光开启时的三模式覆盖；先记录有效失败。
- [x] **2. 配置快照。** 修改 `PresetCatalogController.ReadAutomaticServicePresetsAsync`：灯光跟随开启时并入Office/Gaming/Turbo第一档快照键；仅以照明Selection选择实际槽。修改 `AutomationWorkspaceV2.Service.BuildServiceConfigurationAsync`：调度关闭但灯光跟随开启时仍调用reader；全关闭保持空快照。
- [x] **3. 专用租约。** 在 `AdaptiveAutomationBridge.cs` 增加仅内部灯光单页的模式跟随入口/租约；绑定OwnerSid、配置revision、原生模式和Lighting选择。`IsAutomaticOperation`识别租约；读取自动revision时单独验证灯光同意，不能解除或复用整机调度Enabled/手动接管栅栏。
- [x] **4. 执行白名单。** `HomeServiceRuntime.cs`识别服务内部租约，对该Lighting单页调用既有 `ExecuteControlRequestAsync(..., applyNativeMode:false)`；`HomeServiceRuntime.Control.cs`用当前原生读回确认前提，保留原字段预检/目录版本/所有者/恢复记录。未知或变化立即NoMutation拒绝。
- [x] **5. 独立worker。** 新增 `NativeModeLightingFollowWorker.cs`：两次稳定原生观察、一次意图、配置/owner/epoch基线、启动不重放、暂停不写；仅调用任务3受限入口。生产 `Program.cs` 注册该worker，不改变自适应worker启停规则。
- [x] **6. 验证和候选。** 针对回归通过后构建客户端/服务与隔离harness；harness仅加入新灯光worker，保持AdaptiveAutomationWorker禁用。核对全部跟随关、原配置哈希、当前游戏/#CCFF00/亮度3后受控替换；启动/重连不得新增灯光或性能请求。
- [x] **7. 用户验收及恢复。** 用户手动开启灯光跟随、快捷键办公/游戏、完全退出客户端后重复、重开关闭跟随并恢复原色/亮度3。AI只读核对，随后受控恢复两份原配置及必要的临时目录缓存，更新总账和交接；其余全功能缺口继续执行。

自检：所有写路径须走单页Lighting白名单与同一执行器；原生模式参数只验证不写，配置关闭/换owner必须失效旧队列。启动/重连、退出客户端、键盘切换分别验收，不以主页已通过替代。
