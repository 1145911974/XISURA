# Luna Max 核对摘要

取证时间：2026-10-17T22:28:50+08:00。核对七页 70 项（主页9、CPU22、GPU9、风扇7、灯光6、自动化12、设置5）；稳定ID无重复。
EvidenceKind涉及项数：源码 28、模拟测试 30、真实IPC 13、实际窗口 19、接口读回 32、用户实物验收 15。
附件审计：69条，其中报告文档 27条；当前缺失直接附件 9条；哈希记录不符 0条。

## 冲突与缺件

- LIGHT-05：灯光页15:08旧“快捷菜单入口待”被主页19:28较晚实物记录覆盖；复用Logo关→开及读回，不重复测试，只剩最终安装版。
- LIGHT-06：旧“完全退出后灯光继续跟随”与当前规则冲突；旧结果失效。阶段4需验证完全退出停止全部跟随并恢复（含灯光）。
- 当前缺失直接附件：range-candidate-start.json、range-final-readback.json、range-final-verification.json、range-uia-performance.json、brightness-retest-restored.json、color-restored.json、cycle-failed-restored.json、gradient-restored.json、baseline-hashes。缺件没有重建或复制；其报告文档仍保留的部分按报告范围使用。

## 优先级最高的5个非重复动作

1. 主线先闭合阶段3恢复归属/中断接续、worker交接，再闭合阶段4停止和原值恢复；这是后续设备验收的共享前置。
2. CPU/GPU按ID只补当前UI、接口读回和恢复缺口；数值写入另需逐项授权、设备绑定及精确原值恢复，未知值不猜。
3. 风扇先完成CURRENT-TASK原生恢复重试，再核候选UI拒绝、归属清理及已有回转；不做负载、温噪轨迹或跑分。
4. 灯光只保留常亮/渐变；阶段4核完全退出停止跟随并恢复（含灯光），阶段5只补本行缺口。Logo、Win键、已验颜色入口复用原实物结果。
5. 自动化/设置待共享恢复闭合后核触发、停止、持久化和离线导出GUI；游戏/负载、MUX、显示器、睡眠/重启与最终安装均未在本任务执行。

## 输入变化与输出

结尾复核所有已登记输入SHA256一致。
输出目录：C:\Users\Administrator\Documents\ChatGPT\蛟龙\.worktrees\release108\docs\progress\parallel\luna-max
未编译、未运行测试、未启动候选或服务、未调用硬件工具、未发IPC、未改参数/灯效、未操作托盘或退出主线程序。

