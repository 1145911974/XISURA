using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;
using Jiaolong.Service.Home;
using Jiaolong.Service.Storage;

namespace Jiaolong.Service.Tests;

public sealed partial class ClientSessionExitRecoveryTests
{
    [TestMethod]
    public async Task Preset_submission_requires_exact_published_owner_revision_and_value()
    {
        using var fixture = new Fixture();
        var provider = new SmuSessionProvider(fixture.Provider, fixture.Root);
        var runtime = new HomeServiceRuntime(provider, journal: fixture.Journal, requireClientSessions: true);
        await runtime.InitializeAsync(CancellationToken.None);
        var begun = await runtime.BeginClientControlSessionAsync(Guid.NewGuid(), fixture.Owner, CancellationToken.None);
        var handle = begun.ClientSession!;
        await runtime.ConfigureClientSessionExitAsync(Guid.NewGuid(), new(handle.SessionId, null), fixture.Owner, CancellationToken.None);
        var key = PresetKey.Create(ControlModeId.Gaming, 1);
        var field = CpuUnverifiedSubmissionField.SmuSlowPptMilliwatts;
        var preset = new PagePresetEnvelope(PagePresetEnvelope.CurrentSchemaVersion, ControlPageId.Performance, key, "test",
            System.Text.Json.JsonSerializer.SerializeToElement(new { temperatureLimitC = 85, splWatts = 55, spptWatts = 65,
                acMaxFrequencyMhz = 3200, dcMaxFrequencyMhz = 2400, isBoostEnabled = true,
                windowsPowerSchemeId = Guid.NewGuid(), acMinActiveCoresPercent = (int?)null, dcMinActiveCoresPercent = (int?)null,
                negativeCurveOptimizer = (int?)null, advancedCpuTuning = (object?)null }), DateTimeOffset.UtcNow)
        { Revision = 1, CpuUnverifiedSubmissions = [new(field, 55000)] };
        Task<CommandResult> Write(HardwareCommand command) => runtime.ExecuteAsync(command with { ClientSessionId = handle.SessionId },
            CancellationToken.None, fixture.Owner.ConnectionId, fixture.Owner.UserSid, fixture.Owner);
        Assert.AreEqual(CommandState.Applied, (await Write(new PublishPresetCatalogCommand(Guid.NewGuid(), 0, [preset]))).State);
        SubmitCpuSmuLimitCommand Request(long revision, int value) => new(Guid.NewGuid(), CpuSmuLimitField.SlowPptMilliwatts, value, true)
        { PresetSubmission = new(key, revision, field, value) };
        foreach (var request in new[] { Request(2, 55000), Request(1, 56000) })
        {
            var denied = await Write(request);
            Assert.AreEqual(CommandState.Rejected, denied.State);
            Assert.AreEqual(HardwareMutation.NoMutation, denied.Mutation);
        }
        Assert.AreEqual(0, provider.Writes);
        var valid = Request(1, 55000);
        Assert.AreEqual("SubmittedUnverified", (await Write(valid)).SubmissionStatus);
        var saved = await new AtomicJsonStore(Path.Combine(fixture.Root, "cpu-smu-submissions"), valid.OperationId.ToString("N") + ".json")
            .ReadAsync<CpuSmuSubmission>(CancellationToken.None);
        Assert.AreEqual(valid.PresetSubmission, saved!.PresetSubmission);
        Assert.IsNull(saved.AutomaticConfigurationRevision, "Manual submissions cannot inherit an automatic configuration revision.");
        Assert.AreEqual(1, provider.Writes);
    }

    [TestMethod]
    public async Task Smu_alias_and_recoverable_fields_cannot_take_conflicting_ownership_in_either_order()
    {
        foreach (bool fast in new[] { true, false })
        {
            using var fixture = new Fixture();
            fixture.Provider.DirectLimitsEnabled = true;
            var handle = await fixture.Begin(null);
            var advanced = fast ? new AdvancedCpuTuningPlan(PptWatts: 55) : new AdvancedCpuTuningPlan(TdcCurrentMilliamps: 90000);
            var plan = new CpuTuningPlan(null, null, null, null, null, null, null, null) { Advanced = advanced };
            Assert.AreEqual(CommandState.Applied, (await fixture.Write(new SetCpuTuningCommand(Guid.NewGuid(), plan, true), handle)).State);
            int writes = fixture.Provider.WriteCount;
            var submission = new SubmitCpuSmuLimitCommand(Guid.NewGuid(), fast ? CpuSmuLimitField.FastPptMilliwatts : CpuSmuLimitField.VrmMilliamps,
                fast ? 55000 : 90000, true);
            var result = await fixture.Write(submission, handle);
            Assert.AreEqual(CommandState.Rejected, result.State);
            Assert.AreEqual(HardwareMutation.NoMutation, result.Mutation);
            Assert.AreEqual(writes, fixture.Provider.WriteCount);
            Assert.AreEqual(CommandState.Applied, (await fixture.End(handle)).State);
            Assert.AreEqual(120.125, fixture.Provider.DirectPpt);
            Assert.AreEqual(108000, fixture.Provider.DirectTdc);
        }

        using var second = new Fixture();
        second.Provider.DirectLimitsEnabled = true;
        var provider = new SmuSessionProvider(second.Provider, second.Root);
        var runtime = new HomeServiceRuntime(provider, journal: second.Journal, requireClientSessions: true);
        await runtime.InitializeAsync(CancellationToken.None);
        var begun = await runtime.BeginClientControlSessionAsync(Guid.NewGuid(), second.Owner, CancellationToken.None);
        var session = begun.ClientSession!;
        await runtime.ConfigureClientSessionExitAsync(Guid.NewGuid(), new(session.SessionId, null), second.Owner, CancellationToken.None);
        Task<CommandResult> Write(HardwareCommand command) => runtime.ExecuteAsync(command with { ClientSessionId = session.SessionId },
            CancellationToken.None, second.Owner.ConnectionId, second.Owner.UserSid, second.Owner);
        Assert.AreEqual(CommandState.Applied, (await Write(new SubmitCpuSmuLimitCommand(Guid.NewGuid(), CpuSmuLimitField.FastPptMilliwatts, 55000, true))).State);
        var ppt = new CpuTuningPlan(null, null, null, null, null, null, null, null) { Advanced = new(PptWatts: 55) };
        var rejected = await Write(new SetCpuTuningCommand(Guid.NewGuid(), ppt, true));
        Assert.AreEqual(CommandState.Rejected, rejected.State);
        Assert.AreEqual(HardwareMutation.NoMutation, rejected.Mutation);
        var id = Guid.NewGuid();
        var lighting = new ApplyControlRequestCommand(id, new(id, 0, ControlOrigin.PresetUse, ControlModeId.Turbo,
            PerformanceMode.Turbo, [new(ControlPageId.Lighting, true, PresetKey.Create(ControlModeId.Turbo, 1), 1)]));
        var ordinary = await Write(lighting);
        Assert.AreEqual("smuSubmissionRecoveryOwnershipConflict", ordinary.Error?.Details.GetValueOrDefault("reason"));
        id = Guid.NewGuid();
        var gpuFollow = new ApplyControlRequestCommand(id, new(id, 0, ControlOrigin.ModeFollow, ControlModeId.Turbo,
            PerformanceMode.Turbo, [new(ControlPageId.Gpu, true, PresetKey.Create(ControlModeId.Turbo, 1), 1)]));
        var independent = await Write(gpuFollow);
        Assert.AreNotEqual("smuSubmissionRecoveryOwnershipConflict", independent.Error?.Details.GetValueOrDefault("reason"));
        Assert.AreEqual(1, provider.Writes);
    }

    [TestMethod]
    public async Task Smu_submission_requires_active_authenticated_manual_session_and_retains_audit_after_exit()
    {
        using var fixture = new Fixture();
        var provider = new SmuSessionProvider(fixture.Provider, fixture.Root);
        var runtime = new HomeServiceRuntime(provider, journal: fixture.Journal, requireClientSessions: true);
        await runtime.InitializeAsync(CancellationToken.None);
        SubmitCpuSmuLimitCommand Request(Guid? session) => new(Guid.NewGuid(), CpuSmuLimitField.SlowPptMilliwatts, 55000, true)
            { ClientSessionId = session };
        Assert.AreEqual(CommandState.Rejected, (await runtime.ExecuteAsync(Request(null), CancellationToken.None,
            fixture.Owner.ConnectionId, fixture.Owner.UserSid, fixture.Owner)).State);
        var begun = await runtime.BeginClientControlSessionAsync(Guid.NewGuid(), fixture.Owner, CancellationToken.None);
        Assert.AreEqual(CommandState.Applied, begun.State);
        var handle = begun.ClientSession!;
        Assert.AreEqual(CommandState.Applied, (await runtime.ConfigureClientSessionExitAsync(Guid.NewGuid(),
            new(handle.SessionId, null), fixture.Owner, CancellationToken.None)).State);
        Assert.AreEqual(CommandState.Rejected, (await runtime.ExecuteAsync(Request(handle.SessionId), CancellationToken.None,
            fixture.Owner.ConnectionId, fixture.Owner.UserSid)).State);
        Assert.AreEqual(CommandState.Rejected, (await runtime.ExecuteAsync(Request(handle.SessionId), CancellationToken.None,
            fixture.Owner.ConnectionId, HomeServiceRuntime.AutomaticCatalogOwner(fixture.Owner.UserSid))).State);
        Assert.AreEqual(0, provider.Writes);
        Assert.IsFalse(Directory.Exists(Path.Combine(fixture.Root, "cpu-smu-submissions")));

        var request = Request(handle.SessionId);
        var result = await runtime.ExecuteAsync(request, CancellationToken.None, fixture.Owner.ConnectionId,
            fixture.Owner.UserSid, fixture.Owner);
        Assert.AreEqual(CommandState.Applied, result.State, result.Error?.Code.ToString());
        Assert.AreEqual("SubmittedUnverified", result.SubmissionStatus);
        Assert.AreEqual("Unavailable", result.RestorationStatus);
        var saved = await provider.ReadSubmission(request.OperationId, CancellationToken.None);
        Assert.AreEqual("SubmittedUnverified", saved!.Status);
        Assert.AreEqual(handle.SessionId, saved.ClientSessionId);
        Assert.AreEqual(runtime.SessionId, saved.ServiceSessionId);
        Assert.AreEqual(fixture.Owner.UserSid, saved.OwnerSid);
        Assert.AreEqual(1, provider.Writes);
        var journal = await fixture.Journal.ReadAsync(CancellationToken.None);
        Assert.IsFalse(journal.Current!.Fields.Keys.Any(key => key.Contains("slowPpt", StringComparison.OrdinalIgnoreCase)));
        Assert.AreEqual(CommandState.Applied, (await runtime.EndClientControlSessionAsync(Guid.NewGuid(),
            handle.SessionId, fixture.Owner, CancellationToken.None)).State);
        Assert.AreEqual(1, provider.Writes, "Exit must not invent an SMU baseline or inverse write.");
        Assert.AreEqual(saved, await provider.ReadSubmission(request.OperationId, CancellationToken.None));
        Assert.AreNotEqual(CommandState.Applied, (await runtime.ExecuteAsync(Request(handle.SessionId), CancellationToken.None,
            fixture.Owner.ConnectionId, fixture.Owner.UserSid, fixture.Owner)).State);
        Assert.AreEqual(1, provider.Writes);
    }

    [TestMethod]
    public async Task Smu_lost_reply_blocks_related_runtime_writes_without_redispatch()
    {
        using var fixture = new Fixture();
        var provider = new SmuSessionProvider(fixture.Provider, fixture.Root) { LoseReply = true };
        var runtime = new HomeServiceRuntime(provider, journal: fixture.Journal, requireClientSessions: true);
        await runtime.InitializeAsync(CancellationToken.None);
        var begun = await runtime.BeginClientControlSessionAsync(Guid.NewGuid(), fixture.Owner, CancellationToken.None);
        Assert.AreEqual(CommandState.Applied, begun.State);
        var handle = begun.ClientSession!;
        Assert.AreEqual(CommandState.Applied, (await runtime.ConfigureClientSessionExitAsync(Guid.NewGuid(),
            new(handle.SessionId, null), fixture.Owner, CancellationToken.None)).State);
        Task<CommandResult> Write(HardwareCommand command) => runtime.ExecuteAsync(command with { ClientSessionId = handle.SessionId },
            CancellationToken.None, fixture.Owner.ConnectionId, fixture.Owner.UserSid, fixture.Owner);
        var first = new SubmitCpuSmuLimitCommand(Guid.NewGuid(), CpuSmuLimitField.SlowPptMilliwatts, 55000, true);
        var lost = await Write(first);
        Assert.AreEqual(CommandState.RecoveryRequired, lost.State);
        Assert.AreEqual("Unknown", lost.SubmissionStatus);
        Assert.AreEqual("Unknown", (await provider.ReadSubmission(first.OperationId, CancellationToken.None))!.Status);
        var id = Guid.NewGuid();
        HardwareCommand[] commands = [first with { OperationId = Guid.NewGuid() },
            new SubmitCpuOemLimitCommand(Guid.NewGuid(), CpuOemLimitField.SplWatts, 55, true),
            new SetCpuTuningCommand(Guid.NewGuid(), CpuPlan(4600, -5), true),
            new SetPerformanceModeCommand(Guid.NewGuid(), PerformanceMode.Turbo),
            new ApplyControlRequestCommand(id, new(id, 0, ControlOrigin.PresetUse, ControlModeId.Turbo, PerformanceMode.Turbo, []))];
        foreach (var command in commands)
        {
            var result = await Write(command);
            Assert.AreEqual(CommandState.RecoveryRequired, result.State, command.GetType().Name);
            Assert.AreEqual(HardwareMutation.NoMutation, result.Mutation);
        }
        Assert.AreEqual(1, provider.Writes);
        Assert.AreEqual(0, fixture.Provider.WriteCount);
    }

    private sealed class SmuSessionProvider(Provider inner, string root) : IHomeHardwareProvider
    {
        public int Writes { get; private set; }
        public bool LoseReply { get; set; }
        public Task<CpuSmuSubmission?> ReadSubmission(Guid operationId, CancellationToken token) =>
            new AtomicJsonStore(Path.Combine(root, "cpu-smu-submissions"), operationId.ToString("N") + ".json")
                .ReadAsync<CpuSmuSubmission>(token);
        public async Task<HomeHardwareState> DiagnoseAsync(CancellationToken token)
        {
            var state = await inner.DiagnoseAsync(token);
            return state with { Capabilities = state.Capabilities with
                { Items = [.. state.Capabilities.Items, new("cpuTuning", CapabilityState.Available, null)] } };
        }
        public Task<HomeHardwareState> ReinitializeAsync(CancellationToken token) => DiagnoseAsync(token);
        public Task<HardwareSnapshot> ReadTelemetryAsync(CancellationToken token) => inner.ReadTelemetryAsync(token);
        public Task<HomeControlState> ReadControlsAsync(CancellationToken token) => inner.ReadControlsAsync(token);
        public Task<HomeControlState> ReadControlBaselineAsync(CancellationToken token, bool includeCpuAdvanced = false) => inner.ReadControlBaselineAsync(token, includeCpuAdvanced);
        public Task<string?> ReadDeviceRecoveryKeyAsync(HardwareIdentity identity, CancellationToken token) => inner.ReadDeviceRecoveryKeyAsync(identity, token);
        public async Task<CommandResult> ExecuteAsync(HardwareCommand command, CancellationToken token)
        {
            if (command is not SubmitCpuSmuLimitCommand smu) return await inner.ExecuteAsync(command, token);
            if (smu.Field is CpuSmuLimitField.OcEnabled or CpuSmuLimitField.OcClockMhz or CpuSmuLimitField.OcVoltageMillivolts)
            {
                var oc = await new AtomicJsonStore(Path.Combine(root, CpuOcOwnershipGuard.DirectoryName), smu.OperationId.ToString("N") + ".json")
                    .ReadAsync<CpuOcSubmissionEvidence>(token);
                Assert.IsNotNull(oc);
                Assert.AreEqual("Pending", oc.Status);
                Assert.AreEqual(smu.Value, oc.Value);
                Assert.AreEqual(oc, await new AtomicJsonStore(root, CpuOcOwnershipGuard.IndexName).ReadAsync<CpuOcSubmissionEvidence>(token));
                Writes++;
                if (LoseReply) throw new IOException("reply lost");
                return new(command.OperationId, CommandState.Applied, null, RequiredUserAction.None, null, false)
                    { Mutation = HardwareMutation.Changed };
            }
            var pending = await ReadSubmission(smu.OperationId, token);
            Assert.IsNotNull(pending);
            Assert.AreEqual("Pending", pending.Status);
            Assert.AreEqual(smu.Field, pending.Field);
            Assert.AreEqual(smu.Value, pending.Value);
            var index = await new AtomicJsonStore(root, "cpu-smu-submission-index.json").ReadAsync<CpuSmuSubmission>(token);
            Assert.AreEqual(pending, index, "Both durable records must precede provider dispatch.");
            Writes++;
            if (LoseReply) throw new IOException("reply lost");
            return new(command.OperationId, CommandState.Applied, null, RequiredUserAction.None, null, false)
                { Mutation = HardwareMutation.Changed };
        }
    }
}
