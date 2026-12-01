using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;
using Jiaolong.Service.Home;
using Jiaolong.Service.Storage;

namespace Jiaolong.Service.Tests;

public sealed partial class ClientSessionExitRecoveryTests
{
    [TestMethod]
    public async Task Closing_fan_restart_preserves_evidence_and_allows_a_fresh_session_without_hardware_writes()
    {
        using var fixture = new Fixture(readBootTime: ReadRestartBoot, readPowerContinuity: ReadRestartPower);
        var previous = await fixture.Begin(null);
        Assert.AreEqual(CommandState.Applied, (await fixture.End(previous)).State);
        var current = await fixture.Begin(null);
        var store = new ClientControlSessionStore(fixture.Root);
        var session = (await store.ReadAsync(CancellationToken.None))!;
        var oldScope = new FanEcRecoveryScope(session.ServiceSessionId, current.HardwareEpoch, previous.SessionId,
            session.OwnerSid, session.Identity);
        var ec = new FanEcRecoverySnapshot(oldScope, new([], [], [], false)
        { Unchanged = true, MappingLease = new(0, 0, [], false, true) { TargetWritesStarted = false } });
        var archivePath = Path.Combine(fixture.Root, "completed-client-sessions", previous.SessionId.ToString("N") + ".json");
        var archive = JsonNode.Parse(await File.ReadAllTextAsync(archivePath))!;
        archive["fanEcRecovery"] = JsonSerializer.SerializeToNode(ec, ControlPlanCompiler.Json);
        await File.WriteAllTextAsync(archivePath, archive.ToJsonString());
        session = session with { Phase = ClientControlSessionPhase.Closing,
            PreviousCompletedArchiveSha256 = Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(archivePath))) };
        await new AtomicJsonStore(fixture.Root, "client-control-session.json").WriteAsync(session, CancellationToken.None);
        var operation = Guid.NewGuid();
        string[] keys = ["fan.cpu", "fan.gpu", "fan.fixedRpm", "fan.maximumRpm", "fan.strategy"];
        var fields = keys.ToDictionary(key => key, _ => new FieldExecutionState(operation, ControlOrigin.ManualLive, null, null, ApplyState.Unknown)
        { ClientSessionId = current.SessionId });
        var journal = await fixture.Journal.ReadAsync(CancellationToken.None);
        var state = journal.Current! with { Fields = fields,
            Pages = [new(ControlPageId.Fan, null, 0, ApplyState.Unknown, [], [], [], "RollbackFailed")],
            NativeModeApplyState = ApplyState.Confirmed, NativeModeOwnerClientSessionId = null, WindowsScopeSessionId = null };
        var pending = new UnresolvedControlOperation(operation, DateTimeOffset.UtcNow, session.Identity, state)
        { OwnerSid = session.OwnerSid, CommandKind = nameof(ReleaseFanControlCommand) };
        journal = journal with { Current = state, CurrentOwnerSid = session.OwnerSid, Unresolved = [pending], FanEcRecovery = ec,
            RecoveryScope = new(session.ServiceSessionId, keys.ToDictionary(key => key,
                _ => new ControlFieldRecoveryScope(session.OwnerSid, current.HardwareEpoch, null, state.Generation)), null, 0, current.SessionId) };
        await new AtomicJsonStore(fixture.Root, "control-execution.json").WriteAsync(journal, CancellationToken.None);
        var probe = new ProcessProbe(fixture.Owner) { State = ClientProcessState.Exited };
        var boot = DateTimeOffset.UtcNow;
        var runtime = new HomeServiceRuntime(fixture.Provider, journal: new(fixture.Root), requireClientSessions: true,
            readBootTime: _ => Task.FromResult<DateTimeOffset?>(boot), readPowerContinuity: ReadRestartPower, clientProcessProbe: probe);
        var capturePath = Path.Combine(fixture.Root, "client-control-session.json");
        var journalPath = Path.Combine(fixture.Root, "control-execution.json");
        var captureBytes = await File.ReadAllBytesAsync(capturePath);
        var journalBytes = await File.ReadAllBytesAsync(journalPath);
        int writes = fixture.Provider.WriteCount;
        fixture.Provider.BeforeWrite = _ => throw new AssertFailedException("Retirement must not write hardware.");
        fixture.Provider.BeforeStopLightingDynamics = _ => throw new AssertFailedException("Retirement must not change lighting.");
        var refusedOwner = await runtime.AcknowledgeClosingFanRestartAsync(current.SessionId, CancellationToken.None, "different-owner");
        Assert.AreEqual(CommandState.RecoveryRequired, refusedOwner.State);
        var refusedOffline = await runtime.AcknowledgeClosingFanRestartAsync(current.SessionId, CancellationToken.None,
            fixture.Owner.UserSid, () => throw new IOException("service not stopped"));
        Assert.AreEqual(CommandState.RecoveryRequired, refusedOffline.State);
        CollectionAssert.AreEqual(captureBytes, await File.ReadAllBytesAsync(capturePath));
        CollectionAssert.AreEqual(journalBytes, await File.ReadAllBytesAsync(journalPath));
        probe.State = ClientProcessState.Running;
        var refused = await runtime.AcknowledgeClosingFanRestartAsync(current.SessionId, CancellationToken.None);
        Assert.AreEqual(CommandState.RecoveryRequired, refused.State);
        CollectionAssert.AreEqual(captureBytes, await File.ReadAllBytesAsync(capturePath));
        CollectionAssert.AreEqual(journalBytes, await File.ReadAllBytesAsync(journalPath));
        probe.State = ClientProcessState.Exited;
        var sameBootRuntime = new HomeServiceRuntime(fixture.Provider, journal: new(fixture.Root), requireClientSessions: true,
            readBootTime: ReadRestartBoot, readPowerContinuity: ReadRestartPower, clientProcessProbe: probe);
        refused = await sameBootRuntime.AcknowledgeClosingFanRestartAsync(current.SessionId, CancellationToken.None);
        Assert.AreEqual(CommandState.RecoveryRequired, refused.State);
        CollectionAssert.AreEqual(journalBytes, await File.ReadAllBytesAsync(journalPath));
        int offlineChecks = 0;
        refused = await runtime.AcknowledgeClosingFanRestartAsync(current.SessionId, CancellationToken.None, fixture.Owner.UserSid,
            () => { if (++offlineChecks == 5) throw new IOException("service restarted"); });
        Assert.AreEqual(CommandState.RecoveryRequired, refused.State);
        CollectionAssert.AreEqual(captureBytes, await File.ReadAllBytesAsync(capturePath));
        CollectionAssert.AreEqual(journalBytes, await File.ReadAllBytesAsync(journalPath));
        var result = await runtime.AcknowledgeClosingFanRestartAsync(current.SessionId, CancellationToken.None);
        Assert.AreEqual(CommandState.Applied, result.State, JsonSerializer.Serialize(result.Error));
        Assert.AreEqual(writes, fixture.Provider.WriteCount);
        Assert.AreEqual(ClientControlSessionPhase.Completed, (await store.ReadAsync(CancellationToken.None))!.Phase);
        Assert.AreEqual(0, (await new ControlExecutionJournal(fixture.Root).ReadAsync(CancellationToken.None)).Unresolved.Length);
        using var plan = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(fixture.Root, "client-session-recovery.json")));
        var proof = plan.RootElement.GetProperty("closingFanRestart").GetProperty("evidence");
        CollectionAssert.AreEqual(captureBytes, proof.GetProperty("captureBytes").GetBytesFromBase64());
        CollectionAssert.AreEqual(journalBytes, proof.GetProperty("journalBytes").GetBytesFromBase64());
        foreach (bool beforeRelease in new[] { false, true })
        {
            await File.WriteAllBytesAsync(capturePath, captureBytes);
            if (beforeRelease) await File.WriteAllBytesAsync(journalPath, journalBytes);
            runtime = new HomeServiceRuntime(fixture.Provider, journal: new(fixture.Root), requireClientSessions: true,
                readBootTime: _ => Task.FromResult<DateTimeOffset?>(boot), readPowerContinuity: ReadRestartPower, clientProcessProbe: probe);
            var replay = await runtime.RecoverExitedClientSessionAsync(probe, CancellationToken.None);
            Assert.AreEqual(CommandState.Applied, replay!.State, JsonSerializer.Serialize(replay.Error));
            Assert.AreEqual(writes, fixture.Provider.WriteCount);
        }
        var newRuntime = new HomeServiceRuntime(fixture.Provider, journal: new(fixture.Root), requireClientSessions: true,
            readBootTime: _ => Task.FromResult<DateTimeOffset?>(boot), readPowerContinuity: ReadRestartPower, clientProcessProbe: probe);
        var newOwner = fixture.Owner with { ProcessCreationFileTimeUtc = DateTimeOffset.UtcNow.ToFileTime() };
        var next = await newRuntime.BeginClientControlSessionAsync(Guid.NewGuid(), newOwner, CancellationToken.None);
        Assert.AreEqual(CommandState.Applied, next.State, JsonSerializer.Serialize(next.Error));
    }
}
