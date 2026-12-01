# SMU 跨进程 PCI 互斥

阶段4/7；软件合同及新后台只读集成通过，未调数值、不安装发布。

## 问题与范围

固定 `XisuraV35Resume-20261022/pm-metadata/RyzenSMU.p` 明确要求 resolve/update/SMU register 调用方持有 `\BaseNamedObjects\Access_PCI`。原 transport 只有实例锁；争用 RED 测试在另一线程实际持锁时仍成功读 PM 表，缺失互斥已复现。

只改 `PawnIoCurveOptimizerTransport.cs`：7个同步入口按实例锁→`Global\Access_PCI` 顺序；CO前值/写/读核/失败准确回滚全程共用同一租约，PM resolve→refresh→read和PBO/高级邮箱交换也全程持锁。命名锁等待200ms；超时、取消、遗弃拒绝并正确释放。MSR读取不加PCI锁，只有内部fake构造允许测试锁名。此锁不能约束固件或不遵守协议的外部程序，不保证PM表代次原子性。

## 验证

- RED 1/1按预期失败：预期IOException，实际无异常；不是编译错误。
- 最终GREEN 9/9，0跳过：5个新互斥方法＋4个既有暂停/生命周期方法。真实Mutex与独立线程争抢；设备API/CO为fake，无真实硬件调用。
- 首次合批7过/2失败：测试程序集MethodLevel并行，新用例占生产锁名与旧fake争用。新增类DoNotParallelize后9/9；失败日志和TRX保留，未删弱断言。
- 覆盖PM完整读取、PBO读/写、高级MP1拒绝→RSMU、CO部分写准确向量回滚/确认；所有入口争用、等待取消、遗弃及读取异常释放。
- root核7入口/私有调用路径；独立审阅无must-fix。`git diff --check`通过。

## 新候选实际运行

缓存：`C:/Users/Administrator/AppData/Local/Temp/XisuraSmuPciMutex-20261023`。

后台隔离构建0错误/0警告，Service DLL与测试实际加载副本相同。旧792构建输入只有transport变更；未变GUI产物复用。19产物及17原件启动前核SHA。普通RunAs执行，无安装、无新驱动。

| 轮次 | 结果 | 独立PPT / PBO | 正常退出 |
|---|---|---|---|
| ui | 扩展后未再次滚动导致PBO offscreen，观察器断言失败；原始失败保留 | 65→65 W / 1→1 | 正式TrayExit、stop marker；17原件无差，候选/IPC0 |
| ui-visible | Name+Edit唯一绑定，扩展后滚到底，ValueBox=1、Offscreen=false、Enabled=false；截图root已看 | 65→65 W / 1→1 | 正式TrayExit、stop marker；17原件无差，候选/IPC0 |

两轮共15+24=39个请求，全部getDeviceState；无Begin/End或参数命令。CO八核−50、Windows AC/DC4700及其他控制设定保持；GPU基础频率/观测时间变化单独列出，不作为offset变化。`IsReadOnly=false`与`Enabled=false`为不同UIA属性，禁写依据strictreadonly provider及控件禁用，不伪报可写GUI。

## PPT时序与未完成

旧PPT120→65仅可定位在2026-10-23 17:28:30.917–17:28:53.961 +08:00；模式/平衡方案、MP1、PBO、CO及其他CPU限值未同步改变。没有中间硬件快照或原始槽位型。当前解码指向功率上限，不能解释为瞬时功耗；互斥缺口修复也不等于漂移归因已证。未写回历史120W。

下一：基于新互斥实现核fresh准确基线与恢复准入；如需定位PM变化，必须增加能区分数据来源/原始槽位/操作时序的新证据，不重复相同只读观察或旧寄存器往返。PBO可写GUI/归属/非零退出、PPT GUI/非零退出、SPL/Fan/AUTO及用户总验收仍待。SET04真实系统拖拽留用户。有效旧验收继续复用，目标active。
