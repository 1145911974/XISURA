# 温控修复后最新候选只读集成

阶段4/7，完整目标active；本轮已构建、实际运行及正常退出，未验自动化实际切档／温控／EC效果，不安装发布。

## 候选与输入

- 当前Service包含Fan即时回滚修复与CPU前置拒绝NoMutation修复。重新构建只读host：exit0、792输入前后无差、11产物；Service SHA与上一单元已测冻结完全相同。
- GUI直接依赖Automation／Contracts／Diagnostics，不依赖Service。独立复核319个GUI及共享／根输入和8个GUI产物SHA均等旧构建，复用GUI。合并19产物，818项源码／产物／启动脚本执行清单逐项核对。
- 使用最新FanLiveAdmission边界的17个After；RestorationConfirmed=true、PointPassed=false。启动前再次检查原journal字段0／未决0／原生模式归属空；原client session仍Completed。不复用旧PPT边界或回填旧journal。

## 实际窗口与退出

- 正常Windows RunAs启动管理员只读host PID30420；候选GUI PID35900。只读wrapper禁止控制／恢复，dispatcher仅允许读取；未使用pending模拟、Begin／End或实际调度worker。
- CPU页实际观察CO −50、AC频率4.7GHz、温限99°C；SPL与OEM短时功耗显示未知且禁用。自动化页明确只读／未运行，当前模式显示`--`，候选未运行；不把这解释为已运行自动调度。
- 已用UIA导航并查看两张本程序窗口截图；没有点击数值、保存、启用、预设或模式按钮。
- 正式托盘退出记录绑定PID／出生时间。随后按身份停止同一个只读host；候选0、IPC0，17原件SHA保持。429请求全部为getDeviceState，控制请求0；没有新增测试方法、游戏／跑分／性能轨迹／显示切换／睡眠／驱动安装。
- fresh Win32_BIOS读回MRID6_23_P_V35；未改BIOS。

## 接续

自动化真实切档可能影响OEM保存配置及活动限制；SPL三路准确恢复仍未闭合，本轮不执行该写入。已有GPU／灯光用户验收及Fan分阶段lease软件合同继续继承，不能因本次未写这些页而撤销旧证据，也不能将它们扩大为全部自动化通过。

下一先核模式变更的Windows副作用是否已由现有session／退出路径准确覆盖，必要时仅修明确缺口；然后按70ID未验入口继续推进。SPL和Fan实机待验保持，不重复已有静态研究、温控10方法或只读页面导航。新实机单元须沿用本轮最新产物／输入及最新准确边界；有任何输入变化先更新清单。

缓存：`C:/Users/Administrator/AppData/Local/Temp/XisuraAutoThermalIntegration-20261023`。保留19份当前及11份旧host产物用于本轮验收追溯／回退，两张本程序截图、失败恢复依据与正式退出记录属于必要证据；未生成发布包，不重试此前拒绝的目录清理。
