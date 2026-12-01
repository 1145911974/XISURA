# Home 与 Settings closure review

日期：2026-10-20；工作树：release108。

- 范围：主页快捷行为与设置自启（至多两个待项）。按指令跳过已验证的 SET-02、SET-04 保存反馈、SET-05。
- 源码 / 测试改动：无；只新增本报告。未运行构建或测试，也未启动 GUI、访问硬件或写入任务计划程序。
- HOME：进度页称 HOME-01..09 源码复核未发现确证缺陷（[01-home.md:3](../../pages/01-home.md)）。现有 fake 测试覆盖触控板/Fn 锁定位反转、Wi-Fi/蓝牙直映及只读模式禁用写入（HomeQuickSettingSemanticsTests、HomeViewModelTests）。这不证明主模式、子档、自定义槽与快捷入口的实物效果或恢复；这些仍待集中最终验收，不算通过。
- SET-01：RecordingStartupRegistration fake 覆盖设置 ViewModel 的启用/关闭调用（SettingsViewModelTests）；现有任务 XML 测试覆盖当前用户、交互令牌、提权及启动条件（StartupRegistrationServiceTests）。UI 入口会读回校验并在失败时恢复开关（PrototypePageWorkspace.xaml.cs:617）。这些不覆盖真实 Task Scheduler/安装/登录执行链。
- SET-01 待项：进度页仍列已启用配置、Release 登录链和实机恢复待验（[07-settings.md:20](../../pages/07-settings.md)）；未发现可由当前 fake 行为确认的软件缺陷，真实集成仍未通过。
- 文档冲突：07-settings.md:5 记载 SET-04 已修且实窗回归通过；第9行仍称保存失败反馈有确证缺口、提案未应用。后者是过期状态，与 2026-10-20 最新记录冲突；本轮不重跑、不改该页。
- Root 后续验证：沿用统一 mutex 的构建/测试结果；待其它闭合完成后，把真实登录任务链、设备快捷效果和恢复放入一次集中最终确认，不要求用户当前操作。
- 限制：本结论来自进度记录、源码及现有 fake 测试；未独立证明 Windows 登录、真实设备读回、恢复或最终安装版行为。
