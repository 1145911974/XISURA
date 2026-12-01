# OEM原配置进入启动原值

阶段4，接续成熟92读取器；保持OEM性能写入guard关闭。本单元只完成启动原配置留档，不冒称逐操作WAL或恢复完成。

1. 三个分组方法先观察行为RED：包装链捕获／Preparing和Active重入不重采；未知／失败与取消／epoch中断；不可变原捕获、时间校验及旧JSON。
2. `IHomeHardwareProvider`可选getter默认null，两个包装器转发；Windows沿用既有92读取，未知主板返回null。
3. 新会话读取现有整机baseline后捕获原配置，随后复核boot／power／epoch／identity，再随`ClientControlBaseline`原子保存。已有会话提前返回；旧记录不补写，读取失败为未知，取消继续传播。
4. 非空快照校验有效采集时间且不晚于会话capture，保留六个原始字节，禁止套有效限制范围。基线变更仍由SameCapture拒绝。
5. 关键旧回归＋三新方法合计≤10；root独占构建。输出变化再构建显式只读host集成；无GUI变化，不重复已过页面实窗。保存源码／产物及哈希，更新证据与CPU条目。

本轮并行源审仍未找到540105限制槽位确证，不扩大540108白名单。后续：有效限制getter→逐操作WAL／FPPT、CTCL双层恢复→SPL附加作用→Fan映射lease；完整70ID与用户总验收继续保留。
