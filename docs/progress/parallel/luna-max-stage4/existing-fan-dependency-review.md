# 既有 Blding EC 依赖只读核对

- 只读查询 Win32_SystemDriver 的 Name/PathName，筛选 JiaoLong|Blding|Bitland；仅返回一项：WinRing0_1_2_0，Running/Manual，`\??\F:\JiaoLong7.3\WinRing0x64.sys`。
- 未发现 Name 或 PathName 含 Blding、JiaoLongDriver64 的服务；未发现可复用的既有 Blding 服务实例。
- `BldingFanEcTransport.cs:17–18` 固定服务名 `JiaoLongDriver64`，文件目录为应用目录下 `Drivers\Blding`。
- `:76–90` 的 `HasVerifiedFiles()` 要求注册表服务 ImagePath 精确指向该目录的 `.sys`，且 `.dll/.sys` 分别匹配源码固定 SHA-256。
- `:93–130` 诊断读取注册状态/服务状态及文件签名信息，并明示 `protocolHandshake=notAttempted`；此核对未执行诊断入口、驱动加载或硬件访问。
- 现存 WinRing0 路径不满足 Blding 注册/哈希信任条件；本结果不支持将其作为替代依赖。
