# C盘盘点与清理执行结果

用户要求同步清理，不等待另一个工具。已扫描1,178,159个文件，跳过6,082个重解析点，288处无权读取；目录数值为逻辑大小，包含硬链接时不等于可释放物理空间。另一个清理工具运行中，空间变化不归功本轮。

## 已具体审查的删除批次

22个目录，合计1,798.6MiB（约1.76GiB）：release108的21个可重建.NET bin/obj与npm `_cacache`下载缓存。已核项目文件、忽略规则、目录边界、非重解析点、无跟踪文件及活动可执行文件；无npm缓存写进程。精确路径与大小见[清单](retained/2026-10-28-disk-cleanup/reviewed-cleanup-list.csv)，[分类](retained/2026-10-28-disk-cleanup/classification.json)。

**自动审批在进程启动前整体拒绝该清理命令：`blocked by policy`，未提供具体原因。命令未执行，本代理删除0个文件、释放0字节；22个目标均仍在。未换命令/入口重试。** 见[执行状态](retained/2026-10-28-disk-cleanup/cleanup-status.json)。该时点C盘可用约6.99GiB。

## 保留项与大目录

| 项目 | 逻辑大小 | 处理依据 |
|---|---:|---|
| release108/artifacts | 约7.07GiB | 多版本正式交付/回退、证据及源码快照；未证明每份均有可替代副本，不整树删除 |
| .codex | 22.10GiB | 包含历史数据库/会话，属项目数据库和用户记录 |
| .codex/archived_sessions | 7.63GiB | 已包含在.codex总量中，不重复相加；归档不等于可删 |
| .cache | 8.26GiB | 正在使用的Codex运行时及用途未判定的模型，不能整根删 |
| .gradle | 6.65GiB | 非本项目，尚未逐项分类 |

当前GUI/Service及ControlCenter测试bin、正式113包、installer MSI、恢复证据、源文件/素材、未上传补丁、活动运行时均未纳入删除批次。113的五项GitHub Release资产重新读取其大小与服务端SHA，见[远端记录](retained/2026-10-28-disk-cleanup/github113-assets.json)；仓库存在不等于本地脏工作树已备份。

[完整只读盘点](retained/2026-10-28-disk-cleanup/c-drive-inventory.json)包含C盘大目录及文件元数据。没有读取凭证内容、删除个人媒体/数据库、修改安装版、安装驱动、切输入法或操作硬件。本报告不记为任何软件功能闭合。
