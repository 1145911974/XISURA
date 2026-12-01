# DC频率单独实际UI调节

CPU-05/LIFE4-04本测点通过；验证Windows配置，不声称电池放电时实际运行频率或负载效果。无构建、安装、发布、电源插拔或模式切换。

- 当前8产物复用灯光确认轮；证据根目录 `C:/Users/Administrator/AppData/Local/Temp/XisuraCpuDcLive-20261020/`，最终确认 `confirmation-ready/`；恢复权威仍原20261016-memory-roundtrip目录。
- 实际GUI34184，会话938051a7-67dd-454e-aa04-9f1c977fbc3f。新鲜powercfg确认当前方案381b4222-f694-41f0-9685-ff5bb260df2e，AC/DC均4700MHz。
- 导航性能页→DC按钮，等待该选择器已有180ms过渡结束，再输入4.6GHz。04:28:51.298独立powercfg读AC4700/DC4600；立即同UI恢复4.7，04:28:53.304确认AC/DC4700。生产事务完成后正常退出，5步Verified、Completed、未决0/字段0；host exit0。
- 完整独立后验零差异、十配置原哈希一致；CO8核−50、GPU核心/显存0/VF127全零、灯光Fixed橙/亮度3、模式/其他Windows设置保持。FanEC仍未知。
- 保留三个失败观察轮：根目录及confirmation均因脚本漏导航，写入前找不到DC控件；confirmation-final在选择器动画期间过快提交，未观察到任何目标设置，数值仍4700/4700。全部正常退出、独立后验零差异，不计通过。最后仅修脚本导航和等待，无重建；不把过快输入场景记为已修产品行为。
- 补充排队：AC/DC选择器过渡时可编辑但synchronizing会忽略输入，自动化已观察到目标未提交；后续页面收尾核对普通交互是否应暂禁编辑或保留输入。独立Luna还确认常亮继承渐变非1速度可能误冲突，见parallel/static-lighting-speed-review.md；未实现，不因本点通过而关闭该项。

主要附件：最终目录`build.json`、`sources.csv`、`ui-dc-frequency-independent-{before,target,restored}.json`、`ui-dc-frequency-result.json`、`exit-result.json`、`host-exit.json`、`baseline-after-1.json`、`after-result-1.json`、`stages-result.json`。原失败与完整后验分别保留于前三轮目录。

下一项：Boost精确双侧索引往返；每点立即恢复。其余CPU、跟随停止、渐变退出和未知风扇仍待，阶段4整体未通过。
