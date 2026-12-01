# PBO 当前电脑 GUI 与非零退出恢复

阶段4/7，本项可写GUI、归属及正常退出恢复通过；不证明负载性能/稳定性，不安装发布。

## 改动与验证

`PerformanceWorkspaceV2.xaml.cs` 两行：当前电脑live编辑及无效预设fallback的NativeMode置null，三种正式预设模式映射保留。避免单行PBO编辑携缓存模式覆写外部快捷键的新模式。未新增源码镜像测试，无本修复RED证据；既有稀疏编辑/只读权限9方法全部通过，0跳过。构建日志保留测试项目PRI257/PRI263资源警告。

隔离GUI实际启动，复用SMU互斥单元当前Service；普通Windows RunAs，完整依赖972文件及823执行输入启动前/事后SHA核验。按Name+Edit唯一绑定PBO，ValueBox=1、Enabled=true、Offscreen=false；截图已查看。新session defaults=null，GPU全部零偏移、CO八核−50、全部自动化/跟随关闭后才写。

| 点 | 实际操作与独立确认 | 生产证据 |
|---|---|---|
| A | GUI1→2，生产结束独立读2，立即GUI1、独立读1 | 三批均仅PBO、NativeMode=null；该字段归属本会话 |
| B | GUI1→2、独立2后立即正式TrayExit，独立恢复1 | 同会话Completed；6步骤全Verified；PBO expected2/target1；owner/未决/pending清空 |

完整独立前后controls及现存平衡Windows方案六索引完全一致，仅忽略GPU观测时间和模式证据时间。fresh本轮PPT为120→120W、MP1为99°C、CO八核−50、AC/DC4700、灯光#FF3F00/亮度3保持；没有写回历史PPT120或更改其他参数。此前65与本轮120之间没有采样证据，不归因为互斥修复或本轮PBO。14配置字节保持，3恢复journal按正常新Completed链前进，17文件后边界全部保存。stop marker正常停服务，候选/IPC0。

## 后续

CPU-20当前GUI/归属/非零正常退出闭合，最终候选总验收仍待。不重做旧传输往返或本轮点。CPU-12 PPT可写GUI/非零退出仍独立待验；下一复用同候选核fresh准确前值及退出目标后单点立即恢复。SPL/Fan/AUTO、SET04用户真实拖拽及最终用户验收保持待。原PPT120→65归属未知，禁止据此盲写历史值。

附件缓存：`C:/Users/Administrator/AppData/Local/Temp/XisuraPboGuiLifecycle-20261023`；index.csv逐项SHA，必要当前GUI/恢复host及原始测试证据保留，旧被策略拒绝清理不重试。
