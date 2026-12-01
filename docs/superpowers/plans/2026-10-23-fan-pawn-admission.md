# Fan 默认 PawnIO 准入计划

目标：默认风扇和恢复 transport 使用既有可信 PawnIO；未知主板不得进入固定 EC 写入。唯一阶段4，完整目标不变。

- [x] RED：依赖缺失/篡改/检查失败；默认 factory 构造但不 Open；未知板及缺协议强冷与风扇在 MI/EC 前拒绝。
- [x] 最小生产修复：PawnIoLpcEcPorts 共享只读可信检查及诊断；默认 factory 注入 PawnIO；两个 Set 入口共享 MRID6-23+fanControl 准入；三处旧 DLL 门改用 PawnIO。Open 逐次重新验信任，不安装驱动、不增加 fallback。
- [x] GREEN：固定10方法（新3、Pawn原3、映射provider2、原journal factory2），保留RED和失败证据。恢复/Release不新增preflight，避免挡原归属恢复。
- [ ] Sol窄审，root核输入及准确17原件边界；必要最新host/GUI集成，再另做实机准入。实机未验不得记通过。
- [ ] 更新进度、Fan页面和附件登记。禁止安装发布、游戏/跑分/轨迹/显示切换/睡眠/重启；每点数值测试立即准确恢复并独立确认。

文件：PawnIoLpcEcPorts.cs、WindowsHomeHardwareProvider{,.Fan,.StrongCooling}.cs；对应Pawn/MiProvider测试。MRID6-23板级协议沿用现合同，不以不同BIOS版本直接拒绝。
构建只由root执行，持Local\Xisura-release108-build；TEMP/TMP及缓存均C:。保留既有dirty及已拒绝清理目录。
