# 可见候选启动检查（12:09）

用户指出近期构建未启动软件；补实际主页检查。结论：真实窗口已呈现，不能记为调节/恢复或本轮重连通过。

- 最新Debug前端1.0.110于12:03:42启动，PID27448/出生134366834216159164；第二次激活走单实例恢复窗口，未使用accept-page（该路径注入模拟页面/模式）。只读host28072重新构建0警告0错误，沿用原GPU journal，仅放行读/订阅，provider第二层封锁写入，不启用恢复/自动worker。
- UIA证实XISURA主窗口1589×991可见；通过仅窗口激活将候选前置，截图检查主页。没有修改显示拓扑/MUX、选择模式或点击参数。自适应及Turbo分支禁用；快捷项存在可聚焦但标注不可操作的按钮。读取身份/GPU传感器成功，CPU温度/风扇原生读回缺失，模式Evidence为ReadFailed，界面显示办公选中；不能把该选中项认定实机模式或同步正确。
- 当前shell未提升，host继承普通权限；权限是读回失败的待核对因素，尚未证明唯一根因。只读启动弹“操作未完成／当前为安全只读模式”，属原通用只读通知，不是上轮实例失效分支。仍需处理测试入口提示和未知模式展示，不能据此新增主页常驻诊断文字。
- 12:09核对候选及host已结束，退出原因未确认，未完成本轮同客户端重连。原PID27448已被jcodemunch-mcp复用，禁止按旧PID结束进程；必须核对路径/出生时间。未操作复用PID。
- host共673读请求，其中候选672，控制/会话写请求0；10原配置哈希不变，原实机GPU journal完整SHA256不变，无client-control-session.json；109服务Stopped/Disabled。无安装发布或硬件写入。

证据：C:\Users\Administrator\AppData\Local\Temp\XisuraVisibleReadOnly-20261017，含host-build.log、before.json、processes.json、host.ndjson、host-error.txt、live-state.json、visible-window.json、home-uia.json、home.png、final-boundaries.json。截图已实际查看；首张被Codex遮挡，现home.png为候选前置截图。保留这组现场证据供修复对照；未重试历史被拒清理。

后续：界面行为改动后增加实际可见候选检查；需要原生读回的验收使用已授权且权限足够的只读后台，普通权限空读不能充作通过。启动证明前期仅查官方文档/现有源码，尚未编辑实现；与跨服务恢复及总账继续。
