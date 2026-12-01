# 阶段4：OEM启动原配置留档

已将成熟92读取器接入新客户端会话的启动原值捕获，并随原子`client-control-session.json`保存。不是逐操作WAL、有效限制getter、写入或退出恢复完成。

- `IHomeHardwareProvider`可选getter默认未知，Adaptive及ReadOnly包装均转发；Windows沿用既有受主板／读许可／生命周期保护的读取器。
- 新会话在整机baseline后捕获六个原始字节，前后检查取消、epoch／identity，持久化前再查boot／power。Preparing／Active重入提前返回，不重捕获或补写原值。
- 可选读取IO／权限失败保存null，不伪造零；取消继续传播，变化拒绝。非空快照须具备全部7字段，时间有效且不晚于session capture；原始字节不套有效限制范围。旧记录整个属性缺失／null仍兼容；SameCapture阻止替换原捕获。

验证：首次测试编译因目标类型new导致重载歧义失败，未称RED；修正后观察正确RED3/3（未调用getter／未保存属性）→GREEN3/3。独立复核发现JSON缺字节会补零，扩展同一方法后观察RED1/1，再加JsonRequired。最终只认`tests/final-required-capture`：10/10，713输入运行期间无差异；包括3新分组、5个原session关键方法、2个reader方法。两个早期不适当失败（只读包装导致入场拒绝／属性缺失NRE）留存但不当作行为RED。

独立复核最终无剩余可执行问题。ReadOnlyHost构建0警告0错误；最新诊断进程实际执行显式只读采集，原配置`0/0/0/0/1/0`、错误null；未新建真实客户端会话，也未重做已通过GUI。

边界：17原件与本轮试前哈希不变；CPU、模式、灯光和GPU控制偏移与前次只读采集一致，候选／host0。未写性能值、未安装或发布。禁止把保存配置0解释为有效限制0；OEM写guard仍关闭，93配置恢复未实现。

新增定向来源审查固定10个Git blob，位于缓存`research/verified-source-manifest.csv`：amkillam540105只有长度；monitor仅支持Zen2，UXTU只有setter及MP1 23查询，SMUDebug只有无标签原始浮点；TDPC／JiaolongControl未更新，不重复下载。仍不足以认证540105限制槽位，不扩大白名单。

证据缓存：`C:/Users/Administrator/AppData/Local/Temp/XisuraV35CpuTransaction-20261022`。旧E-2703..2713曾指向可变bin，重建前11个旧产物已逐哈希保存到`prior-products/`，映射`prior-products-preservation.csv`；原登记行保持不变，后续核验先按原路径、变化时依此映射核验原字节。新登记产物只用冻结副本。

下一：可靠有效限制getter→逐操作归属／WAL→FPPT／CTCL有效值与保存字节双层恢复→SPL附加状态→Fan映射lease。阶段4、完整70ID与用户总验收继续待完。
