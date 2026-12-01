# 退出恢复的设备独立配置组件（2026-10-16 23:04）

- 用户补充：−30仅本机，其他电脑恢复各自默认；未把−30作为全局常数或按MRID型号套用。新ExitDeviceDefaults的CO覆盖为nullable，无初始化默认，缺文件/缺设备键返回无覆盖。
- DeviceRecoveryKey结合有效非零/非全FF的MachineGuid、固件UUID和完整板卡/BIOS/CPU/GPU身份生成SHA256；规范化大小写，不保存明文机器/固件标识。同型号不同任一机器标识得到不同键。尚未实现真实标识采集、服务会话签发及绑定；不是现有候选已部署保证。
- ExitDeviceDefaultsStore独立位于用户LocalAppData/exit-defaults/<64hex>.json，文件schema/key/CO范围必须有效；Load再次匹配设备键。Save先严格校验旧文件，同目录临时写、FlushToDisk、原子替换；无效输入、损坏/未知版本/错设备旧文件不会被覆盖。null可撤销本地CO覆盖；不创建ProgramData全局默认。
- 新增4项组件测试：同型号不同设备/缺身份/隐私；无全局默认及本机覆盖；越界/路径键/损坏/未来版本/移植保护；显式更新/null撤销/无残留临时文件。API未实现阶段4项均失败，完成后4项通过（约123ms以内各项）。首次scaffold因未使用primary constructor参数CS9113导致编译失败，修正scaffold后才计4红，未把编译错误当行为回归。总计4红+4绿；审查未发现实质问题。
- 本轮**未接入退出流程/服务协议、未采集真实机器标识、未写本机−30配置、未触发CO/GPU/灯光恢复**。当前运行host3704/客户端8180仍旧已验候选。新鲜CO仍八核-50、PBO1、AC/DC4700，原10配置哈希一致，实际exit-defaults目录不存在，累计硬件指令仍6条（本轮0新增），109停止禁用。
- 证据 `C:/Users/Administrator/AppData/Local/Temp/XisuraCpuProtocolAudit-20261016/`：exit-defaults-red-tests/green.log、defaults-stage-final/summary/boundaries、generated-test-fixtures.json。3个仅新测试生成的小型配置经精确路径/时间/虚构设备键/内容分类后，非递归清理命令仍被自动审批blocked by policy拒绝，整条未执行，未重试。该清单中的3路径仍留C: Temp；历史被拒Debug/构建目录不重试。
- 计划 `docs/superpowers/plans/2026-10-16-session-exit-recovery.md`：接续服务端会话基线/身份与epoch、退出恢复/失败保留及真实PrototypeWindow集成，取消灯光离线后台跟随；多页跨模式/其他总账继续继承。未安装发布，完整目标active。
