# CPU／Fan 外部模式跟随窄审

采样：2026-10-21 23:51（本机）。仅源码／契约静态读取；未操作GUI、硬件、构建、测试或生产文件。

**结论：未发现Performance／Fan的键盘／外部模式producer；主页／托盘主动模式请求仍包含这两页的跟随选择。**

- `src/Jiaolong.ControlCenter/Prototype/PrototypeWindow.xaml.cs:156,897-904`：原生读回只进入 `ObserveGpuModeAsync`。`Services/PresetCatalogController.cs:49,76-78` 只查GpuFollowPreset并限定Gpu一页，无Performance／Fan分支。
- 全src调用搜索：PerformanceFollowPreset／FanFollowPreset用于偏好、槽位选择及启用当前页一次申请；未见另一个外部观察producer。`FanWorkspaceV2.FollowPreset.cs:39-47` 的目标通知仅更新显示。服务 `HomeServiceRuntime.Control.cs:461-492` 外部观察只使旧intent／归属失效，不申请这两页；`Program.cs:69-72` 注册的原生跟随worker仅Lighting，`NativeModeLightingFollowWorker.cs:68-74` 只执行灯光。
- `PrototypeWindow.xaml.cs:1305-1317`：主页／托盘主动模式进入catalog.ApplyAsync，origin为ManualMode／PresetUse，未传applyOnlyPage。`PresetCatalogController.cs:320-328,496-510` 按Performance／Fan各自Follow与记忆槽筛选，故两页开启时会加入同一请求；不代表当前硬件已应用成功。
- `PresetCatalogController.cs:355-401` 的开关启用只应用当前页一次；自动策略调度另属Adaptive入口，均不能证明键盘producer。

契约：`Controls/PagePresetToolbar.xaml:41` 明示“开启后随整机模式自动应用本页配置”，未限定主页点击；CPU-22（`pages/02-cpu.md:231`）、FAN-07（`pages/04-fan.md:75`）均含“保存/使用/跟随”。因此外部／键盘模式跟随存在**软件事件接线缺口**，不能仅列硬件待证；应用内主动切模式跟随已有。独立进程关闭后的支持范围未见明确契约，不扩大判断。既有硬件／协议／恢复待项保持，不升级通过，不在本审计设计实现。
