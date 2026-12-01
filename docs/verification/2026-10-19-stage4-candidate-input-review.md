# 阶段4候选输入审阅

2026-10-19。只读核对，无构建、客户端/可写host启动、调参、安装或驱动注册。

- 联合构建6产物SHA256全部匹配；Service与客户端共有Jiaolong依赖副本无不一致。
- 848输入仅tools/Xisura.ReadOnlyHost/Program.cs变化，属已有one-shot采集入口；生产输入未变，复用已有构建。
- 原10配置及原control-execution.json哈希未变；原目录无client-control-session.json；候选进程为空，109服务Stopped/Disabled。
- PawnIO及用户既有WinRing运行，JiaoLongDriver64未注册；不以WinRing替代Blding，不执行安装脚本。

证据：[candidate-input-review.json](C:/Users/Administrator/AppData/Local/Temp/XisuraStage4-20261019-1902/candidate-input-review.json)。依赖清单、进程、服务及实际哈希均在文件中；它不代表实机生命周期通过。

启动入口接续要求：保留原日志作为恢复权威，显式绑定ControlExecutionJournal，保持生产会话/worker/身份及电源探针；不能直接启动默认ProgramData入口后以新空日志替代原记录。原日志绑定入口尚未完成。准备入口可继续，实机调节须等待同一稳定设备的新鲜完整基线及恢复条件。

用户已确认手动调整显卡或驱动；保持当前状态。旧NVIDIA可见时的GPU快照与新设备键不得合并；旧键CO−30候选不激活。GPU与风扇对应实机项目保留待验，不重复已通过的灯光/Logo操作。
