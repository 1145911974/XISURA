# GPU 预设编辑与返回：真实只读往返

阶段4/7，复用PhysicalMemory候选；无生产改动、重建、新测试方法或性能参数编辑。

- 前置：新进程、跟随/自动化关闭，原journal Completed/无owner/pending，原14配置固定。管理进出会FlushAsync，只适用于本次无待保存/待跟随的新会话。
- 真实路径：GPU当前电脑→更多→管理预设，确认“返回当前电脑”按钮后，仅选择管理分类Turbo/已有均衡槽2；源payload为2280。编辑态的PresetInvoked不会触发PresetUseRequested；未保存、应用、改值或重置，没有全局按键注入。
- 首轮安全停止：宽匹配“*预设 2*”得到2个按钮，断言拒绝选择；未点歧义目标，正常TrayExit/完整后验通过。原脚本、失败结果及818输入保留；第二轮精确选择“选择均衡预设”，不改写首轮。
- 第二轮实窗/UIA：管理草稿2280输入及1800–2685刻度可见，实时未知提示隐藏；返回当前电脑后二者隐藏，支持210–3105MHz/当前上限未知恢复。root已检查编辑/返回两张截图。草稿2280不是当前锁频，真锁频仍禁写。
- 两轮均972依赖/818执行输入哈希保持，正式TrayExit与同会话Completed；完整controls/Windows/OEM前后相等（仅移除GPU/模式观察时间）；14配置相同，3原journal按真实会话前进，17边界核验，candidate/IPC0。没有产生build/obj。
- 通过范围仅预设可见性往返；首帧闪烁、真实锁频写恢复、跨模式跟随、GPU全功能/最终候选和用户总验收未借此通过。HOME-01动态模式/Logo同步不能由同模式静态截图证明，保留最终观察。
- 并行CPU范围复核：基本OEM temperatureLimitC不同于Advanced.Mp1TemperatureC。当前getter可返回有效MP1，但PrepareOemLimitsAsync/WriteMiPowerFieldAsync均由cpuPowerModeIndependentProtocolUnverified拒写。已有MP1 GUI/非零TrayExit通过归CPU-16，不能结案CPU-01。修正CPU01台账及页面下一动作，先取得活动值/保存字节和CMEN/ITSM/STSM准确逆操作；不重复现成拒写/双owner回归，不做OEM数值点。

证据根 `C:/Users/Administrator/AppData/Local/Temp/XisuraGpuPresetDisplay-20261024`。最新17边界 `attempt2/final-boundary.json`。下一沿明确新来源补OEM恢复或同EC修订1060合同，不重做已审setter链/无更新仓库/盲写。70ID与阶段4保持，不安装发布；既有清理拒绝路径不重试。
