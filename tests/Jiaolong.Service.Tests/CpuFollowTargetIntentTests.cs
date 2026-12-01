using System.Text.Json;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Errors;
using Jiaolong.Contracts.Models;

namespace Jiaolong.Service.Tests;

public sealed partial class ClientSessionExitRecoveryTests
{
    [TestMethod]
    public async Task Cpu_follow_target_intent_isolates_other_authorized_targets_and_exact_fields()
    {
        using var fixture = new Fixture();
        var setup = await SameModeRuntime(fixture);
        var saved = await setup.Store.ReadAsync(CancellationToken.None);
        var targets = saved.Configuration!.Presets.Take(2).ToArray();
        Assert.AreEqual(2, targets.Length);
        PresetSubmissionReference Binding(PresetKey key) => new(key, 7, CpuUnverifiedSubmissionField.OemSplWatts, 60);
        var first = Binding(targets[0].Key);
        var second = Binding(targets[1].Key);
        await setup.Store.SetConfigurationAsync(saved.Configuration with
        {
            Presets = saved.Configuration.Presets.Select(preset =>
            {
                var binding = Binding(preset.Key);
                var page = new PagePresetEnvelope(PagePresetEnvelope.CurrentSchemaVersion, ControlPageId.Performance,
                    binding.Key, "CPU follow", JsonSerializer.SerializeToElement(new { }), DateTimeOffset.UtcNow)
                { Revision = binding.Revision, CpuUnverifiedSubmissions = [new(binding.Field, binding.Value)] };
                return preset with { Pages = [page], Selections = [new(ControlPageId.Performance, true, binding.Key, binding.Revision)] };
            }).ToArray()
        }, CancellationToken.None, ownerSid: fixture.Owner.UserSid);
        var revision = (await setup.Store.ReadAsync(CancellationToken.None)).Revision;
        var intent = await setup.Store.SelectCpuFollowTargetAsync(fixture.Owner.UserSid, revision, first.Key, CancellationToken.None);
        Assert.IsNotNull(intent);
        int calls = 0;
        async Task<CommandResult> Send(PresetSubmissionReference binding, bool authorized = true)
        {
            var command = new SubmitCpuOemLimitCommand(Guid.NewGuid(), CpuOemLimitField.SplWatts, binding.Value, true)
                { PresetSubmission = binding };
            return await setup.Store.WithCpuFollowTargetAsync(command, intent, binding, () => authorized, () =>
            {
                calls++;
                return Task.FromResult(new CommandResult(command.OperationId, CommandState.Applied, null, RequiredUserAction.None, null, false));
            }, CancellationToken.None);
        }
        Assert.AreEqual(CommandState.Rejected, (await Send(second)).State);
        Assert.AreEqual(CommandState.Rejected, (await Send(first with { Value = 61 })).State);
        Assert.AreEqual(CommandState.Rejected, (await Send(first, false)).State);
        Assert.AreEqual(0, calls);
        Assert.AreEqual(CommandState.Applied, (await Send(first)).State);
        Assert.AreEqual(1, calls);
        await setup.Store.SelectCpuFollowTargetAsync(fixture.Owner.UserSid, revision, second.Key, CancellationToken.None);
        Assert.AreEqual(CommandState.Rejected, (await Send(first)).State);
        Assert.AreEqual(1, calls);
    }

    [TestMethod]
    public async Task Cpu_follow_target_selection_rejects_wrong_owner_stale_revision_and_stopped_configuration()
    {
        using var fixture = new Fixture();
        var setup = await SameModeRuntime(fixture);
        var saved = await setup.Store.ReadAsync(CancellationToken.None);
        var target = saved.Configuration!.Presets[0].Key;
        Assert.IsNull(await setup.Store.SelectCpuFollowTargetAsync("other-owner", saved.Revision, target, CancellationToken.None));
        Assert.IsNull(await setup.Store.SelectCpuFollowTargetAsync(fixture.Owner.UserSid, saved.Revision - 1, target, CancellationToken.None));
        Assert.IsNotNull(await setup.Store.SelectCpuFollowTargetAsync(fixture.Owner.UserSid, saved.Revision, target, CancellationToken.None));
        await setup.Store.MarkManualModeChangeAsync(DateTimeOffset.UtcNow, true, CancellationToken.None);
        var stopped = await setup.Store.ReadAsync(CancellationToken.None);
        Assert.IsNull(await setup.Store.SelectCpuFollowTargetAsync(fixture.Owner.UserSid, stopped.Revision, target, CancellationToken.None));
    }
}
