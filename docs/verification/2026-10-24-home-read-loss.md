# HOME-02：首次撤销前SPL读值丢失不能完成原分支

真实RED：Quiet成功将fake SPL65→45后，仅关闭getter，实际SPL仍45。旧首次release跳过splWatts、恢复Balanced并返回Applied；原B字段仍存在，却登记completed。不是外部编辑，也不是此前撤回的ReadFan fixture；本fixture完整baseline确实返回SPL=null。

修复：同context/SID/原generation且Confirmed的原B字段缺当前读值时，阻止native恢复与completed，保留原归属及准确基线。已成功恢复的AC/DC与风扇不重复写。下一次getter仍缺时零写保持未决；getter恢复后，在既有连续generation及双鲜读native门槛下，只恢复SPL65，再恢复Balanced。已知外部SPL52仍走原CAS跳过，不覆写。

首轮修复验证7/8：新R3写SPL65后，原执行器将owner临时置Unknown，动态RequiresAdvanced(plan)转false，精简读回令SPL落为SubmittedUnverified。第二处单行修复：派发后高级读需求同时包含实际HasAdvanced(next)，不改变预检、写权限、归属或轮询。最终8/8、零跳过；两路独立审查无阻断。一般派发后真实读失效／SubmittedUnverified及持久恢复仍未全部闭合，不能据此宣称已完成。

- 新后台host构建：0警告、0错误，77产物核验；尚未启动。
- 输入816项、保护文件17份保持；GUI与依赖未变，原895文件核验复用，未重复启动。
- 实机参数写0，无硬件后台／候选IPC；fake测试不代表实机效果、准确恢复或用户验收。
- 本轮仅两生产文件及一测试方法变化；此前7方法有效结果保留。本对话相关单元共9个不同方法，未超10个上限。
- 新host、TRX、源码快照、失败日志与审查留存。新建迟到reply测试单元的artifacts清理已被自动审批拒绝，原因“blocked by policy”，没有删除或换工具重试；本单元生成物已分类，未重复相同清理动作。

证据：[工作单元](C:/Users/Administrator/AppData/Local/Temp/XisuraTurboReadLoss-20261024/)、[最终核验](C:/Users/Administrator/AppData/Local/Temp/XisuraTurboReadLoss-20261024/root-verification.json)、[恢复边界审查](C:/Users/Administrator/AppData/Local/Temp/XisuraTurboReadLoss-20261024/final-review.md)、[高级读回审查](C:/Users/Administrator/AppData/Local/Temp/XisuraTurboReadLoss-20261024/advanced-read-review.md)。

下一：先审HOME-02实际派发后读回失效／SubmittedUnverified是否仍误完成，按合同最小复现；随后持久恢复及HOME-03旧连接失效。实机准入与OEM/Fan/GPU/AUTO项目保留；不猜协议、不试1060/80/93/未知6B，AUTO关。70ID阶段4/7 active；不安装发布。
