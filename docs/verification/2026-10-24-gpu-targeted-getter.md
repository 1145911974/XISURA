# GPU目标域只读查询

阶段4/7；GPU-02/08仍待真实值语义、安全写入与精确恢复。本单元无产品修改或候选构建。

- 新独立来源：LenovoLegionToolkit-Team/NvAPIWrapper，固定提交 `0bc0ff2ef72dec39a8882c0d2b4259bc0c6448bc`，tree `6f5e8474d77df1afbffaa631c992b3a95683622f`。root独立核四份源码的tree/blob/大小/SHA及HTTP200，包括FunctionId。历史LLT产品依赖为浮动版本，未声称该提交就是其历史二进制依赖。
- getter预填count=1及目标domain；新增枚举Voltage=6。工厂六DWORD布局为：频率 `[domain0/1,0,2,0,kHz,0]`；P-state `[domain4/5,0,1,0,Pstate,0]`；电压 `[6,0,3,0,uV,0]`；复位 `[domain,0,0,0,0,0]`。第五DWORD的名称不能单独确定单位，值依赖域/锁模式；因此不能仅凭G-Helper除1000认定其单位错误。源码仍标PRIVATE/Pascal Only，不能据此认定Ada Laptop写入已验证。
- 只在C:临时复制既有只读helper，允许目标域0/6，未知域在任何native解析前拒绝；固定780字节V2/0x2030C。仅Initialize、EnumPhysicalGPUs、GetClockBoostLock、Unload四接口，无setter/reset解析。测试3组通过：精确请求/原包保留、失败清理、未知域零调用。RED保留；第一次GREEN的PowerShell fake out/ref枚举失败属于测试夹具，未调用native；更换C#夹具后GREEN通过。不是同一夹具源文件原封不动的RED/GREEN。
- 本机每域一次只读查询，domain6于2026-10-23T21:08Z、domain0于21:09Z。两次Initialize/Enumerate/Get/Unload均0，唯一RTX4070的PCI/UUID/PNP以及System32签名DLL/smi前后一致，正常卸载并释放。均返回count1；原包780字节恰与预填请求一致，除版本、count、请求域外全零。与旧空表请求返回count7不同，证明此次请求形状被接受；**请求原样返回仍不能证明驱动填充了真实锁状态，不能认定未锁定或可靠复位**。
- root离线再次核原请求/返回/Base64、四源码blob、两上游manifest、815执行输入与17配置/日志边界全部一致，未重跑查询。17边界仍引用Turbo retry1的真实后验；没有创建新会话或伪造硬件后验。候选/后台进程及IPC均0。

证据根 `C:/Users/Administrator/AppData/Local/Temp/XisuraGpuTargetedGetter-20261024`：原始两次result.json及完整请求/返回、3组GREEN、失败记录、815输入、Verify-Offline.py与offline-verification.json。源码响应见兄弟目录 `XisuraGpuLockNewSources-20261024`，新FunctionId补充纳入本轮索引。原计划先冻结plan-executed.md，再标注完成；产品811输入未变，复用既有候选，不新增构建/obj。

后续只在新增真实锁状态/未锁语义及完整原表恢复合同成立时开放写入；不重复既有偏移/VF点，不以返回零解锁控件。GPU跟随、风扇、AUTO及70ID完整验收仍保留；不安装发布。
