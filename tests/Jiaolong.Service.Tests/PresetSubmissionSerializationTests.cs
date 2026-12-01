using System.Text.Json;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;
using Jiaolong.Service.Home;

namespace Jiaolong.Service.Tests;

[TestClass]
public sealed class PresetSubmissionSerializationTests
{
    [TestMethod]
    public async Task Catalog_publication_waits_for_control_request_dispatch()
    {
        const string owner = "control-request-owner";
        var dispatched = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var coordinator = new ControlExecutionCoordinator(async (command, token, connection) =>
        {
            dispatched.TrySetResult();
            await release.Task.WaitAsync(token);
            return new(command.OperationId, CommandState.Applied, null, RequiredUserAction.None, null, false);
        }, (_, _) => Task.CompletedTask, () => Task.CompletedTask);
        var key = PresetKey.Create(ControlModeId.Gaming, 1);
        var preset = new PagePresetEnvelope(PagePresetEnvelope.CurrentSchemaVersion, ControlPageId.Performance, key, "test",
            JsonSerializer.SerializeToElement(new
            {
                temperatureLimitC = 85, splWatts = 55, spptWatts = 65,
                acMaxFrequencyMhz = 3200, dcMaxFrequencyMhz = 2400, isBoostEnabled = true,
                windowsPowerSchemeId = Guid.NewGuid(), acMinActiveCoresPercent = (int?)null,
                dcMinActiveCoresPercent = (int?)null, negativeCurveOptimizer = (int?)null,
                advancedCpuTuning = (object?)null
            }), DateTimeOffset.UtcNow) { Revision = 1 };
        Assert.AreEqual(CommandState.Applied, (await coordinator.ExecuteAsync(
            new PublishPresetCatalogCommand(Guid.NewGuid(), 0, [preset]), CancellationToken.None, owner: owner)).State);

        var id = Guid.NewGuid();
        var pending = coordinator.ExecuteAsync(new ApplyControlRequestCommand(id,
            new(id, 0, ControlOrigin.PresetUse, key.Mode, PerformanceMode.Turbo,
                [new(ControlPageId.Performance, true, key, 1)])), CancellationToken.None, owner: owner);
        Task<CommandResult>? publication = null;
        using var cancelledWait = new CancellationTokenSource();
        try
        {
            await dispatched.Task.WaitAsync(TimeSpan.FromSeconds(5));
            publication = coordinator.ExecuteAsync(new PublishPresetCatalogCommand(Guid.NewGuid(), 1,
                [preset with { Revision = 2 }]), CancellationToken.None, owner: owner);
            Assert.IsFalse(publication.IsCompleted, "Publication must wait until the in-flight preset dispatch finishes.");
            Assert.AreEqual(1L, coordinator.Catalog.Revision(owner));
            var cancelled = coordinator.ExecuteAsync(new PublishPresetCatalogCommand(Guid.NewGuid(), 1,
                [preset with { Revision = 2 }]), cancelledWait.Token, owner: owner);
            Assert.IsFalse(cancelled.IsCompleted);
            cancelledWait.Cancel();
            var cancelledResult = await cancelled.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.AreEqual(CommandState.Rejected, cancelledResult.State);
            Assert.AreEqual(HardwareMutation.NoMutation, cancelledResult.Mutation);
            Assert.AreEqual(1L, coordinator.Catalog.Revision(owner));
        }
        finally
        {
            release.TrySetResult();
            await pending.WaitAsync(TimeSpan.FromSeconds(5));
            if (publication is not null) await publication.WaitAsync(TimeSpan.FromSeconds(5));
        }
        Assert.AreEqual(CommandState.Applied, (await pending).State);
        Assert.AreEqual(CommandState.Applied, (await publication!).State);
        Assert.AreEqual(2L, coordinator.Catalog.Revision(owner));
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task Catalog_publication_waits_only_for_preset_bound_submission(bool bound)
    {
        const string owner = "preset-submission-owner";
        var dispatched = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        int writes = 0;
        var coordinator = new ControlExecutionCoordinator(async (command, token, connection) =>
        {
            Interlocked.Increment(ref writes);
            dispatched.TrySetResult();
            await release.Task.WaitAsync(token);
            return new(command.OperationId, CommandState.Applied, null, RequiredUserAction.None, null, false);
        }, (_, _) => Task.CompletedTask, () => Task.CompletedTask);
        var key = PresetKey.Create(ControlModeId.Gaming, 1);
        var field = CpuUnverifiedSubmissionField.SmuSlowPptMilliwatts;
        var preset = new PagePresetEnvelope(PagePresetEnvelope.CurrentSchemaVersion, ControlPageId.Performance, key, "test",
            JsonSerializer.SerializeToElement(new
            {
                temperatureLimitC = 85, splWatts = 55, spptWatts = 65,
                acMaxFrequencyMhz = 3200, dcMaxFrequencyMhz = 2400, isBoostEnabled = true,
                windowsPowerSchemeId = Guid.NewGuid(), acMinActiveCoresPercent = (int?)null,
                dcMinActiveCoresPercent = (int?)null, negativeCurveOptimizer = (int?)null,
                advancedCpuTuning = (object?)null
            }), DateTimeOffset.UtcNow)
        { Revision = 1, CpuUnverifiedSubmissions = [new(field, 55000)] };
        var initial = await coordinator.ExecuteAsync(new PublishPresetCatalogCommand(Guid.NewGuid(), 0, [preset]),
            CancellationToken.None, owner: owner);
        Assert.AreEqual(CommandState.Applied, initial.State);

        var submission = new SubmitCpuSmuLimitCommand(Guid.NewGuid(), CpuSmuLimitField.SlowPptMilliwatts, 55000, true)
        { PresetSubmission = bound ? new(key, 1, field, 55000) : null };
        var pending = coordinator.ExecuteAsync(submission, CancellationToken.None, owner: owner);
        Task<CommandResult>? publication = null;
        try
        {
            await dispatched.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.IsFalse(pending.IsCompleted);
            publication = coordinator.ExecuteAsync(new PublishPresetCatalogCommand(Guid.NewGuid(), 1,
                [preset with { Revision = 2 }]), CancellationToken.None, owner: owner);

            // ExecuteAsync reaches its first incomplete await before returning, so no timing delay is needed.
            Assert.AreEqual(!bound, publication.IsCompleted,
                "Only a submission carrying a preset binding must block catalog replacement during dispatch.");
            Assert.AreEqual(bound ? 1L : 2L, coordinator.Catalog.Revision(owner));
            Assert.AreEqual(1, writes, "Catalog publication must not dispatch hardware.");
        }
        finally
        {
            release.TrySetResult();
            await pending.WaitAsync(TimeSpan.FromSeconds(5));
            if (publication is not null) await publication.WaitAsync(TimeSpan.FromSeconds(5));
        }

        Assert.AreEqual(CommandState.Applied, (await pending).State);
        Assert.AreEqual(CommandState.Applied, (await publication!).State);
        Assert.AreEqual(2L, coordinator.Catalog.Revision(owner));
        Assert.AreEqual(1, writes);
    }
}
