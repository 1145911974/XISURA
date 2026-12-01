# 模式入场副作用导致退出冲突

当前阶段4：**1/6**；H08c仍10/18流程观察。本轮操作是主页主模式按钮，不是Office:1预设槽，不增加槽验收数量。

## 实机失败与准确恢复

- 原会话：`5f5b4d70-b543-4f95-9ca4-6e7d59a12872`；服务`86d62454-3a7f-440d-b053-5fbbf9ddc859`，epoch`639285259960639730`。
- 用户由游戏切办公后托盘退出报“操作未完成”。恢复operation：`1258374b-7407-4380-940d-0b24d6c90164`；原记录Closing，模式及PPT/TDC/EDC冲突。
- 19:59独立只读捕获：Quiet、PPT55W、TDC80000mA、EDC120000mA；CO八核−50。原捕获：Balanced、120W、108000mA、160001mA、CO八核−50。
- 仅按本会话原记录进行必要恢复：校验session/service/epoch、设备键/V35、进程出生时间、三份原记录哈希、当前Quiet及三个限值；先保存独立恢复意图，再通过已准入method8写回原Balanced。未新增调参测试、未改原恢复记录。
- method8双次读回及独立捕获确认Balanced、120W、108000mA、160001mA、八核−50；原橙色`#FF7F00`、亮度3保持。13组控制对照全部一致；GPU基础频率自然变化不当成偏移变化，127节点偏移仍全部零。
- 原GUI真实托盘重试后退出，同一operation/session Completed、17/17 Verified、GPU ready、unresolved为空、ownership清除；监护进程随后正常停止后台，HostExit=0。最终独立后验13组仍全部一致。
- **首次正常退出仍判失败**。这是“独立准确恢复→原会话托盘重试收尾”，不能冒充修正版正常模式生命周期通过。

证据根：`C:/Users/Administrator/AppData/Local/Temp/XisuraMatureAdoption-20261025/`，保留`exit-failure-20261025-195917/`、`original-mode-restoration/`及`candidate-admission/latest-gui-admission/`。原JournalRoot继续使用，未换空日志。

## 根因与修复

`BuildExitPlan`为模式所有但没有独立ownership的性能字段生成expected=启动baseline。原生模式写入改变PPT/TDC/EDC，却未记录其后态。退出的邻接字段保护因而把软件自身副作用判为Conflict，在恢复模式命令发出前即拒绝。模式编解码并无本次故障证据。

- 两个模式入口均在写入前捕获高级状态，成功写入后双次鲜读稳定后态。
- 仅记录真实变化、已知可读且前态匹配原session baseline或同会话Confirmed owner的性能/灯光字段；保持原baseline、origin及精确CO details。
- 持久化后再进入后续页面写入。Windows索引和方案继续由原scope管理。
- 保留退出冲突保护；不在退出时追认当前值，不倒填本次旧失败计划。
- 进程外部恰与模式命令并发写入仍不能仅凭接口读回证明来源；不放宽未知协议及外部漂移保护。中断于模式写入与副作用持久化之间的旧计划，不推测后态。

变更：`HomeServiceRuntime.Control.cs`增加4行调用；新增`HomeServiceRuntime.Control.ModeEffects.cs`；新增4个ModeEntryEffects测试；fixture仅增加灯光模拟setter。

## 验证与下一步

RED：legacy/configuration两测试因缺`performance.pptWatts` ownership抛KeyNotFoundException。GREEN：4/4。

主对话独立验证10/10：4个入场测试、4个原模式恢复续跑测试、2个Windows外部漂移保护测试；0失败/跳过。TRX位于`C:/Users/Administrator/AppData/Local/Temp/XisuraModeEntryEffects-20261025/verification/`。编译未出现警告/错误。

修正版实机主页“办公→托盘退出→准确原值恢复”仍待用户操作后独立后验；不得用隔离通过或旧会话重试收尾替代。下一先闭合本缺陷，再恢复Office:1及其他剩余槽次序。不安装、不发布。
