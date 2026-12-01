# 灯光退出冲突：只读来源复核

2026-10-21 00:10；阶段4，原会话74e57494-038c-4f9c-a03c-22f101189f42、原退出操作bb9f1643-db53-44dc-ba4d-26624c0ed900继续保留。

- 进程身份复核：后台PID13356路径与出生时间符合host-process.json，Exited=false；原客户端PID32728仍运行。恢复计划仍4项Verified、lighting Conflict，未决仍为原EndClientControlSession。
- 00:10:01服务GetHomeState新鲜读取：Fixed、RGB 0/255/76（#00FF4C）、亮度100/级3、Logo开、速度1、Preview=false。与23:56样本相同；这是服务接口观察，不能代替独立硬件后验，也不能证明期间连续未变。
- 试验导航脚本仅对Nav.Home/Lighting/Automation/Settings执行UIA InvokePattern及只读树快照；没有颜色输入或鼠标坐标操作。
- 当前灯光代码：PresentColor在syncing保护内更新RGB/HEX/色环；ChangeColor在syncing/loading时返回；硬件调色经SetKeyboardLightingCommand。仅凭静态代码与现有记录，不能确认本次颜色来源，也没有复现可修复缺陷。
- 现有events.ndjson最后写入23:47:50，command-journal.ndjson最后写入15:01:09；未匹配23:5时段或本会话/操作ID。日志缺项不能证明没有命令或外部改动，不能据此归责用户或产品。

不重跑入口，不强杀，不改恢复目标/原捕获/归属，不恢复较早#FF6600；无性能写入、构建、安装或发布。待确认是否存在手动/外部调色后，处理原Closing会话；独立后验及完整生命周期继续未通过。
