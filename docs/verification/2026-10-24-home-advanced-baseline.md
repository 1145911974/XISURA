# HOME-02：子档完整CPU基线修复

阶段4/7，70功能ID，完整目标active。无实机参数写入、安装、发布；HOME-02/03实机验收仍未通过。

## 问题与最小修复

生产`WindowsHomeHardwareProvider.cs:771-780`仅在includeCpuAdvanced=true时读取SMU/OEM数值；精简快照保留Windows数据。Turbo子档应用、释放前比较及原归属复接却默认请求精简快照，导致已准入OEM字段在应用时被跳过，释放时无法匹配原写值。

`HomeServiceRuntime.TurboBranches.cs:20,83,148`仅三处显式请求includeCpuAdvanced=true。型号／AC／可读可写能力／epoch／范围／模式副作用／归属及当前值匹配门槛未放宽；未知值仍不写。未改变provider默认、轮询范围、目标值或硬件协议；本机未知OEM协议仍待验。

## 证据

- RED：2项新用例均因SPL仍65、应为45失败，明确复现精简读取缺陷。
- 首次GREEN：3/4通过；负例fake把稳定能力Readable绑到瞬态读值，第二次应用仍被初始化能力缓存拒绝。仅修fixture，使能力保持可读而当前值可未知；原失败记录保留。
- GREEN-retry：4/4通过，失败0、跳过0。新用例覆盖SPL65→Quiet45→精确65、当前值未知不写、外部52不覆盖；另复核既有串行／重复提交及精确Boost读回路径。未执行硬件或负载。
- 主对话逐字节核生产delta恰为三处true，815执行输入哈希与manifest匹配。独立Sol窄审及最终diff审阅无阻断发现；审阅未重跑测试。
- GUI及ReadOnlyHost构建成功，各0警告／0错误；972产物文件哈希登记于products.csv。
- 新候选真实离线主页启动、窗口截图及UIA观察完成；无后台／IPC、无控制会话或参数命令，托盘正常退出。17配置／journal哈希保持，无需恢复偏好。离线画面未知读数不能作为实机子档效果证明。

第三次完整读取用于复接先前advanced字段归属，跨文件合同已核；新增两测试没有先前advanced归属场景，不声称该分支已被新测试单独覆盖。一般释放部分失败续跑及当前Custom路径丢回复／取消仍列下一软件单元。

## HOME-03与网络接续边界

主页子档和自定义槽选择会立即应用。Normal先释放Turbo分支，再提交普通Turbo；Custom会应用所选CPU预设及已开启Follow的其他页面。这符合既有跟随合同，不能当作通用撤销。实机前须核每个触及字段的新鲜准确基线和独立逆操作，不能用任意均衡槽代替原值。

HOME-04/05文档窄审维持原结论：WLAN承载默认路由／有线断开，蓝牙HID／音频未证空闲；本轮不刷新硬件、不切开关，未新增实际往返通过。独立审查材料冻结在contract-evidence。

下一：HOME-03当前Catalog路径提交后丢回复／取消与槽位记忆、原恢复基线的一致性；保留HOME-02实机准入及准确恢复待项。不重试80/1060，不执行93/未知6B，不猜EC替代地址，AUTO关；GPU精确锁值等其余缺口仍未闭合。

证据根：`C:/Users/Administrator/AppData/Local/Temp/XisuraHomeAdvancedBaseline-20261024`。保留新候选用于后续同输入验收，不再复用旧候选表示本次修复。生成obj、重复组件／测试输出和临时备份清理被自动审批以“blocked by policy”拒绝，原样保留，未改用其他方式重试。源码／测试既有改动保留，无commit/push。
