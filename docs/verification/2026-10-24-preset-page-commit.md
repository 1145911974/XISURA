# HOME-03：仅确认所选预设页后记忆槽位

2026-10-24，阶段4/7、目标active。修复已有“确认成功后记忆”合同，不改变硬件执行或恢复范围。

## 问题与修复

服务整体Applied/Error=null仍可包含Partial、Failed、SubmittedUnverified页。原Catalog只看整体结果，会把未成功的显式页记成已用槽位；服务现有GPU-cap fixture已证明native成功但GPU零写、页Partial的路径。

PresetCatalogController仅增加显式RememberSlot门：ExecutionState存在时，要求所选页唯一、page/key/published revision精确匹配、Confirmed且无ErrorCode/Skipped/Unverified；否则原记忆和偏好文件不变。没有ExecutionState沿既有aggregate回包兼容。其他follow页失败/native未验证不否定所选页的准确确认；原result、manualAccepted及finally不改，不重发、不盲撤销、不新增提示文字。

A方案中未知Keep不计Skipped/Unverified，仍可使已知可写字段成功的页面Confirmed。本修复不回退部分基准设计。

## 验证

证据：`C:/Users/Administrator/AppData/Local/Temp/XisuraPresetPageCommit-20261024`。

| 项目 | 结果 |
|---|---|
| red.log | 首次测试缺Commands using导致编译失败，保留；不是产品RED |
| red2 TRX | 2方法，1通过/1正确失败；Partial将原槽3记成1，断言准确失败 |
| green TRX | 5/5，0失败/跳过；2新方法+3既有回包/发布/应用方法 |
| 新分组负例 | Partial、Failed、SubmittedUnverified、错key、错revision、缺页均保持原槽与偏好字节；每项只1次apply |
| 新正例 | 真正请求含GPU Follow；GPU Failed/native未验证时，匹配且Confirmed的Fan页仍记槽；返回ExecutionState不变 |
| 输入/产物 | green-inputs.csv 821输入、gui-outputs.csv 895产物，全SHA独立核验 |
| 普通GUI | 无fixture启动，实际打开主页/CPU及截图复核，正式TrayExit；Failure=null、无恢复偏好动作 |
| 保护/终态 | 17原文件及其备份SHA不变，硬件写0，GUI已退出，候选0、pipe=false |
| 独立窄审 | 通过；early return/finally/manualAccepted、旧回包兼容、partial Keep合同无阻断 |

最终测试相较RED2将正例GPU配置为实际Follow，并读取真实request selection，使其他页失败场景与服务请求一致；未宣称每个分支有独立RED。原2方法先期fixture的精确源码保留red-sources/red2-sources，编译失败不冒充产品问题。

候选：证据根下`artifacts/bin/Jiaolong.ControlCenter/debug_win-x64/Jiaolong.ControlCenter.exe`。本单元只改客户端与测试；服务/Contracts源码不改，未重建或启动host。构建来源、测试DLL、源码/文档快照和附件index均绑定账本；历史账本前缀、70ID/Gates另独立核验。

## 未完成

普通离线窗口与fake pipe不能证明真实预设应用/效果/恢复。HOME-02/03实机、最新合法在线联调、一般Partial/复杂CPU明细/跨服务持久恢复，以及OEM/Fan/GPU/AUTO和用户总验收仍待；不安装发布。

前单元管理员host启动和指定生成物清理被自动审批拒绝（blocked by policy，工具未给更具体原因）；本轮不重试、不换通道，host未启动，未尝试同类清理。候选用于联调、obj/重复测试产物暂留，分类见cleanup-retained.json；未声称本轮又收到新拒绝。

下一优先复杂CPU恢复明细的fresh精确只读确认与正式会话跨服务重启准入；不重新测试本轮槽位门或A基准软件链。每个未来数值点仍须准确试前值→小步→立即精确恢复→独立确认，未知不写、AUTO关、禁测保持。
