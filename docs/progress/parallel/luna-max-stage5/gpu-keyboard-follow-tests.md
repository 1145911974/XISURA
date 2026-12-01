现有 `Mode_fast_path_preserves_each_followed_page_and_explicit_preset` 检查单页 GPU 跟随、Office/2 和仅两条命令；单独的 preset-store 测试检查 Office GPU slot 3。
缺口是模式切换时按各模式 GPU slot 选键与只发 GPU 请求尚未合并验证。
补丁加一个 fake-pipe 行为测试，覆盖 Office/3、Gaming/1，并断言请求仅含 GPU；完整命令数排除 MUX 下发。
`GpuWorkspaceV2.FollowPreset.cs` 仅保存 `GpuFollowPreset` 并委托 `ControlPageId.Gpu`；该提案不实例化 WinUI 事件处理器。
未构建或运行测试；仅提交测试提案，不改源文件。
