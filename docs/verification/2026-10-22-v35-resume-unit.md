# V35接续：风扇读回修复及成熟EC读取路径

用户完成刷写后明确恢复执行，以V35为基础并兼容不同BIOS。唯一阶段4及完整70ID仍未通过；本单元没有调性能值、安装、发布或回放V39日志。 附件索引：C:/Users/Administrator/AppData/Local/Temp/XisuraV35Resume-20261022/v35-evidence-index.csv；登记号E-2690–E-2797。

## 已完成

- 只读确认 MRID6-23／MRID6_23_P_V35／EC0.35／7745HX／RTX4070；启动时间2026-10-22 11:32:33，旧服务停止且禁用。刷写前数值不作本轮原值。
- 兼容层原本按实际接口／主板解析，不需要修改或重签V39文件名的清单。现有兼容测试加入明确V35／V39及已知／未知主板风扇断言，1/1通过。
- `BldingFanEcTransport.ReadControlState` 原先无条件读目标，映射关闭可返回似真的零值。新增2方法先观察RED（2/2失败），在原锁内先检查1060.bit7、读后再次检查；不改归属、WAL、寄存器值。相关最终7/7通过，711输入运行期间不变；独立Sol窄审无新增缺陷。间隙内映射关闭又恢复仍无法由两端检查识别，不宣称原子固件快照。
- 新Service构建后实际启动严格只读候选，打开CPU高级页和风扇页；风扇窗口截图已由root检查，正式托盘退出成功。350请求全部getDeviceState、无控制请求；GUI／host均退出。首次窗口尚未出现导致观察失败，等待实际窗口就绪后成功，原失败保留。

## 直接复用的V35路径与实读结果

复用既有固定源码的协议事实，不运行第三方控制台、不安装驱动：

- [Kennedy固定源码](https://github.com/kennedymike936-lang/mrid6-ec-battery-care/tree/5e66e5ccd783145c9ef51754486928cc6bfa3447)的EC0.35／0.40分析说明：ECF2 FE800400对应XRAM8400，扩展92读取顺序为命令→高地址→低地址→数据。仅使用读取，不使用93写入。
- [washyda固定V35源码](https://github.com/washyda/mrid6-control-center/tree/387e348192d0ac527bd1cf986738ef603448212c)的shadow-window字段与新鲜本机V35 DSDT一致：CMEN=F0.bit7，CSPL=F6，FPPT=F7，CTCL=F8；未照搬短回包补零、错误读数变零或Off仅停写等处理。
- 复用现有已签名LHM资源`LpcACPIEC.bin`，SHA256 C38FD116E7AFF4D1FDB0A494E296BE0A6708E5A22FC72F14587442FB7F8F7906；原PawnIO驱动已运行、签名和哈希核对通过。上游接口源码blob c99ba0bb4b186209a755a929154f1c3beced9262，允许62/66的`ioctl_pio_read/write`。未复制LGPL模块源码进产品；新增探针调用现有依赖接口。
- 标准80探针超时；单独仅读状态66两次均0，随后改用已有文档明确的92事务。没有重复80或执行93。进程外有限等待保证主调用可返回，但不能据轮询期限声称同步驱动调用自身有硬上限。
- 扩展92两轮均读到84E9/EA/EB=242/255/0，与WMI灯光RGB完全一致；84F0/F6/F7/F8均0。**这是关闭的自定义配置及其未启用保存值，不是生效功耗／温度为0的证据。**不填入SMU有效限制，不解锁控件。
- 使用Global Access_EC排除协作程序，但未取得AML ECMT或证明ACPI.sys共享该锁；两轮一致及WMI见证不等于原子快照。当前只作单次诊断，尚未接入后台循环或生产恢复。
- 仅读风扇DLM寄存器：芯片2000=55，1060=0，目标零值因映射关闭保持未知；EC数据写入0，不启动映射。未把这些零值标成可信目标基线。

## 当前V35恢复合同与下一实现

本机新鲜DSDT SHA256 AC6A52E2CCB280B4916E3E0B4FF59184045CDAAE093C0782AB055656EEA6EE6A；新增6张SSDT从注册表读取并反编译，不执行AML。WMAA在本次SSD2-5473D9F15070.dsl，而非沿用V39的SSD3名称。

SSD2:654–667证明WMI23的2/3/4分别保存并立即应用SPL／FPPT／CTCL，不受CMEN关闭保护；selector0仅CMEN原为1才恢复原生限制。DSDT:5103–5177的MSPL还同时改变三路限制；不能用保存的0经WMI恢复，避免瞬时应用0。

接下来按已验证92读取实现独立`OemCpuConfigurationSnapshot`，与`CpuSmuLimitSnapshot`分离；先做FPPT／CTCL的作用及恢复合同。需要分别恢复有效SMU限制和精确保存字节，再独立确认模式／CO／PBO未漂移；成熟93配置写协议只能在完整归属和恢复实现后接入，当前未执行。SPL附加副作用及风扇映射初始化作为后续具体任务，不再搜索同一批仓库或因版本不同暂停。

## 边界与证据

缓存：`C:/Users/Administrator/AppData/Local/Temp/XisuraV35Resume-20261022`。保留原失败、当前源快照、测试TRX、只读前后状态、固件表及正式退出证据。17原件哈希不变；前后deviceKey／Turbo模式／CPU完整读回／灯光相同，CO仍−50；GPU127节点偏移均0。动态GPU基础频率及时间戳不作全快照相等宣称。自动化仍关闭、旧Recovery=null。

主机普通令牌首次停止管理员host时无法读取路径，未强杀；同一正式退出／停止脚本在管理员上下文核对身份后成功结束。构建脚本一次PowerShell catch语法错误在执行构建前失败，修正后ReadOnlyHost构建0警告0错误；未隐藏为测试RED。

全目标仍未完成；第一步8个关键方法，随后新增读取器2个分组方法，合计10个不同关键方法。此记录不代表CPU／Fan实机调参、恢复或用户总验收通过。

## 可复用读取器已接入并实机采集

新增`PawnIoOemCpuConfigurationReader`及独立原配置快照，复用既有NativeDeviceApi和验证后的LpcACPIEC模块；仅92读事务，原配置与有效限制分离。`WindowsHomeHardwareProvider.ReadOemCpuConfigurationAsync`在原硬件读锁及生命周期代次下检查MRID6-23，不限定BIOS版本。读取器只由`Xisura.ReadOnlyHost --capture-oem-current-state`显式调用，不进启动自动应用或遥测循环，也未解锁CPU写入。

两项分组测试覆盖零／非零稳定配置、驱动／模块拒绝、不稳定、读写请求失败、超时、旧输出、取消和生命周期中断；已开始的读事务完成后才停止。最终联合服务测试9/9通过，713输入运行期间不变；前述兼容1/1有效，合计10个方法。ReadOnlyHost重新构建0警告0错误，独立Sol复核无新增缺陷。

正式显式采集成功：`current-state-oem-integrated.json`原配置F0/F6/F7/F8=0、ITSM=1、STSM=0，错误null。CO仍−50、Turbo保持；原17文件、完整CPU读回、灯光和GPU127节点控制偏移与本轮新基线一致，无候选／host残留。GPU动态基础时钟未用于相等断言。新读取器集成证据为实际诊断进程；本轮GUI实窗记录适用于前一步风扇修复构建，未冒称已经实窗测试新CPU写入。

下一不再重复取得配置原值：直接将新快照接入CPU事务捕获／WAL，闭合FPPT／CTCL有效值和保存字节的双层恢复；读取器当前只读，不具备93配置恢复写入授权或实现。SPL额外状态及Fan映射lease仍有后续实现任务。

清理状态：本轮将已核对的iasl压缩包／解压工具及重复模块列为生成物，清理命令被自动审批拒绝（blocked by policy，无具体原因），整条未执行且未绕过。生成物暂留上述C:缓存，未记作清理成功；必要固件／探针／失败／测试证据保留。

## 本次附件登记

索引：C:/Users/Administrator/AppData/Local/Temp/XisuraV35Resume-20261022/v35-evidence-index.csv。本次新增E-2690–E-2797，覆盖报告、源码、测试、只读实采、边界、关键脚本、固件表、窗口及退出证据。最终输入清单来自tests/final-service/inputs-after.csv，共713项；current-products.csv已刷新至最终可见产物哈希。登记过程未构建、测试或访问硬件。
