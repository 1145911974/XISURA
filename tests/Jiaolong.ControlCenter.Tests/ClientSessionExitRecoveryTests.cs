using Jiaolong.Contracts.Commands;
using Jiaolong_ControlCenter.Services;

namespace Jiaolong.ControlCenter.Tests;

[TestClass]
public sealed class ClientSessionExitRecoveryTests
{
    [TestMethod]
    public async Task Rejected_branch_release_is_logged_and_session_recovery_still_runs()
    {
        var events = new List<string>();
        var failure = new InvalidOperationException("oemSubmissionRecoveryRequired");
        var expected = new CommandResult(Guid.NewGuid(), CommandState.Applied, null, RequiredUserAction.None, null, false);
        var result = await ClientSessionExitRecovery.RunAsync(
            () => { events.Add("release"); throw failure; },
            () => { events.Add("end"); return Task.FromResult<CommandResult?>(expected); },
            error => { Assert.AreSame(failure, error); events.Add("log"); });
        Assert.AreSame(expected, result);
        CollectionAssert.AreEqual(new[] { "release", "log", "end" }, events);
    }

    [TestMethod]
    public async Task Session_recovery_failure_remains_visible_after_branch_failure()
    {
        var failure = new InvalidOperationException("exitRecoveryRequired");
        var actual = await Assert.ThrowsAsync<InvalidOperationException>(() => ClientSessionExitRecovery.RunAsync(
            () => throw new InvalidOperationException("oemSubmissionRecoveryRequired"),
            () => throw failure, _ => { }));
        Assert.AreSame(failure, actual);
    }

    [TestMethod]
    public async Task Keep_changes_skips_branch_release_and_preserves_unsuccessful_end_result()
    {
        var expected = new CommandResult(Guid.NewGuid(), CommandState.Rejected, null, RequiredUserAction.None, null, false);
        var result = await ClientSessionExitRecovery.RunAsync(null,
            () => Task.FromResult<CommandResult?>(expected), _ => Assert.Fail("No release was attempted"));
        Assert.AreSame(expected, result);
    }
}
