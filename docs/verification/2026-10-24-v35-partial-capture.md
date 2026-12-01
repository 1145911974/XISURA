# H08b0～b2：新鲜V35只读采集与生产捕获准入

2026-10-24，阶段4/7 active。单次普通进程getter退出0；未启动在线后台、未提权、未创建session/IPC，未执行控制命令，非实机应用/恢复验收。

| 小步骤 | 新鲜结果 / 下一动作 |
|---|---|
| b0 读取/退出副作用核验 | root及独立只读审查确认capture分支在服务/pipe创建前返回；新provider仅读取不建立fan/lighting lease，Dispose不满足控制写条件 |
| b1 单次V35当前采集 | V35/RTX4070，Windows AC/DC4700、Boost2/2、停泊100/17；native mode/CO/OEM读值缺失，未借用旧值；不是模式实际效果或恢复证明 |
| b2 生产LoadOrCapture/Complete | 加载既有GUI生产程序集，使用本次真实快照执行allowPartial:true；CPU部分读取谓词true，但模式null，因此返回null、不写新基准；三个未修改Custom slot2仍因缺基准前置拒绝，Complete结果分别保存 |
| 读取失败归因 | 独立Get-CimInstance仅查询root/WMI的MICommonInterface，返回HRESULT 0x80041003拒绝访问；未调用模式方法。证实本进程读取权限问题，不据此推断V35协议不兼容 |
| 输入/产物复用 | GUI491生产/构建输入与895产物、host232相关输入与77产物核SHA；无重建、无新增测试方法、无产品代码修改 |
| 保护与终态 | 17原文件及备份SHA保持，原V39基准保持且未新增V35文件；控制命令0、候选/pipe0、stderr空 |

根目录：`C:/Users/Administrator/AppData/Local/Temp/XisuraV35PartialCapture-20261024`。`Capture.ps1`前后核原日志与17原件，直接前台运行既有exe的`--capture-current-state`；这是已存在的单次getter，未使用RunAs、替代服务、UAC、任务或被拒的host启动流程。`Resolve.ps1`调用生产程序集的真实LoadOrCapture及Complete；`Verify.py`独立核结果/输入/产物/原件，不能把脚本手写布尔值单独当证明。

已知Windows值满足部分CPU谓词，缺失的是本次真实native mode。不能伪造模式、拼旧V35/V39数据、降低读取/恢复门槛或新开空日志解决。原V39文件只按原身份保留；HOME-03仍缺可用fresh V35基准，HOME-02/03在线应用和实机效果/立即精确恢复待。

下一H08b3合法可用的模式读取/在线入口，随后才能fresh V35 partial捕获/Complete及H08c逐槽/子档实机。此前host启动/生成物清理审批拒绝未重试、未换通道；本轮没有新的自动审批拒绝。当前Windows读取拒绝与旧工具审批拒绝是两个不同事实，不混为同一原因。

H07隔离4/4及H01/H02旧单元沿用，不重测；70ID/Gates不缩减，AUTO关、不猜未知协议写、不安装发布。
