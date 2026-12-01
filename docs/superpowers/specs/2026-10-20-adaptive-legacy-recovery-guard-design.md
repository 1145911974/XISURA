# 遗留自动化快照：暂停自动写入

目的：当前独立AdaptiveAutomationStateStore.Recovery仍会加载，但其写入/恢复方法已无生产调用；worker及自动提交只校验epoch/owner/revision，不能将遗留非空记录视为无待办。

选择：保留原记录，阻断新自动写入及有效Enable；允许Disable关闭调度。另一方案是实现旧整机快照恢复，需要独立归属、crash-pending及override语义，现证据不足，继续排队。删除旧记录违反恢复约束，不采用。

最小实现：两个worker读store后先停；自动入口和执行前二次核验、lighting intent解析拒绝；Store.SetConfiguration在修改任何字段前拒绝有效Enabled=true。拒绝NoMutation，不改原会话End恢复器、不猜快照目标、不改变正常无旧记录路径。

验收：真实公开TryBeginRecovery产生合法C:隔离记录；Enable拒绝字节不变、Disable保留；自动提交不访问fake硬件；lighting tick不读取native mode、不写。≤3新方法，必要既有退出freeze回归合并≤10。红→窄修→同单元一次验证。生产变化后重绑定所需产物；实际启动只读候选，原权威/14配置不变，再正常退出。

执行依据：用户已要求休息期间问题自主解决；本修复落实既定“不覆盖原未决”约束，不需新增产品选择。禁止提交/安装/发布，保持现有全部改动。已自查范围、错误与未知边界，无额外功能。
