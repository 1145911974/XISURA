# R12补丁与验收证据的GitHub备份

已上传至既有[草稿PR #1](https://github.com/1145911974/XISURA/pull/1)，提交[`832107e3390af8c36ee19ab1f39ad728a7cf96d0`](https://github.com/1145911974/XISURA/commit/832107e3390af8c36ee19ab1f39ad728a7cf96d0)，单parent=`cc32607aa5c9c1f605731f60ce1e3ce822a713df`。Tree=`eeef0946eea19d2583b849f6fbe51c23bf48017a`。

11文件：R12窗口消息接线、内部缩放状态类、4个测试方法；STATE/固定台账；HOME-06/07用户验收与SET-02手动缩放报告；最新8/8 TRX、结果、源码构建哈希及明确标失败的空跑结果。原窗口远端preimage严格等于移除本轮插入后的源码；相对原head台账仅HOME-06、HOME-07、SET-02变化。精确tree差异与文件字节已独立核验，无删除或非允许文件。

使用GitHub blob/tree/单parent commit及期望head条件的非force ref更新，不创建本地提交、不改真实index/HEAD。普通匿名API读回遇限流后改用现有授权连接器读取；11个blob逐字与冻结本地内容相同，commit/tree/parent、open draft、main/113标签不变全部核验。[独立读回](retained/2026-10-28-fit-sizing/github-backup/independent-readback.json)、[精确范围](retained/2026-10-28-fit-sizing/github-backup/tree-validation.json)、[本地及安装版身份](retained/2026-10-28-fit-sizing/github-backup/local-after.json)。

本轮无新构建、候选启动、硬件操作、安装、正式Release发布或文件删除；113安装GUI/Service哈希再次确认。主分支`8a9dd15bac2e85ba088bdf346d5cb9b3eb467a8a`，113标签`daa4ea5b6254e8f120cafad19592319d27852a30`。整盘索引、用户数据库、无关脏工作树未上传。

31/79完成、48未完成、39.2%，本轮新增闭合0；SET-02/AUTO-11继续Open，运行审批及协议/恢复证据缺口不因备份而通过。全量ETA仍无可靠依据。本报告和本地STATE中的提交自引用是上传后记录，不属于该11文件快照。
