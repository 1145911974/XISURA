# Luna Max并行执行：阶段4准备

用户2026-10-19要求多开Agent。主线程+3个gpt-6-luna/max；仅阶段4进行中，七页清单是阶段5准备，不提前宣告验收。

| Agent | 独占交付 | 验证/交接 |
|---|---|---|
| /root/luna_entry_safety | CandidateJournalRootSafetyTests.cs；parallel/luna-max-stage4/entry-safety.md | ≤2关键方法，reparse拒绝/原记录保持；主线程统一构建 |
| /root/luna_page_closure | parallel/luna-max-stage4/page-closure.md、page-closure.csv | 七页70个ID，复用证据、准确缺口、可自主任务及实机条件分开；至少核实6个可分派项，不虚增 |
| /root/luna_candidate_preflight | tools/Test-XisuraLifecycleCandidate.ps1；parallel/luna-max-stage4/candidate-preflight.md | 仅哈希/原日志/服务进程只读预检，禁止启动/修复；解析及fixture检查后主线程复核 |
| /root | 生产入口、恢复安全/跨文件复核、公共进度、产物与集成验证 | 当前7方法通过；收齐源码后必要联合测试，总≤10方法 |

禁止并发dotnet；子Agent不构建，主线程持Local\Xisura-release108-build。禁止修改其他Agent文件；问题交主线程。无真实调参、软件/驱动安装、109启动、MUX/显示、睡眠重启、游戏跑分轨迹、commit/push/发布。TEMP/TMP及全部输出明确C盘；仅精确清理自建文件/空目录，不删除未知物。

粗估剩余2–4工作日：代码/集成1–2日、实机/回归1–2日；非承诺，不含等待用户与显卡/风扇读取条件的时间。按70项核对和实际产出更新，不以阶段编号换算完成百分比。

2026-10-19轮转结果：入口安全2方法已纳入9方法全过；预检实际只读＋正常/篡改fixture通过；诊断新2＋旧1全过。七页Agent两次transport失败，root接手原账本70ID提取，未声称完成源码重审；该Agent改接CO范围短核对，预设+30可达性仍在查。预检Agent已落盘SET-03事件链报告，不为已接通链路新增仿实现测试。安全Agent发现存储发布缺口，现独占AtomicJsonStorePublicationTests.cs及journal-publication-tests.md准备≤2方法；root独占AtomicJsonStore生产修复，其他人不可修改。当前仍阶段4，其他软件核对只是后续准备。

后续交接：发布测试2＋root缺文件备份测试1纳入10方法全过；root修发布与精确A→B替换。预检Agent补guard影响及既有风扇依赖短审阅；安全Agent补启动/退出写范围短审阅。CO Agent已交未应用补丁（两个validator＋两测试），仅阶段5提案，不称已修或已测。根进度/产物以CURRENT-TASK.md最新段为准。
