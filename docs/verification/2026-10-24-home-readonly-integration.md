# 最新 HOME 后台与 GUI 只读联调

- 证据：`C:/Users/Administrator/AppData/Local/Temp/XisuraHomeReadOnlyIntegration-20261024`。
- 使用最新 PostWrite host（77产物）与输入未变的原 GUI（895产物）；816构建输入和17保护文件／备份 SHA256 核验一致。没有重复构建或新增测试方法。
- 普通 RunAs 启动受控后台，原干净 journal；没有 pending-session-probe。dispatcher 仅放行查询，provider 的所有写入口拒绝。22请求全部为 getDeviceState，stderr空。
- 实际 GUI 主页显示 Turbo、RTX4070及温度／风扇数据；已有截图。托盘正常退出，后台 stop-file 正常退出码0；root独立核候选进程与目标管道均不存在。
- 17保护文件准确不变，RestoredPreferences为空，硬件控制写入0。不是子档实机应用／效果／退出恢复验收。

## 正式重启候选

`formal-restart-review.md` 排除指定的“旧会话恢复→新会话→旧B覆空未决日志”链：正式 requireClientSessions:true；未决旧会话阻止 Begin；新会话前恢复、持久化、Completed及归档验证均须成功。默认 legacy API 的静态疑点不作为正式可达生产缺陷，不修改代码。未证明跨重启 B lease 重建或全部恢复路径。

## 下一动作

1. 将未检索的 V35 release／tag／issue 附件范围收口；只有新增准确读写与逆操作合同才重开 OEM／Fan 实机准入。
2. HOME-02／03保留实际应用与准确恢复待验；先逐项列出 Follow 触及字段、鲜读基线及独立逆操作，未知项不写，不将只读联调当作通过。
3. 一般 Partial／SubmittedUnverified、复杂明细和持久恢复仍待；已过9服务方法＋1客户端方法不扩测、不重做。阶段4/7、70ID、目标active；AUTO关，不安装发布。
