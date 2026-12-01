using Jiaolong.Contracts.Commands;
using Jiaolong.Service.Home;

namespace Jiaolong.Service.Tests;

public sealed partial class ClientSessionExitRecoveryTests
{
    [TestMethod]
    public async Task Oc_exit_status_is_returned_to_same_owner_and_survives_begin_replay()
    {
        using var fixture = new Fixture();
        var first = await fixture.Begin(null);
        var session = (await new ClientControlSessionStore(fixture.Root).ReadAsync(CancellationToken.None))!;
        await SeedOcEvidence(fixture, session);
        Assert.AreEqual(CommandState.Applied, (await fixture.End(first)).State);
        var nextOwner = fixture.Owner with { ProcessId = 43, ProcessCreationFileTimeUtc = fixture.Owner.ProcessCreationFileTimeUtc + 1 };
        var begin = await fixture.Runtime.BeginClientControlSessionAsync(Guid.NewGuid(), nextOwner, CancellationToken.None);
        Assert.AreEqual(CommandState.Applied, begin.State);
        Assert.AreEqual("CpuOcUnverifiedRetained", begin.RestorationStatus);
        var replay = await fixture.Runtime.BeginClientControlSessionAsync(Guid.NewGuid(), nextOwner, CancellationToken.None);
        Assert.AreEqual("CpuOcUnverifiedRetained", replay.RestorationStatus);
        Assert.AreEqual(begin.ClientSession!.SessionId, replay.ClientSession!.SessionId);
    }

    [TestMethod]
    public async Task Skipped_exit_default_is_reported_at_next_begin()
    {
        using var fixture = new Fixture();
        var first = await fixture.Begin(null);
        var session = (await new ClientControlSessionStore(fixture.Root).ReadAsync(CancellationToken.None))!;
        await SeedOcEvidence(fixture, session);
        Assert.AreEqual(CommandState.Applied, (await fixture.End(first)).State);
        var second = await fixture.Begin(-30);
        Assert.AreEqual("CpuOcExitDefaultSkipped", (await fixture.End(second)).RestorationStatus);
        var nextOwner = fixture.Owner with { ProcessId = 43, ProcessCreationFileTimeUtc = fixture.Owner.ProcessCreationFileTimeUtc + 1 };
        var begin = await fixture.Runtime.BeginClientControlSessionAsync(Guid.NewGuid(), nextOwner, CancellationToken.None);
        Assert.AreEqual(CommandState.Applied, begin.State);
        Assert.AreEqual("CpuOcExitDefaultSkipped", begin.RestorationStatus);
    }
}
