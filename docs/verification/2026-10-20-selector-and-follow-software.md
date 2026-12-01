# CPU选择器与跟随测试收尾

CPU选择器实际离线红绿通过；AUTO/GPU新增隔离测试通过。没有改变实机参数，也不代替真实模式/自动化触发验收。

- `PerformanceWorkspaceV2.SetFrequencyModeAsync`不再跨180ms动画持有工作区全局`synchronizing`。行控件的SetValue/动画帧已在自身同步域内抑制事件，故只删除两处赋值，不新增旁路flag；真实用户输入继续写入对应AC/DC缓存，其他硬件同步守卫保留。
- `C:/Users/Administrator/AppData/Local/Temp/XisuraCpuSelectorAnimation-20261020/`：旧GUI实际离线代表值AC4.2/DC3.6，切DC后30.1ms输入3.5，回切丢为3.6，真实红例。新GUI20312初绿观察跨过250ms断线提交恢复，返回原代表值，失败保留；另一次helper字面替换未命中也保留。最终GUI20208在36.8ms输入，60.4ms完成AC/DC往返，AC4.2/DC3.5均保持，`green-result.json`通过。代表预览恢复DC3.6后正常退出，十配置及原日志哈希不变、全程无控制pipe。首次页面名大小写观察失败也保留。
- GUI绿测限定为250ms断线防抖提交前的编辑缓存；断线提交恢复原读值是另一条既有行为，不伪称联网实机编辑或新增数值效果验收。原实际AC/DC数值往返证据沿用，不重复。
- `client-follow-selector-final.trx` 3/3：行事件原契约、AC/DC命令分离、GPU键盘模式跟随请求Office槽3/Gaming槽1且只含GPU页、不含MUX或整机模式命令。fake peer明确Rejected，不证明实机GPU应用。
- Luna新增`AdaptiveForegroundExitGraceTests`两方法；`XisuraAutoForegroundExit-20261020/auto-foreground-exit-compiled-final.trx` 3/3（前台消失grace/单次回退、重现取消/重新完整grace、退出freeze后不探测硬件）。先前no-build只选中原freeze一方法，单独保留，不计新增两方法通过。
- 当前GUI DLL SHA256 `FC835054EF555EE6C702CC3DEA10B570C8A7A878BE1C14D8F89D8C6E8AD12983`。后端渐变10方法/实际退出仍适用；本轮只改CPU选择器两行及测试，没有改硬件实现。候选仍待其余跟随、自动化实际条件、未知协议与总验收；无安装发布。

复用入口：原LunaCPU提案未应用（实际采用更小变更），GPU/AUTO测试源码已集成并由root运行；见对应局部交付说明。生成物仅保留候选、红绿及回退证据用于后续验收。
