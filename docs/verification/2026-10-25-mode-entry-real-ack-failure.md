# 修正版实机仍失败：真实回包契约与缓存遗漏

阶段4仍**1/6**；H08c仍10/18流程观察。本轮没有预设槽验收。

## 实机与原值恢复

- 用户反馈模式切到办公后托盘退出仍报“操作未完成”。新失败session`007738be-eed3-4d05-bfb8-0232f959790b`，service`c4089f4a-0e5e-44ca-828c-5f040cdf69af`，epoch`639285339634685776`；恢复operation`0a4c81cb-72e9-4ddd-82c6-026dbdf9e227`。
- 原记录Closing，fields仍为空；mode、PPT、TDC、EDC为Conflict。独立读回Quiet/PPT55W/TDC80000/EDC120000，CO八核−50。
- 按本次原会话记录、当前值、设备/服务/epoch/进程出生及原记录哈希严格核验，先记录恢复意图，再仅调用已准入method8恢复Balanced。
- 独立读回Balanced/PPT120W/TDC108000/EDC160001/CO八核−50，灯光原橙色亮度3；13组原值比较一致。
- 之后原GUI真托盘重试成功，同session/operation Completed、17/17 Verified、GPU ready；正常后台退出HostExit0、无候选进程。最终退出后独立13组比较全部一致。
- 本次首次正常退出依然**失败**；手动原值恢复后收尾不计产品通过。旧修正版运行记录中的Active已经过期，以本报告Completed及后续新会话为准。

## 确证原因

1. 真实`WindowsHomeHardwareProvider`模式成功返回`Mutation=Changed`和`ModeEvidence.VerificationLevel=InterfaceAcknowledged`、RequestedMode/ParsedMode；不填写`VerifiedPerformanceMode`。
2. runtime刷新界面状态接受此接口确认，但返回原result。新增helper只接受VerifiedPerformanceMode，于是实机在读取副作用前直接返回，fields为空。
3. 模拟provider直接填写VerifiedPerformanceMode，未模拟生产回包，导致此前10/10隔离测试没有覆盖这条真实契约。
4. 另发现`ReadSmuLimits`有1秒缓存。即使放开正确的ack条件，模式前读入的缓存仍可能被两次紧邻后读复用。此风险有源码依据；本次helper早退，尚未执行到缓存路径。

责任与修复方向：上一版guard及测试契约遗漏已确认；保留外部漂移/退出Conflict保护，修正接口确认准入并让显式高级baseline取得真正新鲜SMU数据。接口确认不冒充实际性能效果验证。还需评估固件异步生效窗口，不凭猜测加延迟。

## 证据与下一步

证据根：`C:/Users/Administrator/AppData/Local/Temp/XisuraModeEntryEffects-20261025/`。保留`exit-failure-20261025-221247/`、`original-mode-restoration/`及原候选运行目录；不覆盖上一失败的`XisuraMatureAdoption-20261025`证据。

下一工作单元：真实ack/noVerified回包先RED、明确高级读缓存测试、最小修复、独立验证；新构建另存`C:/Users/Administrator/AppData/Local/Temp/XisuraModeAckFreshness-20261025/`，不覆盖旧产物。通过前不再启动候选或请求用户重复同一路径。不安装、不发布。
