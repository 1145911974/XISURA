# V35 MP1温限准入（阶段4）

- PPT不扩大45–75W输入；1–250W仅捕获恢复软件范围，缺少250W安全依据。其余OEM／residual保持关闭。
- 仅本机已证MRID6-23／MRID6_23_P_V35／7745HX、PM540105整数MP1读回开放字段；原始SMU descriptor、Writable兼容及当前读取生命周期缺一不可。
- 写入前强制fresh PM并重核profile；旧cache、快暂停恢复、身份变化／getter失败／transport销毁不得保留授权。恢复仍走现有expected-live及首次baseline／WAL。
- 3项准入RED→最小实现→受影响恢复5＋原cap1＋hardware1，共10关键方法GREEN；后台／最新候选集成按当前证据复用。
- 本单元不调实机值。下一温限99→98→99须新鲜完整试前状态、独立PM及OEM／模式后验、finally立即恢复，之后才验正式退出。未知／偏离停止后续点。
- 本机其他BIOS／机型继续按原有兼容解析，其余功能不因温限未准入而整体拒绝。未物理验收不得宣称该项通过，不安装发布。
