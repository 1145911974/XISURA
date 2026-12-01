using System.Text.Json;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Errors;
using Jiaolong.Contracts.Models;
using Jiaolong.Service.Home;

namespace Jiaolong.Service.Tests;

public sealed partial class ClientSessionExitRecoveryTests
{
    [TestMethod]
    public async Task Automatic_cpu_submission_requires_exact_authorization_and_automatic_catalog()
    {
        using var fixture = new Fixture();
        var setup = await CreateCpuDispatchSetup(fixture);
        var request = CpuDispatchRequest(setup.Binding);
        async Task Denied(SubmitCpuSmuLimitCommand command, long? revision = null)
        {
            var result = await ExecutePreparedCpuDispatch(setup, fixture, command, revision: revision);
            Assert.AreNotEqual(CommandState.Applied, result.State);
            Assert.AreEqual(HardwareMutation.NoMutation, result.Mutation);
            Assert.AreEqual(0, setup.Provider.Writes);
        }

        Assert.AreEqual(CommandState.Applied, (await setup.Runtime.ExecuteAsync(
            new PublishPresetCatalogCommand(Guid.NewGuid(), 0, [setup.Page]) { ClientSessionId = setup.Handle.SessionId },
            CancellationToken.None, fixture.Owner.ConnectionId, fixture.Owner.UserSid, fixture.Owner)).State);
        await Denied(request);
        await AuthorizeCpuDispatch(setup, fixture);
        await Denied(request with { OperationId = Guid.NewGuid() });
        await PublishCpuDispatchPage(setup, HomeServiceRuntime.AutomaticCatalogOwner(fixture.Owner.UserSid));
        await Denied(CpuDispatchRequest(setup.Binding), setup.Revision + 1);
        await Denied(CpuDispatchRequest(setup.Binding with { Revision = setup.Binding.Revision + 1 }));
        await Denied(CpuDispatchRequest(setup.Binding with { Value = 56000 }));
        await Denied(CpuDispatchRequest(setup.Binding with { Field = CpuUnverifiedSubmissionField.SmuFastPptMilliwatts })
            with { Field = CpuSmuLimitField.FastPptMilliwatts });

        var authorizedRequest = CpuDispatchRequest(setup.Binding);
        var applied = await ExecutePreparedCpuDispatch(setup, fixture, authorizedRequest);
        Assert.AreEqual(CommandState.Applied, applied.State);
        Assert.AreEqual("SubmittedUnverified", applied.SubmissionStatus);
        Assert.AreEqual(1, setup.Provider.Writes);
        var saved = await setup.Provider.ReadSubmission(authorizedRequest.OperationId, CancellationToken.None);
        Assert.IsNotNull(saved);
        Assert.AreEqual(setup.Binding, saved.PresetSubmission);
        Assert.AreEqual(setup.Revision, saved.AutomaticConfigurationRevision);
        Assert.AreEqual("SubmittedUnverified", saved.Status);
    }

    [TestMethod]
    public async Task Cancelled_or_ended_session_cannot_dispatch_authorized_automatic_cpu_submission()
    {
        using var fixture = new Fixture();
        var setup = await CreateCpuDispatchSetup(fixture);
        await AuthorizeCpuDispatch(setup, fixture);
        await PublishCpuDispatchPage(setup, HomeServiceRuntime.AutomaticCatalogOwner(fixture.Owner.UserSid));
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();
        try
        {
            var result = await ExecutePreparedCpuDispatch(setup, fixture, CpuDispatchRequest(setup.Binding), cancelled.Token);
            Assert.AreNotEqual(CommandState.Applied, result.State);
        }
        catch (OperationCanceledException) when (cancelled.IsCancellationRequested) { }
        Assert.AreEqual(0, setup.Provider.Writes);
        Assert.AreEqual(CommandState.Applied, (await setup.Runtime.EndClientControlSessionAsync(Guid.NewGuid(),
            setup.Handle.SessionId, fixture.Owner, CancellationToken.None)).State);
        var ended = await ExecutePreparedCpuDispatch(setup, fixture, CpuDispatchRequest(setup.Binding));
        Assert.AreNotEqual(CommandState.Applied, ended.State);
        Assert.AreEqual(HardwareMutation.NoMutation, ended.Mutation);
        Assert.AreEqual(0, setup.Provider.Writes);
    }

    [TestMethod]
    public async Task Automatic_cpu_unknown_reply_keeps_pending_audit_and_blocks_redispatch()
    {
        using var fixture = new Fixture();
        var setup = await CreateCpuDispatchSetup(fixture, loseReply: true);
        await AuthorizeCpuDispatch(setup, fixture);
        await PublishCpuDispatchPage(setup, HomeServiceRuntime.AutomaticCatalogOwner(fixture.Owner.UserSid));
        var request = CpuDispatchRequest(setup.Binding);
        var lost = await ExecutePreparedCpuDispatch(setup, fixture, request);
        Assert.AreEqual(CommandState.RecoveryRequired, lost.State);
        Assert.AreEqual("Unknown", lost.SubmissionStatus);
        var saved = await setup.Provider.ReadSubmission(request.OperationId, CancellationToken.None);
        Assert.IsNotNull(saved);
        Assert.AreEqual("Unknown", saved.Status);
        Assert.AreEqual(setup.Handle.SessionId, saved.ClientSessionId);
        Assert.AreEqual(setup.Binding, saved.PresetSubmission);
        Assert.AreEqual(setup.Revision, saved.AutomaticConfigurationRevision);
        foreach (var retry in new[] { request, CpuDispatchRequest(setup.Binding) })
        {
            var result = await ExecutePreparedCpuDispatch(setup, fixture, retry);
            Assert.AreEqual(CommandState.RecoveryRequired, result.State);
        }
        Assert.AreEqual(1, setup.Provider.Writes);
        Assert.AreEqual(saved, await setup.Provider.ReadSubmission(request.OperationId, CancellationToken.None));
    }

    private sealed record CpuDispatchSetup(AdaptiveAutomationHardwareProvider Bridge, HomeServiceRuntime Runtime,
        ClientControlSessionHandle Handle, SmuSessionProvider Provider, long Revision,
        PresetSubmissionReference Binding, PagePresetEnvelope Page);

    [TestMethod]
    public async Task Automatic_cpu_follow_accepts_selected_performance_preset_from_another_target()
    {
        using var fixture = new Fixture();
        var setup = await CreateCpuDispatchSetup(fixture, selectedFromAnotherTarget: true);
        await AuthorizeCpuDispatch(setup, fixture);
        await PublishCpuDispatchPage(setup, HomeServiceRuntime.AutomaticCatalogOwner(fixture.Owner.UserSid));
        var request = CpuDispatchRequest(setup.Binding);
        var result = await ExecutePreparedCpuDispatch(setup, fixture, request, target: new(ControlModeId.Gaming, 2));
        Assert.AreEqual("SubmittedUnverified", result.SubmissionStatus);
        Assert.AreEqual(1, setup.Provider.Writes);
        var saved = await setup.Provider.ReadSubmission(request.OperationId, CancellationToken.None);
        Assert.AreEqual(setup.Binding, saved!.PresetSubmission);
    }

    private static async Task<CpuDispatchSetup> CreateCpuDispatchSetup(Fixture fixture, bool loseReply = false, bool selectedFromAnotherTarget = false)
    {
        var original = await SameModeRuntime(fixture);
        Assert.AreEqual(CommandState.Applied, (await original.Runtime.EndClientControlSessionAsync(Guid.NewGuid(),
            original.Handle.SessionId, fixture.Owner, CancellationToken.None)).State);
        var binding = new PresetSubmissionReference(new(ControlModeId.Office, 2), 7,
            CpuUnverifiedSubmissionField.SmuSlowPptMilliwatts, 55000);
        var page = new PagePresetEnvelope(PagePresetEnvelope.CurrentSchemaVersion, ControlPageId.Performance,
            binding.Key, "CPU follow dispatch", JsonSerializer.SerializeToElement(new {
                temperatureLimitC = 85, splWatts = 55, spptWatts = 65, acMaxFrequencyMhz = 3200, dcMaxFrequencyMhz = 2400,
                isBoostEnabled = true, windowsPowerSchemeId = Guid.NewGuid(), acMinActiveCoresPercent = (int?)null,
                dcMinActiveCoresPercent = (int?)null, negativeCurveOptimizer = (int?)null, advancedCpuTuning = (object?)null }), DateTimeOffset.UtcNow)
        { Revision = binding.Revision, CpuUnverifiedSubmissions = [new(binding.Field, binding.Value)] };
        var saved = await original.Store.ReadAsync(CancellationToken.None);
        var targetKey = selectedFromAnotherTarget
            ? saved.Configuration!.Presets.First(preset => preset.Key != binding.Key).Key : binding.Key;
        await original.Store.SetConfigurationAsync(saved.Configuration! with
        {
            Presets = saved.Configuration!.Presets.Select(preset => preset.Key == targetKey ? preset with
            {
                Pages = [page], Selections = [new(ControlPageId.Performance, true, binding.Key, binding.Revision)]
            } : preset).ToArray()
        }, CancellationToken.None, intent: AutomationConfigurationIntent.Enable, ownerSid: fixture.Owner.UserSid);
        var provider = new SmuSessionProvider(fixture.Provider, fixture.Root) { LoseReply = loseReply };
        var bridge = new AdaptiveAutomationHardwareProvider(provider, original.Store);
        var runtime = new HomeServiceRuntime(bridge, journal: fixture.Journal, requireClientSessions: true);
        await runtime.InitializeAsync(CancellationToken.None);
        var begun = await runtime.BeginClientControlSessionAsync(Guid.NewGuid(), fixture.Owner, CancellationToken.None);
        Assert.AreEqual(CommandState.Applied, begun.State);
        var handle = begun.ClientSession!;
        Assert.AreEqual(CommandState.Applied, (await runtime.ConfigureClientSessionExitAsync(Guid.NewGuid(),
            new(handle.SessionId, null), fixture.Owner, CancellationToken.None)).State);
        return new(bridge, runtime, handle, provider, (await original.Store.ReadAsync(CancellationToken.None)).Revision, binding, page);
    }

    private static async Task<CommandResult> ExecutePreparedCpuDispatch(CpuDispatchSetup setup, Fixture fixture,
        HardwareCommand command, CancellationToken token = default, long? revision = null, PresetKey? target = null)
    {
        var prepared = await setup.Runtime.PrepareCpuFollowTargetAsync(fixture.Owner.UserSid, revision ?? setup.Revision,
            target ?? setup.Binding.Key, token);
        if (prepared is null)
            return new(command.OperationId, CommandState.Rejected, null, RequiredUserAction.None,
                ServiceError.Create(ErrorCode.CancelledBeforeApply, command.OperationId, false), false) { Mutation = HardwareMutation.NoMutation };
        return await setup.Bridge.ExecuteAutomaticCpuFollowCommandAsync(setup.Runtime, command,
            prepared.Value.Intent, prepared.Value.Activation, token);
    }

    private static SubmitCpuSmuLimitCommand CpuDispatchRequest(PresetSubmissionReference binding) =>
        new(Guid.NewGuid(), CpuSmuLimitField.SlowPptMilliwatts, binding.Value, true) { PresetSubmission = binding };

    private static async Task AuthorizeCpuDispatch(CpuDispatchSetup setup, Fixture fixture) =>
        Assert.AreEqual(CommandState.Applied, (await setup.Runtime.ExecuteAsync(
            new AuthorizeCpuPresetFollowCommand(Guid.NewGuid(), setup.Revision, [setup.Binding], true)
            { ClientSessionId = setup.Handle.SessionId }, CancellationToken.None,
            fixture.Owner.ConnectionId, fixture.Owner.UserSid, fixture.Owner)).State);

    private static async Task PublishCpuDispatchPage(CpuDispatchSetup setup, string owner) =>
        Assert.AreEqual(CommandState.Applied, (await setup.Runtime.ExecuteAsync(
            new PublishPresetCatalogCommand(Guid.NewGuid(), setup.Runtime.Execution.Catalog.Revision(owner), [setup.Page]),
            CancellationToken.None, userSid: owner)).State);
}
