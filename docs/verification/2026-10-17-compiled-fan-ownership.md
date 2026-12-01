# 普通/编译风扇计划的强冷归属（13:03）

源码修复及模拟集成验证，未部署/实机风扇写入。

- 普通SetFanControl会关闭强冷，但旧CommandFields/IntendedValues未记录该副作用，自己的strongCooling=true归属残留，End误判外部变化。现记录strongCooling=false及完整CPU/GPU曲线目标。编译路径也使用实际命令生成的目标，而非仅预设显式字段；可选目标消失时记录空目标，防止保留旧计划字段。nullable目标读回按字段缺失比较，首次基线/父op/客户端归属继续保留。
- 明确“强冷开”与普通风扇计划互斥，编译命令拒绝冲突；原始页面意图在首次模式/EC写入前再做校验，覆盖强冷已经开、解析器省略未变化字段的情况。只开强冷、不提交普通计划仍允许；不扩大硬件协议。
- 新3方法覆盖直接强冷→Fixed→End、真实AdaptiveAutomationHardwareProvider桥接的手动及自动编译Fan预设→归属/写前权限校验→End、互斥预设在当前强冷开/关时均零后续硬件写。自动测试控制内存配置/临时store，未启用本机自动化；实际父op/会话/SID验证经过原journal与生产检查点writer创建入口，未启动native EC。

有效红测复现直接强冷目标残留、冲突预设被Applied，以及“已经开”绕过拦截；初始预设样本缺完整字段/gpu为null的fixture失败已按合同修正，正常编译路径会省略未变化命令，断言改为实际1次计划派发，不把这些fixture问题称产品缺陷。最终10/10（新3+production factory3+End归档/整体/未拥有保护3+编译GPU1），服务/依赖编译、diffcheck通过。fake provider补FanControlPlan读回/释放行为，不访问实机。

证据C:\Users\Administrator\AppData\Local\Temp\CpuProtocolAudit\compiled-fan-red.log、compiled-fan-preset-red.log、compiled-fan-enabled-red.log、compiled-fan-{green,final}.log及compiled-fan-boundaries.json；compiled-fan-fixture.log仅记录样本校正。13:03十本机配置/原GPU journal SHA256不变，无真实会话文件、候选/host0、109停禁用。GUID测试目录自清；必要C:构建/证据保留，不重试历史拒删。

仍待MI原强冷值中断持久证据、旧服务epoch接手/电源连续性、未决模式/CPU/复合预设，以及实际完整候选退出和全部用户验收。普通权限原生缺读/通用只读弹窗继续；不安装发布。
