# 第3阶段：风扇EC恢复重开与原日志绑定

16:53：EC传输恢复与原日志绑定已隔离串联；**尚未接Windows provider的固件强冷恢复/整机会话执行器**。不能据此认为跨服务风扇或实机退出已完成。

- `BldingFanEcTransport.OpenForRecovery`复用现有签名依赖、原生导出及EC锁流程，从原Baseline/Expected/Pending恢复；重开不设置初始化位、不下发目标。新传输器可直接释放原控制；保留原初始化受管位及外部无关位，承认原待确认before/attempted值和固件清请求位。
- 恢复专用实例禁止SetTargets，后续Open也保持恢复路径。Released/Unchanged重开不重复写值；仅捕获而未值写时保留外部原目标并记Unchanged。外改/存储失败不继续值写或shutdown。
- `CreateFanEcRecoveryCheckpointWriterAsync`只绑定原Closing capture、服务/epoch/会话/SID及设备身份；原首次Baseline保持，先核对原期望/待定值，再只允许释放方向WAL。快照/日志缺失或变化保留拒绝；不授普通会话权限。
- 返回的恢复字典与内部核验快照独立。新增用例先证明修改返回Expected会错误改变判定，再复制字典/待定数组修复。

## 验证

4项端口恢复+2项恢复绑定+4项原外改/部分写入/生产绑定/重获回归，最终**10/10**。恢复绑定正向直接连接假EC端口→实际Frame无关的原journal→传输器Open/Clear，逐值写核对原scope及落盘Pending先于端口写；无实机端口访问。

新恢复Open/绑定最初未接时6项失败，接入后通过；字典共享复现单项红→最终绿。已包含：重开零值写、恢复初始化位、无关位保留、pending before/attempted、未写入保留原目标、已释放重开零值写、坏/无日志零端口IO、外改/存储失败零值写及零shutdown、非释放WAL拒绝、capture丢失/返回快照被改不替换原记录。

```powershell
$env:TEMP='C:\Users\Administrator\AppData\Local\Temp'; $env:TMP=$env:TEMP
dotnet test tests/Jiaolong.Service.Tests/Jiaolong.Service.Tests.csproj --no-restore --filter 'FullyQualifiedName~Recovery_open_|FullyQualifiedName~Recovery_writer_|FullyQualifiedName~Managed_ec_external_changes_block_rewrite|FullyQualifiedName~Partial_ec_write_keeps_owned_intermediates|FullyQualifiedName~Production_fan_factory_binds_original_capture|FullyQualifiedName~Production_fan_reacquisition_preserves_first_baseline' --logger 'console;verbosity=normal'
```

服务及依赖编译、diff检查通过。C:临时 `CpuProtocolAudit/fan-native-reopen-{red,green}.log`、`fan-native-binding-red.log`、`fan-recovery-binding-mutation-red.log`、`fan-native-recovery-{final.log,boundaries.json}`。16:53:17核对10原配置/原GPU日志哈希不变，无真实会话/候选/host，109停禁用。GUID目录自清，必要构建/证据保留；无GUI改动，不重复开窗。未操作本机风扇/参数、睡眠、显示切换、安装或发布。

下一步：provider中组合原EC恢复绑定/传输器与原固件强冷记录，再接整机会话风扇步骤及失败续跑；当前后台仍未自动启用跨服务恢复。其他GPU/模式/CPU/复合未决及客户端交接继续按主计划排队。
