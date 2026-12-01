# 阶段4候选启动预检工具

新增 tools/Test-XisuraLifecycleCandidate.ps1，参数为 -BuildManifest、-OriginalBoundary、可选 -OutputPath。所有提供的路径及清单内文件路径先经 Path.IsPathFullyQualified / GetFullPath / GetPathRoot 校验为 C:\，接受 C:/ 写法；仍拒绝 ADS 和每级目录 reparse point。脚本只读检查候选 Products[].Path/SHA256、原边界 Configs[].Path/SHA256，并按原边界记录的绝对 Journal 路径校验 JournalHash。缺字段、空数组、坏 JSON、坏哈希、路径不安全或源文件缺失会形成可读失败检查并以非零退出。

服务和进程只通过 Get-CimInstance 查询：要求 JiaolongControlService 为 Stopped / Disabled，并检查产品名、候选产物目录及命令行命中产品路径的候选进程；Xisura.ReadOnlyHost.exe 和 ManualHost.exe 即使位于产品目录外也会报告。-OutputPath 仅接受已有且安全的 C 盘父目录，使用 CreateNew，不会覆盖或创建目录；未提供时只向 stdout 输出 JSON。

JSON 将 ArtifactChecksPassed（候选产品和原配置哈希）、RecoveryAuthorityMatches（原 Journal 路径绑定及精确哈希）、HardwareWriteAuthorized: false 和逐项检查分别列出。预检不启动 host/client、不读取或创建 client session、不创建日志，不访问 GPU/风扇硬件，也不授权候选启动或任何硬件写入；脚本不验证实机生命周期。

验证仅做 PowerShell Parser 解析自检；未执行脚本、未构建、未查询服务/进程或硬件。主线程后续负责正常与篡改 fixture 检查。