# V35 EDC 独立标量实施计划

继承已验TDC设计与用户自主推进授权。仅现有CPU-15，不新增功能、不提交或安装发布。root统一构建/GUI/硬件，Sol写独立测试并审来源。

来源：zenthusiast 42d3419…/raphael.h MP1 3D/mA，PM limit0xF4=slot61；CPUDoc 60eb3c9…明确540105 slot61/A。本轮单次fresh原始位型43200000=160A；整数mA恢复不能沿用CPUDoc整数A截断，也不能覆盖历史160001。桌面500A边界不沿用。

实现：540105 slot61复用整数mA/2ULP精度检查；仅V35/7745HX/fresh profile授权`edcCurrentMilliamps`，owner `performance.edcCurrentMilliamps`；从ResidualSmu拆出，写/回滚/退出同MP1 3D、无fallback。沿用既有软件1000..200000mA/step1，非硬件安全评级；提高需实温<80°C、批前序目标计入。UI独立开放EDC，其他SMU/OEM不开放；旧aggregate形状不符保留Conflict、不迁移。

- [x] 固定来源与fresh原始读取，无setter，17文件保持。
- [x] 冻结当前源码/测试旧字节、映射；所有已验TDC产物保持。
- [x] RED≤10关键方法：精度/3D无fallback/异常回滚，独立权限/热/批次，编译/首基线/退出/重启外变/恢复失败，UI只发EDC。
- [x] 最小生产实现，命名build mutex下受影响GREEN、输入SHA保持；旧失败及程序集冻结。
- [x] 重建受影响host/GUI，实际只读EDC可编辑/VRM只读、正式退出/独立完整后验。
- [x] 数值点另经fresh准确原值/恢复准入，逐点立即恢复和独立确认；软件证据不冒充实写。
- [x] 更新CPU-15/70ID/四个当前位置/页面/证据及准确边界；SPL/Fan/AUTO/SET04/逐核等保留。

禁测、外部漂移不覆盖、原journal不回填及总验收门不变。旧被拒清理路径不重试。
