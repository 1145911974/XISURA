# V35 恢复合同：CMEN影子状态与ALIB返回

阶段4/7；本轮补明确的源码/固件依据，未解除任何实写门。前一goal turn有PBO/PPT/MP1真实GUI/正常退出进展；本轮没有重复该验收，没有构建、测试、GUI、硬件探针或写入。

## 新增确定事实

1. 固定V35 SSD2的CMEN开启分支（642–650）把旧ITSM写入STSM，再设置ITSM=1、FNQS(1)。关闭分支（619–632）把STSM回放到ITSM并清CMEN，**没有恢复原STSM**。开→关并不是全部持久状态的准确逆操作。DSDT的F4=STSM，F0.bit7=CMEN；原STSM必须纳入恢复合同，不能只对比模式和CMEN。
2. 现有`OemCpuConfigurationSnapshot`已包含Itsm/Stsm；reader按F0/F6/F7/F8/E4/F4读取两次并比较，session也已保存该快照。没有新增字段缺陷，不重复补baseline。已知保存字节不等于三路活动限制；现有未提供准确逆操作，不能因字段齐全放开OEM。
3. DSDT COMM（5169–5177）在CMEN开启时重放MSPL、MFPT、CTCL；_Q81/_Q82（5534–5552）先FNQS再COMM。因此恢复即时数值而不还原保存/模式影子会改变后续电源事件行为；无需也不得为验证该事实执行睡眠/电源切换。
4. SSD1 ALIB/A032的05/07/13分支仅装载参数并发送4F/5F/60，没有复制旧值或明确返回；A018只写六参数并等完成。相邻selector30（2102–2111）则明确发送6B后读取A140/A141并返回8字节buffer。**有返回并不证明是SPL getter**；6B语义/单位/副作用尚未定位，禁止以查询名义尝试未知调用。
5. IT5570 A手册§7.23.3.5印刷499/PDF531：`I2EC is not enabled until its controlled register in the EC side register is written.` 未指出该寄存器即200D，更没有1060.bit7的定义或等待时间。本机历史200D=C3不能据此转成1060写成功证据；不重试映射写、不加猜测延时。手册是固定哈希第三方镜像，A/默认rev00，适用范围保持。

## 当前未获解决的事实

SPL仍缺4F/5F/60各自活动原值、单位与准确逆操作，以及F6保存字节、CMEN/ITSM/STSM的完整恢复顺序。Fan仍缺1060.bit7写80读0的物理/固件解释；实际模块outb值过滤已由旧单元排除，不再重查。AUTO真实原生模式切换仍依赖该恢复合同，不以只灯光/同模式绕过。

当前关键词只读进程/服务观察未发现同名第三方控制器，109服务仍Stopped/Disabled；名称筛选不能排除所有外部I/O源，也不能回溯首次1060失败时是否有争用。未停止或启动任何服务。

公开固定来源查询：RyzenAdj `5775fc3e`仍把Firerange的60列作slow-time（不是新getter）；其他ZenStates平台同号6B有多种写命令，不能跨平台移植。GitHub两成熟V35仓库最近30项issue未命中新增说明；通用web工具本轮isError，未冒充搜索成功。没有把负搜索写成协议不存在。

## 执行顺序与防重复

- PBO/PPT/MP1当前GUI与正常退出已闭合；不重复寄存器点、PM快照或构建。
- 下一仅沿**明确定位的新源码/固件入口**追踪ALIB30/MP1-6B的同平台语义，或厂商同EC修订1060的写后确认合同；本轮已核setter链、STSM开关、A手册和实际模块策略不再循环读取。没有新事实就保持门，不重复同样的无据写/采样。
- 保留完整70ID和阶段4；SPL/Fan/AUTO未验、SET04真实拖拽及用户总验收仍待。不安装、不发布、不清理此前被拒绝目录。

证据：`C:/Users/Administrator/AppData/Local/Temp/XisuraV35RecoveryContract-20261023/source-excerpts.json`含完整来源SHA和准确行；review-results、runtime-observation及index冻结范围。进度入口README旧下一已同步，避免再排PBO。
