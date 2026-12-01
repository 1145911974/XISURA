using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;
using Jiaolong_ControlCenter.Services;

namespace Jiaolong.ControlCenter.Tests;

[TestClass]
public sealed class ClientControlSessionRecoveryAttachTests
{
    private static readonly ClientControlSessionHandle Handle = new(Guid.NewGuid(), 1, new string('A', 64), DateTimeOffset.UtcNow);
    private static CommandResult Applied() => new(Guid.NewGuid(), CommandState.Applied, null, RequiredUserAction.None, null, false);
    private static ClientControlSessionLifecycle Lifecycle(Func<Guid, CancellationToken, Task<CommandResult>>? end = null) => new(
        _ => throw new AssertFailedException("Recovery attachment must not capture a new baseline"),
        (_, _) => throw new AssertFailedException("Recovery attachment must not configure exit defaults"),
        end ?? ((_, _) => Task.FromResult(Applied())), _ => null);

    [TestMethod]
    public async Task Explicit_recovery_attach_never_configures_or_opens_writes_and_repeat_is_idempotent()
    {
        var lifecycle = Lifecycle();
        int attachments = 0;
        Task<CommandResult> Attach(CancellationToken _) { attachments++; return Task.FromResult(Applied() with { ClientSession = Handle }); }
        await lifecycle.AttachRecoveryAsync(Attach, CancellationToken.None);
        await lifecycle.AttachRecoveryAsync(Attach, CancellationToken.None);
        Assert.AreEqual(1, attachments);
        await HomeControlSessionTests.AssertExplicitRecoveryReadOnlyAsync();
        await Assert.ThrowsAsync<InvalidOperationException>(() => lifecycle.StartAsync(CancellationToken.None));
        await Assert.ThrowsAsync<InvalidOperationException>(() => lifecycle.SendAsync(new SetLidLogoCommand(Guid.NewGuid(), true),
            (_, _) => throw new AssertFailedException("Recovery attachment must not permit hardware writes"), CancellationToken.None));
        foreach (var command in new HardwareCommand[] { new InspectRestrictedOcExitCommand(Guid.NewGuid(), false),
                     new ConfirmRestrictedOcExitCommand(Guid.NewGuid(), Guid.NewGuid(), false, true) })
            await lifecycle.SendExitCommandAsync(command, (bound, _) =>
            {
                Assert.AreEqual(Handle.SessionId, bound.ClientSessionId);
                return Task.FromResult(Applied());
            }, CancellationToken.None);
    }

    [TestMethod]
    public async Task Failed_attach_must_not_install_rejected_handle_or_end_another_session()
    {
        await HomeControlSessionTests.AssertQueuedRadioCannotWriteAfterRecoveryRequestedAsync();
        var lifecycle = Lifecycle((_, _) => throw new AssertFailedException("Failed attach must not install a handle"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => lifecycle.AttachRecoveryAsync(
            _ => Task.FromResult(Applied() with { State = CommandState.Rejected, ClientSession = Handle }), CancellationToken.None));
        Assert.IsNull(await lifecycle.EndAsync(CancellationToken.None));
    }

    [TestMethod]
    public async Task Attach_rejects_empty_or_invalid_handle_without_retaining_it()
    {
        await HomeControlSessionTests.AssertRecoveryOfferValidationAsync();
        foreach (var handle in new ClientControlSessionHandle?[] { null, Handle with { SessionId = Guid.Empty },
                     Handle with { HardwareEpoch = 0 }, Handle with { DeviceKey = "invalid" } })
        {
            var lifecycle = Lifecycle((_, _) => throw new AssertFailedException("Invalid handle must not survive validation"));
            Task Attach() => lifecycle.AttachRecoveryAsync(
                _ => Task.FromResult(Applied() with { ClientSession = handle }), CancellationToken.None);
            if (handle is null) await Assert.ThrowsAsync<InvalidOperationException>(Attach);
            else await Assert.ThrowsAsync<InvalidDataException>(Attach);
            Assert.IsNull(await lifecycle.EndAsync(CancellationToken.None));
        }
    }
}
