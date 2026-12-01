# CPU 曲线优化范围复核

- UI：`src/Jiaolong.ControlCenter/Prototype/Controls/PerformanceWorkspaceV2.xaml:95`，输入为 -50..0 步、步长 1；帮助文案明确 -50 是软件边界，不是稳定范围。
- SMU 编码校验：`src/Jiaolong.Hardware.Mechrevo/Controls/RyzenSmuProtocol.cs:17-19,26-28`，全核与逐核均拒绝 `< -50` 或 `> 0`；与该 UI 范围一致。
- 限定：这只证明输入边界/编码校验一致，不证明设备可接受或长期稳定。`docs/progress/pages/02-cpu.md:88` 记载逐核值仅读取显示；实机曲线写入、恢复及长期稳定性仍待验。
- 另有范围边界待核对：`src/Jiaolong.Contracts/Models/PresetValidation.cs:159-163` 的高级预设校验允许 +30，宽于 UI/SMU 的 0 上限；本次未展开审计调用链。
- 当前约束下不安排硬件写入、负载/稳定性验证；不得把软件边界表述成实机稳定范围。
- 可达性：`PagePresetEnvelope.Payload` 是 `JsonElement`（`PresetModels.cs:47-52`）；该字段对应 `AdvancedCpuTuningPlan` 的 `int?`/逐核字典（`CommandTypes.cs:105-120`），不是另一个参数。`ControlPresetStore.SaveAsync` 校验原稿与补全稿后序列化入库（`ControlPresetStore.cs:66-92`）；`DefaultControlPresets.Complete` 保留已保存属性（`:127-132`），故 +1..+30 可进入存储。
- 派发：`PerformanceCommandFactory.cs:182-198` 对全核/逐核 >0 返回空步骤及错误，未下发设备；因此是“可保存、不可执行”的契约缺口，不是正值触达 SMU 后被拒，也非实机 bug。
- 判断：该通用数值契约本身没有设备范围标记；目前同一性能路径的 UI 与 SMU 都仅 -50..0，未见证据表明 +值属于另一个可达设备字段。按负向产品范围作为阶段5排队问题。
- 最小修正候选：若维持该产品范围，将 `PresetValidation.cs:159,163` 与 `PerformanceDraftValidator.cs:39` 上限统一为 0；保留 `PerformanceCommandFactory` 的拒发防线，不静默截断已保存目标。阶段4不执行该修正。
