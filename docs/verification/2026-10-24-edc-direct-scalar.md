# V35 EDC 独立标量：实现与只读实窗

2026-10-24；阶段4/7。CPU-15软件、原始PM准入及实际只读窗口通过；尚未EDC数值实写，不代表完整实机验收。无安装、发布或提交。

## 来源与实现

- 固定zenthusiast `42d3419dfa645db27e3136e288fabc5e71269235`，`chips/raphael.h:106–110,130–131,153`：MP1 mailbox、EDC limit 0xF4/slot61、实际值slot62、setter 0x3D/mA。CPUDoc `60eb3c9…/SystemInfo.cs:683–699,1130,1134`确认540105 slot61/A显示。完整来源、提交及blob清单见raw缓存；桌面500A不作本机边界。
- 单次256字节已知getter读取：slot61 `43200000`=160A=160000mA，slot62实际41A；零setter、17原件保持。当前精确160000不否定历史160001，不从历史值推测恢复值。
- 14生产文件：540105整数mA/2ULP恢复精度、V35/7745HX/fresh权限、独立EDC计划与owner `performance.edcCurrentMilliamps`、首基线/退出/未决恢复、UI独立入口。写入、回滚、恢复均MP1 0x3D，无fallback。
- 沿用软件1000..200000mA、步进1，非硬件安全评级。提高需CPU实温<80°C，批前序目标参与比较。VRM/其他残余SMU及OEM未解锁；含VRM完整预设仍受aggregate权限。旧aggregate形状不符保持Conflict，不迁移日志。

## 验证

正好10方法，RED先于实现：Hardware1失败/1通过、Service5失败、UI1失败/2通过；最终Hardware2/2、Service5/5、UI3/3，合计10/10。保留全部失败/TRX，811构建输入SHA保持；受影响host构建0警告/0错误。

覆盖精度拒绝/3D无fallback/写后异常回滚，fresh/profile/权限，prefix升限比较，单字段Set/Official/读回，首基线/重复目标、正式退出、重启未决、外部变化拒绝及恢复失败父记录保留，UI只派发EDC/不带VRM或OEM。Service fake绕过实际provider/transport；prefix只测比较helper，没有真实热拒绝端到端验证；旧aggregate仅静态复核，无专门动态fixture。Root与Sol审14文件，无must-fix。

实际新候选已启动：TDC108A可编辑、VRM空白只读、EDC160A可编辑；EDC行截图已查看。本轮仅查看，零数值编辑。正式TrayExit后同会话Completed，fields/native owner/pending/unresolved均空；独立完整controls、Windows方案及OEM前后相等，仅排除GPU/mode观察时间戳。14配置不变、3真实journal正常前进；972运行依赖、819执行输入SHA保持，候选/IPC为0。

## 接续与附件

缓存 `C:/Users/Administrator/AppData/Local/Temp/XisuraEdcDirect-20261024`：旧21源码、RED22源码/45程序集、最终52程序集及映射，测试/构建日志、输入清单、gui完整状态/截图/独立root核验。raw来源与原始结果在同级 `XisuraEdcRawAdmission-20261024`。附件冻结登记，旧账本前缀不改。

最新17原件边界：`XisuraEdcDirect-20261024/gui/final-boundary.json`，不可回填历史journal。保留当前GUI/host及证据供下一数值单元复用；旧已拒绝清理不重试。

下一：fresh原值与恢复准入后，GUI159.999A→独立159999mA→立即160A→独立160000mA；完整后验通过才另会话验159999→立即正式退出→160000。实际fresh条件不符即不写，不覆盖外部变化。SPL/Fan/AUTO/SET04/逐核与70ID总验收继续待。
