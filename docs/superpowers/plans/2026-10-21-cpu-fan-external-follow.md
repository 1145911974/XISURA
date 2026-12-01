# CPU／风扇外部模式跟随修复计划

> **For agentic workers:** Use the existing worktree and execute task-by-task. Do not build, test, launch GUI/services, or access hardware while the user's gaming restriction remains active. No commits or pushes.

**Goal:** 客户端运行时，CPU／风扇“随模式应用”能响应键盘／外部原生模式变化；完全退出前停止并排空，沿原恢复链退出。

**Architecture:** 复用现有新鲜模式读回事件及两次稳定证据策略，按Performance／Gpu／Fan各自开关、目标和任务代次独立判断。保持服务ModeFollow严格单页请求，串行通过原publication入口；灯光继续由现有服务worker负责，避免重复触发。服务端模式复核、字段能力及恢复准入不放宽。

**Tech Stack:** 现有C#／.NET 10、WinUI、MSTest，无新依赖。

## Global Constraints

- 唯一阶段4，修补本阶段发现的真实触发缺口；[根因与调用证据](../../verification/2026-10-21-cpu-fan-external-follow-audit.md)。当前仅计划，未改生产／未构建／未测试。
- 游戏期间仅轻量离线工作，不能按自动续跑指令恢复实机。解除限制后仍先隔离验证，再安排GUI；未知CPU／Fan协议不靠新增监听解锁。
- 不写整机模式，不把单页请求合成多页ModeFollow；当前服务`HomeServiceRuntime.Control.cs:29–31`拒绝非单页形状，保留该保护。
- 启动／重连只建立基线，不重放；未知／过期／未来证据、连接代次变更、自动化启用、恢复未就绪均不触发。
- 手动应用、开关变化、退出持续校验目标／连接／代次／偏好。每页启用期间保持有效原基线，变化后仍需新鲜稳定证据。
- 不引入第二套调度框架、不新增后台常驻、不复制灯光worker；客户端完全退出后CPU／Fan／GPU均不继续跟随。
- 无游戏、跑分、轨迹、显示/MUX切换、睡眠、重启或驱动安装。数值点需准确前值及立即精确恢复；本计划不授权新数值点，不安装发布。

### Task 1: 补真实调用链的失败用例

**Files:** `tests/Jiaolong.ControlCenter.Tests/HomeControlSessionGpuFollowTests.cs`、`HomeControlSessionFollowEnableTests.cs`；必要时新建同目录`HomeControlSessionPageFollowTests.cs`，避免扩大旧文件。

- [ ] 解除游戏执行限制后，锁定当前输入／产物，沿真实HomeControlSession轮询事件测试，不直接调用Apply模拟触发。
- [ ] RED：GpuFollow=false、PerformanceFollow=true；初始只seed，随后稳定原生模式变化只提交Performance单页ModeFollow；Fan做同一分组参数情形。
- [ ] RED：三页开关组合只触发对应页；一次请求恰一页、对应目标模式记忆槽／revision。灯光不得重复发送。
- [ ] RED：开关／手动应用／退出与await交错，过期目标不得发送；关闭一页不误停其它页。

### Task 2: 最小客户端接线

**Files:** `src/Jiaolong.ControlCenter/Services/PresetCatalogController.cs`、`Services/GpuModeFollowObserver.cs`、`Prototype/PrototypeWindow.xaml.cs`；按职责必要改名，先查全部调用与测试，不保留无用别名。

- [ ] 将现有GPU专用读回入口扩为三页的页级判断，重用证据状态机；每页持有自己的基线／候选／取消／任务与版本。共享原publish执行顺序，不新增并发硬件写。
- [ ] 每页启用、关闭、手动请求及await后持续检查本页开关与连接／目标／恢复状态；原GPU启用抑制、manual去重及unknown重建保持。
- [ ] 各页分别通过原`ApplyAsync(..., ControlOrigin.ModeFollow, applyOnlyPage: page)`执行；不省略applyOnlyPage来绕服务单页契约。
- [ ] 两个正式退出路径先封三页入口，再取消／排空所有任务，随后Flush／End／事件解绑；退出失败按原流程恢复可用状态，不重放旧任务。

### Task 3: 受影响验证与正式集成

**Files:** 上述客户端测试；必要复用`tests/Jiaolong.Service.Tests/ControlExecutionCoordinatorTests.cs`的ModeFollow拒绝／不写模式验证，不为无服务改动重写同类用例。

- [ ] 本单元最多10个不同关键方法：页级producer与组合2、await／开关2、manual／退出1、unknown／重连1、GPU核心回归2、服务单页／模式守卫2；实际选择按修改影响调整，不扩矩阵。
- [ ] RED→最小修复→GREEN，持`Local\Xisura-release108-build`，精确记录输入与产物；无源码变化时不重复构建。
- [ ] 正式候选集成必须独立安排；先只读核对受影响UI／正常退出，不能将fake或绿色测试升级实机跟随通过。
- [ ] CPU／Fan各自硬件准入与可靠恢复条件满足后，才补外部模式事件实际效果；未知协议保持待验，禁止切模式来迎合旧预设目标。
- [ ] 更新CPU-22／FAN-07／GPU-09与生命周期、主计划、证据索引；旧验收、原失败及未完成硬件范围保留。

当前下一：等待可执行条件恢复前，仅复核本计划／现有源码；不启动上述RED、构建或硬件步骤。
