# 三路6.1 Sol协议增量收口

2026-10-21。CPU／风扇／GPU三路6.1 Sol同时工作，root同步完成前单元登记、当前计划更新及关键来源复核。三路均已交付结束，非后台等待。无新生产代码、构建、GUI、硬件调用或参数写入；不重复已过客户端测试。

| 任务／独占报告 | 新证据 | 当前决定／有效下一输入 |
|---|---|---|
| `cpu-safe-getter-next` | ZenStates固定源码支持DragonRange MP1 0x23查询候选；只解包8位功率／温限。MP1 60/61命名与旧RyzenAdj冲突，fused DA/DC不等于当前原配置。持有七份DSL定点符号审计未增加原镜像getter | 查询不含ECAV／CTCL／FPPT原镜像／命令60状态，也未证本机实际生效值；邮箱查询仍有传输寄存器写。先补受信任原配置读取合同，SPL复合恢复继续独立阻断 |
| `fan-revision02-next` | Lecoo列IT5570-02但为其他主板，HRAM窗口采用启发式，风扇字段不同。System76定点材料未给本机rev02适用声明 | 55/70/02修订版手册、1060、C830、B20均未闭合；下一需要明确适用的ITE/OEM定义或可绑定V39的EC处理器固件。当前ACPI表不等于EC固件，不继续盲读配置或初始化 |
| `gpu-lock-semantics-next` | pynvraw佐证V2布局但slot6未定义；ColorControl两份定义与前轮wrapper同SHA。ccminer旧注释出现6，无本机语义／恢复合同。官方GetCurrentClockFreqs仅性能级min/max | 私有与公共域编号不同本身不证明私有定义错，但不能互换；root已明确该边界。保持raw／unknown。下一需本机代际私有域映射及完整恢复合同，或能返回当前locked区间／未锁状态的独立getter |

root定点复核实际0x23解包／MP1命令表、Lecoo启发式及字段、GPU私有域与公开getter说明；不以项目数或接口名称投票。来源覆盖均有限，未找到不等于平台协议不存在。29份新固定来源文本／许可SHA、前单元112注册行、705构建输入及17原件由本单元独立复核；结果留于新root缓存，旧注册内容不覆写。

新研究缓存：`C:/Users/Administrator/AppData/Local/Temp/XisuraCpuSafeGetterNext-20261021`、`XisuraFanRevision02Next-20261021`、`XisuraGpuLockSemanticsNext-20261021`；root索引／复核缓存`XisuraParallelProtocolNext-20261021`。仅保留固定来源、清单和审计；CPU清理6文件93601字节、Fan清理1文件694字节，GPU无冗余生成物。

三份独占报告均为`docs/verification/2026-10-21-<任务名>.md`。不改旧索引，不把研究视为CPU／Fan／GPU功能通过。阶段4、完整70ID、受限硬件效果／恢复及用户总验收仍未通过；不安装发布。后续不继续同源搜索、占位构建或重复只读启动；先取得上述能改变实施决定的具体证据。
