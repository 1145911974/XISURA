# 恢复日志发布缺口修复

阶段4软件准备。当前权威产物：C:/Users/Administrator/AppData/Local/Temp/CpuProtocolAudit/journal-publication-build.json；10关键方法通过，只读候选预检通过。没有启动有效可写host、实机调参、安装或发布。

## 变更与边界

- AtomicJsonStore先写完并flush临时文件，轮换旧备份但不搬走current，再用File.Replace替换并留存原current为.1.bak；首次写入使用不覆盖的Move。读句柄允许Delete共享，已打开reader仍可读旧快照。
- 构造/读/写均拒绝“current缺失但1..3备份仍在”，不自动选旧备份、不建空权威。原文件若在本次写入期间消失，不退成首次创建。
- Restart不再先删除已完成A计划；B发布前重新核对当前A的精确内容及已完成归档，在原恢复gate内替换。缺少或不匹配归档仍拒绝，保留证据。
- internal beforePublish仅用于确定性故障注入，公开二参数构造不变。

采用[.NET File.Replace](https://learn.microsoft.com/en-us/dotnet/api/system.io.file.replace?view=net-10.0)的备份替换接口；[Windows接口文档](https://learn.microsoft.com/en-us/windows/win32/api/winbase/nf-winbase-replacefilew)记载部分I/O失败可能让旧文件只留在备份，因此仍须上述缺文件拒绝，不能把系统调用当作无条件成功保证。未做断电/睡眠或真实服务崩溃测试。

## 验证

3存储方法：发布前中断时第二实例仍读旧current、清除temp；连续成功后current/三层备份及旧reader内容准确；只剩备份时新旧store均拒绝且不覆盖证据。

7原恢复方法：A→B恢复正确基线、精确归档拒绝、外部值保护、缺失/损坏计划拒绝、实际worker循环、真实管道正常/失败接续。均为fake硬件/进程、C:私有fixture。

两次有效红跑分别复现空快照及缺文件未拒绝。首轮集成9/10，A→B因原“计划已存在”门槛保守拒绝；补齐精确归档传递/再次核验后，同10方法全过，相关源码指纹稳定。未放宽原断言、未扩大测试矩阵。

证据前缀CpuProtocolAudit/journal-publication-：red、orphan-red、green、final日志/运行记录，输入指纹、build、boundaries及preflight。十真实配置/原恢复日志哈希不变，原目录无客户端会话，109停禁用；fixture残留0。保留这些当前产物/证明，避免重复构建。

## 下一步

受控核对真实候选零写启动/退出：先新鲜核对全部GPU退出目标本已为零、CO原值且−30覆盖未激活、自动化关闭及正常停止方式，再决定启动；不能把该小范围检查当作最终−30/完整实机验收。

风扇EC未知不阻断Begin/Configure或无风扇归属的退出；实际风扇项目仍缺可信Blding依赖。当前仅发现WinRing，历史F:/JiaoLongControl/Drivers/Blding两文件已不存在，不执行旧安装脚本、不盲换驱动。CO正值可保存但拒发问题及未应用补丁保留阶段5排队。
