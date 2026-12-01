# HOME-03：同连接迟到回复相关性

真实 ControlCenterClient／专用命名管道隔离通过1方法、2分支（调用取消／真实10秒超时），零跳过。A execute已被fake接收后结束等待；B同连接挂起时发送A迟到成功回复，再发FIFO遥测标记，确认reader已越过A且B原pending TCS未完成；只接受B独有回复。C重复同样交错，验证重复A不串包。共1 execute、2查询、1订阅，无自动重发。fake不接硬件；超时不代表实机NoMutation。

仅新增测试，无生产缺陷或生产修改。首轮CS1061是测试误用GetDeviceStateAsync，已改GetHomeStateAsync；原失败日志保留。最终构建有PRI257／PRI263测试资源语言警告，不称零警告。独立审查无阻断。源码816项与17受保护文件核验；前轮GUI895文件及最新host77文件完整核验复用，未重开窗口。当前新测试构建产物可清理，TRX／日志／源码快照保留。

证据：[工作单元](C:/Users/Administrator/AppData/Local/Temp/XisuraHomeLateReplyTest-20261024/)、[独立审查](C:/Users/Administrator/AppData/Local/Temp/XisuraHomeLateReplyTest-20261024/final-review.md)。

此证据不覆盖真实服务重启／旧连接失效、持久恢复、硬件应用／准确恢复。下一先复现HOME-02普通release前SPL读值丢失导致Partial仍完成B的静态候选；未执行前不宣称产品缺陷。不重做已过模式／灯光。70ID阶段4/7 active；未安装发布。
