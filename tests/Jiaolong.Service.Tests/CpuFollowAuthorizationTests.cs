using System.Reflection;
using System.Text.Json;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Errors;
using Jiaolong.Contracts.Models;
using Jiaolong.Service.Home;
using Jiaolong.Service.Ipc;

namespace Jiaolong.Service.Tests;

public sealed partial class ClientSessionExitRecoveryTests
{
    [TestMethod]
    public async Task Cpu_follow_authorization_requires_matching_session_identity_and_saved_configuration()
    {
        using var fixture = new Fixture();
        var setup = await SameModeRuntime(fixture);
        var binding = new PresetSubmissionReference(new(ControlModeId.Office, 2), 7,
            CpuUnverifiedSubmissionField.OemSplWatts, 60);
        var saved = await setup.Store.ReadAsync(CancellationToken.None);
        var page = new PagePresetEnvelope(PagePresetEnvelope.CurrentSchemaVersion, ControlPageId.Performance,
            binding.Key, "CPU follow", JsonSerializer.SerializeToElement(new { }), DateTimeOffset.UtcNow)
        { Revision = binding.Revision, CpuUnverifiedSubmissions = [new(binding.Field, binding.Value)] };
        await setup.Store.SetConfigurationAsync(saved.Configuration! with
        {
            Presets = saved.Configuration!.Presets.Select(preset => preset.Key == binding.Key ? preset with
            {
                Pages = [page], Selections = [new(ControlPageId.Performance, true, binding.Key, binding.Revision)]
            } : preset).ToArray()
        }, CancellationToken.None, intent: AutomationConfigurationIntent.Enable, ownerSid: fixture.Owner.UserSid);
        long revision = (await setup.Store.ReadAsync(CancellationToken.None)).Revision;
        var command = new AuthorizeCpuPresetFollowCommand(Guid.NewGuid(), revision, [binding], true)
        { ClientSessionId = setup.Handle.SessionId };
        Task<CommandResult> Execute(AuthorizeCpuPresetFollowCommand value, ClientIdentity? owner) =>
            setup.Runtime.ExecuteAsync(value with { OperationId = Guid.NewGuid() }, CancellationToken.None,
                owner?.ConnectionId ?? Guid.Empty, owner?.UserSid, owner);
        int writes = fixture.Provider.WriteCount;
        var gate = (SemaphoreSlim)typeof(AdaptiveAutomationStateStore).GetField("gate", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(setup.Store)!;
        using (var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5)))
        {
            await gate.WaitAsync(deadline.Token);
            try
            {
                using var cancelled = new CancellationTokenSource();
                var pending = setup.Runtime.ExecuteAsync(command with { OperationId = Guid.NewGuid() }, cancelled.Token,
                    fixture.Owner.ConnectionId, fixture.Owner.UserSid, fixture.Owner);
                while (setup.Runtime.Execution.IsIdle) await Task.Delay(5, deadline.Token);
                cancelled.Cancel();
                var stopped = await pending.WaitAsync(deadline.Token);
                Assert.AreEqual(ErrorCode.CancelledBeforeApply, stopped.Error!.Code);
                Assert.AreEqual(HardwareMutation.NoMutation, stopped.Mutation);
            }
            finally { gate.Release(); }
        }
        foreach (var invalid in new[] { command with { ClientSessionId = null }, command with { ClientSessionId = Guid.NewGuid() } })
            Assert.AreEqual(ErrorCode.UnauthorizedClient, (await Execute(invalid, fixture.Owner)).Error!.Code);
        foreach (var owner in new ClientIdentity?[] { null, fixture.Owner with { UserSid = "S-1-5-21-other" },
            fixture.Owner with { ProcessId = fixture.Owner.ProcessId + 1 },
            fixture.Owner with { ProcessCreationFileTimeUtc = fixture.Owner.ProcessCreationFileTimeUtc + 1 } })
            Assert.AreEqual(ErrorCode.UnauthorizedClient, (await Execute(command, owner)).Error!.Code);
        foreach (var invalid in new[]
        {
            command with { ConfigurationRevision = revision + 1 },
            command with { Bindings = [binding with { Revision = binding.Revision + 1 }] },
            command with { Bindings = [binding with { Field = CpuUnverifiedSubmissionField.OemSpptWatts }] },
            command with { Bindings = [binding with { Value = 61 }] }
        })
            Assert.AreEqual(ErrorCode.CancelledBeforeApply, (await Execute(invalid, fixture.Owner)).Error!.Code);
        Assert.AreEqual(writes, fixture.Provider.WriteCount);
        Assert.IsFalse(await HasCpuFollowPermission(setup.Runtime, fixture.Owner.UserSid, revision, binding));

        var result = await Execute(command, fixture.Owner);
        Assert.AreEqual(CommandState.Applied, result.State);
        Assert.AreEqual(HardwareMutation.NoMutation, result.Mutation);
        Assert.AreEqual(writes, fixture.Provider.WriteCount);
        Assert.IsTrue(await HasCpuFollowPermission(setup.Runtime, fixture.Owner.UserSid, revision, binding));
        Assert.IsFalse(await HasCpuFollowPermission(setup.Runtime, "S-1-5-21-other", revision, binding));
        Assert.IsFalse(await HasCpuFollowPermission(setup.Runtime, fixture.Owner.UserSid, revision + 1, binding));
        Assert.IsFalse(await HasCpuFollowPermission(setup.Runtime, fixture.Owner.UserSid, revision,
            binding with { Field = CpuUnverifiedSubmissionField.OemSpptWatts }));
        Assert.IsFalse(await HasCpuFollowPermission(setup.Runtime, fixture.Owner.UserSid, revision, binding with { Value = 61 }));
        Assert.AreEqual(CommandState.Applied, (await setup.Runtime.EndClientControlSessionAsync(Guid.NewGuid(),
            setup.Handle.SessionId, fixture.Owner, CancellationToken.None)).State);
        Assert.IsFalse(await HasCpuFollowPermission(setup.Runtime, fixture.Owner.UserSid, revision, binding));
        Assert.AreEqual(ErrorCode.CancelledBeforeApply, (await Execute(command, fixture.Owner)).Error!.Code);
        Assert.AreEqual(writes, fixture.Provider.WriteCount);
    }

    private static Task<bool> HasCpuFollowPermission(HomeServiceRuntime runtime, string owner, long revision,
        PresetSubmissionReference binding) => (Task<bool>)typeof(HomeServiceRuntime)
            .GetMethod("HasCpuFollowAuthorizationAsync", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(runtime, [owner, revision, binding, CancellationToken.None])!;
}
