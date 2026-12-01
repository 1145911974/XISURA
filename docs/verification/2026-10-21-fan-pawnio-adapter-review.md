# FAN-P02：PawnIO端口接入最小边界复核

2026-10-21；仅静态复核。结论：可把现有签名LpcIO模块作为Blding寄存器事务的端口后端；不能因此开放风扇写入。保留原WAL、归属、恢复及退出路径，不另建PawnIO风扇控制器。本轮只新增本报告，无源码/测试修改，无硬件、驱动、服务、GUI、构建、安装、发布或提交。

## 证据与当前阻断

- 生产候选引用`LibreHardwareMonitorLib 0.9.6`：`Directory.Packages.props:15`、`src/Jiaolong.Service/Jiaolong.Service.csproj:13`。已研究候选原有资源`LibreHardwareMonitor.Resources.PawnIo.LpcIO.bin`，17172字节、SHA256 `3DCF8B2BC80FF642D97C4608511A818642B5BF315FF53DF3DF393D043E71D101`；与LHM提交`3d331e3370efb858411f19511373eff65a218701`资源相同。不能替换成已清理的最新18076字节模块。
- 原有PawnIO驱动SHA256 `FCA6E7D58B0CF38DBB913A2B9E532F48629145D395F454B16A9F58E97B8D3940`，既有只读研究记录为Running、Authenticode Valid/Microsoft WHCP。产品签名兼容清单绑定版本`2.2.0.0`、publisher `namazso`、同一SHA；清单publisher与Authenticode签名者是两种证据，不互相替代。
- 首轮只读：slot1、`2000=55`，13次读、143次地址选择输出、EC数据值写入0；`1060/B20/C83C/C83D=0`，tach与同期WMI不符。只证明驱动接受模块及端口访问可达；四个零不能当恢复基线。
- 当前FAN-P01在`BldingFanEcTransport.VerifyOwnedRegisters`和`OpenForRecovery`拒绝`1060.bit7=0`基线。端口后端必须原样保留，不能为取基线先置位1060。即使bit7已开，V39通道/编码、B20语义、可信自动态及释放证据仍须独立闭合。
- 研究材料：`C:/Users/Administrator/AppData/Local/Temp/XisuraProtocolResearch-20261021`；总证据见[协议研究](2026-10-21-github-protocol-research.md)、[接续路线](../progress/2026-10-21-pawnio-fan-route.md)。jCodemunch索引时间为2026-10-13，落后于当前FAN-P01；本文关键实现以当前工作树目标方法核对，不采用旧索引行号。

## 已有实现可直接承接什么

下列路径均相对仓库根。

| 位置/符号 | 已有实现 | 接入要求 |
| --- | --- | --- |
| `Home/PawnIoCurveOptimizerTransport.cs:11`，`IPawnIoDeviceApi` | `Open`、`LoadModule`、`Execute`测试缝。该文件位于`src/Jiaolong.Service/`。 | 复用设备API边界；不要共享CO的RyzenSMU/MSR句柄。每个Pawn模块独立句柄。 |
| 同文件`OpenModule:97` | 打开`\\?\GLOBALROOT\Device\PawnIO`，access `0xC0000000`、share `3`、OPEN_EXISTING `3`；Load IOCTL `(41394u << 16) | (0x821u << 2)`；失败关闭句柄。无启动服务。 | 机械提取原生调用为`IPawnIoDeviceApi`的生产实现，保留调用者的生命周期守卫；FAN只加载固定LpcIO资源。 |
| 同文件`ExecuteCore:518` | 函数名占32字节，随后8字节参数；Execute IOCTL `(41394u << 16) | (0x841u << 2)`。 | 当前只要IOCTL成功就返回true，短输出可能补零。端口读取必须验证返回恰好8字节、值在0..255；零字节或短读不能产生“0”基线。 |
| 同文件`ReadEmbeddedModule:551` | 从`typeof(Computer).Assembly`获取内嵌模块。 | 复用此程序集及资源读取方式；FAN用完整固定资源名、长度和SHA校验，拒绝缺失/歧义/替换。不要读取临时研究目录中的bin作为产品输入。 |
| `Home/PawnIoDependencyProbe.cs`，`ReadInstalled` | WMI读取驱动路径、PnP版本/publisher、文件SHA；`ManifestResolver.Resolve`比较签名清单依赖。 | 该probe不检查服务Running，也不执行Authenticode校验；不能单独作为“已运行可信驱动”守卫。打开前补查已有服务状态/路径/哈希/签名，任何不符拒绝；绝不StartService。 |
| `Home/BldingFanEcTransport.cs:447`起，`SelectRegister/ReadRegister/WriteRegister` | 原4E/4F索引协议；`WriteRegister`先`SaveCheckpoint`，再记录pending/HasWritten/attempt，再发送事务。 | 只替换字节端口来源；保留整个顺序、异常及计数。适配器不认识C83C/D、B20、1060，不私自重试值写或清理寄存器。 |
| 同文件`VerifyOwnedRegisters/SaveCheckpoint/Clear/OpenForRecovery/Dispose` | mapping守卫、owned mask、pending候选、checkpoint及恢复限制。`Dispose`遇HasWritten拒绝关闭。 | 不复制、不改写恢复逻辑。现有`Clear`是经现有语义定义的释放，不能宣传成已证明的任意非零原值恢复。 |

研究源`LibreHardwareMonitorLib/PawnIo/LpcIO.cs`已有`SelectSlot/ReadPort/WritePort`对应调用，内部类型不宜反射接入；`PawnIo.Execute`失败返回零数组，不适合作为可信基线读取API。只复用既有二进制资源和明确的IOCTL格式。

研究源`namazso/PawnIO.Modules@24425a5/LpcIO.p:128–152,193–236`说明slot1为4E/4F、`select_slot`会reset模块状态、pio接口要求ISA互斥；`main:288`只检查x64。这是固定研究源码的事实，不能据此宣称17172字节候选二进制所有内部行为均已源码证明；候选哈希、模块接受及受限操作另由首轮证据绑定。

## 最小端口契约与锁顺序

建议一个内部接口及一个PawnIO实现，名称可沿项目习惯调整：

```csharp
internal interface IFanEcPortAccess : IDisposable
{
    IDisposable AcquireBus();
    void Open();
    byte ReadByte(ushort port);
    void WriteByte(ushort port, byte value);
}
```

- `PawnIoLpcEcPorts`只接受4E/4F；固定`ioctl_select_slot([1], out0)`、`ioctl_pio_inb([port], out1)`、`ioctl_pio_outb([port,value], out0)`。函数、参数数量、端口和字节值固定检查；不暴露任意Execute、slot切换、`find_bars`、SuperIO helper、PCI/MMIO或扫描入口。
- `AcquireBus`取得`Global\Access_ISABUS.HTP.Method`；Blding实例级包装先AcquireBus，再进入现有静态`WithEcGate`取得`Global\Access_EC`。现有7处EC事务调用统一经过此包装；无Pawn后端时保持原EC路径。不能只给每个inb/outb分别加锁，也不能在已持有EC时才取ISA。
- 顺序固定：provider现有command/gate → ISA → EC → 模块加载/slot或完整寄存器事务；释放EC → ISA。锁超时不I/O；新增ISA锁遇abandoned也应释放所取得所有权并拒绝本次访问。现有EC锁将abandoned视作已取得；不得把这一事实描述为两个锁均已严格拒绝。若统一收紧EC策略，单列行为变化及验证。
- `Open`只能在两个锁均持有时执行，首次完成可信依赖检查后的CreateFile→LoadModule→select slot1；复用同一个私有句柄，重复Open不重载/重置。首次签名/基线读取也在该事务内。普通事务沿用所选slot1；句柄重建必须重新完整校验，不后台静默重连。
- 模块打开期间以及每次等待锁后，在下一项操作前检查捕获生命周期。开始一个寄存器的多次选择输出后，沿用`ReadRegister/WriteRegister`现有事务边界完成并在finally检查；适配器不要在每次端口输出之间加入生命周期中止，避免留下半个协议。
- `Dispose`只关闭自己句柄；不卸载或停止PawnIO，不碰LHM其他句柄。关闭必须等provider序列化及本端口事务结束；恢复未决时Blding保留状态、由原恢复路径处理，适配器不能自行关闭后声称恢复成功。

现有`BldingFanEcTransport`注入delegate构造器（47–56）直接把`initialized/ready/signatureVerified`置true，是测试缝，不能原封不动用于生产。新增接口构造路径必须从未初始化开始：在`OpenCore`的后端分支打开PawnIO端口，然后仍执行`2000==55`、`VerifyOwnedRegisters`及checkpoint。它必须绕开旧Blding的HasVerifiedFiles/ServiceController/NativeLibrary启动分支，不能仅提前设置ready。

## 具体调用链及生命周期

正常lease：

1. `WindowsHomeHardwareProvider.CreateFanTransport`取得`CreateFanEcCheckpointWriterAsync`，捕获backgroundWorkPaused版本、powerLifecycle对象及Version，构造原Blding事务对象＋新的端口实现。
2. `BldingFanEcTransport.OpenCore`：检查Current → ISA → EC → 再检查Current → 检查当前已运行可信PawnIO、精确LpcIO资源 → 打开独立句柄/LoadModule/slot1 → 原`ReadRegister(2000)`及`VerifyOwnedRegisters` → 检查Current → 释放锁。任何mapping不可用直接拒绝，EC值写入仍为0。
3. 后续`SetTargets`仍是原`VerifyOwnedRegisters`→每个`WriteRegister`的持久意图→原寄存器事务→读回/归属检查；只换byte读写来源。协议未证时此步骤继续禁用。
4. `ReleaseFanLocked`继续停timer→原`Clear`→`ReadControlState`→`Dispose`→`RestoreStrongCoolingLocked`；遇归属冲突、暂停、未知读数不把journal结案。

归档恢复：`RecoverSessionFanLocked`现有scope、identity、op和lifecycle检查 → `CreateFanEcRecoveryCheckpointWriterAsync` → **同一factory、同一端口实现** → `OpenForRecovery` → `Clear`/读回 → `Dispose` → 原固件恢复和journal完整性检查。不提供“重启时自动清零”的第二入口。

生命周期现状：`CreateFanTransport`的写许可已绑定版本；普通read委托目前仅`CpuHardwareReadAllowed`，不像恢复路径还检查Current。新的端口对象不能只依赖瞬时布尔值跨暂停后复用旧lease；端口调用继续由Blding边界及捕获版本约束，过期对象只留恢复证据。`WindowsHomeHardwareProvider.Dispose:990`在暂停时延后恢复并留未确认证据；不得在Pawn适配器构造/析构里偷偷恢复或在暂停期间发I/O。现有`ReadControlState`是观测接口，mapping关闭的零读数不能拿来填可信基线或Released。

## 后续改动清单与交付门槛

| 最小变更 | 范围 |
| --- | --- |
| 原生Pawn设备API | 从现有CO文件提取CreateFile/Load/Execute及PInvoke到一个内部实现，复用`IPawnIoDeviceApi`。其生产`Execute`约定成功须返回完整请求输出，避免adapter收到bool=true但内容短缺；CO改为调用提取实现，不改任何SMU命令、参数、恢复及邮箱锁。该短读强化会影响共用调用者，必须回归CO/MSR读及lifecycle，不能当成纯挪代码。 |
| 新端口文件 | 一个`PawnIoLpcEcPorts.cs`，含上述接口/实现、固定资源核验、私有句柄、ISA锁及3个白名单函数；复用现有资源读取方式，无新增驱动/模块/包/配置。 |
| Blding事务文件 | 添加生产端口构造路径及OpenCore后端分支；现有EC事务调用加ISA外层；read/write委托接端口方法，shutdown只关该端口句柄。WAL、owned mask、Clear、恢复策略原样保留。 |
| provider接线 | `WindowsHomeHardwareProvider.Fan.cs`的factory及依赖检查、主文件capability diagnosis选择对应后端，消除Pawn路径仍被旧Blding文件检查挡住的问题；`FanRecovery.cs`继续用同一factory。未闭合协议证据前不把fanControl标成Available，不自动回退到启动旧驱动。 |
| 可信依赖守卫 | 复用清单匹配及probe采集，新增只读Running/路径/SHA/Authenticode检查；签名校验可复用当前Blding已有WinVerifyTrust实现方式，缓存只绑定本次生命周期，不能凭旧研究文件授权。 |

软件验证由root统一安排；本报告未运行：①提取前后Pawn原生请求布局一致、完整/短读/失败；②固定资源失配及驱动未运行/身份失配均拒绝且无StartService；③slot1/4E/4F白名单；④两个锁覆盖Load/slot和整个多输出寄存器序列、超时/异常释放、无反序；⑤加载前后及锁等待期间暂停、暂停后恢复版本变化、正在进行的寄存器边界；⑥新生产构造不跳过chip/mapping，FAN-P01及WAL/恢复回归。集中成不超过6组关键用例；既有归属、短写、journal失败和恢复未决覆盖保留，不新增实机写入。

可交付界线：端口适配和fake验证可以先完成；FAN-P01仅堵住不可信映射基线，FAN-P02仍须可信自动态、V39映射/转速及B20/释放语义证据。当前实机映射关闭且tach不匹配，写门继续关闭，不能以适配器测试通过代替这些证据。
