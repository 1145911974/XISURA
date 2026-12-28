using System.Text.Json;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Errors;
using Jiaolong.Contracts.Models;
using Jiaolong.Contracts.Protocol;
using Jiaolong.Service.Home;
using Jiaolong.Service.Ipc;

namespace Jiaolong.Service.Tests;

public sealed partial class ClientSessionExitRecoveryTests
{
    [TestMethod]
    public async Task Self_heal_archives_stale_live_state_conflict_without_hardware_writes_and_opens_fresh_session()
    {
        using var fixture = new Fixture(readBootTime: ReadRestartBoot, readPowerContinuity: ReadRestartPower);
        var oldHandle = await fixture.Begin(null);
        await fixture.Write(new SetGpuMemoryOffsetCommand(Guid.NewGuid(), 0, 1000, true), oldHandle);
        fixture.Provider.SetExternalVfOffset(17, 12345);
        int writesBefore = fixture.Provider.WriteCount;

        var restarted = Restarted(fixture);
        var nextClient = fixture.Owner with { ProcessId = fixture.Owner.ProcessId + 100, ProcessCreationFileTimeUtc = fixture.Owner.ProcessCreationFileTimeUtc + 50 };
        var healed = await restarted.ResetClientSessionForSelfHealAsync(Guid.NewGuid(), nextClient, CancellationToken.None);

        Assert.AreEqual(CommandState.Applied, healed.State);
        Assert.IsNotNull(healed.ClientSession);
        Assert.AreNotEqual(oldHandle.SessionId, healed.ClientSession.SessionId);
        Assert.AreEqual(writesBefore, fixture.Provider.WriteCount, "Self-heal must not perform blind hardware writes.");
        Assert.IsTrue(Directory.Exists(Path.Combine(fixture.Root, "self-heal-archives")));
        Assert.AreEqual(1, Directory.GetDirectories(Path.Combine(fixture.Root, "self-heal-archives")).Length);
        var journal = await new ControlExecutionJournal(fixture.Root).ReadAsync(CancellationToken.None);
        Assert.AreEqual(0, journal.Unresolved.Length);
    }

    [TestMethod]
    public async Task Self_heal_recovers_after_reboot_power_change_and_corrupt_journal_files()
    {
        using var fixture = new Fixture(readBootTime: ReadRestartBoot, readPowerContinuity: ReadRestartPower);
        var oldHandle = await fixture.Begin(null);
        await fixture.Write(new SetGpuMemoryOffsetCommand(Guid.NewGuid(), 0, 1000, true), oldHandle);

        // Corrupt both session and journal files.
        await File.WriteAllTextAsync(Path.Combine(fixture.Root, "client-control-session.json"), "{corrupt");
        await File.WriteAllTextAsync(Path.Combine(fixture.Root, "control-execution.json"), "{not-valid-json");

        var rebootedTime = RestartBoot.AddMinutes(30);
        var newPower = new PowerContinuityEvidence(500, 400);
        var restarted = Restarted(
            fixture,
            boot: _ => Task.FromResult<DateTimeOffset?>(rebootedTime),
            power: _ => Task.FromResult<PowerContinuityEvidence?>(newPower));
        var nextClient = fixture.Owner with
        {
            ProcessId = fixture.Owner.ProcessId + 200,
            ProcessCreationFileTimeUtc = rebootedTime.AddMinutes(1).ToFileTime()
        };

        var healed = await restarted.ResetClientSessionForSelfHealAsync(Guid.NewGuid(), nextClient, CancellationToken.None);
        Assert.AreEqual(CommandState.Applied, healed.State);
        Assert.IsNotNull(healed.ClientSession);
        var saved = await new ClientControlSessionStore(fixture.Root).ReadAsync(CancellationToken.None);
        Assert.AreEqual(nextClient.ProcessId, saved!.ProcessId);
        Assert.AreEqual(rebootedTime, saved.BootStartedAtUtc);
        Assert.AreEqual(newPower, saved.PowerContinuity);
    }

    [TestMethod]
    public async Task Self_heal_refuses_to_hijack_running_other_process_in_same_service_epoch()
    {
        using var fixture = new Fixture(readBootTime: ReadRestartBoot, readPowerContinuity: ReadRestartPower);
        var handle = await fixture.Begin(null);
        var configure = await fixture.Runtime.ConfigureClientSessionExitAsync(
            Guid.NewGuid(), new(handle.SessionId, null), fixture.Owner, CancellationToken.None);
        Assert.AreEqual(CommandState.Applied, configure.State);

        var intruder = fixture.Owner with { ProcessId = fixture.Owner.ProcessId + 777, ProcessCreationFileTimeUtc = fixture.Owner.ProcessCreationFileTimeUtc + 10 };
        var probe = new ProcessProbe(fixture.Owner) { State = ClientProcessState.Running };
        var journal = new ControlExecutionJournal(fixture.Root);
        var sameRuntimeField = typeof(HomeServiceRuntime).GetField("sessionProcessProbe",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        sameRuntimeField.SetValue(fixture.Runtime, probe);

        var refused = await fixture.Runtime.ResetClientSessionForSelfHealAsync(Guid.NewGuid(), intruder, CancellationToken.None);
        Assert.AreEqual(CommandState.Rejected, refused.State);
        Assert.AreEqual(ErrorCode.ConflictDetected, refused.Error!.Code);
        Assert.AreEqual(0, journal.ReadUnresolvedOperationsAsync(CancellationToken.None).GetAwaiter().GetResult().Length);
    }

    [TestMethod]
    public async Task RequestDispatcher_admits_resetClientSession_for_v1_1_authorized_client()
    {
        using var fixture = new Fixture(readBootTime: ReadRestartBoot, readPowerContinuity: ReadRestartPower);
        var dispatcher = new RequestDispatcher(homeRuntime: fixture.Runtime);
        var req = new RequestEnvelope(
            new ProtocolVersion(1, 1),
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            Guid.NewGuid(),
            "resetClientSession",
            DateTimeOffset.UtcNow.AddSeconds(15),
            JsonSerializer.SerializeToElement(new { }));
        var response = await dispatcher.DispatchAsync(req, fixture.Owner, CancellationToken.None);
        Assert.AreEqual(ResponseStatus.Success, response.Status);
        var result = response.Payload!.Value.Deserialize(ProtocolJsonContext.Default.CommandResult)!;
        Assert.AreEqual(CommandState.Applied, result.State);
        Assert.IsNotNull(result.ClientSession);
    }

    [TestMethod]
    public async Task Self_heal_writes_registered_diagnostic_event_to_local_json_sink()
    {
        using var fixture = new Fixture(readBootTime: ReadRestartBoot, readPowerContinuity: ReadRestartPower);
        var logsDir = Path.Combine(fixture.Root, "diag-logs");
        await using var sink = new Jiaolong.Diagnostics.LocalJsonLogSink(logsDir);
        var journal = new ControlExecutionJournal(fixture.Root);
        fixture.BindGpuJournal(journal);
        fixture.BindModeJournal(journal);
        var runtime = new HomeServiceRuntime(
            fixture.Provider,
            diagnostics: sink,
            journal: journal,
            requireClientSessions: true,
            readBootTime: ReadRestartBoot,
            readPowerContinuity: ReadRestartPower);

        var healed = await runtime.ResetClientSessionForSelfHealAsync(Guid.NewGuid(), fixture.Owner, CancellationToken.None);
        Assert.AreEqual(CommandState.Applied, healed.State);
        Assert.IsNotNull(healed.ClientSession);
        var eventsPath = Path.Combine(logsDir, "events.ndjson");
        Assert.IsTrue(File.Exists(eventsPath));
        StringAssert.Contains(await sink.ReadRecentAsync(100, CancellationToken.None), Jiaolong.Diagnostics.DiagnosticEventNames.ClientSessionSelfHealed);
    }
}
