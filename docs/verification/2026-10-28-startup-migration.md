# SET-01：启动注册迁移、关闭恢复与后台修复竞态

固定79项：完成31、未完成48（39.2%）；本轮闭合0。SET-01仍Open，未登录/登出/重启，未启动GUI或执行计划任务。

## 产品缺陷及修复

旧Disable先DeleteTask，再删除旧Run；注册表删除失败会先丢失原任务。独立窄审指出后，使用真实隔离HKCU键和只读句柄复现：旧顺序taskRemoved=true，随后DeleteValue抛UnauthorizedAccessException，断言失败。原disable-order-red.trx保留；最初缺新内部入口的编译失败不算行为复现。

最小补丁仅StartupRegistrationService：先打开Run写句柄，DoNotExpandEnvironmentNames捕获原值和Kind；先删本产品Run，再用原路径删任务。任务删除失败时恢复原Run原值/类型；恢复前若已出现新值，保留新值并以AggregateException保留原失败及恢复冲突。不重建任务XML，不用默认值代替旧注册；未知任务操作结果/任意外部并发不作强保证。检查和写入并非原子CAS，不能宣传完全并发安全。

7/7零跳过：4项恢复检查及原2项任务XML/1项设置VM回归。覆盖只读Run失败不触任务、ExpandString不展开恢复、并发新值不覆盖、成功只删产品值/无原值不凭空创建。测试隔离键均已删除；没修改Run键ACL或其他用户。

## 实际迁移与恢复

证据：`retained/2026-10-28-startup-migration/`。

- 新鲜原状态：当前SID任务、Run/JiaolongControlCenter、StartupApproved对应值均不存在。未以历史记录代替本轮读取。
- 只加载新Release GUI程序集中的StartupRegistrationService，未构造App/窗口/硬件provider。显式Enable参数为现已安装113的程序路径，避免把PowerShell宿主误当GUI默认路径。
- 临时写入精确已知Run ExpandString及StartupApproved禁用字节3，产品IsEnabled=false；改已知启用字节2后IsEnabled=true。
- 产品Enable(installedPath)真实迁移：Run删除，任务Enabled/Ready；Action为正式安装路径，Principal为当前SID、InteractiveToken、HighestAvailable。LastRunTime=1999-11-30，未执行。
- 产品Disable删除任务，Run仍缺失，StartupApproved未改；立即移除本次已知的Approved值。最终独立COM/注册表复核三入口均缺失，GUI无残留、隔离测试键0，见independent-after.json。

首次与补采轮因触发器UserId字符串断言失败，Passed=false/OriginalRestored=true的JSON均保留。补采确认Task Scheduler把LogonTrigger/UserId规范化成账户名，而Principal仍为SID；验收器现在将账户名通过Windows身份API解析回SID并精确比较，未放宽用户归属。修正后的live-migration-sid-resolved-result.json为Passed=true/OriginalRestored=true。每轮都准确恢复后才开始下一轮，没有修改失败原始证据。

Release GUI DLL SHA `AF9756B5AB438DEC95F07ACCC114DE325A19699BECB51B14AD93A1B88E10B432`。未安装/提交/推送/发布本轮补丁；当前安装版仍113。测试生成输出沿用已被拒清理的目录，未改用其他删除方式；原始TRX/JSON及恢复脚本保留。

## 剩余

17:54增量后，既有任务迁移已补；真实登录触发、最终正式版本实际运行仍未证明。PPT事故未归因，其他硬件验收暂停；不将软件回归或注册成功冒充真实登录启动。

## 17:54增量：后台修复可能撤销用户关闭

实际调用链：App.xaml.cs启动后Task.Run创建新StartupRegistrationService执行RepairEnabledRegistration；设置页用另一实例Disable。原修复先读IsEnabled、再Enable，无同步；可发生“修复读true→用户关闭成功→修复重新开启”。

新增窄内部入口RepairRegistration用于执行原检查/启用顺序。受控双线程测试在读取后暂停修复，让Disable完成，再释放修复；repair-race-red.trx真实失败，最终enabled=true。补static registrationGate，覆盖Repair检查和Enable、IsEnabled、DisableRegistration删除/补偿全过程；同线程重入允许原公共方法复用。锁外仅有路径检查及Run句柄打开，不写注册。此锁解决同进程跨实例竞态，不承诺阻止外部程序修改任务。

repair-race-green.trx：并发1项+既有恢复4项+任务XML2项+设置VM1项，8/8零跳过。测试finally统一等待两worker，避免一项异常跳过另一项收束。500ms等待有极端调度边界，已保存原行为RED；未删断言/Ignore。

新GUI DLL SHA256 `3D7F7AD3FE122240ED77C1D461EC769AECBAE39899B0EE7AF5C759878FE26B29`；该程序集仅用于软件回归与原生注册方法加载，未启动GUI，不能继承旧GUI生命周期实证。

## 已有Windows任务的真实迁移

`Test-ExistingTaskMigration.ps1`与`existing-task-migration-com-result.json`：两轮分别创建本SID产品任务Enabled=true/false，旧不可用路径、LeastPrivilege、触发器禁用及PT1M延迟。任务只注册、不执行；原始产品任务/Run/StartupApproved均新鲜确认不存在。

- Enabled=true旧任务经生产Enable(installed113Path)原位更新：正式路径/工作目录、本SID、InteractiveToken、HighestAvailable、触发器启用且无延迟。
- Enabled=false旧任务先调用真实RepairEnabledRegistration，任务XML与禁用状态保持；随后显式Enable同样正确更新。禁用分支不会用PowerShell宿主作为默认产品路径。
- 每轮结束立即生产Disable并核验任务缺失，Run/StartupApproved保持缺失后再做下一轮。LastRunTime均1999-11-30，TaskRunInvocations=0、GuiLaunches=0。
- 原`existing-task-migration-result.json`Passed=false/OriginalRestored=true保留：Task Scheduler规范化XML时省略默认Enabled=true元素，原验收器把缺失误作禁用。修正用COM Trigger.Enabled及Delay直接读有效语义，仍严格要求启用、零延迟；不是放松产品要求。没有改变产品生成XML。
- 最终独立COM/注册表检查`existing-task-independent-after.json`：任务与两注册值缺失、GUI缺失、隔离测试键0；硬件会话保持Completed。助手退出，无硬件采样/写入、登录/重启、安装或发布。

Enable注册成功后若删除旧Run失败，新任务可能已生效；当前UI异常分支会重新读取真实状态，该失败语义未在本轮改成事务保证。SET-01保持Open，后续集中验证真实登录及最终版本。
