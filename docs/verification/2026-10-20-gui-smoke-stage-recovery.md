# 候选集成验证脚本：失败收尾与就绪门槛

2026-10-20 20:44，主对话独立完成。目标工具本轮active；唯一阶段4仍未通过，完整70ID保留。上一目标轮仅给出客户端排查建议，未执行项目验证，计无项目进展；本轮取得原版红证据、修正验证脚本并完成隔离验证。

## 已修

- `XisuraLegacyAdmission-20261020/gui-smoke/Run-Stages.ps1`原在GUI启动失败时直接退出，遗漏正常退出、后台停止、配置核对及独立后验。原版StartupFailure只执行Start-Gui，取得红证据。
- 原版就绪等候结束后仅检查host-process文件。HostNotReady场景实际执行后续步骤、退出0并写通过记录，取得误通过证据。
- 现将收尾放入finally：确认就绪后，先通过新增`Exit-Gui.ps1`调用原托盘正式退出，再调用原Stop-Host、Restore-TestConfig及Capture-After。原试验失败和收尾失败分别保留，任一失败不写成功。已退出的客户端不重复退出；活动客户端沿用原路径/出生时间身份核对，无强杀真实客户端或后台的新分支。
- 超时子步骤仍活跃时不并发收尾，保留stage-running身份及原恢复待办，须先处理该进程才能进入下一轮。
- 必须实际观察Ready标记，不凭进程记录存在通过；未确认就绪时不接管未知进程。
- Restore-TestConfig原脚本仅核对14配置哈希，并未盲目复制备份；未修改它。

## 验证

| 隔离阶段 | 结果 |
|---|---|
| 原版StartupFailure | 红：遗漏收尾 |
| 原版HostNotReady | 红：未就绪误报通过 |
| 中间修复 | 5/5通过 |
| 最终StartupFailure / TrialFailure / ExitFailure / Success / Timeout / HostNotReady | 6/6通过 |

仅运行临时目录假步骤，不加载真实GUI、后台、Ui-Functions或硬件探针；持命名构建/测试mutex。超时测试仅缩短隔离副本等待时间，测试收尾只停止副本创建且PID/出生时间/命令行匹配的假子进程。共6个关键场景。

20:44鲜核14真实配置＋原三日志＋8产物＋45源码，70哈希全不变；候选/构建/测试进程0、控制pipe无、109服务Stopped/Disabled；两份PS修改/新增脚本解析错误0。无产品构建、真实候选或探针启动、实机调参、提权、安装或发布。

首次边界核对误把after-boundary的Products/Sources计数当数组，该结果无效，保留boundary-check-invalid.json。改读build.Products及sources.csv、强制数量/路径/哈希校验后才取得70项结论。

## 附件与限制

附件根：`C:\Users\Administrator\AppData\Local\Temp\XisuraGuiHarnessRecovery-20261020`。保留原运行器、测试脚本、原红/中间绿/最终绿、有效及无效边界记录，供复核回退；真实gui-smoke两份脚本保留供后续允许的集成使用。E-1263起逐件登记。

13个场景目录、179个假步骤及运行生成文件已检查，确认是本单元生成。删除命令在CreateProcess前被自动审批以blocked by policy拒绝，无更细原因，未执行、不换通道重试；生成文件暂留C:，不冒称已清理。

本单元只修验证脚本，不改变产品实现或任何功能验收状态。当前Service实际集成、PBO当前UI/归属/准确恢复、物理项、协议及最终用户验收继续保留。原提权启动审批拒绝未重试、未绕过；普通令牌不是已证明的审批原因。下一仍为具备允许执行条件后的同候选集成，不重复已有有效产品构建。
