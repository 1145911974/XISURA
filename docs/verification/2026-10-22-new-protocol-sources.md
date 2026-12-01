# 新增GitHub协议来源：固定文本审计

本轮新增6个仓库的去重审查，没有取得足以解除本机V39／IT5570 rev02拒写门禁的原配置、模式副作用或准确恢复合同。发现V38扩展读取候选，尚不可执行。本轮只读网络文本及本地文件；无硬件、候选、第三方程序、驱动、构建或测试。

## 固定来源与结论

| 仓库／固定提交 | 实际覆盖 | 本机边界 |
|---|---|---|
| [washyda/mrid6-control-center](https://github.com/washyda/mrid6-control-center/tree/387e348192d0ac527bd1cf986738ef603448212c) | 文档明确MRID6-23／V35；V36仅包分析。backend检查2000=55后置1060.bit7，未知ID仍初始化成功；部分snapshot读取失败变0；Off仅停止下发。 | 无V39/rev02身份合同、B20映射、原1060保留或准确释放。WMI短返回可被补零解释，不能作为可靠原值getter。 |
| [zhaob1n/mechrevo-jiaolong16pro-fan](https://github.com/zhaob1n/mechrevo-jiaolong16pro-fan/tree/7c6a3904bd9a3c0280b60ce34de2b2b3545248ae) | 7945HX／4060／V35；官方0.3.15.0样本使用WMI20/21风扇上限，没有曲线表或温度循环；WMI23 get只读CMEN。 | 型号相近不等于V39合同。CSPL/FPPT/CTCL镜像及作者负载实验不填本机原值、一致性和恢复缺口；不执行其跑分脚本。 |
| [kzyha/jiaolong16-linux](https://github.com/kzyha/jiaolong16-linux/tree/35045af4d4918b55d3aac3bf5bc355650d9bf8f2) | 2022款6800H／3060，ACPI EC及MIFS，文档明确与后续固件布局不同。 | 不能移植到本机7745HX／V39；不执行其显示、独显电源或重启操作。 |
| [kennedymike936-lang/mrid6-ec-battery-care](https://github.com/kennedymike936-lang/mrid6-ec-battery-care/tree/5e66e5ccd783145c9ef51754486928cc6bfa3447) | 7940HX／4060／V38／IT5570；称标准ACPI EC映射XRAM8400+offset，0x92/93为扩展读写。所分析固件来自0.35与0.40，对0.38做电池功能验证。 | 不能将V39夹在版本之间当支持证明。电池协议不扩产品范围；扩展读需写EC命令/地址，未证明本机命令及副作用，不执行。 |
| [Frozen8852本地化补丁](https://github.com/Frozen8852/Mechrevo-Dragon-16-pro-2023-control-center_UPDATE-Frozen_8852/tree/261fd1636fbd881e9f2561ff12d19bfb78ab8ffa) | 仅0.3.10.0翻译、BAML布局补丁工具及输入DLL哈希，不含原程序。 | 不提供硬件getter或恢复实现；不构建／应用其补丁，不另追二进制。 |
| [faintonce/open-revo](https://github.com/faintonce/open-revo/tree/51f1d917183758e65ce5d3ebe70294e6157a79f1) | 固定树与README说明公开部分不含设备逆向数据、厂商映射及探测资产；硬件能力宣传不是公开合同。 | 无可审查的本机getter／驱动实现，不从截图或功能列表推导支持，不下载可执行程序或继续追同源fork。 |

## 新候选的准确限度

V38电池项目的 `docs/01-hardware-and-registers.md:35–48` 给出0x92读地址、0x93写地址序列；这提供了区别于此前1060发现窗口的一条静态候选。`ecguard/transport.py` 通过桥接读取并使用自身Global mutex；该互斥名不等于平台ECMT、ACPI／SMM共享锁。重复读取值稳定也不证明原子快照、ECAV有效性或原生配置等于生效值。

其 `docs/02-firmware-analysis.md` 比较0.35/0.40的电池处理代码，未提供V39完整镜像对照；镜像嵌入BIOS的偏移只适用于其持有样本。不能借版本插值、相似板号或电池测试来证明V39 CPU／Fan协议。

进入下一硬件诊断之前仍需：本机准确V39 EC镜像或厂商/固定实现合同，确认扩展命令、地址别名、返回有效性、与平台一致性锁的关系及失败处理；即使读到镜像，也仍须独立生效值与精确恢复依据。没有这些输入，不实现占位后端、不发端口命令、不解锁控件。

## 核验与留存

- root保存12份固定文本，逐份Git blob SHA1与远端一致并保存SHA256；Sol核查washyda的24文本，留6份关键文本，root独立复核初始化、短返回和Off路径。未把第三方的测试结论当本机验收。
- 三项补充GitHub搜索保留摘要：V39精确名字无索引命中，另两项只见无关匹配；仅说明该检索范围，不证明接口不存在，不跟随无关结果。
- 缓存：`C:\Users\Administrator\AppData\Local\Temp\XisuraProtocolNewSources-20261022`。保留源清单、固定树、18份必要文本、来源摘要和校验；合并后删除两份未登记的中间清单，不删来源证据。
- 711源码／构建输入未变；本机auto关闭、Recovery=null，候选／host0，无新硬件恢复负担。复用上轮1/1与17原件证据，不重建或重测相同单元。
- Luna任务因用量限制终止，root已接手其三仓范围并完成；Sol任务已交付，无待等后台代理。

## 当前接续

AUTO／CPU／Fan软件接线问号已闭合，硬件协议及实物效果门槛保留。SET-02/04真实指针通路没有新增准入证据，留用户末验，不复跑旧失败方法。下一有效推进需要新增可信V39读取/恢复合同或可独立满足现有准入的证据；不重复相同仓库／旧getter／已证GPU或灯光点。完整目标继续阶段4，70ID与用户总验收未过，不安装发布。
