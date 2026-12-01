# A方案：部分本机基准软件链验证

2026-10-24，HOME-03及CPU基准依赖；70稳定ID、唯一阶段4/7、完整目标active。用户明确选择A：首次仅捕获可靠已知字段；手动“使用均衡”仅恢复已捕获且当前可写字段；未知保持未知、不写、不阻断其他已知字段。首次读取不调参，原协议、恢复及最终验收门不放宽。

## 已实现

- 基准schema1沿旧严格谓词，不迁移、不重写；schema2显式opt-in、带CapturedCpuFields。要求Ready、真实native模式、完整合法Windows读回；已知无效OEM拒绝。ObservedSpl不是可恢复SPL。保留身份、首份值、锁及原子落盘；Home最终已接allowPartial:true。
- preset schema3及factory revision `2026-10-24.control-v7`；KnownFields与SettingRequests分离。旧预设兼容、用户值不覆盖；unknown只能Keep，缺GPU/Fan保持Keep。GPU/Fan旧payload与UI本轮未扩展未知投影。
- 草稿、默认槽、保存/自动保存/失败Flush重试、读取、命令串联。显式编辑即使等于占位值仍为Set；元数据不生成数值意图。高级只读source与可写target分离，逐核仅发送实际编辑子集；旧KnownFields=null但已有intent时也读取Set.Value。停车编辑成对；CO方式切换而无数值编辑不生成target。
- GUI未知行空白、推荐标记/摘要不泄漏参考值；编辑预设不以当前硬件或推荐值回填未知高级字段。宽范围只读source不放宽实际写入范围：Keep SPPT90可与温度编辑共存，Set SPPT90仍拒绝。
- ClientSession退出baseline、原journal及恢复语义未改；基准对象存在不等于所有页可写。

## 验证与候选

证据根：`C:/Users/Administrator/AppData/Local/Temp/XisuraPartialSchedulingBaseline-20261024`。

| 证据 | 结果与限度 |
|---|---|
| `verified-green2.log`、`verified-green2/*.trx` | 最终10方法全部通过，失败0、跳过0；仅本单元隔离/软件证据 |
| `verified-green2-inputs.csv` / `verified-host-inputs.csv` | 820 / 823输入SHA已独立核验；host最新构建0警告0错误，未启动 |
| `gui-outputs.csv` / `host-outputs.csv` | 895 / 77产物SHA全核验；两份Contracts.dll元数据常量均schema3，但文件SHA不同 |
| `runtime/` | 带`--accept-page=Home`的DEBUG fixture预览；CPU85/95/45、4200等不是实机读回，不能用于未知显示验收 |
| `runtime-normal/` | 无fixture参数，按该PID托盘“打开客户端”后导航CPU、正式托盘退出；仅新`home-normal-offline.png`、`cpu-normal-offline.png`及本轮normal-open/result为普通窗口证据；目录内复制旧图/日志不算新验收 |
| 普通CPU截图 | 后台断开，温度/频率/功耗为`—`，遥测未知；不代表已接真实partial基准的在线显示通过 |
| 两轮`result.json` | 正常退出，Failure=null，17保护文件及备份SHA不变，RestoredPreferences=[]，HardwareWrites=0 |
| `root-verification.json` | 独立核输入/产物/最终10/10/17文件/两次退出/schema3；最终候选0、pipe=false |

10方法分配：store3、projection2、defaults/schema2、save2、真实fake pipe Home startup1。覆盖原件保留、首次值/身份隔离、无效捕获拒绝、未知与显式同值编辑、高级source/target子集、schema3拒绝、真实文件锁失败重试与快照隔离、启动零execute命令。没有增加旧测试矩阵；旧未知schema夹具2改99及两处schema常量更新未被本轮单独重跑，不计额外通过。

过程失败保留：初始RED5；早期StrongCooling断言及JSON属性fixture修正；chain RED4后9/9；集成编译失败、8/10后10/10；后续复核9/10暴露legacy高级子集校验，修复后最终10/10。追加断言并非各自都有独立RED。

GUI候选：`artifacts/bin/Jiaolong.ControlCenter/debug_win-x64/Jiaolong.ControlCenter.exe`；host：`host-artifacts/bin/Xisura.ReadOnlyHost/debug_win-x64/Xisura.ReadOnlyHost.exe`（均相对证据根）。保留产物用于后续联调、证据及回退，不重复构建。

## 未完成及边界

- 最新GUI-host合法在线联调、真实部分基准捕获/槽位应用/实际效果与准确恢复仍待；不能把离线窗口或fake pipe当实机通过。
- 一般Partial/Unverified、复杂持久恢复及HOME/OEM/Fan/GPU/AUTO、最终用户验收保留。禁止项不转普通必测项；不安装、不发布。
- 前单元管理员只读host启动被自动审批拒绝（blocked by policy），未执行；本轮仅构建host，没有换通道重试。
- 本单元已检查的生成物清理也被自动审批拒绝，未执行、零删除、未重试：`artifacts/obj`、`host-artifacts/obj`、`artifacts/bin/Jiaolong.ControlCenter.Tests`共309665294字节；工具未给更具体原因。GUI/host保留用于联调，其余待允许清理。见`cleanup-inspection.json`、`cleanup-rejected.json`。
- 本轮无实机调参。后续数值点仍须fresh准确原值→最小改变→立即精确恢复→独立确认；未知恢复值不写，AUTO保持关，不试80/93/1060/未知6B，不猜EC地址。

本报告、当前进度及源码冻结在本单元document-snapshots/source-snapshots；附件index与追加evidence.csv绑定。历史证据前缀和70ID/Gates保持，由registration-audit另核。
