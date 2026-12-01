# PPT启动读取取证补点

2026-11-03；PPT漂移仍未定责。用户否认主动调整，不写回历史65/120W。

## 缺口与最小变更

现有`control.exitStep`仅覆盖退出。Begin先经`GetStateAsync`返回缓存或调用Diagnose，再独立读取控制基线、OEM快照；旧日志不能区分这些阶段。

- 新增`control.sessionRead`：记录上述既有调用的started/returned/threw；GetState在实际选择分支后标记cachedState/diagnosedState/suspendedState，不用进入前缓存猜测。
- 每条保留operationId、服务session、UTC、共享序号、单调时钟、丢弃计数。返回字段仅取该次既有对象：PPT、模式或OEM原快照字段及其采集时间；未知为unreadable，不借后续快照填补。
- OEM快照在baseline之后读取，不能解释为Diagnose之前的原值；不含原PM表，不宣称raw/decoded关联已完成。
- 复用原256条有界队列、单worker、250ms异步超时和ExecutionContext隔离。同步卡sink仍只占该worker；失败停日志，不阻塞控制。没有新增硬件读写、调参或配置回放。
- 缺事件不证明未写；started至returned只是调用区间，不证明底层读取造成漂移。

## 软件验证

原件位于[retained/2026-11-03-session-read](retained/2026-11-03-session-read/)。

- 首次测试编译失败：throw条件括号及MSTest API用法错误，见startup-red.log；修正夹具后再跑，未计为RED测试结果。
- 有效RED：5/5失败，均因缺少预期启动事件而在WaitForStageAsync超时；startup-red-valid.trx保留。
- GREEN：10/10，零跳过。含5个新增场景与5个既有退出回归：冷/缓存路径、基线失败/取消、不伪造PPT或成功返回、同步/异步卡日志和日志异常不阻塞，以及退出派发/跳过/真实sink。
- 全量Service：管理员token、预构建程序集617/617，零跳过。runner JSON记录Elevated=true、ExitCode=0；TRX计数与UnitTestResult数量独立核对。10项已包含于617项，不相加。未改变管道ACL或关键断言。
- Luna独立解析三份TRX及提升runner结果；Sol本轮后续窄审因代理额度失败，不能宣称完成本轮独立代码审查。主对话已核分支、锁释放、取消/异常传播及队列复用。

冻结源文件及程序集SHA见evidence-audit.json。新Service构建SHA为`BE0562A555059FE65EA134E5F744D717FF9CA456D6D502946DA5AC275767682F`；这是软件回归构建，未实际启停，GUI未同步构建。不能继承09:36旧候选的运行证据。

## 实机缺证据与保留原因

13:52:52本地时间只读EnumDisplayMonitors/GetMonitorInfo仅见主屏DISPLAY1、2560×1600；displays.json保留。不改显示布局或输入法，不主屏代验。本轮未启动GUI/候选后台，没有硬件操作、安装、发布或正式版本闭合。

下一步在副屏可用、基线与归属清楚后，将首次退出派发/跳过、第二次初始化阶段日志及同次raw/decoded关联。事故候选8CE489…与当前安装GUI不同；本补丁不能倒推出事故原因。新构建及测试输出暂留供候选集成和复跑，小体积TRX/脚本/审计为验收证据；不重试先前被拒绝的清理命令。

固定79项仍完成31、未完成48，39.2%；本轮闭合0。全量收束时间仍缺协议、恢复及实机证据，无法可靠估算。
