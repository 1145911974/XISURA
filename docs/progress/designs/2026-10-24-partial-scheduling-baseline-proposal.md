# 均衡槽：部分本机基准方案（A已批准，软件链与离线窗口已验）

状态：2026-10-24用户明确选择A；阶段4内实现及10/10、普通离线窗口已验，在线联调/实机仍待。依据：10/14原设计、当前生产调用链、两份独立窄审。仅部分基准准入规则被本次选择替代，其余约束保留。

## 要解决的问题

当前V35读不到SPL/SPPT，完整CPU基准不成立，未修改的工厂均衡槽会被拒绝。已有V39基准不能混用。此前用户设计是首次完整CPU基本读回；允许部分基准会改变这条规则，不能当成普通异常修复。

## 两种方案

| 方案 | 用户可见结果 | 代价／限制 |
|---|---|---|
| A：部分本机基准（建议） | 手动“使用均衡”只恢复可靠捕获且当前允许写入的字段；未读字段显示未知、保持不变 | 需要贯通基准、草稿、保存、应用与兼容检查；不补齐OEM协议，部分字段仍不可用 |
| B：保留完整基准规则 | 继续拒绝工厂均衡槽，待SPL/SPPT可靠读取及恢复合同补齐 | 不改产品规则，但当前这台机器的均衡槽继续不可用；已有手动配置路径不变 |

A不等于所有参数恢复、原厂复位或风扇/GPU协议通过；不是用CO −30或推荐功耗代替首次本机值。软件启动依旧只读；只有用户明确“使用”才应用。

## A的行为约束

1. 最小可捕获条件：同一可靠硬件身份、Ready、实际native为Quiet/Balanced/Turbo，Windows方案及AC/DC频率、Boost基本读值完整有效。OEM温限/SPL/SPPT、CO/PBO、GPU、Fan允许缺失，不把Custom当物理native。
2. 首份基准不可变。未知字段不补默认值；之后出现的读值不自动拼进旧基准，避免把后续调节混成“首次值”。身份变化绝不复用。
3. 每字段分开记录“首次确实已知”与当前SettingIntent。Keep可能表示已知但不可写，不能把Keep统一画成未知；已知也不能自动升Set。
4. 原始native仍为首次本机实际模式，可能为Turbo；“均衡槽”不强制改为系统Balanced。用户修改预设与退出恢复目标不变。
5. 应用仍经过当前字段能力、单位/范围、读回、副作用、会话恢复/归属及串行化门。数值已捕获不能绕过写入协议；未知SPL/SPPT不发送OEM命令，相关配对/关系不明也不发送。
6. GPU/Fan没有对应基准字段时全Keep；不从GPU全零表、Fan Auto/3000占位推断写入，不扩大跨页Follow。

## 数据与兼容

- 基准schema1按现有严格规则读取、保留，不迁移、不放宽；坏文件/未知版本/身份不符保留原件，沿已修复错误路径停用，不退回重采。
- 新schema2才表达部分捕获：保留nullable原始状态并带明确已知字段集合；只允许定义过的字段，字段集合与有效原始值、来源条件必须一致。新文件仍用原identity指纹、路径锁、大小限制、CreateNew/Flush/原子Move。
- 不修改本机现有V39记录、不伪造V35记录。单元测试仅在隔离路径生成。
- preset projection需持久表达已知字段来源；数值载荷、字段意图、已知来源是不同信息。新含partial语义的预设使用可被旧客户端拒绝的版本边界；不得只加一个被旧客户端忽略的JSON属性。
- 当前PagePresetEnvelope版本2；若采用版本3承载来源，保留版本1/2原验证严格性，不能因CurrentSchemaVersion变化使旧版本缺字段变为合法。无来源的既有用户预设沿旧语义，不推断为未知。

## 最小实现范围与数据流

`fresh state → baseline store → factory preset → SavedPerformancePreset → draft/UI → explicit edit → autosave/manual save → MergeDraft → service apply`

| 环节 | 必须处理 |
|---|---|
| 基准store | 分开v1完整性与v2最小条件；校验来源、native、身份和原子写；坏文件不可覆盖 |
| 默认CPU/GPU/Fan | 按来源投影已知值；缺项Keep；维持字段能力和恢复门；非均衡槽不扩大 |
| draft/read/validator | 传播来源及SettingRequests；可保留现有int编辑载荷，禁止用载荷占位充当读值；缺来源旧预设沿旧语义 |
| 参数行与推荐/摘要 | 复用现有nullable SetValue/SetValueAnimatedAsync显示未知；未知基准不能进入推荐栏、摘要或“当前值” |
| 编辑与dirty | TryCreateDraft保留来源及意图；未知行不回填RecommendedValue；显式编辑才产生Set，即使恰好等于原占位数；dirty比较包含来源/意图 |
| 保存全链 | 手动保存、另存、自动保存、failedSaves/Flush均快照来源/意图；不能只传JsonIgnore后的payload再按数值diff推断 |
| 应用与恢复 | partial对象非null不等于所有页就绪；每字段仍独立准入。ClientSession退出恢复另用其原baseline，不改其语义或journal |

不进行全仓nullable重构，不新建通用调度框架，不重写已有恢复状态机。SavedPerformancePreset、PresetValidation、默认工厂版本及必要的合同序列化须同一单元贯通。

## 实施顺序与有限验收

1. 先冻结批准的行为与schema/兼容定义，再修改代码。
2. RED→最小实现→GREEN；最多10个关键测试方法，相关场景用DataRow合并，不扩旧9服务＋1客户端矩阵。
3. 必测：v1严格fixture/不重写；v2未知OEM往返及缺GPU/Fan全Keep；完整有效的另一身份不串用；损坏/未知版本原件保留；显示投影未知与已知只读区分；编辑恰等占位值也成为Set；自动保存/失败重试保留来源；旧预设/新版本拒绝边界；应用命令排除未知字段及原恢复门不变。
4. 仅输入改变时构建；当前管理员host启动已被自动审批拒绝，不换通道重试。同一最新候选实际页面检查与后续合法实机窗口仍须补齐，不用隔离GREEN代替。
5. 实机开始前fresh试前值与可靠逆操作；每点立即恢复并独立确认。原OEM/Fan/自动化待验不因本方案通过而删除。

## 现有证据与未完成

- 已修复：基准加载漏接InvalidDataException；坏JSON/schema2（引入schema2之前的未知版）隔离2/2、新GUI离线主页及正常退出、17保护文件保持。若正式引入schema2，未知版测试须改用确实未知版本，仍覆盖拒绝。
- 审查：`C:/Users/Administrator/AppData/Local/Temp/XisuraSchedulingBaselineContract-20261024/{partial-implementation-review.md,schema-compatibility-review.md}`；仅静态审查。
- 已选择A；B不实施。贯通实现与最终10/10后，生产Home已接allowPartial:true；仅软件与离线窗口已验，在线联调、实机效果/恢复仍待。

实施证据：[软件链与普通离线窗口](../../verification/2026-10-24-partial-scheduling-baseline.md)。最终10/10，未知版夹具已改99；首次读取不调参、旧schema1不迁移、原恢复门保持。
