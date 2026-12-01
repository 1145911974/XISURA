# V35 本机退出配置暂存验证（2026-10-25）

LIFE4-02 部分推进，阶段4仍0/6。本轮只验证下一新会话的配置文件；未激活、未开始新会话、未改变原Active或硬件，不构成本机−30实际退出验收。

## 已证

- 当前V35采集与原capture设备键一致：`A8C85A796DD852B04C695AD542FADAF5F795E6D01DE904B40D102DED17F2A70C`。隔离JSON为schema1、该完整键、`curveOptimizerAll=-30`，SHA256 `9548E9D8FCCE9B34960B7962BD41049425C6D0A2A804E549E7C48B9A33A46A3B`。
- 直接调用已构建客户端的生产`ExitDeviceDefaultsStore.LoadCore`：本机键读取−30成功；不同设备键抛出`InvalidDataException`。没有以自写解析器替代生产校验。客户端DLL SHA256 `3CC047AB8E3F92BAAB595056F40D03E224014D7DD44AFD28C2718CFCB5426BA4`，Contracts DLL `13BC76ACC039B77C4E0E365004B05B9167044B405D96E86E0374F8B8A6E2BC25`。
- 实际AppData的`exit-defaults`目录文件数仍0；原会话`e7ddb8e4-516a-4f48-8178-d5c5c665624f`的ExitDefaults仍null，capture原字节不变。历史CO−50来自前轮采集，本轮未访问硬件，不能将它称为本轮鲜读。
- 00:49进程/文件后验：GUI42220出生FILETIME `134373220231064555`匹配且响应；服务候选进程及IPC均无，109服务Stopped/Disabled；17份保护文件全部SHA匹配`retained-boundary.json`。

## 失败与修正

首版反射参数为PSObject，转换string失败；上一轮已改为显式string。续验时生产正确拒绝不同设备键，但PowerShell外层`MethodInvocationException`未被仅捕获`TargetInvocationException`的观察脚本接住。本轮改为沿InnerException链确认`InvalidDataException`，其他异常仍抛出；仅用`-VerifyExisting`续验原暂存文件，最终exit0。初版、失败脚本及已有日志保留；两份旧日志为空，不将其视为失败详情证据。

后验观察脚本首轮控制台投影显示null，保存的JSON包含真实值；已将控制台投影改为PSCustomObject，并直接读取原JSON确认，无重复硬件采集。

## 附件与下一步

附件根：`C:/Users/Administrator/AppData/Local/Temp/XisuraV35LifecycleAdmission-20261024`。结果为`staged-v35-exit-defaults-result.json`、`staged-v35-terminal.json`；成功日志`staged-v35-exit-defaults-verification-wrapper-fixed.log`。冻结副本及逐件SHA见`staged-v35-evidence.csv`。

原Active/旧GUI继续保留。前轮现场PPT120W、灯光#7200FF不同于原capture的65W/#FF7F00，来源待用户已提问题的答复；本轮不覆盖、不关闭原GUI。下一先闭合旧会话合法收尾，再把暂存配置用于新会话的准确设备绑定及实际退出链；随后最新GUI集成、H08c逐槽与每点立即精确恢复。禁止重复软件10方法或无输入变化重建；未安装、未发布。
