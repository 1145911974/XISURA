# V35 PPT 独立准入与范围

目标：阶段4接通单PPT普通调节，沿用逐字段WAL／首基线／准确恢复，不扩aggregate或OEM权限。

- 范围：仅已验证MRID6-23／V35／7745HX／PM540105的PPT普通输入45–120W、整数mW。120是本机原生Turbo实测值（v35-mp1-admission报告），不是硬件最高或稳定保证；已捕获恢复值仍独立允许1–250W。
- 保留精确profile、1秒fresh、sensor access／生命周期、AC、风险确认、epoch与原父权限；单／批派发均重新读取。升功耗须温度低于80°C，批内对前一步目标比较，降功耗不增加温度门槛。
- 父摘要允许独立已验证PPT或MP1保留原Available，不升级原ReadOnly／Unavailable。legacy整组仍禁用。540108普通功耗域不扩大。
- 同步PPT草稿／预设／V2刻度与帮助；其余功耗项仍45–75W。SPL另有三路有效限制、OEM保存值及CMEN恢复合同，不混入此路径。
- 先扩既有测试RED，再最小生产修改GREEN。根持mutex构建；代理仅读审查。必要当前host与实窗只读集成，验证准确恢复边界与配置零变。硬件单点另须fresh准入，未执行不得称通过。

本单元恰10不同方法：V35Mp1AdmissionTests 4；V35DirectSmuTests 2；ScalarCpuUiTests前2；ClientSessionExitRecoveryTests.DirectSmu_compiled_preset_and_official_preserve_first_baseline_after_scheme_change及DirectSmu_pending_partial_restore_keeps_parent_and_retry_retains_first_baseline。RED／GREEN重复同方法不新增计数。无全套矩阵，不重复MP1实机。

恢复权威仍为XisuraV35Mp1Roundtrip-20261022-retry4-completion/boundary.json；本单元不改旧冻结附件／journal、不安装发布。完整阶段4、70ID和最终用户验收仍待。
