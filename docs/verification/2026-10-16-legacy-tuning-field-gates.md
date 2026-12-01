# 旧调节命令的字段级门禁

## 问题与修复

- 旧 CPU/GPU 命令只经过整类能力检查；整类可用不代表其中功耗、温限、SMU 或绝对频率字段可写。
- 模拟复现：只读字段、缺少可信字段证据、OEM 模式/供电/范围未满足时，旧入口仍会到达假硬件提供者。修复前 4 个新测试中 3 个失败。
- `HomeServiceRuntime.Control.cs` 在读取调节基线和建立所有权之前检查每个字段；批次检查每一步，不能以最后一步的合法值覆盖前一步的越界值。
- 复用 `PresetValidation.IsVerifiedWritable`，要求可用、可写、非 UI 建议、已验证且硬件代次一致。数值满足字段范围；OEM 温限/SPL/SPPT 另需接电、已知范围和保持当前模式的证据。
- `HomeServiceRuntime.cs` 在实际提交及重试前复查，覆盖编译后的内部命令路径。
- PBO/CO 与其他 SMU 参数独立映射；禁止未知 SMU 字段不会连带禁止已验证的 CO/PBO。失败返回 `CapabilityUnavailable`、`NoMutation`。

## 验证

`dotnet test tests/Jiaolong.Service.Tests/Jiaolong.Service.Tests.csproj --no-restore --filter '<下列 10 个方法的 FullyQualifiedName OR 条件>' --logger 'console;verbosity=normal' --verbosity quiet`

全部通过，最终运行 10/10、0 跳过：

1. `Legacy_tuning_rejects_readonly_fields_before_capture_or_dispatch`
2. `Legacy_tuning_requires_verified_field_metadata`
3. `Legacy_oem_tuning_requires_ac_preserved_mode_and_verified_bounds`
4. `Legacy_verified_fields_remain_usable_with_readonly_advanced_limits`
5. `No_mutation_rejection_preserves_state_and_unknown_write_keeps_readback`
6. `Parking_restored_to_confirmed_baseline_retires_manual_ownership`
7. `Frequency_restored_to_confirmed_baseline_retires_manual_ownership`
8. `Boost_ownership_retires_only_after_exact_ac_dc_modes_return`
9. `Preset_restores_per_core_co_and_pbo_without_smu_capability`
10. `Gpu_preset_restores_core_memory_and_curve_after_the_core_shifts_the_table`

前四项新增；其余检查已有恢复逻辑。均使用假硬件，不证明本机物理效果。本轮未启动已安装客户端/服务，未写性能参数、安装或发布，未进行游戏、跑分、轨迹、显示器切换或睡眠测试。

服务端 Release Candidate 构建通过：`dotnet build src/Jiaolong.Service/Jiaolong.Service.csproj --no-restore -c Release -p:XisuraBuildChannel=Candidate --verbosity quiet`，0 警告、0 错误；`git diff --check` 通过。未生成新安装包。

验证后已分别 `dotnet clean` 测试 Debug 与服务端 Release，均退出 0；核对两份目标程序集均已清除。本轮文件均位于 C:，保留原有候选安装包，不新增交付包。

## 尚未达标

OEM 功耗/温限的独立效果及保持模式的精确恢复、未知 SMU 参数、GPU 绝对频率/功率上限仍缺所需本机证据；不能据此解除只读状态或宣称全功能完成。用户操作硬件验收的约束继续有效。
