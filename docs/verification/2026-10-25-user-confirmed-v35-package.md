# 用户实际刷写V35包：来源关联与更正

2026-10-25。用户提供并确认`D:/下载/R7_MRID6_23_V35.exe`为实际刷写包。本轮补齐用户来源关联，纠正“缺原始包、等待提供才能继续分析”的错误判断；不新增功能/实机通过。阶段4仍 **1/6**，仅LIFE4-03完成。

## 字节核验

9890704字节，SHA256 `862dbe5186bbe049e63186992a68b1e6d1170673862b3d41bdcc9fcb1348cf1a`，与[10月24日已分析原包](2026-10-24-v35-local-package.md)完全相同。此前遗漏该报告而要求补包，现撤销此等待条件；无需再次提供同一文件。

主代理从当前EXE的227438偏移在内存中ROR1，逐字节核对既有C:归档；再用系统tar将内层数据输出至内存，未执行SFX或包内程序，也未重建大体积中间文件：

| 数据 | SHA256 |
|---|---|
| 解码归档 | 5e8cde7bf04742bafbd76fba5dab87d8bd39ab5a54026c09db95373fd3a9e8f4 |
| BIOS.bin | 82eb11b8db9745fefffed40d83a458641bef716b580e37ddc5053d1be05e24c1 |
| 32MiB BIOS raw | f075ae29233d53557821db5ae20def9ef33e041c8ff8e1476c1796268978afdc |
| 131073字节EC样本 | 007756ae54e7f6a29aedec4447846d53759ed9f7c94be0b0964afc0f6bea8c70 |
| platform.ini原始字节 | 252d94ea95366f496d7e1b941ecb9c8935acab088046d48e6c574f6438ceff30 |

EC样本与此前已分析文件逐字节相同，不重新反汇编已收束窗口。包的外层NotSigned事实沿用并鲜读核对，不能称官方签名已验证。

## 更新配置及实机报告的边界

`platform-original.ini:763–803`：`UpdateEC.Flag=0`未启用该独立EC更新分支；BIOS_Only等只在Flag=1有效，EC_Compare与EC_Verify均0。另有`ForceFlash.ALL=1`及`Region`全零默认SPI全区规则，不能混同三个分支，也不能据此断言实际EC未刷或建议用户重刷。Luna独立配置审阅由主代理核对原始节及注释。

本轮仅OS inventory鲜读`Win32_BIOS`：BIOS `MRID6_23_P_V35`，EmbeddedControllerMajorVersion=0、MinorVersion=35。其与用户刷写确认都不证明运行EC镜像逐字节等于包内样本；不是运行固件全镜像读取。

## 下一动作及留存

原包可用与V35样本身份已经确定，不再以缺包或版本差异单独阻断。仍缺[原生模式/Fan/OEM准确恢复合同](2026-10-25-remaining-native-recovery-contract.md)：完整隐藏写集合、保存/生效关系、STSM逆入口、CMEN/FNQS原配置恢复保证。相同样本不产生新的逆操作事实，不重试未知写入、1060或失败80对照，不重复已过CO/灯光测试。

证据根`C:/Users/Administrator/AppData/Local/Temp/XisuraV35UserConfirmed-20261025`保留验证脚本、哈希链、原始INI、OS inventory及配置审阅。初始INI观察副本与原始字节SHA/长度相同，确认系本轮生成的冗余副本后仅删除该副本。D:用户文件、旧解码归档、旧冻结与原有清理拒绝记录均不动。没有产品源码修改、构建、候选启动、性能控制命令、刷写、安装或发布。
