# V35 TDC 独立字段实施计划

> 执行：root统一修改、构建及实机；Sol审恢复调用边界，Luna审测试夹具。继承现有PPT/MP1合同，不提交、不安装发布。

**目标：** 将既有TDC字段接通独立、可准确恢复的V35路径；不把通用SMU、VRM、EDC或OEM一并解锁。

**设计：** 复用现有标量WAL/owner/恢复；新增键`tdcCurrentMilliamps`。固定Raphael来源MP1 3C/mA，PM540105 slot8/A；仅本机已证V35/7745HX/fresh540105可获权限。原值必须在整数mA精度内，写入与恢复使用同一命令且无fallback。沿用软件1000..200000mA边界，不将其称硬件安全评级。提高限值沿用实温<80°C保护，批次按前序目标判断。其他平台原路由保留。

**兼容：** 不改journal schema、不删旧记录；旧aggregate含TDC如读回形状不符则保留Conflict，不把其升级成新TDC权限。新TDC只占`performance.tdcCurrentMilliamps`；正常退出及restart均走既有direct scalar合同。UI独立TDC编辑不得捎带VRM。

## 顺序与验收

- [x] 冻结待改源码/测试旧字节与原hash映射；fresh核17原件，保存输入清单。
- [x] Hardware RED：slot8整数mA精度、MP1 3C无fallback写/恢复、失败回滚；最小实现。
- [x] Service RED：独立capability/fresh失效/残余拒绝；Set/Official/readback/owner拆分；非原值退出、pending/restart/冲突和恢复失败保留；最小实现。
- [x] UI RED：工厂只生成TDC单字段、拒绝无权限；独立编辑解除VRM联动。保留全部未知字段保护。
- [x] 命名build mutex下运行最多10个不同关键方法；检查构建输入未漂移，冻结测试程序集与结果。
- [x] 若代码/隔离验证完成，重建受影响候选并实际只读窗口检查/正式退出；实机数值点必须另经fresh原值及立即准确恢复准入。本软件单元不得冒充实写已验。
- [x] 更新70ID的CPU-14、页面/当前目标/证据及准确新17边界；保留其余待验。无新增事实不重试SPL/Fan/6B。

## 修改范围

Hardware：`RyzenSmuAdvancedLimits.cs`、`WindowsCpuTuningTransport.cs`。Service：`WindowsHomeHardwareProvider.CpuAdvancedLimits/FieldCapabilities/CpuRestore.cs`、`ControlPlanCompiler.cs`、`HomeCapabilityCatalog.cs`、`HomeServiceRuntime.Control.cs`、`HomeServiceRuntime.ClientSession.PendingCpu/Exit.cs`。Contracts：`PresetValidation.cs`。UI：`PerformanceCommandFactory.cs`、`PerformanceWorkspaceV2.xaml.cs`、`AdvancedCpuTuningWorkspaceV2.xaml.cs`。测试仅受影响夹具及TDC关键用例。

不做游戏/负载/轨迹/睡眠/显示切换/重启/驱动安装，不启动109旧服务。每点立即恢复、外部漂移不覆盖、用户总验收门保持。

## 本单元结果

实现及隔离最终10/10、两轮实际只读窗口与正式退出已留证；本轮没有TDC数值写入。初始RED筛选实际11个不同方法，超10上限，原始结果保留；GREEN收窄10，后续仅重跑相同UI3，不新增方法。UI夹具空基线与首轮未展开高级区域两次观察错误均修正并保留失败，不计产品RED。旧aggregate Conflict仅静态审核；预存VRM预设仍受aggregate权限。清理11个生成目录被自动审批拒绝，未删除、不重试。下一TDC实机单点另经fresh准入。
