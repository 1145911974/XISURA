# 预设拒绝时保留原记忆档位

2026-10-20 17:38。证据根：`C:/Users/Administrator/AppData/Local/Temp/XisuraPresetSlotCommit-20261020/`。关联 CPU-22、GPU-09、FAN-07、LIGHT-06 的共享目录入口，不改变既有实机验收范围。

根因：`PresetCatalogController.ApplyAsync` 在发布目录和执行硬件请求之前持久化 `RememberSlot`。真实页面的预设管理通过 Catalog 早退分支使用此路径；旧页面直接执行分支成功后才记忆档位，不能用旧分支的成功门证明正常目录入口安全。

先新增真实双管道 fake peer 行为测试，原生产代码红：发布拒绝后预期仍为 slot3，实际为 slot1。未构造真实硬件或篡改用户配置。红 TRX/日志保留。

最小修复只改共享控制器：保留公开 PublishAsync 签名；私有发布重载临时携带本次 page/key，使发布及 Apply 都使用所选档位，随后仅当前请求 Applied 且 Error=null 才持久化。过期、发布拒绝、执行拒绝均不提交记忆档位。成功后保存失败明确通知“预设已应用，但记忆档位保存失败”，不伪报硬件未执行。没有新增接口、窗口或硬件协议。

`dotnet test tests/Jiaolong.ControlCenter.Tests/Jiaolong.ControlCenter.Tests.csproj -c Debug --no-restore`，精确 filter 见 green-run.json：

- 新1方法依次验证发布拒绝、应用拒绝、成功提交；拒绝时偏好原字节、各页 follow/slot 不变，通知及返回错误可见；成功才提交新 slot；两次发布/请求选择仍正确。
- 原4方法覆盖各跟随页/显式预设的快速请求、灯光仅本页启用、过期启用无发布、发布失败仍同步已保存跟随意图。
- 绿色 TRX 独立解析5/5 Passed、0跳过。首轮原生产红1方法，之后绿色5方法；全程同构建 mutex、TEMP/TMP=C:。不扩大矩阵。

新候选实际运行：17:36离线打开 Fan 页，唯一 PID7872、CPU/GPU均 `-- RPM`，无硬件管道；只读保存页面结构，未点预设或硬件控件。正式托盘 Exit、进程退出码0。此实窗仅证明启动/页面/正常退出；拒绝语义来自真实协议 fake peer，不冒称 WinUI 拒绝弹窗或风扇实效已验。

8产物仅 ControlCenter.dll、ControlCenter.Tests.dll 更新，其余6项一致；42相关源码绑定，原41中仅控制器变更，新增1测试文件。实际14配置与原3恢复日志哈希完全不变；原会话25c6e53f-73b6-49af-bb9a-302b8bcdb007仍 Completed / 5 Verified / 字段未决0；候选/管道0、109 Stopped/Disabled。最近完整硬件采集仍17:03，本单元无实机写入。

保留原生产源码副本用于未安装候选回退，红/绿TRX及日志、manifest、只读UI结构和前后边界用于复核；新增测试自己的 GUID 临时目录已在 finally 限定绝对范围清理，无新增截图/导出包。既有候选运行产物继续供后续验收，不删除未知目录。

Luna并行分工：A交付producer/slot行为测试，root复核修正测试选择器后执行红绿及生产修复；B核对HOME/SET-01，未发现确证代码缺陷并定位SET-04过期状态；C编制70-ID范围地图。它们不替代真实登录、物理快捷键/托盘图标及未知协议证据。唯一阶段4仍未整体通过，不安装、不发布。
