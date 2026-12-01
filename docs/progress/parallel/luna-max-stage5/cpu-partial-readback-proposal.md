# CPU 实时编辑：部分读回提案

- 证据：`PerformanceWorkspaceV2.xaml.cs:208-210,1094-1129` 实时编辑要求温度/SPL/SPPT、AC/DC频率、Boost与行值齐全；草稿缺值时还回填 `RecommendedValue`。SPL 未读回会挡住已知 STAPM/CO 编辑。
- 投影已有：`PerformanceDraft.SettingRequests` (`PerformanceViewModel.cs:16-17`) 配合 `PerformanceCommandFactory.ShouldSet` (`PerformanceCommandFactory.cs:18-19`) 已区分无映射=全 Set、显式 Keep=不投影；工厂按字段生成温度/SPL/SPPT、频率、SMU/CO步骤 (`PerformanceCommandFactory.cs:69-144,362-385`)。
- 当前断点：`PerformanceDraftValidator.Validate` 将 JsonIgnore 意图丢掉后调用完整 payload/range 校验 (`PerformanceDraftValidator.cs:12-28`)；`CreatePresetCommands` 的 OEM 主字段及别名一致性守卫也未按 Keep 跳过 (`PerformanceCommandFactory.cs:39-59`)。仅移除 UI 完整性门槛会把推荐回填值当 Set。
- 最小改法：只给实时编辑加临时 partial-draft builder，完整预设编辑/保存继续用旧完整路径。UI 未知值仍保持 null；临时草稿显式给未知字段 `Keep`、仅将用户修改且可安全提交的字段标 `Set`，不把推荐值写回 UI或保存为预设。
- 校验与派发：共享同一 intent 判定；`PerformanceDraftValidator` 对 Keep 字段从 payload/字段范围检查中省略，只校验 Set；工厂 OEM 与温度/SPPT别名一致性检查仅在相关字段都 Set 时执行，`HasPresetTargets` 至少要求一个 Set。保留 AC/DC频率、核心停泊等既有成对读回约束；未知配对仍 Keep/跳过。
- 入口1：`PerformanceWorkspaceV2ContractTests`（或抽出的纯 builder 单测）：SPL=null、STAPM读回73.8，改 CO/已知字段可建草稿；SPL请求为 Keep、行值仍 null。
- 入口2：`PerformanceViewModelTests`：部分草稿 Keep 的缺值不报范围错；Set 的越界仍拒绝；无请求映射的旧完整草稿维持原校验。
- 入口3：`AdvancedCpuContractTests`：STAPM/CO 单字段 Set 只生成目标 `Step`/readback plan，不出现 SPL 或其他 Keep 字段；缺失 AC/DC 配对读回仍不生成频率写。
- 入口4：`PerformancePresetStoreTests`：部分实时草稿不进入持久化；完整预设保存、恢复及字段意图保持现状。
- 提案阶段：未修改源码、未构建、未运行测试或调用硬件；需主线阶段5实现与验证后才能关闭阻断。
