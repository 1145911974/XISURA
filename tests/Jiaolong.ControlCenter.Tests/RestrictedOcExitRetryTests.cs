using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;
using Jiaolong_ControlCenter.Services;

namespace Jiaolong.ControlCenter.Tests;

[TestClass]
public sealed class RestrictedOcExitRetryTests
{
    private static readonly ClientControlSessionHandle Handle = new(Guid.NewGuid(), 1, new string('A', 64), DateTimeOffset.UtcNow);
    private static CommandResult Applied() => new(Guid.NewGuid(), CommandState.Applied, null, RequiredUserAction.None, null, false);

    [TestMethod]
    public async Task Failed_end_allows_bound_inspect_and_confirm_but_keeps_hardware_writes_closed()
    {
        int ends = 0;
        var lifecycle = new ClientControlSessionLifecycle(_ => Task.FromResult(Applied() with { ClientSession = Handle }),
            (_, _) => Task.FromResult(Applied()), (_, _) => Task.FromResult(++ends == 1
                ? Applied() with { State = CommandState.RecoveryRequired } : Applied()), _ => null);
        await lifecycle.StartAsync(CancellationToken.None);
        Assert.AreEqual(CommandState.RecoveryRequired, (await lifecycle.EndAsync(CancellationToken.None))!.State);
        await lifecycle.CancelEmptyExitPreparationAsync(CancellationToken.None);
        foreach (var command in new HardwareCommand[] { new InspectRestrictedOcExitCommand(Guid.NewGuid(), true),
                     new ConfirmRestrictedOcExitCommand(Guid.NewGuid(), Guid.NewGuid(), true, true) })
            await lifecycle.SendExitCommandAsync(command, (bound, _) =>
            {
                Assert.AreEqual(Handle.SessionId, bound.ClientSessionId);
                return Task.FromResult(Applied());
            }, CancellationToken.None);
        await Assert.ThrowsAsync<InvalidOperationException>(() => lifecycle.SendAsync(new SetLidLogoCommand(Guid.NewGuid(), true),
            (_, _) => throw new AssertFailedException("Hardware writes must remain closed"), CancellationToken.None));
        await Assert.ThrowsAsync<InvalidOperationException>(() => lifecycle.SendExitCommandAsync(
            new SetLidLogoCommand(Guid.NewGuid(), true),
            (_, _) => throw new AssertFailedException("Exit channel must not permit hardware writes"), CancellationToken.None));
        await Assert.ThrowsAsync<InvalidOperationException>(() => lifecycle.SendExitCommandAsync(
            new InspectRestrictedOcExitCommand(Guid.NewGuid(), true) { ClientSessionId = Guid.NewGuid() },
            (_, _) => throw new AssertFailedException("Mismatched session must not be sent"), CancellationToken.None));
        Assert.AreEqual(CommandState.Applied, (await lifecycle.EndAsync(CancellationToken.None))!.State);
    }

    [TestMethod]
    public async Task Captured_but_unconfigured_session_can_inspect_without_opening_hardware_writes()
    {
        var lifecycle = new ClientControlSessionLifecycle(_ => Task.FromResult(Applied() with { ClientSession = Handle }),
            (_, _) => Task.FromResult(Applied() with { State = CommandState.Rejected }),
            (_, _) => Task.FromResult(Applied()), _ => null);
        await Assert.ThrowsAsync<InvalidOperationException>(() => lifecycle.StartAsync(CancellationToken.None));
        await lifecycle.SendExitCommandAsync(new InspectRestrictedOcExitCommand(Guid.NewGuid(), false), (bound, _) =>
        {
            Assert.AreEqual(Handle.SessionId, bound.ClientSessionId);
            return Task.FromResult(Applied());
        }, CancellationToken.None);
        await Assert.ThrowsAsync<InvalidOperationException>(() => lifecycle.SendAsync(new SetLidLogoCommand(Guid.NewGuid(), true),
            (_, _) => throw new AssertFailedException("Unconfigured session must not write"), CancellationToken.None));
    }

    [TestMethod]
    public async Task Empty_preflight_followed_by_failed_flush_must_not_permanently_disable_control()
    {
        var lifecycle = new ClientControlSessionLifecycle(_ => Task.FromResult(Applied() with { ClientSession = Handle }),
            (_, _) => Task.FromResult(Applied()), (_, _) => Task.FromResult(Applied()), _ => null);
        await lifecycle.SendExitCommandAsync(new InspectRestrictedOcExitCommand(Guid.NewGuid(), false),
            (_, _) => throw new AssertFailedException("Empty preflight must not contact service"), CancellationToken.None);
        // The GUI cancels the empty preparation when preset flush fails before EndAsync.
        await lifecycle.CancelEmptyExitPreparationAsync(CancellationToken.None);
        await lifecycle.StartAsync(CancellationToken.None);
        await lifecycle.SendAsync(new SetLidLogoCommand(Guid.NewGuid(), true),
            (_, _) => Task.FromResult(Applied()), CancellationToken.None);
    }

    [TestMethod]
    public async Task Never_captured_session_exits_without_connecting_or_requesting_consent()
    {
        await using var session = new HomeControlSession(new ControlCenterClient("unused-exit-" + Guid.NewGuid().ToString("N")),
            manageClientSession: true);
        Assert.IsTrue(await session.PrepareControlSessionExitAsync(false,
            _ => throw new AssertFailedException("No captured session needs no consent"), CancellationToken.None));
        Assert.IsNull(await session.EndControlSessionAsync(CancellationToken.None));
        var lifecycle = new ClientControlSessionLifecycle(
            _ => throw new AssertFailedException("Safe skip must prevent late background capture"),
            (_, _) => Task.FromResult(Applied()), (_, _) => Task.FromResult(Applied()), _ => null);
        var skipped = await lifecycle.SendExitCommandAsync(new InspectRestrictedOcExitCommand(Guid.NewGuid(), false),
            (_, _) => throw new AssertFailedException("No handle must not contact service"), CancellationToken.None);
        Assert.AreEqual("RestrictedExitNotRequired", skipped.SubmissionStatus);
        await Assert.ThrowsAsync<InvalidOperationException>(() => lifecycle.StartAsync(CancellationToken.None));
        await lifecycle.EndAsync(CancellationToken.None);
        await lifecycle.CancelEmptyExitPreparationAsync(CancellationToken.None);
        await Assert.ThrowsAsync<InvalidOperationException>(() => lifecycle.StartAsync(CancellationToken.None));
    }
}
