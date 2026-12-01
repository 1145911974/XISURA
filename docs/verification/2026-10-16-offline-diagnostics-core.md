# 离线诊断包核心链路：后台实测

- 19:43在独立进程直接加载当前LightingRevisionCandidate中的ControlCenter/Diagnostics/Contracts DLL；AppContext仍为候选目录，模块版本来自实际候选。独立不存在的命名管道使该测试客户端连接取消、IsConnected=false，不断开现有17380客户端或30076临时后台。
- 调用实际SupportDiagnosticCollector.CollectAsync离线路径，读取本机设备库存、现有日志、SC查询和相关服务事件；不调用硬件控制、服务暂存或新遥测采样。再运行实际SupportDiagnosticBundle与DiagnosticDestinationCopy，仅写C:验收临时目标。
- 完整本地包11条目、10条SHA-256校验、3个JSON解析均通过；个人路径/SID模式扫描通过。实际创建及覆盖自己的临时目标均通过，复制暂存无残留。ZIP SHA-256 `C4D175607DA30D236F8E27D913E971DDAB50D87503D852147DBE2E9A8BCC5591`；原始ZIP验证后已删除，仅留摘要/复验工具源码。
- 6项SupportDiagnosticBundleTests及2项DiagnosticDestinationCopyTests通过，涵盖脱敏/校验、白名单、无效服务包回退、受限日志读取、取消、失败复制保留旧目标并清暂存。测试Debug既有PRI257/PRI263资源警告保留，输出已clean。无业务源码改动。
- 首次工具因JIT提前解析Private=false引用而加载失败，尚未采集；将强类型执行分离到注册解析器之后并显式加载候选程序集后通过。不是产品导出失败，也不将该次失败当作业务回归证据。
- 当前客户端17380/host30076保持，109停止/禁用；候选DLL哈希、两原配置及命令日志前后不变。加入候选目录的3个验收工具文件已由工具清理，正式DLL未改。证据 `C:/Users/Administrator/AppData/Local/Temp/XisuraOfflineDiagnostics-20261016/verification.json` 及host.log、baseline-hashes；复验源码在其host目录。
- 本次覆盖真实候选的离线采集/打包/复制核心链路；未重新操作GUI保存对话框或切断当前UI连接。此前在线UI新建/覆盖证据仍见diagnostic-export-ui.md；最终安装版及关闭客户端后的候选服务独立留存仍待，未安装发布。
- 自动审批拒绝包含临时日志删除的复合清理命令，理由仅“blocked by policy”，整条未执行且未重试删除。656字节首次加载错误日志、空日志及验收工具构建目录保留C: Temp；已另行完成只读状态检查和两个测试项目的标准clean，不把保留物称为已清除。
