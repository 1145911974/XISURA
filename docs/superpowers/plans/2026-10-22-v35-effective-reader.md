# V35有效字段读取 Implementation Plan

**Goal:** 复用CPUDoc显式540105字段定义，接通已知读取；保留540108路径，不增加OEM写权限。
**Architecture:** 现有PM读取／decoder原位适配，无新store、IPC、轮询或驱动。SPL未知改为nullable，已知仅PPT/TDC/THM/EDC；PPT不别名FastPPT。完整原始数据见PM单次快照报告。
**Tech Stack:** C#／现有MSTest／PawnIO。

**执行结果：**步骤1–4已完成：行为RED各1，最终Hardware5/5＋Service4/4、713输入无变；latest只读host构建并实际读取四字段，17原件不变、候选0。源码／必要产物冻结，独立root复核及Sol调用链审查通过；不开放写入。CPUDoc后端追链未新增FPPT独立认证；真实V35 AML已明确FPPT／温限为MP1 3E／3F，下一评估直接有效限制路径复用WAL，避开不必要的OEM配置写入。详见[结果报告](../../verification/2026-10-22-v35-pm-prefix.md)。缓存frozen中的本计划为执行前输入，不作为最终状态文档。

1. 保持原生行为提取响应复制边界；测试证明BOOL成功但短／长回包不能成功或污染输出。
2. 添加540105字段测试：槽2／8／10／61，浮点ULP按既有精度处理；0／4／6／62不读取或冒充原值，SPL及Fast/Slow/STAPM为空。坏／短／未知版本拒绝。
3. 最小修改decoder、nullable调用点及响应字节校验；严格守卫不变。两项目定向联合最多10方法，记录713输入及冻结产物，不重复原恢复矩阵。
4. 源码静态窄审。后端只读采集实际读取已知字段并确认未知保留；不创建控制会话或写性能值。更新CPU页／当前位置及证据。可靠FPPT／逐操作WAL／双层恢复／SPL及Fan仍继续，不将读取适配记作全功能完成。
