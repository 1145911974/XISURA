# 当前只读客户端集成／CPU显示修复

2026-10-21。阶段4增量，不是完整实机生命周期或全功能通过。root负责构建、测试、GUI、EC身份读取与跨文件安全；三路6.1 Sol独立复核。

## 可见交付

- 修复CPU只读能力会清空真实读值：`CpuReadbackPresentation`分别保存读值与写权限；实际ApplyState使用该结果。数值、计划选择器、曲线模式及高级入口均受已验证写权限约束，预设草稿编辑保留。未知仍为null，未改acceptance preview、主页提示或性能值。
- 真实RED两项在保留旧行为后编译并失败；GREEN四项通过、零跳过、执行期间源码不变。包含完整／部分只读状态、字段写权限、显式编辑投影及不可读字段拒绝。原始TRX、输入与定格源码留存。
- 新依赖下ReadOnlyHost构建成功，零警告／错误；后续GUI及测试DLL因上述修改重建。705输入零漂移；9产物相对前单元仅GUI／GUI.Tests DLL变化，host身份另记。构建使用`Local\Xisura-release108-build`，未打包。

## 普通窗口与观察入口修正

首轮root误用`--accept-page=Performance`，入口会注入Turbo预览；其“狂飙模式·安静”不能证明普通当前电脑显示缺陷。该轮1135条请求均为allowed getDeviceState，仅证明只读导航及正常退出。无效DPI截屏已删除；两张预览截图保留并明确标注边界。

最终普通无参启动GUI PID38612、strict readonly host PID20624，未用pending-session模拟，沿用原已结算journal，未创建控制会话。16:41～16:43实际窗口与UIA：

| 入口 | 观察 | 范围 |
|---|---|---|
| CPU | 温限99°C、SPL45／SPPT65、4.7GHz、CO−50；当前电脑·手动设置、只读、硬件回读 | 数值输入／计划／曲线模式禁用；不是独立硬件调节证明 |
| 风扇 | 有遥测，策略入口禁用，参考曲线未运行 | 不证明FanEC控制／交还 |
| 正式托盘退出 | GUI正常退出、host stop标记正常停止；463条请求全部allowed getDeviceState | 其他操作0、拒绝0；候选进程0 |

root已查看PrintWindow按自有HWND捕获的`cpu-ordinary.png`、`fan-ordinary.png`。测试fixture的60／120与普通窗口45／65分别记录；旧读数不是当前恢复目标。原17配置／权威文件哈希不变，无新Active会话，不替换原journal。

## 协议新证据与限制

- CPU：固定LHM0.9.6及IsaBridgeEC资源已离线核验。FindSuperIoMMIO及PCI发现涉及配置写；ReadMmio忽略返回长度可能把未加载时的零当成功。不能用于本轮无配置写getter，也不能用全零证明可靠原值。
- 风扇：固定IT5570 A手册575页及来源SHA留存。手册未证明1060.bit7或V39 B20／C83x语义。root只读2000／2001／2002各一次，结果55／70／02，即IT5570 revision02；33次selector输出、3次inb，EC数据写0，自有句柄已释放。手册revision00与本机02适用性未证，未继续读取200D／H2RAM或目标寄存器。
- 默认风扇control factory及写门禁保持，CPU未证OEM路径不开放；GPU上单元原始锁表语义／恢复缺口未被本单元解决。

## 证据与留存

两个新缓存均在`C:/Users/Administrator/AppData/Local/Temp/`：`XisuraCurrentReadonlyClient-20261021`（首轮预览、host构建、固定CPU／风扇来源及EC身份）、`XisuraReadonlyCpuFix-20261021`（RED／GREEN、定格源码、普通窗口／退出、705输入／9产物／17原件核验）。附件索引设在后者，稳定ID／SHA登记于`docs/progress/evidence.csv`，不覆盖旧注册证据。

相关六份报告：`2026-10-21-readonly-ui-script-review.md`、`2026-10-21-cpu-isabridge-getter-review.md`、`2026-10-21-fan-v39-mapping-evidence.md`、`2026-10-21-readonly-context-review.md`、`2026-10-21-ec-identity-readonly-contract.md`、`2026-10-21-cpu-readonly-presentation.md`。

精确清理空stderr和无效截屏共3文件234987字节；保留必要源码前态、失败证据、原件与当前候选，供追溯及回退。未修改性能数值，未游戏／跑分／轨迹／切屏／睡眠／重启／装驱动／安装／发布。

下一：三路6.1 Sol独立补CPU安全getter、IT5570 revision02／V39映射、GPU锁表语义；root收口并复核，存在可靠最小合同才实施。已过四项测试及普通窗口不重复。完整70ID、未知硬件效果／恢复与用户总验收保留，唯一阶段4继续。
