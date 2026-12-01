using System.Text.Json;
using Jiaolong.Contracts.Commands;
using Jiaolong.Service.Home;

namespace Jiaolong.Service.Tests;

public sealed partial class ClientSessionExitRecoveryTests
{
    [TestMethod]
    public async Task Explicit_retention_of_exited_session_archives_and_preserves_hardware_without_writes()
    {
        using var fixture = new Fixture();
        var handle = await fixture.Begin(null);
        Assert.AreEqual(CommandState.Applied, (await fixture.Write(new SetLidLogoCommand(Guid.NewGuid(), false), handle)).State);
        int writes = fixture.Provider.WriteCount;
        var capturePath = Path.Combine(fixture.Root, "client-control-session.json");
        var journalPath = Path.Combine(fixture.Root, "control-execution.json");
        byte[] capture = await File.ReadAllBytesAsync(capturePath), journal = await File.ReadAllBytesAsync(journalPath);
        var probe = new ProcessProbe(fixture.Owner) { State = ClientProcessState.Exited };
        var runtime = new HomeServiceRuntime(fixture.Provider, journal: new(fixture.Root), requireClientSessions: true, clientProcessProbe: probe);
        var wrongOwner = await runtime.RetainExitedSessionAsync(handle.SessionId, "other", CancellationToken.None);
        Assert.AreNotEqual(CommandState.Applied, wrongOwner.State);
        CollectionAssert.AreEqual(capture, await File.ReadAllBytesAsync(capturePath));
        probe.State = ClientProcessState.Running;
        Assert.AreNotEqual(CommandState.Applied, (await runtime.RetainExitedSessionAsync(handle.SessionId, fixture.Owner.UserSid, CancellationToken.None)).State);
        probe.State = ClientProcessState.Exited;
        var result = await runtime.RetainExitedSessionAsync(handle.SessionId, fixture.Owner.UserSid, CancellationToken.None);
        Assert.AreEqual(CommandState.Applied, result.State, JsonSerializer.Serialize(result.Error));
        Assert.AreEqual(HardwareMutation.NoMutation, result.Mutation);
        Assert.AreEqual(writes, fixture.Provider.WriteCount);
        var saved = await new ClientControlSessionStore(fixture.Root).ReadAsync(CancellationToken.None);
        Assert.AreEqual(ClientControlSessionPhase.Completed, saved!.Phase);
        string proofPath = Path.Combine(fixture.Root, "explicit-retention-evidence", handle.SessionId.ToString("N") + ".json");
        using var proof = JsonDocument.Parse(await File.ReadAllTextAsync(proofPath));
        CollectionAssert.AreEqual(capture, proof.RootElement.GetProperty("files").GetProperty("client-control-session.json").GetBytesFromBase64());
        CollectionAssert.AreEqual(journal, proof.RootElement.GetProperty("files").GetProperty("control-execution.json").GetBytesFromBase64());
        Assert.AreEqual(CommandState.Applied, (await runtime.RetainExitedSessionAsync(handle.SessionId, fixture.Owner.UserSid, CancellationToken.None)).State);
        Assert.AreEqual(writes, fixture.Provider.WriteCount);
    }
}
