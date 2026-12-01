# 未确认模式操作的退出核对（11:30）

源码接入，未部署/实机验收。

- End允许核对单个直接SetPerformanceMode未决：原step/app/service/epoch/SID/identity必须吻合，不含GPU复合恢复/其他未知字段或预设页。两次新鲜原生标志读回须与Before或Target一致，原始字节解码相符；两次完整状态核对CPU/GPU/灯光/风扇的启动值+本会话最近归属，CO逐核和boost精确索引额外比较。磁盘原记录及epoch再次核对后，才在原op admission下解决记录。
- 已到Target且曾发生模式变化，保留模式会话归属，随后正常End回启动模式；仍为Before时不冒认未改变的外部模式。只把接口状态标SubmittedUnverified，未赋独立性能效果Confirmed。其他参数状态不符、陈旧/未知/抖动读回、复合操作仍保留，不猜模式副作用。
- 同轮修复：RecoveryRequired即使Error对象为空，直接模式Runtime也必须保留Unknown/未决；此前会误清。逐核CO的目标字典和统一读回标量按已有精确比较规则核对，不能拿JSON形状差异当真实参数变化。

新增3方法复现缺口，最终10/10（新3+旧7），服务编译/diffcheck通过。End fake链覆盖写入已生效/未生效、原操作解决后完整退出、未改变的外部Before保留、此前CPU/CO/GPU/灯光归属继续恢复；外部模式/CPU/GPU/灯光、过期/未知/抖动证据、复合操作零新增写/原记录保留。回归真实provider+fake MI写前记录、模式结果及GPU退出组件。新增整链是模拟provider，不代替真实OEM副作用或实机验收。

证据C:\Users\Administrator\AppData\Local\Temp\CpuProtocolAudit\native-mode-exit-{red,green,final}.log及native-mode-exit-boundaries.json。11:30文件/进程核对10原配置不变、候选/host0、109停禁用，旧GPU journal时间/fields/unresolved不变；无实机模式/参数读写。测试GUID目录/两个空根清除；C:必要构建/日志保留供后续集成。

仍待：模式确实改变CPU/灯光等参数时的可归属副作用恢复；复合预设/CPU未决、服务重启旧epoch/客户端重连、普通GPU非有限温度守卫、其他并发、完整候选正常/异常退出实机验收及全功能总账。不安装、不发布。
