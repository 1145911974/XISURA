# V35原包与精确EC样本

阶段4/7。新证据已解决“缺少原始EC0.35样本”，未解决准确逆操作或Fan1060写80读0；不据此开放硬件写入。无产品改动、构建、候选启动或硬件调用。

- 系统Downloads实际重定向到 `D:/下载`。只读发现 `R7_MRID6_23_V35.exe`，9890704字节，SHA256 `862dbe5186bbe049e63186992a68b1e6d1170673862b3d41bdcc9fcb1348cf1a`。此前只查C:下载目录的库存结论范围有限；原文件保留不动，全部输出C:。外层NotSigned；包内BIOS签名者mrid623Cert但链不受信任，不能称官方验证签名。
- 成熟静态解包依据：BIOSUtilities `f799425af93264b62a2f3c3cc5bbabf8a2226114` / tree `4fb5fb1afdffdb6a1fde1d2e2f344d6afb740f40`；root独立核7源码/许可blob与manifest。保留BSD-2-Clause-Patent文本。SFX配置Protect=yes，archive起227438，混淆magic `6ef4795f4e38`；源码193–199对整个archive逐字节ROR1。不是执行更新器。
- 最初直接替换magic未通过原头/next头CRC，两次断言失败无输出，保留static-inspection.json。按成熟算法后正常7z magic、两个CRC均通过；系统tar只提取BIOS.bin/platform.ini/H2OFFT.inf，exit0，无需安装7-Zip或密码。未运行任何SFX、刷写器、提取出的EXE/DLL/驱动。
- 内层BIOS.bin 35576936字节，SHA256 `82eb11b8db9745fefffed40d83a458641bef716b580e37ddc5053d1be05e24c1`，含 `MRID6_23_P_V35`。IFLASH marker1965688，raw起1965712，32MiB SHA256 `f075ae29233d53557821db5ae20def9ef33e041c8ff8e1476c1796268978afdc`。相对0x81000提取131073字节，EC SHA256 **`007756ae54e7f6a29aedec4447846d53759ed9f7c94be0b0964afc0f6bea8c70`**，与Kennedy固定ec35声明精确相同。这是实际V35包内样本，未声称是运行中EC全镜像读出。与V33候选相差19916字节，不能沿用V33全部代码偏移。
- 采用radare2 6.0.0便携包的rasm2，tag commit `a2bb4f058c410f9ef988f9ce13b37303b9d739e8`，发行ZIP SHA256 `35cca4e7225d8e69a1907e56243296286e0d46d37c4f0cb5331d4a95c058a968`；root核ZIP/checksum、实际rasm2与ZIP条目一致。8051源码/测试及LGPL许可保留；只作外部静态分析工具，未引入产品依赖。radare2/rabin2启动崩溃，rasm2可用；不再试失败入口。
- root发现 `-B -f -i` 读文件时exit0却仍从文件开头解码，仅改变PC标签，故第一次4AF6窗口作废保留。改为Python精确切片→hex argv→rasm2，逐条对照原始字节/地址；不把线性反汇编中的switch表或截断invalid当代码。root-static-verification.json记录7个精确函数边界窗口，另有6个初步窗口及候选窗口，后者只作定位原记录。
- 新静态入口：9E9调用7A4A，9ED表中80→A0C→889、81→A0F→892。889/892设状态1/2；8D5/8E7分别调用2B6B/2B70，后者经2800银行切换桩到B546/B54C；均调用B614，然后MOVX读/写。B614明确DPL=R7、DPH=84，给标准EC E4/F4/F6→XDATA84E4/84F4/84F6提供**待运行时验证的映射入口**。银行运行语义/host实际绑定未独立证明，不能据此写影子字节或宣称恢复可用。
- Fan额外1窗口DFC–ECC：109指令/208字节均匹配样本，1063/1064与200D有清零形态，入口可达性未证。5AEA/5BC2另有200D bit7/bit6置清指令；不证明host1060映射/可写或其硬件位语义。没有901060不能证明该路径不存在。仍不重试1060、不调用未知6B，AUTO关。

证据根 `C:/Users/Administrator/AppData/Local/Temp/XisuraV35PackageLocator-20261024`；工具来源见兄弟目录 `XisuraEcDisassemblyAdmission-20261024`。815执行输入/811生产输入与17配置/日志边界精确保持；没有新会话，真实边界仍Turbo retry1。首批静态窗口只解决入口定位，不把来源/反汇编当实机效果。

下一：先按该样本核标准EC与XDATA84xx的运行时只读交叉准入，以及保存字节/活动值相关的精确函数；确认字段/单位及准确逆操作后才进入最小写入验收。GPU锁频/跟随、OEM/Fan/AUTO、实体观察及最终70ID总验收继续保留。不安装发布。

清理：已检查decoded-sfx.7z与selected/BIOS.bin均为生成中间物，删除调用被自动审批以“blocked by policy”拒绝；记录cleanup-rejected.json并保留，不改通道重试。原D:包不动；精确EC样本、来源、日志与工具保留供后续核验。
