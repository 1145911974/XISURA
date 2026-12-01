# 验收 CLI 占位退出码（2026-10-16）

`tools/Jiaolong.DeviceAcceptance` 的8个阶段全部委托 `AcceptancePrompt.RunAsync`。该函数只输出未知指纹/依赖/当前值及确认短语，没有设备检查；正确确认却返回0，可能被脚本误认为验收通过。

最小修复：正确确认仍不执行设备动作，向标准错误输出 `NOT_IMPLEMENTED: no device checks ran; no acceptance result was produced.`，返回4。错误确认保持3，参数错误保持2。没有接入服务、WMI、EC、硬件写入或恢复逻辑；实际验收功能仍未实现。

验证脚本：[Verify-DeviceAcceptanceCli.ps1](../../tools/Verify-DeviceAcceptanceCli.ps1)。仅启动 `--stage read-only` 子进程，在确认其输出无设备动作声明后，验证正确确认的未实现结果与错误确认的拒绝结果；不会为其他阶段自动输入确认短语。

```powershell
dotnet build tools/Jiaolong.DeviceAcceptance/Jiaolong.DeviceAcceptance.csproj -c Release --artifacts-path C:/Users/Administrator/AppData/Local/Temp/XisuraAcceptanceCliCheck-20261016 --verbosity quiet
./tools/Verify-DeviceAcceptanceCli.ps1 -ExecutablePath C:/Users/Administrator/AppData/Local/Temp/XisuraAcceptanceCliCheck-20261016/bin/Jiaolong.DeviceAcceptance/release_win-x64/Jiaolong.DeviceAcceptance.exe
```

- 修复前：分组检查失败，实际退出0，复现误报。
- 修复后：分组检查通过，正确确认返回4且包含未实现标记，错误确认返回3且保留拒绝提示。
- 两次独立 Release 构建均0警告0错误，约7.73秒/3.34秒。
- 当前候选客户端和临时验收后台未重启；未修改本机性能值、安装或发布。Logo实物验收仍待用户反馈。
- 验证后 `dotnet clean --artifacts-path` 成功，CLI可执行交付输出已移除。剩余 `obj` 文件已逐项确认是NuGet还原、自动生成C#及apphost中间产物；尝试删除本轮独立目录时自动审批返回 `blocked by policy`，整条未执行，无详细原因，未绕过。`C:/Users/Administrator/AppData/Local/Temp/XisuraAcceptanceCliCheck-20261016` 的剩余生成缓存暂留；源码和可复跑验证脚本在仓库中保留。
