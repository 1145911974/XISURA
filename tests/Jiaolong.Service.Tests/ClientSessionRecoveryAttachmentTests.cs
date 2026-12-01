using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Protocol;
using Jiaolong.Service.Home;
using Jiaolong.Service.Ipc;
using System.Text.Json;

namespace Jiaolong.Service.Tests;

public sealed partial class ClientSessionExitRecoveryTests
{
    [TestMethod]
    public async Task Recovery_offer_is_authenticated_read_only_and_refuses_unsafe_evidence()
    {
        using var fixture = new Fixture();
        var handle = await fixture.Begin(null);
        Assert.AreEqual(CommandState.Applied, (await fixture.Runtime.FreezeClientSessionWritesAsync(
            Guid.NewGuid(), handle.SessionId, fixture.Owner, CancellationToken.None)).State);
        byte[] capture = await File.ReadAllBytesAsync(Path.Combine(fixture.Root, "client-control-session.json"));
        var process = new ProcessProbe(fixture.Owner) { State = ClientProcessState.Exited };
        var runtime = new HomeServiceRuntime(fixture.Provider, journal: fixture.Journal,
            requireClientSessions: true, clientProcessProbe: process);
        var next = fixture.Owner with { ProcessId = 43, ConnectionId = Guid.NewGuid() };
        int writes = fixture.Provider.WriteCount;
        var dispatcher = new RequestDispatcher(homeRuntime: runtime);
        var request = new RequestEnvelope(new(1, 1), Guid.NewGuid(), DateTimeOffset.UtcNow, Guid.NewGuid(),
            "getClientSessionRecoveryOffer", DateTimeOffset.UtcNow.AddSeconds(10), JsonSerializer.SerializeToElement(new { }));
        var response = await dispatcher.DispatchAsync(request, next, CancellationToken.None);
        var offered = response.Payload!.Value.Deserialize(ProtocolJsonContext.Default.CommandResult)!;
        Assert.AreEqual(CommandState.Applied, offered.State);
        Assert.AreEqual(handle, offered.ClientSession);
        Assert.AreEqual("RecoveryAvailable", offered.SubmissionStatus);
        Assert.IsNull(offered.RecoveryAttachment);
        var foreignResponse = await dispatcher.DispatchAsync(request with { OperationId = Guid.NewGuid() },
            next with { UserSid = "S-1-5-21-2" }, CancellationToken.None);
        Assert.IsNull(foreignResponse.Payload!.Value.Deserialize(ProtocolJsonContext.Default.CommandResult)!.ClientSession);
        foreach (var state in new[] { ClientProcessState.Running, ClientProcessState.Unknown })
        {
            process.State = state;
            var refused = await runtime.GetClientSessionRecoveryOfferAsync(Guid.NewGuid(), next, CancellationToken.None);
            Assert.IsNull(refused.ClientSession);
            Assert.AreNotEqual(CommandState.Applied, refused.State);
        }
        process.State = ClientProcessState.Exited;
        foreach (var candidate in new[] { next with { UserSid = "S-1-5-21-2" }, next with { ConnectionId = Guid.Empty } })
        {
            var refused = await runtime.GetClientSessionRecoveryOfferAsync(Guid.NewGuid(), candidate, CancellationToken.None);
            Assert.IsNull(refused.ClientSession);
            Assert.AreNotEqual(CommandState.Applied, refused.State);
        }
        var wrong = new HomeServiceRuntime(new Provider(OriginalCurve, new string('B', 64)), journal: fixture.Journal,
            requireClientSessions: true, clientProcessProbe: process);
        Assert.IsNull((await wrong.GetClientSessionRecoveryOfferAsync(Guid.NewGuid(), next, CancellationToken.None)).ClientSession);
        Assert.AreEqual(writes, fixture.Provider.WriteCount);
        CollectionAssert.AreEqual(capture, await File.ReadAllBytesAsync(Path.Combine(fixture.Root, "client-control-session.json")));
    }

    [TestMethod]
    public async Task Replaced_attachment_cannot_write_after_same_epoch_process_probe()
    {
        using var fixture = new Fixture();
        var process = new AttachmentRaceProbe();
        var runtime = new HomeServiceRuntime(fixture.Provider, journal: fixture.Journal,
            requireClientSessions: true, clientProcessProbe: process);
        var begun = await runtime.BeginClientControlSessionAsync(Guid.NewGuid(), fixture.Owner, CancellationToken.None);
        Assert.AreEqual(CommandState.Applied, begun.State);
        var handle = begun.ClientSession!;
        Assert.AreEqual(CommandState.Applied, (await runtime.ConfigureClientSessionExitAsync(Guid.NewGuid(),
            new(handle.SessionId, null), fixture.Owner, CancellationToken.None)).State);
        Assert.AreEqual(CommandState.Applied, (await runtime.FreezeClientSessionWritesAsync(Guid.NewGuid(),
            handle.SessionId, fixture.Owner, CancellationToken.None)).State);
        var next = fixture.Owner with { ProcessId = 43, ConnectionId = Guid.NewGuid() };
        var attached = await runtime.AttachClientSessionRecoveryAsync(Guid.NewGuid(), handle.SessionId, next, CancellationToken.None);
        Assert.AreEqual(CommandState.Applied, attached.State);
        int writes = fixture.Provider.WriteCount;
        byte[] capture = await File.ReadAllBytesAsync(Path.Combine(fixture.Root, "client-control-session.json"));
        // Continue validates twice under its first gate, then probes once before End reacquires the gate.
        process.AfterObservations = 3;
        process.Replace = () => Assert.AreEqual(CommandState.Applied,
            runtime.AttachClientSessionRecoveryAsync(Guid.NewGuid(), handle.SessionId,
                next with { ConnectionId = Guid.NewGuid() }, CancellationToken.None).GetAwaiter().GetResult().State);
        var result = await runtime.ContinueAttachedClientSessionRecoveryAsync(Guid.NewGuid(),
            attached.RecoveryAttachment!.AttachmentId, next, CancellationToken.None);
        Assert.IsTrue(process.Replaced);
        Assert.AreNotEqual(CommandState.Applied, result.State);
        Assert.AreEqual(writes, fixture.Provider.WriteCount);
        CollectionAssert.AreEqual(capture, await File.ReadAllBytesAsync(Path.Combine(fixture.Root, "client-control-session.json")));
    }

    private sealed class AttachmentRaceProbe : IClientProcessProbe
    {
        public int AfterObservations { get; set; }
        public Action? Replace { get; set; }
        public bool Replaced { get; private set; }
        public ClientProcessState Observe(int processId, long creationFileTimeUtc)
        {
            if (AfterObservations > 0 && --AfterObservations == 0)
            {
                Replaced = true;
                var replace = Replace;
                Replace = null;
                replace!();
            }
            return ClientProcessState.Exited;
        }
    }

    [TestMethod]
    public async Task Recovery_attachment_preserves_original_capture_and_never_grants_ordinary_write_authority()
    {
        using var fixture = new Fixture();
        var handle = await fixture.Begin(null);
        Assert.AreEqual(CommandState.Applied, (await fixture.Runtime.FreezeClientSessionWritesAsync(
            Guid.NewGuid(), handle.SessionId, fixture.Owner, CancellationToken.None)).State);
        byte[] original = await File.ReadAllBytesAsync(Path.Combine(fixture.Root, "client-control-session.json"));
        var process = new ProcessProbe(fixture.Owner) { State = ClientProcessState.Exited };
        var runtime = new HomeServiceRuntime(fixture.Provider, journal: new ControlExecutionJournal(fixture.Root),
            requireClientSessions: true, clientProcessProbe: process);
        await runtime.GetHomeStateAsync(CancellationToken.None);
        var next = fixture.Owner with { ProcessId = fixture.Owner.ProcessId + 1,
            ProcessCreationFileTimeUtc = DateTime.UtcNow.AddSeconds(-1).ToFileTimeUtc(), ConnectionId = Guid.NewGuid() };
        int writes = fixture.Provider.WriteCount;
        var attached = await runtime.AttachClientSessionRecoveryAsync(Guid.NewGuid(), handle.SessionId, next, CancellationToken.None);
        Assert.AreEqual(CommandState.Applied, attached.State);
        Assert.AreEqual(handle, attached.ClientSession);
        Assert.AreEqual("RecoveryAttachmentReadOnly", attached.SubmissionStatus);
        Assert.IsNotNull(attached.RecoveryAttachment);
        Assert.AreEqual(handle, attached.RecoveryAttachment.OriginalSession);
        Assert.AreNotEqual(Guid.Empty, attached.RecoveryAttachment.AttachmentId);
        Assert.AreNotEqual(CommandState.Applied, (await runtime.ContinueAttachedClientSessionRecoveryAsync(
            Guid.NewGuid(), Guid.NewGuid(), next, CancellationToken.None)).State);
        Assert.AreNotEqual(CommandState.Applied, (await runtime.ContinueAttachedClientSessionRecoveryAsync(
            Guid.NewGuid(), attached.RecoveryAttachment.AttachmentId, next with { ProcessId = next.ProcessId + 1 }, CancellationToken.None)).State);
        var write = await runtime.ExecuteAsync(new SetKeyboardLightingCommand(Guid.NewGuid(), fixture.Provider.Light with { Red = 1 })
            { ClientSessionId = handle.SessionId }, CancellationToken.None, next.ConnectionId, next.UserSid, next);
        Assert.AreNotEqual(CommandState.Applied, write.State);
        var configure = await runtime.ConfigureClientSessionExitAsync(Guid.NewGuid(), new(handle.SessionId, null), next, CancellationToken.None);
        Assert.AreNotEqual(CommandState.Applied, configure.State);
        Assert.AreEqual(writes, fixture.Provider.WriteCount);
        CollectionAssert.AreEqual(original, await File.ReadAllBytesAsync(Path.Combine(fixture.Root, "client-control-session.json")));
    }

    [TestMethod]
    public async Task Recovery_attachment_refuses_running_unknown_foreign_owner_and_wrong_device()
    {
        using var fixture = new Fixture();
        var handle = await fixture.Begin(null);
        Assert.AreEqual(CommandState.Applied, (await fixture.Runtime.FreezeClientSessionWritesAsync(
            Guid.NewGuid(), handle.SessionId, fixture.Owner, CancellationToken.None)).State);
        var next = fixture.Owner with { ProcessId = fixture.Owner.ProcessId + 1,
            ProcessCreationFileTimeUtc = DateTime.UtcNow.AddSeconds(-1).ToFileTimeUtc(), ConnectionId = Guid.NewGuid() };
        foreach (var state in new[] { ClientProcessState.Running, ClientProcessState.Unknown, ClientProcessState.Exited })
        {
            var runtime = new HomeServiceRuntime(fixture.Provider, journal: new ControlExecutionJournal(fixture.Root),
                requireClientSessions: true, clientProcessProbe: new ProcessProbe(fixture.Owner) { State = state });
            await runtime.GetHomeStateAsync(CancellationToken.None);
            var candidate = state == ClientProcessState.Exited ? next with { UserSid = "S-1-5-21-2" } : next;
            Assert.AreNotEqual(CommandState.Applied, (await runtime.AttachClientSessionRecoveryAsync(
                Guid.NewGuid(), handle.SessionId, candidate, CancellationToken.None)).State);
        }
        var wrong = new Provider(OriginalCurve, new string('B', 64));
        var otherRuntime = new HomeServiceRuntime(wrong, journal: new ControlExecutionJournal(fixture.Root), requireClientSessions: true,
            clientProcessProbe: new ProcessProbe(fixture.Owner) { State = ClientProcessState.Exited });
        await otherRuntime.GetHomeStateAsync(CancellationToken.None);
        Assert.AreNotEqual(CommandState.Applied, (await otherRuntime.AttachClientSessionRecoveryAsync(
            Guid.NewGuid(), handle.SessionId, next, CancellationToken.None)).State);
    }
}
