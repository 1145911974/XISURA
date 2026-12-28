using System.Buffers.Binary;
using System.IO.Pipes;
using System.Text.Json;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Errors;
using Jiaolong.Contracts.Models;
using Jiaolong.Contracts.Protocol;
using Jiaolong_ControlCenter.Services;

namespace Jiaolong.ControlCenter.Tests;

[TestClass]
public sealed class SessionSelfHealTests
{
    private static string ReadRepoSource(params string[] parts)
    {
        var dir = new DirectoryInfo(global::Jiaolong.ControlCenter.Tests.TestSourceRoot.Path);
        while (dir.Parent is not null && !File.Exists(Path.Combine(dir.FullName, "Jiaolong.ControlCenter.slnx")))
            dir = dir.Parent;
        return File.ReadAllText(Path.Combine([dir.FullName, .. parts]));
    }

    [TestMethod]
    public async Task Auto_self_heal_rebinds_after_service_restart_and_stays_connected()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        string name = "Xisura-selfheal-restart-" + Guid.NewGuid().ToString("N");
        await using var first = new SelfHealServer(name, CreateState(PerformanceMode.Turbo));
        using var paths = new TempPaths();
        await using var session = new HomeControlSession(
            new ControlCenterClient(name),
            new StubRadio(),
            new AppliedConfigurationRestore(paths),
            new DeviceSchedulingBaselineStore(paths),
            manageClientSession: true,
            autoSelfHeal: true);

        await session.StartAsync(deadline.Token);
        Assert.AreEqual(HomeSessionStatus.Connected, session.Status);

        var reconnected = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        session.StateChanged += state =>
        {
            if (session.Status == HomeSessionStatus.Connected && state.Controls.PerformanceMode == PerformanceMode.Quiet)
                reconnected.TrySetResult();
        };

        await first.DisposeAsync();
        await using var second = new SelfHealServer(name, CreateState(PerformanceMode.Quiet));
        await reconnected.Task.WaitAsync(deadline.Token);

        Assert.AreEqual(HomeSessionStatus.Connected, session.Status);
        CollectionAssert.Contains(second.SessionOperations, "resetClientSession");
        var cmdResult = await session.ExecuteAsync(new SetLidLogoCommand(Guid.NewGuid(), true), deadline.Token);
        Assert.AreEqual(CommandState.Applied, cmdResult.State);
        Assert.AreEqual(second.Handle.SessionId, second.Commands.Single().ClientSessionId);
    }

    [TestMethod]
    public async Task Auto_self_heal_calls_reset_when_begin_returns_recovery_required()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        string name = "Xisura-selfheal-begin-" + Guid.NewGuid().ToString("N");
        await using var server = new SelfHealServer(name, CreateState(PerformanceMode.Balanced)) { RefuseBegin = true };
        using var paths = new TempPaths();
        await using var session = new HomeControlSession(
            new ControlCenterClient(name),
            new StubRadio(),
            new AppliedConfigurationRestore(paths),
            new DeviceSchedulingBaselineStore(paths),
            manageClientSession: true,
            autoSelfHeal: true);

        await session.StartAsync(deadline.Token);
        Assert.AreEqual(HomeSessionStatus.Connected, session.Status);
        CollectionAssert.Contains(server.SessionOperations, "beginClientSession");
        CollectionAssert.Contains(server.SessionOperations, "resetClientSession");
        CollectionAssert.Contains(server.SessionOperations, "configureClientSession");
    }

    [TestMethod]
    public async Task Auto_self_heal_recovers_and_retries_once_on_persisted_recovery_required()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        string name = "Xisura-selfheal-retry-" + Guid.NewGuid().ToString("N");
        int calls = 0;
        await using var server = new SelfHealServer(name, CreateState(PerformanceMode.Balanced))
        {
            CommandResultFactory = cmd =>
            {
                if (++calls == 1)
                {
                    var err = ServiceError.Create(ErrorCode.RollbackFailed, cmd.OperationId, false);
                    err.Details["reason"] = "persistedRecoveryRequired";
                    return new(cmd.OperationId, CommandState.RecoveryRequired, null, RequiredUserAction.None, err, false)
                    { Mutation = HardwareMutation.NoMutation };
                }
                return new(cmd.OperationId, CommandState.Applied, null, RequiredUserAction.None, null, false)
                { Mutation = HardwareMutation.NoMutation };
            }
        };
        using var paths = new TempPaths();
        await using var session = new HomeControlSession(
            new ControlCenterClient(name),
            new StubRadio(),
            new AppliedConfigurationRestore(paths),
            new DeviceSchedulingBaselineStore(paths),
            manageClientSession: true,
            autoSelfHeal: true);

        await session.StartAsync(deadline.Token);
        var result = await session.ExecuteAsync(new SetLidLogoCommand(Guid.NewGuid(), true), deadline.Token);
        Assert.AreEqual(CommandState.Applied, result.State);
        Assert.AreEqual(2, calls);
        CollectionAssert.Contains(server.SessionOperations, "resetClientSession");
    }

    [TestMethod]
    public void Tray_service_app_log_and_window_shutdown_contracts_are_present()
    {
        var tray = ReadRepoSource("src", "Jiaolong.ControlCenter", "Services", "TrayIconService.cs");
        StringAssert.Contains(tray, "RegisterWindowMessage(\"TaskbarCreated\")");
        StringAssert.Contains(tray, "WsPopup");
        Assert.IsFalse(tray.Contains("new nint(HwndMessage)", StringComparison.Ordinal));
        StringAssert.Contains(tray, "ReAddTrayIcon()");

        var log = ReadRepoSource("src", "Jiaolong.ControlCenter", "Services", "AppRuntimeLog.cs");
        StringAssert.Contains(log, "MaxLogBytes = 2L * 1024 * 1024");
        StringAssert.Contains(log, "application.log.1");

        var shell = ReadRepoSource("src", "Jiaolong.ControlCenter", "Prototype", "PrototypeWindow.xaml.cs");
        StringAssert.Contains(shell, "autoSelfHeal: true");
        StringAssert.Contains(shell, "0x0011"); // WM_QUERYENDSESSION
        StringAssert.Contains(shell, "0x0016"); // WM_ENDSESSION
        StringAssert.Contains(shell, "homeSession.RequestImmediateRefresh()");
    }

    private static HomeStateSnapshot CreateState(PerformanceMode mode) => new(
        new CapabilitySnapshot([
            new CapabilityDescriptor("performanceMode", CapabilityState.Available, null),
            new CapabilityDescriptor("monitoring", CapabilityState.Available, null)
        ])
        {
            Identity = new HardwareIdentity("board", "bios", "cpu", "gpu"),
            SupportState = DeviceSupportState.Ready,
            Reason = null
        },
        null,
        new HomeControlState(mode, false, [
            new QuickSettingStatus(QuickSettingKind.Wifi, true, null),
            new QuickSettingStatus(QuickSettingKind.Bluetooth, false, null)
        ]));

    private sealed class TempPaths : IUserPreferencesPathProvider, IDisposable
    {
        private readonly string root = Path.Combine(Path.GetTempPath(), "xisura-selfheal-tests-" + Guid.NewGuid().ToString("N"));
        public TempPaths() => Directory.CreateDirectory(root);
        public string LocalAppDataRoot => root;
        public string ProgramDataRoot => root;
        public void RecordWrite(string path) { }
        public void Dispose()
        {
            try { if (Directory.Exists(root)) Directory.Delete(root, recursive: true); } catch { }
        }
    }

    private sealed class StubRadio : IInteractiveRadioController
    {
        public Task<HomeRadioSnapshot> ReadAsync(CancellationToken cancellationToken) =>
            Task.FromResult(new HomeRadioSnapshot(true, false, null));
        public Task<bool> SetAsync(QuickSettingKind setting, bool enabled, CancellationToken cancellationToken) =>
            Task.FromResult(true);
    }

    private sealed class SelfHealServer : IAsyncDisposable
    {
        private readonly NamedPipeServerStream pipe;
        private readonly CancellationTokenSource stopping = new();
        private readonly Task task;
        private int disposed;
        public ClientControlSessionHandle Handle { get; } = new(Guid.NewGuid(), 1, new string('A', 64), DateTimeOffset.UtcNow);
        public List<string> SessionOperations { get; } = [];
        public List<HardwareCommand> Commands { get; } = [];
        public bool RefuseBegin { get; set; }
        public Func<HardwareCommand, CommandResult>? CommandResultFactory { get; set; }
        public Guid ServiceInstanceId { get; } = Guid.NewGuid();

        public SelfHealServer(string name, HomeStateSnapshot state)
        {
            pipe = new(name, PipeDirection.InOut, 8, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
            task = ServeAsync(state);
        }

        private async Task ServeAsync(HomeStateSnapshot state)
        {
            try
            {
                await pipe.WaitForConnectionAsync(stopping.Token);
                var hello = (HelloEnvelope)await ReadAsync();
                await WriteAsync(new HelloAckEnvelope(new(1, 1), Guid.NewGuid(), DateTimeOffset.UtcNow, hello.MessageId, "test")
                    { ServiceInstanceId = ServiceInstanceId });
                while (!stopping.IsCancellationRequested)
                {
                    var request = (RequestEnvelope)await ReadAsync();
                    if (request.Operation == "subscribeTelemetry") continue;
                    var payload = request.Operation switch
                    {
                        "subscribeModeEvents" or "unsubscribeTelemetry" => JsonSerializer.SerializeToElement(true),
                        "getTelemetryHistory" => JsonSerializer.SerializeToElement(Array.Empty<HardwareSnapshot>(), ProtocolJsonContext.Default.HardwareSnapshotArray),
                        _ => JsonSerializer.SerializeToElement(state, ProtocolJsonContext.Default.HomeStateSnapshot)
                    };
                    if (request.Operation is "beginClientSession" or "resetClientSession" or "configureClientSession" or "endClientSession")
                    {
                        SessionOperations.Add(request.Operation);
                        bool refused = request.Operation == "beginClientSession" && RefuseBegin;
                        var outcome = new CommandResult(request.OperationId,
                            refused ? CommandState.RecoveryRequired : CommandState.Applied,
                            null, RequiredUserAction.None,
                            refused ? ServiceError.Create(ErrorCode.RollbackFailed, request.OperationId, false) : null, false)
                            {
                                ClientSession = request.Operation is "beginClientSession" or "resetClientSession" && !refused ? Handle : null,
                                Mutation = HardwareMutation.NoMutation
                            };
                        payload = JsonSerializer.SerializeToElement(outcome, ProtocolJsonContext.Default.CommandResult);
                    }
                    if (request.Operation == "executeCommand")
                    {
                        var cmd = request.Payload.Deserialize(ProtocolJsonContext.Default.HardwareCommand)!;
                        Commands.Add(cmd);
                        var res = CommandResultFactory?.Invoke(cmd) ??
                            new(cmd.OperationId, CommandState.Applied, null, RequiredUserAction.None, null, false)
                            { Mutation = HardwareMutation.NoMutation };
                        payload = JsonSerializer.SerializeToElement(res, ProtocolJsonContext.Default.CommandResult);
                    }
                    await WriteAsync(new ResponseEnvelope(new(1, 1), Guid.NewGuid(), DateTimeOffset.UtcNow,
                        request.MessageId, request.OperationId, ResponseStatus.Success, payload, null));
                }
            }
            catch (OperationCanceledException) when (stopping.IsCancellationRequested) { }
            catch (IOException) { }
            catch (ObjectDisposedException) when (stopping.IsCancellationRequested) { }
        }

        private async Task<MessageEnvelope> ReadAsync()
        {
            var prefix = new byte[4];
            await pipe.ReadExactlyAsync(prefix, stopping.Token);
            var bytes = new byte[BinaryPrimitives.ReadInt32LittleEndian(prefix)];
            await pipe.ReadExactlyAsync(bytes, stopping.Token);
            return JsonSerializer.Deserialize(bytes, ProtocolJsonContext.Default.MessageEnvelope)!;
        }

        private async Task WriteAsync(MessageEnvelope envelope)
        {
            var bytes = JsonSerializer.SerializeToUtf8Bytes(envelope, ProtocolJsonContext.Default.MessageEnvelope);
            var prefix = new byte[4];
            BinaryPrimitives.WriteInt32LittleEndian(prefix, bytes.Length);
            await pipe.WriteAsync(prefix, stopping.Token);
            await pipe.WriteAsync(bytes, stopping.Token);
        }

        public async ValueTask DisposeAsync()
        {
            if (Interlocked.Exchange(ref disposed, 1) != 0) return;
            stopping.Cancel();
            await pipe.DisposeAsync();
            await task;
            stopping.Dispose();
        }
    }
}
