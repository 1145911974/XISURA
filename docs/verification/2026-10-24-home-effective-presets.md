# HOME-03有效预设与新鲜V35准入

证据：`C:/Users/Administrator/AppData/Local/Temp/XisuraHomeEffectivePreset-20261024`。复用最新host77产物、816输入及原GUI895产物，均准确SHA核验；没有构建或新增测试方法。

## 实际执行

- 原journal无未决／归属字段，原client session Completed，候选／目标IPC空。普通RunAs执行最新host --capture-current-state，仅一次当前只读采集，无控制管道／session／参数命令；退出0，17原文件保持。
- 首次准入脚本把client session字段误写state，未启动host即拒绝；保留Capture-first.ps1、helper-process-first.json和capture-failure.json。按真实phase=Completed修正后成功；不是生产失败或参数测试。
- 新鲜V35/RTX4070：native请求态Turbo，AC/DC4700，Boost=true，CO−50且hardwareReadback，PBO1，PPT120，MP1温限99；SPL/SPPT/ObservedSPL/FastPPT均null。没有把接口模式证据扩大为负载效果。
- 现存device-baselines只有V39 identity；结构完整也不能用于V35。没有新建、改写或跨身份拼接baseline。
- 新.NET10 pwsh进程加载实际GUI及Contracts DLL，直接调用生产DefaultControlPresets.Complete(...resolveFactory:true,baseline:null)，反射生产HasCompleteCpuReadback。纯文件解析，不调用GUI/App/LoadOrCapture，也不重造算法。
- 原Custom1/2/3:2均Revision2、UserModified=false。三个effective均factory-v6；AC/DC与CO均Keep，其他8字段Official；磁盘旧CO Set−30没有进入有效意图。RawCpuMeetsProductionCaptureCondition=false，三个显式slot2均会被PresetCatalogController缺SchedulingBaseline门前置拒绝。已确认源合同与生产谓词结果，未做UI点击复现。

## 决定及下一动作

当前不能开始这些slot2的实机应用；这是有具体证据的基准准入缺口，不是构建失败。下一主对话审查SchedulingBaseline完整性对未知OEM字段的依赖合同：已知Windows/Boost/CO与未知OEM应如何保持原恢复语义；先审现有默认槽产品合同、全部调用方和持久兼容，再决定是否存在值得修改的过度依赖。不得直接放宽谓词、伪造完整基准、借旧V39数值、改用户槽制造差异，或将局部可用冒充全功能。若需修改，先明确有限测试单元预算；本相关会话既有9服务＋1客户端方法不扩测。

## 阶段进度口径

2026-10-24清单70ID；12项Gates仅final，30项含protocol（CPU8/GPU3/Fan7/AUTO12，共用问题有交集，不是30个独立协议）。这些是全项目门槛计数，不能直接换算第4阶段验收百分比。对用户给出的50%–60%仅剩余工作量粗估，非量化通过率；可直接核验收尾估1–2工作日，不包括尚无可靠耗时的协议解决，也不是整个阶段或全软件交付承诺。没有为方便给日期而缩减功能或禁测边界。

阶段4/7，目标active；HOME实机、OEM/Fan/GPU/AUTO及一般Partial/Unverified/复杂持久恢复、最终总验收仍待。不试1060/80/93/未知6B，不安装发布。只读采集及解析产物作为本次准入证据保留，无新构建目录待清理。
