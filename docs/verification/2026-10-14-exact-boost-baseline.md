# Windows Boost 基准：源码验证

用户批准：手动“均衡”恢复首次保存的本机设置。未写实机参数、启动应用/服务、安装或发布；全部测试为内存设备和 C 盘临时配置。

- 可选 `CpuBoostPolicy(AcMode,DcMode)` 保留原布尔接口。索引 0–6；两个索引均为必填，0 不因默认值序列化而省略。原始值缺失/矛盾不生成基准 Set。
- 预设中策略与布尔显示、Set 意图必须一致；Metadata 不变成额外硬件字段。其他编辑保留策略，修改开关清除不一致策略；兼容旧编辑器缺失策略字段。
- 复用 `RestoreCapturedBoostModesAsync`、现有 Windows 快照与回滚。精确请求检查两个索引；开关关闭要求 AC/DC 均为 0，不能将部分关闭误判完全关闭。
- 同一个 Boost 所有权字段保持精确 AC/DC 细节；原布尔手动撤销/官方意图恢复仍可用。重复相同策略不写电源配置；缺失读回在原生模式写入前拒绝。
- 实时参数编辑保持原布尔路径，仅预设编辑/保存当前快照保留策略，避免切换 Windows 计划时夹带旧计划的模式。

## 验证

- 首次客户端 2 项、硬件 2 项均失败；实现后通过。
- 服务模拟补全旧单命令处理、修正测试起始状态后，精确策略 2 项通过。
- 部分关闭用例先失败（DC 仍为 4 却 Confirmed）；修复后通过。
- 最终：客户端 4、硬件 3、服务 3，共 10 项通过。包括 4/1、0/4、2/2、0/0；关闭双范围、错误索引不确认、重复请求零写入、失败回滚原值、缺失/非法/冲突输入、旧接口、PBO/均衡共享基准回归。
- 过滤方法名：`Balanced_boost_baseline_restores_exact_modes_without_boolean_coercion`、`Exact_boost_policy_survives_other_edits_and_clears_for_a_changed_switch`、`All_balanced_slots_display_the_same_device_values_without_write_intents`、`Balanced_restores_verified_pbo_from_baseline_without_adding_smu_limits`；`Exact_boost_policy_applies_and_rolls_back_failed_readback_without_oem_access`、`Invalid_or_conflicting_boost_policy_is_rejected_before_power_reads_and_boolean_api_still_works`、`Windows_only_capture_needs_no_smu_and_oem_capture_still_requires_a_baseline`；`Exact_boost_preset_restores_indices_skips_repeated_requests_and_keeps_boolean_undo`、`Exact_boost_requires_both_readbacks_and_never_confirms_equal_booleans_with_wrong_indices`、`Boolean_boost_off_disables_both_scopes_and_does_not_confirm_a_partial_disable`。
- 测试命令均设置 C 盘 TEMP/TMP、`-p:UseSharedCompilation=false`，未连接实际 IPC。无实机效果或性能改善结论。
- 服务/客户端 Release 均成功，分别 0 警告/0 错误；三个测试项目 Debug、服务/客户端 Release 已 `dotnet clean`，`git diff --check` 通过。无新安装包。
- C 盘 `AppData/Local/Temp/JiaolongTests` 下 4 个本轮生成目录（`3c8b00f87ca246a9abac75752f3395c5`、`86620913dedf4787b1fa418254e7ba3b`、`d0c2ae43411340e6b84f0e8360523d77`、`f26c5d409d074c4094858b2791b997f8`）含 6 个模拟 JSON，共 15,247 字节。逐项检查后，仅逐文件删除仍被自动审批以 `blocked by policy` 拒绝；未绕过，文件留存。

后续：首次实机基准捕获/恢复仍需用户验收；审计自动服务预设适配器是否严格遵守 Keep，尤其旧 CO/PBO 读回草稿。未知 OEM/SMU/GPU 协议及完整实机验收缺口仍未关闭。

范围依据：[Microsoft Boost 枚举（0–6）](https://learn.microsoft.com/en-us/dotnet/api/microsoft.windows.eventtracing.power.processorperformanceboostmode)、[PERFBOOSTMODE](https://learn.microsoft.com/en-us/windows-hardware/customize/power-settings/options-for-perf-state-engine-perfboostmode)。未知 OEM/SMU/GPU 协议保持原门禁。
