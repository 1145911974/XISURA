# 阶段4原日志候选入口

生产服务增加参数：`--control-journal-root <已有C盘目录>`。Program在创建Host/硬件provider之前校验参数，显式注入同一ControlExecutionJournal；会话捕获、恢复worker、进程/启动/电源连续性探针沿用现有生产实现。不另建验收后台，不迁移或覆盖原记录。

仅接受单独、完整、准确的参数对；相对路径、其他盘、目录/原control-execution.json缺失、目录祖先或日志reparse均拒绝。不传参数时保留正常服务位置。该参数不授权硬件写入，也不绕过恢复门槛。

## 当前验证

- 四个入口方法：正常服务参数、已有原日志及相邻会话/计划原样保留、缺日志不创建目录或空日志、歧义/相对/其他盘参数拒绝。
- 三个既有集成方法：真实管道旧会话恢复/新会话退出，失败保留原记录并由worker接续，实际BackgroundService循环恢复后不重放。硬件/身份/进程为fake。
- 7方法通过；新增reparse安全测试由并行Agent交付后统一集成，当前不声称其已验证。
- 首次红跑因误用当前MSTest不存在的ThrowsException编译失败，单独保留；改用ThrowsExactly后红跑1通过/3预期失败，再实现入口后7通过。
- 十配置、原日志哈希不变；原目录无真实客户端会话、无候选进程；109仍Stopped/Disabled。没有启动可写后台、调参、安装、注册驱动。

证据均在C:/Users/Administrator/AppData/Local/Temp/CpuProtocolAudit：`stage4-journal-entry-{red.log,red-corrected.log,green.log,run.json,build.json,inputs.csv,boundaries.json}`。保留用于失败追踪及候选绑定；测试临时文件/空目录由finally清理。

## 未完成

GPU用户外变后当前不可读、设备键已变，不能沿用旧GPU快照或激活旧键CO−30候选；风扇完整读取依赖仍缺。入口构建与隔离测试不代表启动零写或实机退出恢复已通过。阶段4继续准备。
