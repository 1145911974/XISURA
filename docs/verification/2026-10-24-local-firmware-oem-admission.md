# 本地固件样本与OEM逆操作证据

阶段4/7。本单元只读文件、已有源码/响应和Windows固件驱动元数据；未运行更新包、写固件、访问EC或修改性能参数。

- 新来源补充此前有限Downloads/Desktop库存：Windows固件设备的oem159.inf指向 `C:/Windows/Firmware/MRID6_23_P_V33.Bin`，35586824字节，SHA256 `73338e1f05e836978ebb49cf75934d66b924775dd470d289e42672a72a84fde2`，Authenticode有效、签名者Microsoft Windows Hardware Compatibility Publisher。DriverStore对应副本SHA相同。INF DriverVer为10/11/2023,1.0.0.4；这是V33包来源，不是当前V35机器读出镜像。
- 容器 `$_IFLASH_BIOSIMG` 位于1965688，声明33554440/33554432字节，数据起点1965712。32MiB raw BIOS SHA256 `ba0c5e7b8456d25492f0fc4c2c09bfbca3b8caea1ccb6e19770d1f028fb71fad`。初次按文件绝对0x81000取得的全零段无效，保留原错误检查记录；实际样本按BIOS相对0x81000提取131073字节。
- 样本SHA256 `b437acc73efe4f0fd2e670fb93b3c71f7953fb5668654e23c8236350a9a5d1ee`，0x4E含UUITE-EC，末字节FF。与Kennedy声明的ec35哈希不同。root核提取边界及全部报告字节位置；仅90 81 50在0x4AF6/0x4B6B与文档指定位置吻合，另有0x4B01；90 10 60没有命中。短字节对应不是反汇编、版本身份或1060写后语义。V33差异本身不判全局阻断，欠缺的是样本身份与准确恢复合同。
- 公共搜索仅定位4PDA帖子1134（showtopic=1097570&st=1120）中的R7_MRID6_23_V35.exe/9.43MiB线索，直接访问403；无已取得原包或哈希，不把搜索摘录当二进制证明。官网产品下载页/下载中心各一次HTTP200，保留SSR与解析数据；所取范围没有V35链接，不扩大成全站不存在。TDPC及sakura固定tip未变，未重下旧源码。
- OEM逆操作复核：现有V35 AML明确ITSM=E4、STSM=F4，method8在生产已由用户验证可切模式；不是整条WMI路径未证。对历史STSM0/ITSM1存在条件序列：先native0，再CMEN复制ITSM0至STSM、设ITSM1。但它要求ECWR/供电阈值>200、CMEN0，伴随FNQS/模式/CMEN副作用；不能作为任意准确逆操作，也未实机尝试。AML中的通用ECWT辅助方法不能直接视为受支持的Windows调用接口。

证据根 `C:/Users/Administrator/AppData/Local/Temp/XisuraV35FreshAdmission-20261024`：保留131073字节样本、签名/INF/布局/HTTP/搜索来源；完整固件仍留Windows原位置，不额外复制。OEM分析见兄弟目录 `XisuraOemInverseAdmission-20261024/admission.md`；root复核见 `XisuraGpuTargetedGetter-20261024/offline-verification.json`。无新构建产物可清理；必要来源和失败记录保留供复核，Windows固件/DriverStore不清理。

不据此重试1060，不调用未知6B，AUTO保持关。活动SPL值/单位、F6保存态及CMEN/ITSM/STSM准确逆操作仍待，CPU/Fan/AUTO不新增实机通过。下一仅做有明确入口的新静态分析或其他页面的独立可执行事项，不重跑已通过项目。

并行限定审阅另见 `XisuraGpuTargetedGetter-20261024/backlog-software-next.md`：HOME02/03当前缺实际应用及恢复证据，未发现可直接修的软件缺陷。CPU07单字段链已由root补核selector→intent map→WindowsPlan仅GUID→NativeMode=null→SetScheme/PowerSetActiveScheme；前置会拒活动Turbo子档，开启自适应时会实际暂停，故无额外副作用仅限原先全关且无pending的干净会话。历史仅一个Balanced，未重采当前硬件；自然具备第二既存方案后才能条件化往返验收，不新建方案或同GUID空操作。此处仅新增静态范围，CPU07实机仍未验。
