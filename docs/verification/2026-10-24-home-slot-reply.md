# HOME-03：保留已确认应用与槽位记忆

阶段4/7，70功能ID，目标active。仅软件／离线窗口验证，无本机参数写入、安装或发布。实机槽位效果与准确恢复仍待。

## 问题与修复

当前Custom入口通过PresetCatalogController→HomeControlSession→ControlCenterClient立即提交CPU及启用Follow的页面。Session已收到服务结果后，仍先await只读RefreshStateAsync，再return；刷新取消／断管会使Catalog收到异常并返回null，漏记已成功应用的槽位。

仅在`HomeControlSession.ApplyControlRequestAsync`收到结果后的刷新调用局部处理调用方取消，以及IOException／TimeoutException／ControlCenterServiceException；普通读回失败记已有运行日志，再继续返回**原result**。不改State／Error／Mutation，不生成确认值，不改服务归属／基线／恢复日志。SendBoundCommandAsync仍在catch范围外：回复前取消／断管继续为未知结果，不记忆新槽、不重发、不盲撤销。无新增用户提示文字。

## 复现与验证

实际Catalog／Session／Client配合隔离命名管道，双peer共享barrier；按请求类型定位，不猜连接先后。fake应用仅为命令计数与Changed结果，不是硬件模拟验收。

- 首次编译漏System.Text.Json using，记录保留，不算产品RED；补using及源生成反序列化入口后运行。
- RED-retry：已回复Applied后取消getDeviceState，Catalog返回null，新断言失败；回复前取消／断管负例通过（1失败／1通过）。
- 取消修复GREEN：4/4通过。随后新增同路径刷新断管，readback-red为3通过／1失败，仍丢已知Applied。
- 最终：4/4通过，失败0、跳过0。覆盖Applied后刷新取消／断管、回复前取消／断管、原发布／应用拒绝时不记槽及成功提交、主模式Follow页面保留。
- 主对话核TRX、815输入及17原文件哈希；生产diff仅后续刷新局部处理。独立Sol审阅无阻断发现，未重复跑测试。未知回复两场景偏好文件字节保持、应用提交均仅一次；已知成功两场景槽3→1并保留原Changed结果。

测试未证明迟到回复后的下一查询、真实硬件状态、持久journal恢复或UI直接点击效果。未将接口／fake Applied作为HOME-03实机验收。

## 候选与现场边界

客户端重新构建成功，0警告／0错误；新GUI895文件哈希在products.csv。实际离线主页启动，截图／UIA观察及托盘正常退出；17原配置／journal保持，无控制服务／IPC、硬件命令0。未知监控读数为离线状态，不冒充本机实测。

新GUI：`C:/Users/Administrator/AppData/Local/Temp/XisuraHomeSlotReply-20261024/artifacts/bin/Jiaolong.ControlCenter/debug_win-x64`。
后台复用：`C:/Users/Administrator/AppData/Local/Temp/XisuraHomeAdvancedBaseline-20261024/artifacts/bin/Xisura.ReadOnlyHost/debug_win-x64`。该项目只引用Service；相对上一候选仅Client及两个Client测试文件变化，Service／依赖输入保持，后台产物逐个核hash。无需重复构建。

## 下一单元

HOME-02部分恢复后最终native restore失败的同原branch归属重试：先复用既有fake RejectModeWithoutMutation，证明失败确发生在字段恢复后，核后续generation／ownership／原基线及不重复已恢复字段。独立四文件窄审只给测试设计，未判缺陷、未执行；报告冻结在contract-evidence。

HOME-02/03真实应用及恢复、OEM／Fan／GPU／AUTO缺口和用户总验收仍开放。禁止80/93/1060／未知6B与猜EC替代地址，AUTO关；不跑负载／睡眠／显示切换。

证据根：`C:/Users/Administrator/AppData/Local/Temp/XisuraHomeSlotReply-20261024`。保留当前GUI、原后台、必要截图／源码／结果和原件回退副本。生成obj及冗余测试／组件输出清理被自动审批拒绝，仅返回“blocked by policy”，未重试；上一轮被拒目录未碰。无commit/push。
