using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Errors;
using Jiaolong.Contracts.Models;

namespace Jiaolong.Service.Tests;

public sealed partial class ClientSessionExitRecoveryTests
{
    [TestMethod]
    public async Task Cpu_follow_revision_lease_blocks_configuration_update_until_dispatch_completes()
    {
        using var fixture = new Fixture();
        var setup = await SameModeRuntime(fixture);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var token = timeout.Token;
        var saved = await setup.Store.ReadAsync(token);
        var command = new SubmitCpuSmuLimitCommand(Guid.NewGuid(), CpuSmuLimitField.FastPptMilliwatts, 45000, true);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var expected = new CommandResult(command.OperationId, CommandState.Applied, null, RequiredUserAction.None, null, false);
        int dispatches = 0;
        var dispatch = setup.Store.WithCpuFollowRevisionAsync(command, fixture.Owner.UserSid, saved.Revision,
            () => true, async () =>
            {
                dispatches++;
                entered.SetResult();
                await release.Task.WaitAsync(token);
                return expected;
            }, token);
        Task? update = null;
        try
        {
            await entered.Task.WaitAsync(token);
            update = setup.Store.SetConfigurationAsync(saved.Configuration! with { Enabled = false }, token,
                expectedRevision: saved.Revision, ownerSid: fixture.Owner.UserSid);
            Assert.IsFalse(update.IsCompleted, "Configuration must wait while dispatch holds the revision lease.");
            release.SetResult();
            Assert.AreSame(expected, await dispatch.WaitAsync(token));
            await update.WaitAsync(token);
            var after = await setup.Store.ReadAsync(token);
            Assert.AreEqual(1, dispatches);
            Assert.AreEqual(saved.Revision + 1, after.Revision);
            Assert.IsFalse(after.Configuration!.Enabled);
        }
        finally
        {
            release.TrySetResult();
            try { await dispatch.WaitAsync(token); }
            finally { if (update is not null) await update.WaitAsync(token); }
        }
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task Cpu_follow_revision_lease_rejects_stale_revision_or_revoked_authorization(bool staleRevision)
    {
        using var fixture = new Fixture();
        var setup = await SameModeRuntime(fixture);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var token = timeout.Token;
        var saved = await setup.Store.ReadAsync(token);
        if (staleRevision)
            await setup.Store.SetConfigurationAsync(saved.Configuration!, token,
                expectedRevision: saved.Revision, ownerSid: fixture.Owner.UserSid);
        var command = new SubmitCpuSmuLimitCommand(Guid.NewGuid(), CpuSmuLimitField.FastPptMilliwatts, 45000, true);
        int dispatches = 0;
        var result = await setup.Store.WithCpuFollowRevisionAsync(command, fixture.Owner.UserSid, saved.Revision,
            () => staleRevision, () =>
            {
                dispatches++;
                return Task.FromResult(new CommandResult(command.OperationId, CommandState.Applied, null,
                    RequiredUserAction.None, null, false));
            }, token).WaitAsync(token);

        Assert.AreEqual(0, dispatches);
        Assert.AreEqual(command.OperationId, result.OperationId);
        Assert.AreEqual(CommandState.Rejected, result.State);
        Assert.AreEqual(ErrorCode.CancelledBeforeApply, result.Error!.Code);
        Assert.AreEqual(HardwareMutation.NoMutation, result.Mutation);
        Assert.AreEqual(staleRevision ? saved.Revision + 1 : saved.Revision,
            (await setup.Store.ReadAsync(token)).Revision);
    }
}
