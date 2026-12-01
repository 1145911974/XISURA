# SET-04：快捷菜单保存失败反馈

已修复并实际离线开窗验证；没有硬件后台或参数命令。仅改HomeSidebar/QuickMenuEditor两处UI源码：IO、拒绝访问、JSON异常显示保存失败并记日志；错误保存在编辑器实例中，ApplyLayout重开仍显示，后续成功保存清除。沿用现有SemaphoreSlim串行写入，无新存储框架。

证据目录：`C:/Users/Administrator/AppData/Local/Temp/XisuraSet04-20261020/`。

| 附件 | 验证范围 |
|---|---|
| red-process.json、red-result.json | 修前正式候选真实UI：锁偏好文件、编辑CapsLock菜单成员两次还原，两个写入失败；重开无错误反馈，复现原缺陷，文件哈希未变 |
| processes.json、green-result.json | 修后同路径新候选：相同故障，提示“快捷菜单未保存；重启后将恢复上次保存的布局”跨重开保持，文件未变 |
| success-result.json | 解锁后成功保存清除旧错；再次变更恢复试前菜单布局，重开保持无错误；准确原始文件字节已恢复并核验SHA256 |
| build-tests.log、layout-tests.log | 必要重建客户端/Tests；UserPreferencesStore原存储方法1＋菜单唯一性/往返/隐藏项位置3，共4方法通过。首次filter包含不存在的QuickMenuLayoutTests，实际只跑1项，不记成额外覆盖；补跑3项用现有输出，无重建 |
| exit-27016.json、exit-12980.json | 两候选均通过自有PID对应正式托盘“退出”路径结束；没有反射/强杀 |
| before.json、after.json、preferences.before.json | 十配置与原恢复日志最终哈希不变、偏好文件原样恢复、无候选/host遗留、109仍Stopped/Disabled；backup为本点准确回退证据保留 |
| build.json、sources-after.csv、preflight.json/log | 当前8产物和源码后采集快照；实际只读预检通过。源码快照在验证后，不冒称前后指纹；Service复用上一7方法有效产物 |
| Test-EditorFailure.ps1、Test-EditorSuccess.ps1、Exit-Candidate.ps1 | 可复核的UIA故障/成功及正常退出操作；限定exe/PID/出生时间、只编辑菜单成员，不切实际CapsLock按键状态 |

故障注入仅持有偏好文件读锁约1秒，两个菜单变更都在释放锁前恢复；成功验证期间只改变菜单成员，检测后立即恢复布局。序列化导致文件字节变化时，在核对本轮已保存文件哈希未发生并发变化后原子替换准确备份，再独立核对。不是用默认布局覆盖用户布局。

首次辅助脚本用ControlView祖先找行，因WinUI扁平化/不可见项定位失败；改为OptionsScrollViewer滚动及同容器CapsLock前序toggle后，得到有效红跑。错误脚本尝试未改变偏好；修前/修后都核验哈希。脚本问题不当成产品新缺陷。

仅实际复现IO失败路径；UnauthorizedAccess/JSON catch经源码复核，未破坏真实偏好JSON或修改ACL制造故障，不扩称所有异常已实窗通过。本项不证明设备快捷开关效果、实机退出恢复或全软件完成。下一步CPU剩余范围差异定案，复用有效证据，之后集中生命周期。
