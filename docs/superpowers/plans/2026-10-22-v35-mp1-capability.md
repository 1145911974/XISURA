# V35 MP1能力汇总反馈修复计划

**Goal:** 修复已验证MP1独立权限被aggregate只读状态降级后，派发始终拒绝的问题；不开放其他SMU字段。

**Architecture:** 保持原始SMU descriptor门槛；aggregate或已验证独立MP1可写时保留父Available。客户端整组高级控件与残余命令继续要求aggregate verified writable。

**Tech Stack:** C#／.NET10／MSTest／WinUI3。

## 约束

- 阶段4；保留dirty改动、原journal和两次失败原件，不安装／发布。
- 不扩大设备profile、1秒fresh TTL、逐字段门、热保护或恢复权限。
- 原始父ReadOnly／Unavailable不得升级；PPT／OEM／aggregate继续只读。
- root独占构建、GUI和硬件；最多10不同关键测试方法。全部证据C:，构建持`Local\Xisura-release108-build`。
- 本单元先纯软件；真实单点测试另建证据，准确边界使用retry2-completion/boundary.json。

## 执行

- [x] 冻结3生产原件、最终9相关源码／测试及13产物；保留17原件边界。
- [x] RED：真实CreateFieldCapabilities→WithFieldAvailability→compatibilityDecision反馈→独立MP1门；残余命令缺aggregate必须零步骤。
- [x] 修复`HomeCapabilityCatalog.cs`，仅保留原已Available且独立MP1已验证可写的父能力。
- [x] 修复`PerformanceCommandFactory.cs`及legacy `PerformanceWorkspace.xaml.cs`的aggregate门。
- [x] GREEN：Service5＋UI6＝11方法；原计划把scalar3误计2，超过10上限，原UI首次通过但ExpectedMethods错误的失败保留，发现后未新增方法。
- [x] 独立审查、必要host／候选构建、实际只读窗口及退出检查；核783输入／13产物／22冻结／17原件。附件登记与进度同步见报告。
- [ ] 后续MP1小步与立即恢复→PPT范围／SPL→Fan；软件通过不计实机通过。
