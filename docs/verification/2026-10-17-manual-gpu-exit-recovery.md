# 手动GPU失败后退出（11:15）

源码接入，未部署/实机验收。

- End冻结后遇到单个未决直接GPU命令，先核对原operation/type/step、SID/应用会话/service session/epoch/identity及确切字段归属/尝试目标。仅core/memory/vf三个已验证直接命令；复合预设、模式未知、多未决、其他会话/字段不符继续保留。直接GPU页Unknown是预期失败状态，不能误判为复合操作。
- 以原operation建立可信恢复admission与GPU scope，调用已有受控恢复；不改绑新End。provider就绪后新鲜读回完整曲线/核心/显存必须等于最近Before，并再次核对会话epoch及原磁盘日志未变。
- 原操作字段最近值更新为已核对Before，保留原基线和此前其他归属；一次主journal保存同时更新字段并解决该原记录。存盘失败恢复内存归属，原证据留待重试。之后才创建End计划，继续用户指定GPU官方0及其他退出目标。

验证：新3中2先红，修复后最终10/10（新3+旧7），服务编译/diffcheck通过。新增End fake链覆盖三种直接失败→原ID恢复→完整退出、恢复失败保留原ID且不创建End计划→重试、此前显存1000归属保持到正式退出再复位；复合命令/其他应用会话字段零恢复调用、零新增写。回归包含真实provider+fake NVAPI三种部分写/外改拒绝/恢复自身中断、End原scope、核心丢确认、整体退出及进程退出。End新增链使用模拟provider，不能说已做真实NVAPI+End整链或实机验收。

证据C:\Users\Administrator\AppData\Local\Temp\CpuProtocolAudit\manual-gpu-exit-{red,green,final}.log、manual-gpu-exit-debug.log及manual-gpu-exit-boundaries.json。11:15文件/进程核对10配置不变、候选/host0、109停禁用，旧GPU journal时间/fields/unresolved不变；无实机参数读写。自建测试目录/空根清除；C:必要构建/日志保留供后续集成。

仍待：复合预设/模式/CPU未决恢复、服务重启旧epoch策略、其他并发与客户端重连、普通GPU非有限温度校验、完整候选正常/异常退出实机验收及全功能总账。不安装、不发布。
