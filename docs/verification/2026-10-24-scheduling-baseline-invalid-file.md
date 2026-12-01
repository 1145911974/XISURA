# 本机均衡基准：损坏文件异常处理与部分基准审查

阶段4/7，完整目标active；本单元只闭合客户端异常处理，不新增硬件效果通过，不安装发布。

## 修复与验证

- DeviceSchedulingBaselineStore对坏JSON、未知schema/校验失败抛InvalidDataException；该异常不属于IOException。HomeControlSession.RefreshStateAsync原catch遗漏，外层把连接误置Disconnected。
- 生产仅一行：基准加载的既有catch加入InvalidDataException。复用原warning/log及baselineReadFailed；不改schema1完整性、不重采/覆盖原件、不放行工厂均衡槽。
- 新增1个测试方法、2个DataRow：真实完整CPU快照生成基准→改坏JSON或schema2→新store经真实命名管道/StartAsync/Refresh。RED两个均在Connected断言失败，实际Disconnected；修复后GREEN 2/2、零跳过。
- 同测试验证：只警告一次、后续Quiet状态经生产poll继续发布、基准null、slot2明确拒绝、原文件字节保持/目录仅一文件、executeCommand为0。仅隔离路径与fake服务器，无实机调参。
- Sol独立窄审未发现需修项；审查报告未自称执行测试。

## 候选与实际窗口

- GREEN dotnet test已编译受影响GUI；815输入测试前后SHA一致，895 GUI产物冻结。后台原816输入中仅GUI源码本行变化，77后台产物核验不变；无需重建后台。
- 自动审批拒绝本轮管理员只读后台启动，返回blocked by policy，命令未执行；未换启动通道重试。最新GUI与后台联调保持待验，不能沿用旧GUI检查冒充本轮通过。
- 改做普通权限离线实窗：实际打开主页，截图复核未知值未冒充读回；正常托盘退出。真实17文件/备份SHA保持、无配置恢复写、实机硬件写0、GUI/host/IPC0。
- 自动审批亦拒绝清理已检查的本轮生成目录，返回blocked by policy，未复制/删除/改工具重试。约626MB输出暂留；895文件GUI保留供后续联调，重复输出清理待办。来源、失败证据、TRX、快照与原配置保留。

## 合同审查结论与下一动作

- 首次启动不调参；所有工厂均衡槽使用首次本机基准，不等于原厂Balanced。退出恢复另用ClientSession baseline，本次未改。
- 不能直接删SPL/SPPT完整性条件。当前PerformanceDraft的SPL/SPPT是非nullable参考值45/65；partial若只改store，会把未知显示/保存成参考数字。
- 下一仅完成部分基准贯通设计：schema1兼容且原件不变；明确已知字段coverage及真实native模式；coverage贯通默认envelope、draft、显示、保存和应用intent，未知始终Keep。仍需逐调用方核恢复准入，不能仅schema2+Keep完成。
- 当前V35缺SPL/SPPT读回、只有不匹配V39基准，三Custom:2实际应用/准确恢复仍待。不得借V39、伪造基准、重做已证capture/Complete或未知EC写。

证据：C:/Users/Administrator/AppData/Local/Temp/XisuraSchedulingBaselineContract-20261024（product-evidence/cross-page/design-review及invalid-file-fix子目录）。
