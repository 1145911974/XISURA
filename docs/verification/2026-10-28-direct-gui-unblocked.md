# 候选运行路径与窗口记忆验收

2026-10-28 16:20 +0800。未构建新二进制、替换服务、安装或发布。候选GUI DLL SHA256：`3AF9CFD097C0C8B055F9580ACB54E52A59C0BBE8F58E4DBA102E5CB5D011D479`；版本字段仍113，与正式113的DLL不同。

## 执行问题已解决

- 非提升进程访问管道失败来自Windows ACL；SYSTEM/管理员规则保持原样。标准`Start-Process -Verb RunAs -WindowStyle Hidden`执行只读验收脚本后成功连接正式服务。
- 原脚本Hashtable未保证`kind`首位，服务JSON多态解析拒绝帧；Envelope改`[ordered]`后hello/getDeviceState/getSnapshot成功。未弱化解析或授权。
- Windows PowerShell含中文脚本使用UTF-8 BOM；原生ShowWindow不能代替WinUI正常打开，改走真实托盘菜单。历史复合命令`blocked by policy`具体原因仍未知，不再推断所有候选都无法运行。
- GPU官方退出复位是既有合同，见`2026-10-16-session-write-admission.md:13`。本轮不改合同，启动前核核心/显存/127点VF偏移全零，无设备退出覆盖配置，Follow/AUTO/Keep全关。

## 实际结果

| 验收 | 结果 | 原始证据（下列路径均相对retained/2026-10-28-direct-gui） |
|---|---|---|
| GPU页 | PID24068，副屏DISPLAY1，原生外框2725,281 / 1589×991；“当前105 / 最高140 W” | `gui-result.json` |
| 托盘/退出 | WM_CLOSE隐藏到托盘；真实托盘菜单正常退出 | 同上 |
| 记忆开启 | PID44468；真实设置页开启，客户区1280×800、DPI96，保存1280×800 DIP | `window-memory/gui-result.json` |
| 重开恢复 | PID35420恢复1280×800 DIP，开关仍开启，正常退出 | 同上 |
| 记忆关闭 | 设置页关闭；PID11388重开自动1573×983 DIP，正常退出 | 同上 |
| 独立对账 | 7组静态控制状态一致、6原配置SHA一致、GPU全零；无GUI残留，正式服务PID41828 Running | `final-audit.json`及before/after JSON |

原前台线程HKL前后均`134481924`。未设置输入法、移动鼠标、切显示布局或发送硬件数值命令；不据此宣称所有IME组合态均已验证。最终会话`b9f93e51-3f55-4932-91d3-4f185f4fff64` Completed，恢复同session、5/5 Verified。原偏好字节已恢复，Remember=false、Width/Height=0。

失败证据保留：GPU run1未正常打开WinUI内容导致UIA缺元素；窗口run1为助手算术数组优先级错误，run2为异步导航后立即查询控件。均正常退出并恢复偏好；修助手后最终通过，不能把助手失败/修复算成产品功能闭合。JSON及配置备份仅供本地恢复/复核，不作为公开发行附件。

GPU-07仍Open：本机双值可读，未自然复现max-only；固定请求上限及恢复语义仍缺。SET-02仍Open：记忆开启/关闭与新进程恢复已证；手拖、跨DPI、铺满还原仍待。固定79项：完成31、未完成48，39.2%，新增闭合0。产品源码本轮无新增修改，不重复已有9/9、8/8回归或构建；后续集中验收后依持续授权安装/发布。
