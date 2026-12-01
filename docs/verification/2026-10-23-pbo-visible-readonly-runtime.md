# CPU-20：PBO可见行实际只读验证

当前相同候选/严格只读host已实际打开CPU页，展开并用UIA ScrollPattern滚动到底；PBO标签和数值框真正可见，截图已由root检查。新鲜独立PBO四次均1×、CO八核−50及AC/DC4700保持；没有性能值写入。19产物和822执行项核SHA后复用，没有构建或新增测试。

## 可见入口与脚本失败

首轮按Name查PBO“标签”得到两个元素而终止。诊断轮保留同失败结果并采截图/完整UIA：一个ControlType.Text LabelText和一个ControlType.Edit ValueBox使用相同Name“PBO Scalar（倍频放大）”；均Offscreen=false，输入值1。故不是产品重复行/不可见故障。由实际快照按精确Name+ControlType独立唯一绑定，派生验证文件visible-evidence-derived.json记录原快照SHA；不修改原runner VisiblePboBound=false或失败字段。

strict readonly wrapper按设计将字段Writable=false，因此Enabled=false；这里只证明可见/当前值及定位。当前可写GUI、PBO归属、小步立即恢复和非零正式退出恢复仍未证明；不把禁用态升级为可调节通过，不以UIA直接设值或旧传输1→2→1替代。

## 额外观察：PPT漂移未归属

首轮独立前值PPT120W，退出后65W；诊断轮前后均65W。不能声称全控制快照零差。两轮17/24共41请求全为getDeviceState，pendingSessionProbe=false；没有参数命令或Begin/End控制会话，17原配置/恢复原件哈希不变。除首轮PPT外，控制设定无差；GPU127节点offsetKhz全保持，51/47节点仅baseFrequencyMhz变化及观测时间戳变化，不将动态基础频率算偏移恢复差异。

两轮均正式TrayExit、正常stop marker停host，独立后验完成，候选/IPC0。没有将旧120W写回：未证明本轮拥有该变化，不能用历史基线覆盖实时65W。PBO入口只读结果可保留，PPT变化归属仍待；在本轮发现后停止数值写入准入。

root与独立审阅核正常host/capture→wrapper/runtime→Diagnose/ReadControlBaseline/Dispose。未找到可达PPT/模式setter或CPU自动恢复：wrapper写命令拒绝；capture只Diagnose/基线读；transport读取无WriteField调用；强冷恢复受原flag保护，当前无触碰归属。进一步核底层Pawn TryInitialize只开已签名嵌入模块/读codeName，PBO getter RSMU6D，PM导出走ioctl_update_pm_table；固定来源RyzenSMU.p DragonRange transfer_table_to_dram为RSMU03。源码路径未发现PPT setter，但没有运行底层调用追踪，不能证明固件无副作用或归因外部软件；不捏造原因，不用猜写验证。

下一：只读闭合PPT数据来源/时序及fresh准入，核实际getter/固件更新与可能外部管理者；资料/代码证据不足时保留未归属漂移，不反复启动同一观察轮或回写120。PBO实际可写验收待准确基线/恢复条件重新成立后进行。SET-04真实拖拽留用户；SPL/Fan/AUTO和最终总验收仍待。

阶段4/7、目标active；未安装发布。失败/截图/快照及冻结文件保留用于归因和复用，不清理必要证据。
