# 服务重启后的客户端写入隔离（11:42）

源码接入，未部署/实机恢复验收。

- HelloAck新增可选ServiceInstanceId，真实服务使用HomeServiceRuntime.SessionId，非Home host使用自身实例GUID；同一后台各管道相同。字段兼容旧只读客户端，不改变协议主次版本。
- 真实HomeControlSession启用实例绑定，主连接和CreatePeer快捷连接共享首个可信实例。请求写帧前在状态锁下同时捕获实际管道并核对实例，覆盖executeCommand及Begin/Configure/End；连接替换不能把已校验请求写到新后台。断开不重置原绑定。
- 同实例断线重连正常；实例改变或旧后台未提供标识时只读请求/订阅继续，旧控制请求不发帧、不重新Begin替换原会话，不自动重放旧值。未启用managed session的legacy测试/只读用法维持兼容；真实Prototype使用managed=true。实例GUID不替代服务已有kernel PID/SID/epoch校验。

验证：首次构建遇到未补齐的嵌套类型编译错误，补齐后新3管道测试通过；最终客户端9/9+服务1/1，共10方法，WinUI/Contracts/Service编译及diffcheck通过。覆盖托管客户端重启后继续读取且不发旧命令/替代Begin/End，同后台重连可写、新后台快捷peer被拒、缺标识仍可读、旧只读重连不重放、生命周期/配置拒绝及真实host跨两连接实例一致。使用本机临时命名管道和fake dispatcher/provider，无实机参数/设备控制。

证据C:\Users\Administrator\AppData\Local\Temp\CpuProtocolAudit\client-service-binding-{red,green,final}.log（red仅编译错误，非缺陷红测）、service-instance-handshake-final.log及client-service-binding-boundaries.json。11:42文件/进程核对10配置不变、候选/host0、109停禁用，旧GPU journal时间/fields/unresolved不变，无实机参数读写。测试GUID目录自行清理，空托管测试根已清；既有未知临时目录不删除。必要C:构建和日志保留供后续候选集成。

仍待：服务重启后旧epoch会话的恢复执行/新会话交接及UI禁写状态呈现；当前正确阻止跨实例写，不等于退出恢复已成功。模式参数副作用、复合预设/CPU未决、并发、完整候选正常/异常退出实机验收及全功能总账继续。不安装、不发布。
