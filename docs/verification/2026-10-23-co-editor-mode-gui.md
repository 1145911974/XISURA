# CO 编辑方式选择：实际窗口与无数值写入

阶段4/7。CPU-08补齐“全核统一／沿用BIOS／逐核设置”的实际选择与恢复切片；不是逐核数值编辑，也不是恢复BIOS原值。

## 实际结果

复用当前PBO GUI与SMU互斥Service，无生产修改、重建或新增测试方法。正常Windows RunAs；972依赖文件及本轮857执行输入前后SHA保持。fresh八核CO均−50，其他控制、OEM及现存Windows方案已先捕获；自动化／全部跟随关闭、退出defaults=null、GPU127点零偏移、旧会话Completed且无归属未决才启动。

| 当前电脑编辑方式 | 检查 | 立即恢复 |
|---|---|---|
| 全核统一→沿用 BIOS | 选中项、可见界面截图；独立逐核CO仍八核−50；journal无字段／batch／owner／pending | 全核统一；独立八核−50、无归属未决 |
| 全核统一→逐核设置 | 同上；高级区域自动展开 | 全核统一；独立八核−50、无归属未决 |

root已查看两张截图。最后正式TrayExit，同session Completed；独立CO及完整controls、Windows六索引、OEM配置与fresh试前相等（仅排除GPU观测时间与modeEvidence时间）。14配置字节保持，3恢复journal按真实会话前进、不回填旧字节。全部候选及IPC0，109旧服务Stopped/Disabled。最新17文件边界：`XisuraCoModeGui-20261023/retry4/final-boundary.json`。

源码合同：SelectCurveMode清理数值编辑标记，只变编辑方式；live draft仅显式编辑数值才含CO请求。Factory的BIOS分支不生成CO写入。界面帮助已明确“沿用BIOS不写入，也不撤销偏移”；本轮观察相符，不把标签当成BIOS数值读回。未验证逐核数值修改／独立恢复，也未断言全部UI草稿字段不变；这些范围不冒充通过。

## 观察脚本失败与修正

父轮在读取选中项时用了不存在的SelectionPattern.GetCurrentSelection，改为Current.GetSelection。retry在弹出动画尚未稳定时查不到项；retry2/3则观察到重复投影。失败都在选择前或选择被拒前，未改数值，正常退出且各有完整前后独立核对、14配置保持；原始result保留，不报通过。

retry4按所属进程／主窗口、精确ListItem名称、可见状态筛选，并仅对**相同RuntimeId**的两份UIA投影去重；不同身份仍拒绝。原始selection-identities已保存相同身份，保留唯一实际元素校验，未增加坐标点击或任取首项。该轮两点成功；此前失败不归为生产缺陷。

## 恢复协议窄审与剩余

Sol复核固定ZenStates-Core 2a57e9242dd32d7b2a06962d62c89a896882d23a的Zen4Settings：Raphael **RSMU** 03B10524/03B10570/03B10A40的GetDramBase=04。固定zenthusiast 42d3419dfa645db27e3136e288fabc5e71269235/chips/raphael.h核对MP1 03B10530/03B1057C/03B109C4；不能据此给V35 ALIB30/**MP1**6B命名。root核本地原行及SHA；没有找到6B可靠含义，不调用未知命令、不重复该查询方向。

CPU-01是基本OEM温度墙，CPU-16是Advanced.Mp1TemperatureC；MP1通过不覆盖基本入口。CPU-12旧“本轮只读”描述限定回历史轮次，避免盖过后续PPT真实GUI／退出结果。

TDC/EDC窄审新增：固定raphael.h明确MP1 3C/3D及mA单位；现有TDC写映射却是RSMU57，EDC是MP1 3D可回退RSMU58。PM540105电流解码先舍入0.001A再转mA，没有PPT式精度检查。fresh TDC108000／EDC160001仅是当前解码读值；160A本身可用float精确表示，不能将+1mA笼统归于该数的存储误差，也不能反证其必为异常。尚缺原始slot61与整数setter值一致性。残余SMU仍只读，独立owner／退出恢复未接入，未实写。

下一先做TDC离线合同：同平台已知MP1 3C／mA、独立字段和精度验证／准确逆值／所有权及退出恢复；准备关键测试后最小实现，不能先放开控件。EDC待原始值一致性依据。SPL保存字节／CMEN完整逆操作、Fan1060写80读0、相关AUTO真实触发仍待；AUTO保持关闭。SET04用户实拖、逐核数值项及最终候选／用户总验收保留，全部70ID不缩减。不安装发布，不做任何禁测。

附件缓存：`C:/Users/Administrator/AppData/Local/Temp/XisuraCoModeGui-20261023`。保留五轮原始结果、完整恢复后验及两张成功截图，用于审计失败与连续journal；无新增编译产物，旧被拒清理目录不重试。Luna做只读状态／脚本边界复核，root执行硬件／GUI／独立确认；source-excerpts.json、各轮root-verification.json及index.csv记录范围与SHA。
