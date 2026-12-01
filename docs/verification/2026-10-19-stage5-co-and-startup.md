# 阶段5：CO校验与候选启动隔离

用户已明确允许纯软件先行、阶段4/5实机集中后验。使用Karpathy/TDD/WinUI启动核对规范；没有改变完整目标、硬件权限或发布门槛。本单元关联CPU-08/21、SET-01及HOME-01离线展示。

## 已改

- `PresetValidation`、`PerformanceDraftValidator`和`CommandValidation.ValidateAdvanced`的全核/逐核CO写入范围统一为−50..0；纠正原+30上限及错误提示。保留已支持−50下限和步长，不改读取协议对正值的观察范围，不截断/覆盖现有用户文件，不将本机−30写成通用默认。
- 调用边界：预设保存、草稿应用、通用命令校验均提前拒绝+1/+30及−51；原SMU/PawnIO写入和逐步骤派发已只支持−50..0。正值不能保存为可应用的CO预设或绕过命令入口。原逐核索引/能力检查保留。
- `App.OnLaunched`仅对非Candidate构建自动调用`RepairEnabledRegistration`。原调用在存在启用自启任务时会用当前候选路径重新登记；新增一处条件沿用现有构建元数据判断，未增加注册层/依赖。用户主动启停接口及Stable自动修复保留。

## 验证与范围

附件根：`C:/Users/Administrator/AppData/Local/Temp/CpuProtocolAudit/`。

| 附件 | 证据 |
|---|---|
| stage5-co-range-red.log | 两项新测试实际复现+1被预设/草稿接受，2失败 |
| stage5-co-contract-red.log | 首次契约测试误经draft工厂，−51先被工厂拒绝；不是有效契约缺陷复现 |
| stage5-co-contract-red-corrected.log | 改为直接构造命令，实际复现高级+1被契约接受，1失败 |
| stage5-co-range-final.log/run.json | CO修复后7方法通过；仅中间候选历史证据 |
| stage5-software-final.log/run.json、stage5-software-final-inputs.csv | 最终同输入10方法通过/指纹稳定：3新CO边界、既有−50往返/高级契约4、窗口/构建通道策略3。不是自启COM端到端模拟测试 |
| stage5-contract-service-build.log | 新Contracts同步后必要重建服务，0警告/0错误，未启动服务 |
| stage5-software-build.json、stage5-software-preflight.json/log | 当前7产物、三份Contracts副本一致；实际只读预检通过，HardwareWriteAuthorized=false |

实际窗口证据：`C:/Users/Administrator/AppData/Local/Temp/XisuraStage5Software-20261019-2234/`。当前客户端DLL `CE38E3E13C85A0439A62827C323CFAFDA8B803684B89457CF33B9055A51271EF`；PID19664及出生时间已登记，启动前控制管道确认为不存在。仅用`--accept-secondary`显示正常窗口，未用`--accept-page`或预览数据，不启动任何后台、不更改显示配置。

- 主页响应正常，四模式均禁用，无禁止的读回/验证提示或启动错误弹窗；`home-uia.json`、`home.png`、`home-verification.json`。
- 正式导航到性能页；UIA确认CO滑块禁用、范围−50..0，未知值以占位显示；`cpu-uia.json`、`cpu-slider-ranges.json`。`cpu-verified.png`为原始PrintWindow截图，含DPI留黑，不据此宣称全窗口布局验收；删除了逐字节相同的`cpu.png`副本。
- 通过本进程托盘回调对应右键菜单的“退出”项正常退出；`exit.json`确认进程结束，ExitCode未取得、不冒称0。首次定位因辅助脚本未指定Static类失败，修正脚本后正常菜单可用；未绕过生命周期、未强杀进程。
- `before-boundary.json`/`after-boundary.json`：十配置、原恢复日志、自启任务及Run项均未变；109仍Stopped/Disabled，无候选/host/真实capture遗留。当前自启原为关闭，已启用自启场景未实机切换，不扩称全自启验收通过。

没有实机数值调节，因此无需数值恢复；也未因退出测试套用−30或GPU默认。窗口验证后正常退出，避免在用户使用现有控制台期间留驻候选。只保留必要编译产物、日志、两张窗口图与核验附件；未清理继承的未知文件。

## 后续

三个Luna交付已检查实际文件：主页未找到可证明纯软件缺陷；SET-04主快捷菜单保存异常被静默吞掉；AUTO-01/05..09按原Enabled校验再套Enable意图，可绕过电池Turbo限制。root已核对后两处原函数，尚未应用补丁/运行对应测试，不算修复。设置Agent首次误报落盘已纠正并核验哈希，不以口述交付当证据。

继续固定页面软件收尾，保留全部70ID；硬件往返/效果/恢复、安装及总验收均未完成。托盘回调定位依据[Microsoft FindWindowExW](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-findwindowexw)，只定位自有PID窗口并走真实UI入口。
