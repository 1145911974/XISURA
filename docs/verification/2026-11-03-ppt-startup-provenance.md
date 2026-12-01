# PPT漂移：启动路径与模块来源

PPT65→120仍未定责；本轮新增二进制来源和启动路径证据，无产品补丁、构建、GUI/硬件会话、安装或发布。固定79项：完成31、剩余48（39.2%），新增闭合0，全量ETA仍无可靠依据。

证据在[retained/2026-11-03-ppt-startup](retained/2026-11-03-ppt-startup)。所有DLL检查使用PEReader，不加载或执行目标程序集；官方发布ZIP只在内存中核验，没有写出/执行二进制。

## 实际模块与官方版本绑定

1. 安装版`LibreHardwareMonitorLib.dll` SHA256仍为`984B539048880D37257A5EDEAB36378152C54943069F400D68A34565292D35DA`，与事故时已核对的DLL及现有NuGet 0.9.6缓存相同；ProductVersion关联LHM commit `3d331e3370efb858411f19511373eff65a218701`。
2. PE内嵌资源`LibreHardwareMonitor.Resources.PawnIo.RyzenSMU.bin`，长度38,036；SHA256 `0CF0FE1296C5C38F4BEE0F96352B35F14D32AB97CB58FD17600646D98507D8AA`。内存计算Git blob SHA1 `efc55f7748e61d9c3dd4e0ad92ff3e78479e31c3`，与LHM固定tag树的资源条目及长度一致。
3. LHM该资源最后修改commit `4b3ed8bb4623128927480aaa8cdf0d9e09ebc999`明确链接PawnIO.Modules release `0.2.2`。发布tag指向source commit `e12a858d952461ee2e919897cacbff7f905fe370`。
4. 主对话独立读取官方`release_0_2_2.zip`至内存，先核47,526字节和官方asset SHA256 `B9E05E52C07FD76B7F9DB3DA0F542B710D55511DC995D4F4CA08E9179B4C4032`，再解读其中唯一`RyzenSMU.bin`；模块SHA256与实际内嵌资源完全一致。见`official-release-module-match.json`及可重放脚本。

已证明发布二进制身份及release tag源码关联；没有证明可重复编译，也未独立验证tag签名、PawnIO驱动原生实现或固件内部行为。

## 对应release源码的加载与读取

保留`pinned-RyzenSMU-0.2.2.p`，SHA256 `072AF741E2F0AE6E8730133E5EADF6D257400923AD62BD63D24C7523FAF0914C`；详细行号见Sol的`release-callback-review.md`。

- `main`649–692仅CPU识别、PCI ID读取、检查和模块变量赋值；没有SMU命令、PPT、模式或CMEN显式设置。该版本没有显式unload/init/exit回调；不能套用较新main分支的卸载逻辑。
- DragonRange PM命令仍为版本`0x05`、表地址`0x04`（参数1,1）、刷新`0x03`；表读取514–538逐次映射、读取、解除映射。较新参考main采用缓存映射，属于版本差异，不是已证实的PPT原因。
- 当前产品源码初始化能力探测会进入CO/PBO读取：RSMU `0xD5`（core<<20）和`0x6D`，最终写邮箱响应/参数/命令寄存器。未发现所审托管读取链转入PPT Set、模式或CMEN设置；不能据Read命名宣称完全无硬件写入，或据源码审查排除固件副作用。此项为当前源码传递链审查，不冒充事故逐次调用轨迹。

## GUI身份与启动回放边界

安装GUI SHA256 `415D5CD7AAC7BEBF06D4920D01E5024EF6100689DCC33623167BDF5BE40CD88A`；PE/IL原件`installed-startup-il.txt`：

- `PrototypeWindow::.ctor` IL005E传true构造`HomeControlSession`；其构造IL0064检查该参数，IL00B5创建控制会话并在IL00BA存入`controlSession`。
- `RestoreWhenReadyAsync.MoveNext` IL00E4读取`controlSession`，非null经IL00EB直接退出，绕过后面的`AppliedConfigurationRestore.RestoreAsync`。这是当前安装版正常构造路径的静态事实。
- 事故原始`window-fit-sizing/gui-result.json`却记录候选GUI SHA256 `8CE4891040D8242FBC366E76DCF47F5029308FC3E1F202C81E11F64AFCD05B24`，PID32932，Success=false。候选与安装版身份不同，不能把上述安装GUI结论外推为事故候选已排除启动回放。本轮没有找到并核验该旧候选原DLL；不宣称它已全盘确认不存在。

## 当前阻断与下一步

10:20本会话只读`EnumDisplayMonitors`成功，仅DISPLAY1主屏2560×1600；未改显示配置或输入法，未在主屏代跑。缺事故首次退出→第二初始化的raw/decoded及来源调用时序仍是关键证据缺口。下一轮应取得该关联证据，按PPT真实变化前后区分CO/PBO邮箱、PM刷新、MI读取及退出实际派发；不以重复稳定采样代替，不盲写历史65/120W。

保留少量脚本、元数据、IL与固定官方源码供复核；不重新构建、安装或重复清理已被审批拒绝的目录。
