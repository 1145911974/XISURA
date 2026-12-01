# HOME-02：CPU恢复成功、Fan失败后的原分支续跑

阶段4/7 active；70ID完整保留。本单元证据：`C:/Users/Administrator/AppData/Local/Temp/XisuraTurboFieldFailure-20261024`。前单元E-7826–7912冻结，不修改。

## 缺陷与修复

真实RED：Quiet分支B释放时，CPU恢复batch成功，独立Fan恢复Fixed4200命令在fake实际写前Rejected/NoMutation；执行器保留B原Fan归属，但整体返回Applied，Turbo释放错误地继续恢复Balanced并退役B。新R2因“已完成”短路，不再恢复Fan。

仅改`HomeServiceRuntime.TurboBranches.cs`：

- 页面ErrorCode／Failed／Unknown阻止后续native恢复与completed，整体RecoveryRequired，保留B和原基线。
- 原lease.Generation仍为B；将上轮NativeRestoreGeneration扩为ReleaseGeneration，分别记录已知字段可续跑和native可续跑资格。原CPU／fan基线、PreviousOwners不改。
- 字段派发前先保留不可重试pending；派发异常／丢回包不能误完成。仅仍有原B Confirmed归属、无Unknown及不可核读字段的已知失败可继续。
- 新R2须连续generation、同owner／epoch／scheme、双新鲜native raw译码Turbo及最终基线一致；只扫描B残留字段，已恢复CPU不再写，完成字段后才恢复原native目标。
- 上轮native NoMutation失败、reader拒绝后显式重试、Unknown／RolledBack／未验证／丢native回包保护均保留。SubmittedUnverified的通用策略未在本单元扩改；不能将该结果称全部字段均已验证。

## 验证与产物

最终`complete` **7/7，0失败／跳过**：2个新方法＋前5方法。新方法验证R1 CPU先恢复而Fan失败、B原Confirmed归属保留；新R2只Fan→native两命令，CPU零重复；R3零写幂等；字段Unknown／派发后丢回包／外部generation均不重写或完成。

`green`初轮2失败保留：测试误以Auto保留非null FanPlan，实际为null；另一个门槛把所有Unverified页面也当硬失败，影响既有OEM未知boost只读范围，已撤掉该范围扩改。修正后`final`6/6，加三类guard后`complete`7/7。真实产品RED为`red`的RecoveryRequired预期／Applied实际，不混淆fixture修正。

root核TRX、815输入、17真实配置／日志零变化、77新host产物；host构建0警告／错误。独立静态审查无新增问题。前轮GUI895文件及全部前轮972产物hash仍有效，客户端／依赖未改，复用前轮实际离线主页／托盘退出证据，不重复启动／构建。当前后台已构建、未启动，无候选进程／IPC，硬件命令0；不据隔离结果称实机恢复通过。

前轮同类生成目录清理已被自动审批拒绝（仅“blocked by policy”）；本轮生成目录已检查分类但未重复尝试删除。新host、原GUI及恢复／验收证据保留；不清理源文件或旧拒绝目标。

## 剩余与下一步

仍待：HOME-02/03实机应用、效果与立即准确恢复；Skipped／Partial完整策略、持久服务重启后的分支恢复；OEM／Fan协议与GPU锁getter等原门槛不变。没有新增未知EC、1060或AUTO写授权。

下一HOME-03迟到命名管道回复后下一查询：核请求相关性、旧连接失效和是否误重发；先复用现有测试，只有确证缺口才补最小fixture。已通过两个HOME-02失败续跑单元不重测。所有实机数值测试仍须新鲜原值与准确逆操作，无法独立证实的留最终验收。不安装、不发布。
