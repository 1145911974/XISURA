# 快捷台编辑实窗检查与修复复验

2026-10-13，MRID6-23 / V39，仅主屏。候选 UI Debug 构建 0 警告/0 错误，连接已安装 1.0.109 服务。测试前 `preferences.json` SHA-256 `32508DE8584E3E94428CEEEE5FBEEEBA872FB795A5C5EE03250FE48AA7027A06`；快捷台顺序为 `Touchpad,FnLock,LidLogo,StrongCooling,DisplayOff,WinKey`，主菜单仍为 9 项。仅在编辑器操作显示项，没有点击硬件快捷开关。

设置页打开“编辑快捷台六宫格”，取消“触控板”后，持久化快捷台变为 5 项，设置页汇总显示 5/6；实时打开托盘快捷控制台，触控板按钮已消失，其他快捷按钮可见。主菜单的触控板配置未变化。

重新勾选“触控板”后，快捷台恢复 6 项，但新顺序为 `FnLock,LidLogo,StrongCooling,DisplayOff,WinKey,Touchpad`。**取消再勾选会把原首位追加到末尾**，不是无损恢复；“可编辑、保存、跟随”的完整逻辑仍需决定并修复此行为，再验证拖拽排序、重启读回和两套菜单独立性。候选客户端经托盘正常退出。退出后逐字段比较仅快捷台顺序与原配置不同，原始配置字节已恢复，SHA-256 再次等于 `32508DE8584E3E94428CEEEE5FBEEEBA872FB795A5C5EE03250FE48AA7027A06`。

候选源码后续修复：将保存顺序与当前启用项分开，取消显示时保留位置，重新勾选按原位置插入；主动拖拽仍可改变顺序。旧 9 项主菜单迁移到 6 项快捷台的限制同步保留。快捷菜单、用户偏好及界面合同相关 66 项测试通过。

2026-10-13 修复版候选实窗复验：设置页取消触控板后，`TrayQuickMenuEnabled` 为剩余 5 项，`TrayQuickMenuOrder` 仍从 `Touchpad` 开始；重新勾选后两者均为原始顺序 `Touchpad,FnLock,LidLogo,StrongCooling,DisplayOff,WinKey`，偏好文件 SHA-256 恢复为 `32508DE8584E3E94428CEEEE5FBEEEBA872FB795A5C5EE03250FE48AA7027A06`。托盘快捷控制台 UI Automation 依次读到触控板、Fn 锁、A 面标志、一键强冷、息屏、Win 键锁；正常退出并重启候选客户端后，设置页仍显示主菜单 9/9、快捷台 6/6，托盘仍按该六项顺序显示，偏好哈希不变。随后主菜单编辑器取消触控板，`QuickMenuEnabled` 变 8 项而 `QuickMenuOrder` 保留原 9 项；快捷台启用项及顺序均未变化。主菜单复勾后原九项顺序和偏好哈希恢复。未点击任何硬件快捷按钮。拖拽排序及最终安装版仍待验证。
