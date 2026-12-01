using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Errors;
using Jiaolong.Contracts.Models;
using Jiaolong.Service.Home;

namespace Jiaolong.Service.Tests;

public sealed partial class ClientSessionExitRecoveryTests
{
    [TestMethod]
    public async Task Ambiguous_oc_values_are_rejected_before_evidence_or_provider_dispatch()
    {
        using var fixture = new Fixture();
        var provider = new SmuSessionProvider(fixture.Provider, fixture.Root);
        var runtime = new HomeServiceRuntime(provider, journal: fixture.Journal, requireClientSessions: true);
        await runtime.InitializeAsync(CancellationToken.None);
        var begun = await runtime.BeginClientControlSessionAsync(Guid.NewGuid(), fixture.Owner, CancellationToken.None);
        var handle = begun.ClientSession!;
        Assert.AreEqual(CommandState.Applied, (await runtime.ConfigureClientSessionExitAsync(Guid.NewGuid(),
            new(handle.SessionId, null), fixture.Owner, CancellationToken.None)).State);
        foreach (var (field, value) in new[] { (CpuSmuLimitField.OcClockMhz, 3800),
            (CpuSmuLimitField.OcClockOffsetMhz, -100), (CpuSmuLimitField.OcVoltageMillivolts, 1000) })
        {
            var result = await runtime.ExecuteAsync(new SubmitCpuSmuLimitCommand(Guid.NewGuid(), field, value, true)
                { ClientSessionId = handle.SessionId }, CancellationToken.None, fixture.Owner.ConnectionId, fixture.Owner.UserSid, fixture.Owner);
            Assert.AreEqual(CommandState.Rejected, result.State, field.ToString());
            Assert.AreEqual(HardwareMutation.NoMutation, result.Mutation);
            Assert.AreEqual(field == CpuSmuLimitField.OcVoltageMillivolts ? "ocVoltageFieldSemanticsUncertain" : "ocClockFieldSemanticsUncertain",
                result.Error?.Details.GetValueOrDefault("reason"));
            Assert.AreEqual(0, provider.Writes);
            Assert.IsFalse(Directory.Exists(Path.Combine(fixture.Root, CpuOcOwnershipGuard.DirectoryName)));
        }
    }

    [TestMethod]
    public async Task Manual_oc_candidate_refuses_dynamic_or_unreadable_exit_baseline_before_dispatch()
    {
        foreach (string scenario in new[] { "gradient", "unknownLight", "strongCooling" })
        {
            using var fixture = new Fixture();
            if (scenario == "gradient") fixture.Provider.SetExternalLight(Fixture.OriginalLight with { Effect = "Gradient" });
            if (scenario == "unknownLight") fixture.Provider.ReadBaselineOverride = controls => controls with { KeyboardLighting = null };
            if (scenario == "strongCooling") fixture.Provider.FirmwareStrongCooling = true;
            var provider = new SmuSessionProvider(fixture.Provider, fixture.Root);
            var runtime = new HomeServiceRuntime(provider, journal: fixture.Journal, requireClientSessions: true);
            await runtime.InitializeAsync(CancellationToken.None);
            var begun = await runtime.BeginClientControlSessionAsync(Guid.NewGuid(), fixture.Owner, CancellationToken.None);
            Assert.AreEqual(CommandState.Applied, begun.State);
            var handle = begun.ClientSession!;
            Assert.AreEqual(CommandState.Applied, (await runtime.ConfigureClientSessionExitAsync(Guid.NewGuid(),
                new(handle.SessionId, null), fixture.Owner, CancellationToken.None)).State);
            var result = await runtime.ExecuteAsync(new SubmitCpuSmuLimitCommand(Guid.NewGuid(), CpuSmuLimitField.OcEnabled, 1, true)
                { ClientSessionId = handle.SessionId }, CancellationToken.None, fixture.Owner.ConnectionId, fixture.Owner.UserSid, fixture.Owner);
            Assert.AreNotEqual(CommandState.Applied, result.State, scenario);
            Assert.AreEqual(HardwareMutation.NoMutation, result.Mutation, scenario);
            Assert.AreEqual(0, provider.Writes, scenario);
        }
    }

    [TestMethod]
    public async Task Manual_oc_candidate_supported_fields_exit_and_reopen_preserve_unverified_oc_without_replay()
    {
        foreach (string scenario in new[] { "normal", "lostReply", "indexMismatch" })
        {
        using var fixture = new Fixture();
        var provider = new SmuSessionProvider(fixture.Provider, fixture.Root);
        var runtime = new HomeServiceRuntime(provider, journal: fixture.Journal, requireClientSessions: true);
        await runtime.InitializeAsync(CancellationToken.None);
        var begun = await runtime.BeginClientControlSessionAsync(Guid.NewGuid(), fixture.Owner, CancellationToken.None);
        var handle = begun.ClientSession!;
        Assert.AreEqual(CommandState.Applied, (await runtime.ConfigureClientSessionExitAsync(Guid.NewGuid(),
            new(handle.SessionId, null), fixture.Owner, CancellationToken.None)).State);
        Guid lastOperationId = Guid.Empty;
        foreach (var (field, value) in new[] { (CpuSmuLimitField.OcEnabled, 1), (CpuSmuLimitField.OcClockMhz, 3800),
            (CpuSmuLimitField.OcEnabled, 0) })
        {
            provider.LoseReply = scenario == "lostReply" && field == CpuSmuLimitField.OcEnabled && value == 0;
            var result = await runtime.ExecuteAsync(new SubmitCpuSmuLimitCommand(lastOperationId = Guid.NewGuid(), field, value, true)
                { ClientSessionId = handle.SessionId }, CancellationToken.None, fixture.Owner.ConnectionId, fixture.Owner.UserSid, fixture.Owner);
            if (field == CpuSmuLimitField.OcClockMhz)
            {
                Assert.AreEqual(CommandState.Rejected, result.State);
                Assert.AreEqual("ocClockFieldSemanticsUncertain", result.Error?.Details.GetValueOrDefault("reason"));
                Assert.AreEqual(HardwareMutation.NoMutation, result.Mutation);
                Assert.AreEqual(1, provider.Writes);
                continue;
            }
            Assert.AreEqual(provider.LoseReply ? "Unknown" : "SubmittedUnverified", result.SubmissionStatus);
            Assert.AreEqual("Unavailable", result.RestorationStatus);
        }
        Assert.AreEqual(2, provider.Writes);
        provider.LoseReply = false;
        if (scenario == "indexMismatch")
        {
            string record = Path.Combine(fixture.Root, CpuOcOwnershipGuard.DirectoryName, lastOperationId.ToString("N") + ".json");
            await File.WriteAllTextAsync(record, (await File.ReadAllTextAsync(record)).Replace("SubmittedUnverified", "Unknown", StringComparison.Ordinal));
            async Task<CommandResult> Send(HardwareCommand command) => await runtime.ExecuteAsync(command with { ClientSessionId = handle.SessionId },
                CancellationToken.None, fixture.Owner.ConnectionId, fixture.Owner.UserSid, fixture.Owner);
            var inspected = await Send(new InspectRestrictedOcExitCommand(Guid.NewGuid(), false));
            Assert.AreEqual(CommandState.Applied, inspected.State);
            Assert.IsNotNull(inspected.RestrictedOcExitPreview);
            Assert.AreEqual(CommandState.Applied, (await Send(new ConfirmRestrictedOcExitCommand(Guid.NewGuid(),
                inspected.RestrictedOcExitPreview.ChallengeId, false, true))).State);
        }
        var exit = await runtime.EndClientControlSessionAsync(Guid.NewGuid(), handle.SessionId, fixture.Owner, CancellationToken.None);
        Assert.AreEqual(CommandState.Applied, exit.State, exit.Error?.Details.GetValueOrDefault("clientSessionExit"));
        Assert.AreEqual("CpuOcUnverifiedRetained", exit.RestorationStatus);
        Assert.AreEqual(2, provider.Writes, "Exit cannot invent OC restoration or resubmit it.");
        var reopened = await runtime.BeginClientControlSessionAsync(Guid.NewGuid(),
            fixture.Owner with { ProcessId = 43, ConnectionId = Guid.NewGuid() }, CancellationToken.None);
        Assert.AreEqual(CommandState.Applied, reopened.State);
        Assert.AreEqual(2, provider.Writes);
        }
    }

    [TestMethod]
    public async Task Oc_submission_rejects_missing_exit_plan_with_existing_backup()
    {
        using var fixture = new Fixture();
        var provider = new SmuSessionProvider(fixture.Provider, fixture.Root);
        var runtime = new HomeServiceRuntime(provider, journal: fixture.Journal, requireClientSessions: true);
        await runtime.InitializeAsync(CancellationToken.None);
        var begun = await runtime.BeginClientControlSessionAsync(Guid.NewGuid(), fixture.Owner, CancellationToken.None);
        var handle = begun.ClientSession!;
        Assert.AreEqual(CommandState.Applied, (await runtime.ConfigureClientSessionExitAsync(Guid.NewGuid(),
            new(handle.SessionId, null), fixture.Owner, CancellationToken.None)).State);
        var backup = Path.Combine(fixture.Root, "client-session-recovery.json.1.bak");
        await File.WriteAllTextAsync(backup, "retained evidence");
        var result = await runtime.ExecuteAsync(new SubmitCpuSmuLimitCommand(Guid.NewGuid(), CpuSmuLimitField.OcEnabled, 1, true)
            { ClientSessionId = handle.SessionId }, CancellationToken.None, fixture.Owner.ConnectionId, fixture.Owner.UserSid, fixture.Owner);
        Assert.AreNotEqual(CommandState.Applied, result.State);
        Assert.AreEqual(HardwareMutation.NoMutation, result.Mutation);
        Assert.AreEqual(0, provider.Writes);
        Assert.AreEqual("retained evidence", await File.ReadAllTextAsync(backup));
    }

    [TestMethod]
    public async Task Manual_oc_session_allows_own_fields_and_preserves_pending_before_provider()
    {
        using var fixture = new Fixture();
        var provider = new SmuSessionProvider(fixture.Provider, fixture.Root);
        var runtime = new HomeServiceRuntime(provider, journal: fixture.Journal, requireClientSessions: true);
        await runtime.InitializeAsync(CancellationToken.None);
        var begun = await runtime.BeginClientControlSessionAsync(Guid.NewGuid(), fixture.Owner, CancellationToken.None);
        Assert.AreEqual(CommandState.Applied, begun.State);
        var handle = begun.ClientSession!;
        Assert.AreEqual(CommandState.Applied, (await runtime.ConfigureClientSessionExitAsync(Guid.NewGuid(), new(handle.SessionId, null), fixture.Owner, CancellationToken.None)).State);
        Task<CommandResult> Write(SubmitCpuSmuLimitCommand command) => runtime.ExecuteAsync(command with { ClientSessionId = handle.SessionId },
            CancellationToken.None, fixture.Owner.ConnectionId, fixture.Owner.UserSid, fixture.Owner);
        foreach (var item in new[] { (CpuSmuLimitField.OcEnabled, 1), (CpuSmuLimitField.OcClockMhz, 3800), (CpuSmuLimitField.OcEnabled, 0) })
        {
            var result = await Write(new(Guid.NewGuid(), item.Item1, item.Item2, true));
            if (item.Item1 == CpuSmuLimitField.OcClockMhz)
            {
                Assert.AreEqual(CommandState.Rejected, result.State);
                Assert.AreEqual("ocClockFieldSemanticsUncertain", result.Error?.Details.GetValueOrDefault("reason"));
                Assert.AreEqual(HardwareMutation.NoMutation, result.Mutation);
                Assert.AreEqual(1, provider.Writes);
                continue;
            }
            Assert.AreEqual("SubmittedUnverified", result.SubmissionStatus, result.Error?.Code.ToString());
            Assert.AreEqual("Unavailable", result.RestorationStatus);
        }
        Assert.AreEqual(2, provider.Writes);
        var invalid = await Write(new(Guid.NewGuid(), CpuSmuLimitField.OcVoltageMillivolts, 1001, true));
        Assert.AreNotEqual(CommandState.Applied, invalid.State);
        Assert.AreEqual(HardwareMutation.NoMutation, invalid.Mutation);
        Assert.AreEqual(2, provider.Writes);
    }

    [TestMethod]
    public void Oc_submission_requires_explicit_manual_confirmation_and_valid_units()
    {
        Assert.IsNull(CommandValidation.Validate(new SubmitCpuSmuLimitCommand(Guid.NewGuid(), CpuSmuLimitField.OcEnabled, 1, true)));
        foreach (var command in new[] {
            new SubmitCpuSmuLimitCommand(Guid.NewGuid(), CpuSmuLimitField.OcEnabled, 1, false),
            new SubmitCpuSmuLimitCommand(Guid.NewGuid(), CpuSmuLimitField.OcEnabled, 2, true),
            new SubmitCpuSmuLimitCommand(Guid.NewGuid(), CpuSmuLimitField.OcClockMhz, 5101, true),
            new SubmitCpuSmuLimitCommand(Guid.NewGuid(), CpuSmuLimitField.OcVoltageMillivolts, 1001, true),
            new SubmitCpuSmuLimitCommand(Guid.NewGuid(), CpuSmuLimitField.OcEnabled, 1, true)
                { PresetSubmission = new(new(ControlModeId.Office, 1), 1, CpuUnverifiedSubmissionField.OemSplWatts, 1) } })
            Assert.IsNotNull(CommandValidation.Validate(command));
    }
}
