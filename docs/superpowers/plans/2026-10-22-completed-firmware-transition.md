# 阶段4：已完成会话跨固件交接

- 根因：旧V39 Completed已全量Verified且无归属，Begin仍比较新V35身份；只删此检查会在End／重启恢复再次拒绝。
- 新capture持久化`PreviousCompletedArchiveSha256`，严格归档后对同一份最终字节验证完整record并取SHA256。只捕获新身份／基线，不重放旧值。
- 共用Verify helper对同一次读取核摘要、旧session／plan完整对应、全Verified／GpuReady。无摘要旧schema保留原身份／key检查。
- Active／Preparing／Closing、未知原值、未决归属、进程／boot／power检查不放宽；不删原journal，不另起空目录。
- ≤10关键方法：跨身份fresh Begin／End；跨身份服务重启；新会话中断恢复；损坏／联合篡改旧归档零写；外部改动保护；未完成跨身份拒绝；旧schema及坏摘要拒绝。
- 先行为RED→最小生产修改→最终GREEN→必要集成构建／只读运行；更新阶段4与CPU进度、证据索引。本单元不调性能值、不安装发布。
