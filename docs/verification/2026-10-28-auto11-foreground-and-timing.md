# AUTO-11：前台归属与CPU活动计时

固定79项：完成31、Open48（39.2%）；本轮闭合0。两项判定缺陷已修，AUTO-11完整实效/恢复尚未闭合。

## 前台入口漏身份核验

运行列表已有SID/session校验，但ReadForegroundExecutable仍通过PID读MainModule/ProcessName。ForegroundOnly且RequireActivity=false的规则不经过服务进程活动采样，因此另一SID运行的同名窗口可能命中当前用户规则。

将原PID→名称代码提取为窄internal ReadProcessExecutable；以真实测试宿主PID、错误预期SID调用，foreground-identity-red.trx返回testhost.exe而非null，真实行为RED。不是编译失败，也没有启动其他账户或切换前台来造证据。

修复：query-only句柄核对Token SID/session及同句柄映像路径；身份或映像未知返回null，删除ProcessName回退。ReadForegroundExecutable使用当前SID/session，结束复核前台HWND/PID，变化则unknown。现有SendServiceContextAsync仅Foreground=true时发送名称，unknown仍为null，不改IPC合同。进程/Token句柄using释放，无窗口激活、鼠标或输入法操作。

foreground-identity-green.trx 5/5零跳过：真实宿主保留、错SID/Session及非法PID拒绝；既有系统会话排除、Token未知、运行信号及未知输入保护回归。另一账户窗口实际场景未运行，不宣称跨用户场景已实机演示。

## CPU采集耗时缩短分母

AdaptiveProcessCpuReader原先capture后取时间戳，用两次完成时间差计算CPU累计量差。采集耗时变化会缩短分母；单逻辑核恒定4%的可复现序列：

| 累计量读取时刻/秒 | CPU累计秒 | capture完成时刻/秒 | 旧计算 |
|---:|---:|---:|---:|
| 0 | 0 | 4 | unknown |
| 5 | 0.20 | 7 | 6.667% |
| 8 | 0.32 | 9 | 6% |
| 10 | 0.40 | 10 | 8% |

cpu-delay-red.trx在第二点真实断言失败：4%被放大至6.6667%，越过5%活动阈值。未运行CPU工作负载；这些时间及累计量为注入样本，不冒充实机计时或完整模式切换。

最小修复在capture前记开始时间；分母采用“前次开始→本次完成”，保存本次开始作下一基线。每个真实累计量读取均处于该完整窗口内，因此这是利用率保守下界，采集延迟不能放大活动；多进程归一化、PID/创建时间/归属核验保持。超5秒仍unknown，慢采集可能保守低估。不是把阈值调高或把未知替换为默认值。

修后序列unknown、unknown、3%、4%；cpu-delay-green.trx 5/5零跳过，包含身份/逻辑核归一化、成员变化/PID重用/计数回退/长间隔、缺失/异常、作用域重置。未用此次结果代替3秒活动持续门槛及硬件派发实效验收。

## 原生读取与产物

所有证据在`retained/2026-10-28-auto11-process-scope/`。

- Read-NativeCpuAfterTimingFix.ps1仅加载新Service程序集的CPU reader，查询当前用户/会话同名进程组；未构造硬件provider/IPC端点。5点约1秒间隔：首点unknown，后4点0–0.279%可读；新scope和非法session返回unknown。native-cpu-after-timing-fix.json Passed=true。无故意负载、游戏或性能轨迹。
- 本轮定向软件合计10/10、零跳过；未重复全部套件，未冻结正式版本。独立窄审确认前台调用合同与CPU区间下界计算，无新阻断。
- GUI DLL SHA256 `AED4F171CA6CB47F9C7EFF70B64FD8176658308A6209AD3460E8AD1899B52CC1`；Service DLL SHA256 `4EB8086C5CB14F21767D61B49E0C7C26B210D6204EB542D920DE473C5B3E1549`。版本字段仍113，区别于已发布正式113；新GUI未启动，不能继承旧生命周期证据。
- 正式服务PID41828保持，硬件会话保持Completed。未写硬件、改配置、安装、提交、推送或发布。沿用既有C盘构建目录；此前被拒删除的输出不重复清理，原始RED/GREEN和本轮原生读回证据保留。

剩余：真实活动阈值触发/解除、应用启停与完整服务派发、跨native/硬件页及准确恢复。PPT漂移未归因，不为该验收启动硬件写入。
