# GPU V/F 单节点、恢复默认及正式退出

阶段4两个独立测点通过；无新构建或产品/服务改动。沿用CPU修复后8产物、同原20261016-memory-roundtrip恢复权威。源未变的核心/显存点不重跑。

最终目录 `C:/Users/Administrator/AppData/Local/Temp/XisuraGpuVfUiExit-20261020/confirmation-final/`；GUI27428，会话 `c96071d3-ceca-416d-992e-cdfd1c1c853c`。

1. 新鲜独立NVAPI确认核心/显存0、127点全零，唯一950mV节点为index80。实际手动曲线草稿仅将该点设−1MHz，独立确认草稿未写硬件；点击当前电脑“应用调整”，实际表仅index80为−1000kHz。03:42:18.678观察目标，立即点击“恢复默认”，03:42:21.090确认核心/显存0、127点全零。
2. 第一测点已恢复，另作新鲜原值读取；再次仅将950mV节点设−1MHz并实际应用。03:42:25.497确认单节点目标，立即正常托盘退出，03:42:27.969确认全表/核心/显存恢复0。

每点原厂签名DLL交叉核对核心/显存0，直接NVAPI独立进程核对整张127点表；直接NVAPI使用当前产品解析实现，不称独立协议实现。Pstate电压delta试前/默认后/退出后均0。只证明驱动设定值，不证明负载频率、画面或稳定性。

原会话Completed、5步Verified、未决0/字段0；host正常停止exit0。最终完整独立前后验零差异、十配置原哈希一致，CO8核−50、模式/Windows/灯光保持；FanEC未知保留。所有候选/控制器结束。

## 保留的观察器失败

- 根目录：等待菜单前即查“应用调整”未找到，尚未发数值命令；finally正常退出、独立全零及完整后验无变化。修等待异步菜单/仅同PID窗口查找。
- `confirmation/`：单节点及恢复默认已执行，但归零后生产已撤销字段归属，观察器却等待不存在的`LastWritten=0`而超时。finally正常退出并独立确认全零、完整后验无变化；缺目标落盘证据，不把该轮计通过。
- 最终观察器在归属已撤销时要求新鲜独立全表读数匹配零，未把“没有字段”当零；异常先恢复，随后留存已读目标。原失败/日志/回退资料不改写。均非产品源码修复。

## 附件

`factory-result.json`、`factory-independent-{target,restored}.json`、`factory-oem-restored.json`：测点1。`vf-exit-result.json`、`vf-exit-independent-{before,target,restored}.json`、`vf-exit-oem-restored.json`、`vf-exit-client-session-recovery.json`：测点2。`vf-voltage-nodes.json`、`build.json`、`before.json`、`host-exit.json`、`stages-result.json`、`baseline-before.json`、`baseline-after-1.json`、`after-result-1.json`：身份、可复用产物及完整前后验。

GPU-05/06增加实际UI单节点/手动默认/非零正式退出证据；不据此称GPU跟随、任意电压、MUX或安装版跨重启通过。下一灯光亮度退出恢复，已过GPU点不重跑。
