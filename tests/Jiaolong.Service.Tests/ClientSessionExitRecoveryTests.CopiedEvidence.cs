using System.Text.Json;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;
using Jiaolong.Service.Home;
using Jiaolong.Service.Ipc;

namespace Jiaolong.Service.Tests;

public sealed partial class ClientSessionExitRecoveryTests
{
    // Explicitly opt in with a disposable pre-verified copy. This test never reads the installed journal.
    [TestMethod]
    public async Task Copied_evidence_offline_retention_reopens_with_no_hardware_writes()
    {
        string? requested = Environment.GetEnvironmentVariable("XISURA_RETENTION_TEST_COPY");
        if (string.IsNullOrWhiteSpace(requested)) Assert.Inconclusive("Set XISURA_RETENTION_TEST_COPY to a disposable verified user Temp copy.");
        string root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(requested!));
        string allowedLocal = Path.TrimEndingDirectorySeparator(Path.GetFullPath(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Temp")));
        string allowedWorkspace = Path.TrimEndingDirectorySeparator(Path.GetFullPath(@"D:\Workspace\Temp"));
        if (!root.StartsWith(allowedLocal + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) &&
            !root.StartsWith(allowedWorkspace + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            Assert.Fail("A disposable user Temp subdirectory is required.");
        for (var directory = new DirectoryInfo(root); directory is not null; directory = directory.Parent)
            if ((directory.Attributes & FileAttributes.ReparsePoint) != 0) Assert.Fail("Reparse point in copy path.");
        var pending = new Stack<string>();
        pending.Push(root);
        while (pending.TryPop(out string? current))
            foreach (var entry in Directory.EnumerateFileSystemEntries(current))
            {
                var attributes = File.GetAttributes(entry);
                if ((attributes & FileAttributes.ReparsePoint) != 0) Assert.Fail("Reparse point in copied evidence.");
                if ((attributes & FileAttributes.Directory) != 0) pending.Push(entry);
            }
        var sessionStore = new ClientControlSessionStore(root);
        var capture = await sessionStore.ReadAsync(CancellationToken.None);
        Assert.IsNotNull(capture);
        Assert.AreEqual(ClientControlSessionPhase.Active, capture.Phase);
        byte[] captureBytes = await File.ReadAllBytesAsync(Path.Combine(root, "client-control-session.json"));
        byte[] journalBytes = await File.ReadAllBytesAsync(Path.Combine(root, "control-execution.json"));
        var owner = ClientIdentity.LocalAdministrator(capture.OwnerSid, capture.OwnerSessionId) with
        { ProcessId = capture.ProcessId, ProcessCreationFileTimeUtc = capture.ProcessCreationFileTimeUtc, ConnectionId = Guid.NewGuid() };
        var probe = new ProcessProbe(owner) { State = ClientProcessState.Exited };
        var provider = new Provider(OriginalCurve, capture.Handle.DeviceKey)
        {
            Identity = capture.Identity,
            BeforeWrite = _ => throw new InvalidOperationException("Hardware writes prohibited in copied-evidence rehearsal.")
        };
        Task<DateTimeOffset?> Boot(CancellationToken _) => Task.FromResult(capture.BootStartedAtUtc);
        Task<PowerContinuityEvidence?> Power(CancellationToken _) => Task.FromResult<PowerContinuityEvidence?>(capture.PowerContinuity);
        var runtime = new HomeServiceRuntime(provider, journal: new(root), requireClientSessions: true,
            readBootTime: capture.BootStartedAtUtc is null ? null : Boot,
            readPowerContinuity: capture.PowerContinuity is null ? null : Power, clientProcessProbe: probe);
        var result = await runtime.RetainExitedSessionAsync(capture.Handle.SessionId, capture.OwnerSid, CancellationToken.None);
        Assert.AreEqual(CommandState.Applied, result.State, JsonSerializer.Serialize(result.Error));
        Assert.AreEqual(HardwareMutation.NoMutation, result.Mutation);
        Assert.AreEqual(0, provider.WriteCount);
        Assert.AreEqual(ClientControlSessionPhase.Completed, (await sessionStore.ReadAsync(CancellationToken.None))!.Phase);
        string proofPath = Path.Combine(root, "explicit-retention-evidence", capture.Handle.SessionId.ToString("N") + ".json");
        using var proof = JsonDocument.Parse(await File.ReadAllTextAsync(proofPath));
        CollectionAssert.AreEqual(captureBytes, proof.RootElement.GetProperty("files").GetProperty("client-control-session.json").GetBytesFromBase64());
        CollectionAssert.AreEqual(journalBytes, proof.RootElement.GetProperty("files").GetProperty("control-execution.json").GetBytesFromBase64());
        var nextOwner = owner with { ProcessId = owner.ProcessId + 1, ProcessCreationFileTimeUtc = DateTime.UtcNow.ToFileTimeUtc(), ConnectionId = Guid.NewGuid() };
        var restarted = new HomeServiceRuntime(provider, journal: new(root), requireClientSessions: true,
            readBootTime: capture.BootStartedAtUtc is null ? null : Boot,
            readPowerContinuity: capture.PowerContinuity is null ? null : Power);
        var next = await restarted.BeginClientControlSessionAsync(Guid.NewGuid(), nextOwner, CancellationToken.None);
        Assert.AreEqual(CommandState.Applied, next.State, JsonSerializer.Serialize(next.Error));
        Assert.AreEqual(0, provider.WriteCount);
    }
}
