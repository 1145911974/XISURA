using System.Reflection;
using Jiaolong.Contracts.Commands;
using Jiaolong.Service.Home;
using Jiaolong.Service.Ipc;
using System.Text.Json;

namespace Jiaolong.Service.Tests;

public sealed partial class ClientSessionExitRecoveryTests
{
    [TestMethod]
    public async Task Copied_closing_fan_restart_retains_current_and_reopens_without_hardware_writes()
    {
        var requested = Environment.GetEnvironmentVariable("XISURA_FAN_RETIRE_COPY");
        if (string.IsNullOrWhiteSpace(requested)) Assert.Inconclusive("Set XISURA_FAN_RETIRE_COPY to a disposable D: copy.");
        string root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(requested!));
        string allowed = Path.TrimEndingDirectorySeparator(Path.GetFullPath(@"D:\Workspace\Temp"));
        if (!root.StartsWith(allowed + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) Assert.Fail("Invalid copy path.");
        for (var dir = new DirectoryInfo(root); dir is not null; dir = dir.Parent)
            if ((dir.Attributes & FileAttributes.ReparsePoint) != 0) Assert.Fail("Reparse point in copy path.");
        if (!File.Exists(Path.Combine(root, ".xisura-disposable-rehearsal"))) Assert.Fail("Disposable-copy marker is required.");
        var pendingDirectories = new Stack<string>();
        pendingDirectories.Push(root);
        while (pendingDirectories.TryPop(out var currentDirectory))
            foreach (var path in Directory.EnumerateFileSystemEntries(currentDirectory))
            {
                var attributes = File.GetAttributes(path);
                if ((attributes & FileAttributes.ReparsePoint) != 0) Assert.Fail("Reparse point in copied evidence.");
                if ((attributes & FileAttributes.Directory) != 0) pendingDirectories.Push(path);
            }
        var store = new ClientControlSessionStore(root);
        var session = (await store.ReadAsync(CancellationToken.None))!;
        var originalCapture = await File.ReadAllBytesAsync(Path.Combine(root, "client-control-session.json"));
        var originalJournal = await File.ReadAllBytesAsync(Path.Combine(root, "control-execution.json"));
        var owner = ClientIdentity.LocalAdministrator(session.OwnerSid, session.OwnerSessionId) with
        { ProcessId = session.ProcessId, ProcessCreationFileTimeUtc = session.ProcessCreationFileTimeUtc };
        var probe = new ProcessProbe(owner) { State = ClientProcessState.Exited };
        var provider = new Provider(OriginalCurve, session.Handle.DeviceKey)
        { Identity = session.Identity, BeforeWrite = _ => throw new AssertFailedException("No hardware writes allowed."),
            BeforeStopLightingDynamics = _ => throw new AssertFailedException("No lighting changes allowed.") };
        var boot = await new WindowsSystemBootProbe().ReadAsync(CancellationToken.None);
        Assert.IsNotNull(boot);
        Task<DateTimeOffset?> Boot(CancellationToken _) => Task.FromResult(boot);
        var runtime = new HomeServiceRuntime(provider, journal: new(root), requireClientSessions: true,
            readBootTime: Boot, readPowerContinuity: ReadRestartPower, clientProcessProbe: probe);
        var result = await runtime.AcknowledgeClosingFanRestartAsync(session.Handle.SessionId, CancellationToken.None, session.OwnerSid);
        Assert.AreEqual(CommandState.Applied, result.State, JsonSerializer.Serialize(result.Error));
        Assert.AreEqual(0, provider.WriteCount);
        using var plan = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(root, "client-session-recovery.json")));
        var evidence = plan.RootElement.GetProperty("closingFanRestart").GetProperty("evidence");
        CollectionAssert.AreEqual(originalCapture, evidence.GetProperty("captureBytes").GetBytesFromBase64());
        CollectionAssert.AreEqual(originalJournal, evidence.GetProperty("journalBytes").GetBytesFromBase64());
        Assert.AreEqual(ClientControlSessionPhase.Completed, (await store.ReadAsync(CancellationToken.None))!.Phase);
        var next = owner with { ProcessId = Environment.ProcessId, ProcessCreationFileTimeUtc = DateTimeOffset.UtcNow.ToFileTime(), ConnectionId = Guid.NewGuid() };
        runtime = new HomeServiceRuntime(provider, journal: new(root), requireClientSessions: true, readBootTime: Boot, readPowerContinuity: ReadRestartPower);
        result = await runtime.BeginClientControlSessionAsync(Guid.NewGuid(), next, CancellationToken.None);
        Assert.AreEqual(CommandState.Applied, result.State, JsonSerializer.Serialize(result.Error));
        Assert.AreEqual(0, provider.WriteCount);
    }

    [TestMethod]
    public async Task Copied_closing_fan_evidence_does_not_authorize_unproven_recovery()
    {
        var requested = Environment.GetEnvironmentVariable("XISURA_FAN_CLOSING_COPY");
        if (string.IsNullOrWhiteSpace(requested)) Assert.Inconclusive("Set XISURA_FAN_CLOSING_COPY to a verified disposable D: copy.");
        string root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(requested!));
        string allowed = Path.TrimEndingDirectorySeparator(Path.GetFullPath(@"D:\Workspace\Temp"));
        if (!root.StartsWith(allowed + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            Assert.Fail("Expected a disposable D:\\Workspace\\Temp subdirectory.");
        for (var dir = new DirectoryInfo(root); dir is not null; dir = dir.Parent)
            if ((dir.Attributes & FileAttributes.ReparsePoint) != 0) Assert.Fail("Reparse point in copy path.");
        var session = await new ClientControlSessionStore(root).ReadAsync(CancellationToken.None);
        Assert.IsNotNull(session);
        Assert.AreEqual(ClientControlSessionPhase.Closing, session.Phase);
        var saved = await new ControlExecutionJournal(root).ReadAsync(CancellationToken.None);
        Assert.HasCount(1, saved.Unresolved);
        Assert.AreEqual(nameof(ReleaseFanControlCommand), saved.Unresolved[0].CommandKind);
        Assert.IsNotNull(saved.FanEcRecovery);
        Assert.AreNotEqual(session.Handle.SessionId, saved.FanEcRecovery.Scope.ClientSessionId);
        const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
        var prior = typeof(HomeServiceRuntime).GetMethod("PriorPendingFan", flags)!;
        Assert.IsNull(prior.Invoke(null, [session, saved]), "An earlier session's checkpoint cannot authorize current-session recovery.");
        var idle = typeof(HomeServiceRuntime).GetMethod("IdleFanReleaseShape", flags)!;
        Assert.IsFalse((bool)idle.Invoke(null, [session, saved, Guid.NewGuid()])!, "Unknown release outcome cannot be classified as an idle no-write release.");
    }
}
