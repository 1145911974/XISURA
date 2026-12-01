# V35 MP1温限独立准入

- 阶段4；本单元仅源码、隔离验证、最新后台只读集成，不调实机值，不证明实机调节／恢复通过。
- 缓存：`C:/Users/Administrator/AppData/Local/Temp/XisuraV35Mp1Admission-20261022`。
- 计划：[MP1准入](../superpowers/plans/2026-10-22-v35-mp1-admission.md)。

## 实现与范围

- 仅已证MRID6-23／MRID6_23_P_V35／7745HX、PM540105、40–100°C整数原值放行MP1字段；兼容Writable、原始SMU能力、当前读取生命周期及一秒内一致快照均必需。
- 生命周期代次变化、暂停、transport销毁、读回不一致及未知身份撤销授权。single／batch在派发前强制fresh PM，再核同一profile；不是显示缓存可写就直接派发。
- PPT保持45–75W输入及只读；1–250W来源仅软件捕获／恢复范围，不是本机250W额定证据。OEM、residual、aggregate继续只读，CO／PBO原有路径不受新增profile门槛影响。
- 降低／保持温限不要求升温余量；提高才检查CPU温度低于80°C。批次按已验证计划前缀比较，99→70→99不能绕过第二步升限检查。
- single派发前拒绝全部标记NoMutation，避免零写操作留下Unknown恢复归属。PM读取和外层CPU读取保留取消异常；命中缓存也不能吞已取消token，取消后清除缓存授权。
- capture-only工具保存raw能力，明确只是观察；该分支直接返回、无会话／命令端点。长驻host仍使用ReadOnly wrapper，不开放写入权限。

## 验证

- 原准入3方法RED；首次GREEN后独立审阅定位三项边界。新增断言在原3方法中复现取消被吞、零写Unknown两个行为失败，见`tests/review-red`；随后修复并补批次前缀／缓存取消检查。
- 最终服务9/9、失败／跳过0：准入3＋DirectSmu恢复5＋原逐字段能力1，见`tests/final-cancellation/run.json`。服务输入779项运行期间不变。
- Hardware既有直接MP1写／小数准确恢复1/1沿用`tests/hardware-final`；最终核验该测试的Hardware／Contracts／构建输入未变。本单元共10个不同关键方法，无新增实机写测试。
- 最新host必要重建成功，782输入零变化，11产物，见`final-host/build.json`。首次成功只读集成后补命中缓存取消边界，已重新构建并再次实采，前次证据保留。
- 最终实采`final-host/current-state-mp1-admission.json`：raw MP1 available／Writable=true，范围40–100／step1；PPT／OEM温限／aggregate仍只读。PPT120W、温限99°C、TDC108A、EDC160A；未知SPL／FPPT保留null，OEM getter成功。未为准入扩大TTL；两次实采均成功不代表所有诊断时延已覆盖。
- CPU／Windows、模式、灯光及GPU控制偏移与既有独立采集作字段比较；结果见`root-final-verification.json`。GPU基础频率等动态遥测不作为必须静止值。
- 17原件前后SHA一致，host产物未变，采集退出0、host剩余0。没有GUI或性能控制命令；页面沿用上一单元实际窗口证据，本轮不据此宣称可写控件或实机效果通过。
- 独立Sol静态审阅覆盖两条dispatch、取消、前缀热保护及capture-only／长驻host权限边界；root运行并核对测试、构建、实采和附件。

## 下一步与保留

- 下一单独实机单元：新鲜准确试前状态及恢复条件→MP1仅99→98→立即99→独立有效PM／OEM／模式后验，再验正式退出；本报告不授予新写入权限。数值偏离或恢复不确定立即停止后续点。
- 随后PPT范围依据／SPL附加状态→Fan映射与恢复。CPU-01..03及完整阶段4、70ID、用户总验收仍未完成；已过灯光／GPU点不重做。
- 保留冻结源码、测试／构建／只读原始记录及首次完整host回退副本；后次只留11个项目产物回退副本。均C:，不删除未知或用户文件，不安装发布。
