# Legacy adaptive admission call-site review

- 结论：未证实缺陷；当前服务调用链未发现可达的 managed 硬件写绕过旧 `Recovery` 门，正常会话退出/重启恢复也未被该门阻断。
- `HomeServiceRuntime.ClientSession.cs:96-97` 在读取快照前拒绝 retained recovery，因此同会话 `Begin` replay 也会保守拒绝（随后原本会在 `:103` 读取、`:148-152` 返回旧 handle）。这是有意安全限制：旧 recovery 无设备/boot/会话归属，旧 handle 本身不能证明当前基线仍有效；不据此放宽门。
- 新测试 `ClientSessionExitRecoveryTests.LegacyAdaptiveAdmission.cs:43-50` 覆盖已有会话上的手动写入拒绝，未覆盖同会话再次 Begin；记为覆盖边界，不作为缺陷结论。
- managed 写经 `HomeServiceRuntime.cs:249,264` 检查 `CheckPersistedAdmissionAsync`；自动入口另在 `AdaptiveAutomationBridge.cs:555-557` 检查 Recovery。wrapper 手动分支自身可能继续到 inner（`:508-542`），但仓库服务调用经上述 runtime 门控。
- GetState、正常 End 与退出/重启恢复走各自入口，不经过此 admission 检查（恢复入口：`ClientSession.Process.cs:16-33`、`ClientSession.Restart.cs:11-12`）。
- 仅静态调用点/模拟审查；未运行测试、未启动进程、未做实机验证。
