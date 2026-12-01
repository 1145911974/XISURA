# 回滚归属修复：正式候选集成及只读生命周期

目标 active；当前阶段4 **1/6**，仅 LIFE4-03 完成。本轮为已修软件的候选集成，不能替代跨 native 写入、完整硬件恢复或用户总验收。

## 结果与适用产物

- [回滚归属修复](2026-10-25-native-windows-rollback-ownership.md)已进入新正式后台；Service/ControlCenter 分别构建成功，均0警告/0错误。未重复上一单元10个隔离方法。
- 1319输入仅6文件较前候选改变（2生产、4测试），未发现其他 Service/ControlCenter 构建输入遗漏；967产物及6执行脚本、72外部getter/GUI依赖前后SHA及长度核验通过。
- 新后台硬件DLL SHA256：`BBA2CEDEBE43D428FE19C2A0926AC3705E3C8777CFBFBE25CC568179A40860A5`。GUI不引用该DLL；没有向GUI目录额外复制硬件模块。
- 真实无参数GUI启动，无 acceptance preview。GUI34052、Host39808，路径/出生时间及正式会话均核对。
- 会话 `a843e899-7375-4e95-a370-b24abe84588e`；服务 `c43b2e87-be00-4899-bf9a-9aed790154f4`；epoch `639285200937148419`。初始generation0，无fields/pages/batch/pending/unresolved/新恢复归属；exitDefaults=null。
- 主代理已查看实际主页截图，游戏模式选中，设备信息/传感器及导航正常，无此前禁止的读回验证提示。未点击模式/预设/调参入口。
- 两次独立IPC连接分别执行hello/getDeviceState，原始成功响应、服务及epoch绑定已复核。此项不声称模拟了GUI断线重连。
- 正常托盘退出后原会话Completed，5步Verified、GPU ready；无PPT或模式恢复步骤。Host正常exit0，候选进程/管道0。

产物根：`C:/Users/Administrator/AppData/Local/Temp/XisuraNativeRollbackIntegration-20261025/artifacts/bin`。保留Service与ControlCenter两套运行目录，供后续同候选验证/回退；未安装、未发布。

## 前值漂移及保留当前状态

首次鲜读PPT为120W，与旧65W记录不同；原脚本在启动Service/GUI前拒绝，原失败文件保留。颜色仍橙色、CO八核−50、GPU偏移0；未发现当时运行的候选或匹配名称第三方控制台，但不能据此认定变化来源。

第二次使用独立目录及首次鲜读作为只读保持基准，重读13组全部一致才启动。没有按旧65W回写，没有重做数值测试。

| 字段 | 本轮启动前 | 观察/退出后 |
|---|---|---|
| 模式/PPT | Balanced / 120W | 保持 |
| CO | 8核均−50 | 保持 |
| GPU | core/memory/VF节点偏移0 | 保持 |
| 灯光 | 常亮#FF7F00、亮度3、速度1、Logo开 | 保持 |
| Windows活动方案 | Balanced | 保持 |
| AC/DC频率、Boost、停泊 | 4700/4700、2/2、100/17 | 保持 |
| AUTO及4个Follow | 关闭；后台presets=[] | 保持；revision44→44 |

第二次证据根：`C:/Users/Administrator/AppData/Local/Temp/XisuraNativeRollbackIntegration-20261025/readonly-current-baseline/latest-gui-admission`。

- 前值加3个后续独立快照：7组controls、明确指定的Balanced方案六索引、GPU4标量及节点电压/偏移，共13组×3全部一致。逐字段补核：GPU仅observedAtUtc不同，其余属性/节点/基频均相同。
- 17份保护文件中14份SHA保持，3份会话/恢复计划/执行日志合法推进。前Completed会话`577a178b-efd6-412a-84d9-9ade1af900da`已按原内容及hash归档。
- 最新边界为本轮`completed-boundary.json`；前轮QuickReverse边界保留为历史，不再作为当前准入快照。
- OEM域未独立采集。本轮观察不证明每一次短暂固件/OS写入均不存在，也不扩展未知协议写入权限。

## 独立核验与保留问题

主代理Python审计直接比较原始记录、哈希和响应；Sol只读复核同一原始证据，均支持上述有限范围结论。

- PowerShell序列化的hello文件含`[{}, helloAck]`；提取唯一真实helloAck核对，未改原文件。
- 普通时间戳按UTC语义比较，保留7位小数精度。PowerShell对AUTO的MaxValue时间哨兵另有表示差异：处理后快照为15:59:59Z，原权威JSON为23:59:59Z；实际文件与原二进制边界SHA完全相同。以原文件/原边界为准，不用处理后快照证明该哨兵值。
- 后台stdout有4条invalidFrame及1条Sensor shutdown deferred警告；stderr为空、exit0、无残留进程。未称日志无告警或完整传感器拆卸已验。
- 具体软件续接点：`FrameCodec.ReadExactlyAsync`把读到0字节统一转为InvalidFrame，`NamedPipeServiceHost`已有EndOfStreamException静默分支。需先隔离区分正常帧边界EOF与截断帧，再决定最小修复；不能直接吞掉所有InvalidFrame。传感器延迟关闭另列待核，不据单条日志猜因或扩大实机测试。

## 清理与接续

清理本轮生成的obj及六个中间依赖bin目录；保留两套正式运行目录、唯一主页截图及必要原始证据。清理清单/大小见`cleanup.json`，未触碰旧候选或此前拒绝删除路径。

阶段4六项状态不变：01完整前检部分、02退出目标部分、03零启动写完成、04逐点恢复部分、05退出全部恢复部分、06重开/待办保护部分。此次零写生命周期更新其可用候选证据，不补算其他整项。跨native余8槽、Fan/OEM完整隐藏写集合及准确逆操作、实体效果和最终用户验收仍待。
