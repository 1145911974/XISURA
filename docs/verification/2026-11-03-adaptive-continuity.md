# 自动化应用规则：中断与连续证据

修复应用离开或活动证据中断后借用旧计时的问题。仅软件验证；无GUI/硬件会话、安装或发布。AUTO-11仍Open，台账31/79不变；PPT漂移仍未归因。

## 根因与改动

`AdaptiveFilteredSession`在负载缺失后重置负载采集并重新暖机，但在检查应用规则变化前返回；供电未知也提前返回。因此负载/供电缺失期间A离开、稍后返回时，旧`lastRule`及应用/活动计时可能被当作连续证据。最小复现：t2开始匹配A；t3–12负载缺失且前台已离开；t13–14恢复负载但仍离开；t15返回A，原代码直接使用累计13秒授权，实际刚返回。

将规则身份、应用/活动连续性及既有3秒/15秒失效迟滞的观测移到热、供电、暖机的提前返回之前。首次计时仍须暖机完成；已经开始的计时只有对应独立证据继续成立时保留。应用切换或活动证据丢失即重计，不因无关负载/供电缺失一律重置可靠应用证据。实际决策仍通过原热保护、供电、暖机及升档限制；不改IPC、恢复目标或硬件入口。

## 验证

全部[原始结果](retained/2026-11-03-adaptive-continuity)保留；不Ignore、不删断言。

| 结果 | 通过/总数 | 含义 |
|---|---:|---|
| continuity-red.trx | 2/6 | 负载/供电缺失×规则离开/活动中断共4例真实失败；2例独立持续证据对照通过 |
| continuity-green.trx | 8/8 | 6例通过；另含既有前台离开及重现的3秒迟滞回归 |
| service-regression.trx | 602/612 | 普通权限运行，10例均在真实测试管道连接时报UnauthorizedAccessException |
| service-regression-elevated.trx | 612/612 | 同一预构建测试程序集，提升权限后全量通过，零跳过；runner exit0、Elevated=true |
| automation-regression.trx | 9/9 | 自动化项目全量通过，零跳过，含温度缺失/过期升档及热保护回归 |

管道ACL只允许SYSTEM/管理员；未降低产品授权来获得绿色。首次提升helper进程已退出且无result，不计测试完成；最终使用保留的`Run-ServiceRegression.ps1`，通过脚本位置定位工作树。一次不支持的`dotnet test --locked-mode`调用没有执行测试；改为`-p:RestoreLockedMode=true`后通过。612项包含定向用例，不能与8项重复相加。

Sol只读窄审确认首次计时起点、既有迟滞及安全门保持；Luna独立解析首轮TRX与产物SHA。最终提升结果由主对话独立核对runner JSON和TRX。冻结SHA及结果计数见`evidence-audit.json`。

Service DLL仍为`5A60945B1BA70A0BCC6AD1DD7C407B75F2631D7754E113FAD3ECFD6865E791EA`；行为变化位于其依赖Automation DLL：`0C73EA8C83148D5B6657E6E6E7090E73852740C95B4AED258F1323061A8FB33B`，源码输出/Service输出/服务测试目录副本一致。版本字段仍113，GUI未重建；不能将旧GUI或09:36后台运行证据作为这组新依赖的运行验收。

## 剩余

应用启停、活动阈值、跨native/硬件页派发及立即准确恢复仍需实机验证；副屏缺失及PPT未定责期间不进入该硬件会话。保留新Service/Automation候选及服务测试程序集，用于下一轮取证。自动化测试项目bin/obj共71,319,028字节（约68.02MiB），已核实无跟踪文件或reparse point、均为生成物；删除命令被自动审批以“blocked by policy”拒绝，命令未执行，目录仍保留，未绕过。源码及原始TRX保留。
