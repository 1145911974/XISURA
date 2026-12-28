using System.Text.Json;
using System.Text.Json.Nodes;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;
using Jiaolong.Service.Home;

namespace Jiaolong.Service.Tests;

public sealed partial class ClientSessionExitRecoveryTests
{
    private static readonly DateTimeOffset RestartBoot = DateTimeOffset.UtcNow.AddHours(-2);
    private static readonly PowerContinuityEvidence RestartPower = new(200, 100);
    private static Task<DateTimeOffset?> ReadRestartBoot(CancellationToken token) => Task.FromResult<DateTimeOffset?>(RestartBoot);
    private static Task<PowerContinuityEvidence?> ReadRestartPower(CancellationToken token) => Task.FromResult<PowerContinuityEvidence?>(RestartPower);
    private static HomeServiceRuntime Restarted(Fixture fixture,
        Func<CancellationToken, Task<DateTimeOffset?>>? boot = null,
        Func<CancellationToken, Task<PowerContinuityEvidence?>>? power = null)
    {
        var journal = new ControlExecutionJournal(fixture.Root);
        fixture.BindGpuJournal(journal);
        fixture.BindModeJournal(journal);
        return new(fixture.Provider, journal: journal, requireClientSessions: true,
            readBootTime: boot ?? ReadRestartBoot, readPowerContinuity: power ?? ReadRestartPower);
    }

    private static Dictionary<string, string> OriginalRecords(Fixture fixture) => Directory.GetFiles(fixture.Root, "*.json", SearchOption.AllDirectories)
        .ToDictionary(path => Path.GetRelativePath(fixture.Root, path), File.ReadAllText, StringComparer.Ordinal);

    private static void AssertOriginalRecords(Fixture fixture, Dictionary<string, string> expected)
    {
        var actual = OriginalRecords(fixture);
        Assert.AreEqual(expected.Count, actual.Count);
        foreach (var pair in expected) Assert.AreEqual(pair.Value, actual[pair.Key], pair.Key);
    }

    private static void AssertPriorRecovery(CommandResult? result, string reason)
    {
        Assert.IsNotNull(result, "A restarted service must discover pending records without requiring a new client Begin.");
        Assert.AreEqual(CommandState.RecoveryRequired, result.State);
        Assert.AreEqual(HardwareMutation.NoMutation, result.Mutation);
        Assert.AreEqual(reason, result.Error!.Details["clientSessionRecovery"]);
    }

    [TestMethod]
    public async Task Restarted_worker_restores_original_exited_session_without_begin_or_rewriting_capture_identity()
    {
        using var fixture = new Fixture(readBootTime: ReadRestartBoot, readPowerContinuity: ReadRestartPower);
        var handle = await fixture.Begin(-30);
        await fixture.Write(new SetGpuMemoryOffsetCommand(Guid.NewGuid(), 0, 1000, true), handle);
        int writes = fixture.Provider.WriteCount;
        var restarted = Restarted(fixture);
        Assert.AreNotEqual(fixture.Runtime.SessionId, restarted.SessionId);
        var result = await restarted.RecoverExitedClientSessionAsync(new ProcessProbe(fixture.Owner) { State = ClientProcessState.Exited }, CancellationToken.None);
        Assert.IsNotNull(result);
        Assert.AreEqual(CommandState.Applied, result.State);
        Assert.IsFalse(restarted.CanRunClientAutomation(fixture.Owner.UserSid));
        int settledWrites = fixture.Provider.WriteCount;
        var refused = await restarted.ExecuteAsync(new SetLidLogoCommand(Guid.NewGuid(), false)
            { ClientSessionId = handle.SessionId }, CancellationToken.None, fixture.Owner.ConnectionId, fixture.Owner.UserSid, fixture.Owner);
        Assert.AreEqual(CommandState.RecoveryRequired, refused.State);
        Assert.AreEqual(HardwareMutation.NoMutation, refused.Mutation);
        Assert.AreEqual(settledWrites, fixture.Provider.WriteCount);
        Assert.AreEqual(0, fixture.Provider.Gpu.MemoryOffsetKhz);
        Assert.AreEqual(-30, fixture.Provider.Cpu.NegativeCurveOptimizer);
        Assert.IsTrue(fixture.Provider.WriteCount > writes);
        var completed = ReadCapturedSession(fixture);
        Assert.AreEqual("Completed", completed.GetProperty("phase").GetString());
        Assert.AreEqual(fixture.Runtime.SessionId, completed.GetProperty("serviceSessionId").GetGuid());
        Assert.AreEqual(handle.HardwareEpoch, completed.GetProperty("handle").GetProperty("hardwareEpoch").GetInt64());
        Assert.AreEqual(handle.SessionId, completed.GetProperty("handle").GetProperty("sessionId").GetGuid());
        var settled = OriginalRecords(fixture);
        writes = fixture.Provider.WriteCount;
        Assert.IsNull(await Restarted(fixture).RecoverExitedClientSessionAsync(new ProcessProbe(fixture.Owner)
            { State = ClientProcessState.Exited }, CancellationToken.None));
        Assert.AreEqual(writes, fixture.Provider.WriteCount);
        AssertOriginalRecords(fixture, settled);
    }

    [TestMethod]
    public async Task Restarted_worker_waits_for_original_process_or_requires_confirmed_exit_before_hardware_reads()
    {
        using var fixture = new Fixture(readBootTime: ReadRestartBoot, readPowerContinuity: ReadRestartPower);
        var handle = await fixture.Begin(null);
        await fixture.Write(new SetGpuMemoryOffsetCommand(Guid.NewGuid(), 0, 1000, true), handle);
        var original = OriginalRecords(fixture);
        int keys = fixture.Provider.RecoveryKeyReads, diagnoses = fixture.Provider.DiagnoseReads;
        var restarted = Restarted(fixture);
        var probe = new ProcessProbe(fixture.Owner);
        Assert.IsNull(await restarted.RecoverExitedClientSessionAsync(probe, CancellationToken.None));
        probe.State = ClientProcessState.Unknown;
        AssertPriorRecovery(await restarted.RecoverExitedClientSessionAsync(probe, CancellationToken.None), "ClientProcessUnknown");
        Assert.AreEqual(keys, fixture.Provider.RecoveryKeyReads);
        Assert.AreEqual(diagnoses, fixture.Provider.DiagnoseReads);
        AssertOriginalRecords(fixture, original);
    }

    [TestMethod]
    public async Task Restarted_worker_rejects_missing_changed_or_unstable_boot_evidence_without_replacing_capture()
    {
        using var fixture = new Fixture(readBootTime: ReadRestartBoot, readPowerContinuity: ReadRestartPower);
        var handle = await fixture.Begin(null);
        await fixture.Write(new SetGpuMemoryOffsetCommand(Guid.NewGuid(), 0, 1000, true), handle);
        var original = OriginalRecords(fixture);
        int writes = fixture.Provider.WriteCount;
        foreach (DateTimeOffset?[] values in new DateTimeOffset?[][] { [null], [RestartBoot.AddMinutes(-1)], [RestartBoot, RestartBoot.AddMinutes(1)] })
        {
            int reads = 0;
            var restarted = Restarted(fixture, _ => Task.FromResult(values[Math.Min(reads++, values.Length - 1)]));
            AssertPriorRecovery(await restarted.RecoverExitedClientSessionAsync(new ProcessProbe(fixture.Owner)
                { State = ClientProcessState.Exited }, CancellationToken.None), "BootEvidenceMissingOrChanged");
            AssertOriginalRecords(fixture, original);
        }
        Assert.AreEqual(writes, fixture.Provider.WriteCount);
        using var legacy = new Fixture();
        var old = await legacy.Begin(null);
        await legacy.Write(new SetGpuMemoryOffsetCommand(Guid.NewGuid(), 0, 1000, true), old);
        var legacyRecords = OriginalRecords(legacy);
        AssertPriorRecovery(await Restarted(legacy).RecoverExitedClientSessionAsync(new ProcessProbe(legacy.Owner)
            { State = ClientProcessState.Exited }, CancellationToken.None), "BootEvidenceMissingOrChanged");
        AssertOriginalRecords(legacy, legacyRecords);
    }

    [TestMethod]
    public async Task Restarted_worker_preserves_missing_corrupt_and_changed_original_records()
    {
        foreach (string damage in new[] { "capture-missing", "capture-corrupt", "journal-missing", "journal-corrupt", "scope-missing", "journal-changed", "current-fields-missing" })
        {
            using var fixture = new Fixture(readBootTime: ReadRestartBoot, readPowerContinuity: ReadRestartPower);
            var handle = await fixture.Begin(null);
            await fixture.Write(new SetGpuMemoryOffsetCommand(Guid.NewGuid(), 0, 1000, true), handle);
            var restarted = Restarted(fixture);
            if (damage == "journal-changed") await restarted.ReadControlJournalAsync(CancellationToken.None);
            string capture = Path.Combine(fixture.Root, "client-control-session.json"), journalPath = Path.Combine(fixture.Root, "control-execution.json");
            if (damage == "capture-missing") File.Delete(capture);
            if (damage == "capture-corrupt") File.WriteAllText(capture, "{}");
            if (damage == "journal-missing") File.Delete(journalPath);
            if (damage == "journal-corrupt") File.WriteAllText(journalPath, "{}");
            if (damage is "scope-missing" or "journal-changed")
            {
                var json = JsonNode.Parse(File.ReadAllText(journalPath))!;
                if (damage == "scope-missing") json.AsObject().Remove("recoveryScope");
                else json["current"]!["generation"] = json["current"]!["generation"]!.GetValue<long>() + 1;
                File.WriteAllText(journalPath, json.ToJsonString());
            }
            if (damage == "current-fields-missing")
            {
                var json = JsonNode.Parse(File.ReadAllText(journalPath))!;
                json.AsObject().Remove("recoveryScope");
                json["current"]!["fields"] = null;
                File.WriteAllText(journalPath, json.ToJsonString());
            }
            var original = OriginalRecords(fixture);
            int writes = fixture.Provider.WriteCount;
            string reason = damage switch
            {
                "capture-missing" => "OriginalRecordsInvalid", "journal-missing" => "OriginalJournalMissing",
                "scope-missing" or "current-fields-missing" => "OriginalRecordsInvalid",
                "journal-changed" => "OriginalRecordsChanged", _ => "OriginalRecordsInvalid"
            };
            AssertPriorRecovery(await restarted.RecoverExitedClientSessionAsync(new ProcessProbe(fixture.Owner)
                { State = ClientProcessState.Exited }, CancellationToken.None), reason);
            Assert.AreEqual(writes, fixture.Provider.WriteCount);
            AssertOriginalRecords(fixture, original);
        }
    }

    [TestMethod]
    public async Task Restarted_worker_rejects_another_device_without_mutating_original_records()
    {
        using var fixture = new Fixture(readBootTime: ReadRestartBoot, readPowerContinuity: ReadRestartPower);
        var handle = await fixture.Begin(null);
        await fixture.Write(new SetGpuMemoryOffsetCommand(Guid.NewGuid(), 0, 1000, true), handle);
        var original = OriginalRecords(fixture);
        var foreign = new Provider(-50, new string('B', 64));
        var restarted = new HomeServiceRuntime(foreign, journal: new(fixture.Root), requireClientSessions: true,
            readBootTime: ReadRestartBoot, readPowerContinuity: ReadRestartPower);
        AssertPriorRecovery(await restarted.RecoverExitedClientSessionAsync(new ProcessProbe(fixture.Owner)
            { State = ClientProcessState.Exited }, CancellationToken.None), "DeviceIdentityMismatch");
        Assert.AreEqual(0, foreign.WriteCount);
        AssertOriginalRecords(fixture, original);
    }

    [TestMethod]
    public async Task Restarted_worker_detects_original_journal_changed_during_boot_recheck()
    {
        using var fixture = new Fixture(readBootTime: ReadRestartBoot, readPowerContinuity: ReadRestartPower);
        var handle = await fixture.Begin(null);
        await fixture.Write(new SetGpuMemoryOffsetCommand(Guid.NewGuid(), 0, 1000, true), handle);
        string path = Path.Combine(fixture.Root, "control-execution.json"), capture = File.ReadAllText(Path.Combine(fixture.Root, "client-control-session.json"));
        string? changed = null;
        int reads = 0, writes = fixture.Provider.WriteCount;
        var restarted = Restarted(fixture, _ =>
        {
            if (++reads == 2)
            {
                var json = JsonNode.Parse(File.ReadAllText(path))!;
                json["current"]!["generation"] = json["current"]!["generation"]!.GetValue<long>() + 1;
                File.WriteAllText(path, changed = json.ToJsonString());
            }
            return Task.FromResult<DateTimeOffset?>(RestartBoot);
        });
        AssertPriorRecovery(await restarted.RecoverExitedClientSessionAsync(new ProcessProbe(fixture.Owner)
            { State = ClientProcessState.Exited }, CancellationToken.None), "OriginalRecordsChanged");
        Assert.IsNotNull(changed);
        Assert.AreEqual(changed, File.ReadAllText(path));
        Assert.AreEqual(capture, File.ReadAllText(Path.Combine(fixture.Root, "client-control-session.json")));
        Assert.AreEqual(writes, fixture.Provider.WriteCount);
    }

    [TestMethod]
    public async Task Restarted_worker_recovers_original_gpu_parent_and_preserves_unknown_external_changes()
    {
        foreach (bool conflict in new[] { false, true })
        {
            using var fixture = new Fixture(readBootTime: ReadRestartBoot, readPowerContinuity: ReadRestartPower);
            var handle = await fixture.Begin(-30);
            fixture.Provider.FailNextGpuWrite = true;
            var operation = Guid.NewGuid();
            Assert.AreEqual(CommandState.RecoveryRequired, (await fixture.Write(new SetGpuMemoryOffsetCommand(operation, 0, 1000, true), handle)).State);
            fixture.Provider.RecoverOnRequest = true;
            if (conflict) fixture.Provider.ReadBaselineOverride = controls => controls with
                { CpuTuning = controls.CpuTuning! with { PerCoreCurveOptimizer = controls.CpuTuning.PerCoreCurveOptimizer!
                    .ToDictionary(pair => pair.Key, pair => pair.Key == 0 ? -6 : pair.Value) } };
            var original = OriginalRecords(fixture);
            int writes = fixture.Provider.WriteCount;
            var result = await Restarted(fixture).RecoverExitedClientSessionAsync(new ProcessProbe(fixture.Owner)
                { State = ClientProcessState.Exited }, CancellationToken.None);
            if (conflict)
            {
                AssertPriorRecovery(result, "LiveStateConflict:performance.negativeCurveOptimizer");
                Assert.AreEqual(0, fixture.Provider.GpuRecoveries);
                Assert.AreEqual(writes, fixture.Provider.WriteCount);
                AssertOriginalRecords(fixture, original);
                Assert.AreEqual(operation, (await new ControlExecutionJournal(fixture.Root).ReadAsync(CancellationToken.None)).Unresolved.Single().OperationId);
            }
            else
            {
                Assert.AreEqual(CommandState.Applied, result!.State);
                Assert.AreEqual(operation, fixture.Provider.RecoveredOperationId);
                Assert.AreEqual(1, fixture.Provider.GpuRecoveries);
                Assert.IsTrue(fixture.Provider.WriteCount > writes);
                Assert.AreEqual(0, fixture.Provider.Gpu.MemoryOffsetKhz);
                CollectionAssert.AreEqual(new int[127], fixture.Provider.Offsets());
                Assert.AreEqual(0, (await new ControlExecutionJournal(fixture.Root).ReadAsync(CancellationToken.None)).Unresolved.Length);
                Assert.AreEqual(ClientControlSessionPhase.Completed,
                    (await new ClientControlSessionStore(fixture.Root).ReadAsync(CancellationToken.None))!.Phase);
            }
        }
    }

    [TestMethod]
    public async Task Restarted_worker_leaves_empty_and_completed_sessions_idle()
    {
        using var fixture = new Fixture(readBootTime: ReadRestartBoot, readPowerContinuity: ReadRestartPower);
        Assert.IsNull(await Restarted(fixture).RecoverExitedClientSessionAsync(new ProcessProbe(fixture.Owner)
            { State = ClientProcessState.Exited }, CancellationToken.None));
        Assert.AreEqual(0, fixture.Provider.WriteCount);
        Assert.AreEqual(0, fixture.Provider.DiagnoseReads);
        Assert.AreEqual(0, OriginalRecords(fixture).Count);
        var handle = await fixture.Begin(null);
        Assert.AreEqual(CommandState.Applied, (await fixture.End(handle)).State);
        var original = OriginalRecords(fixture);
        int writes = fixture.Provider.WriteCount;
        Assert.IsNull(await Restarted(fixture).RecoverExitedClientSessionAsync(new ProcessProbe(fixture.Owner)
            { State = ClientProcessState.Exited }, CancellationToken.None));
        Assert.AreEqual(writes, fixture.Provider.WriteCount);
        AssertOriginalRecords(fixture, original);
    }

    [TestMethod]
    public async Task Restarted_worker_finalizes_closing_session_whose_exit_steps_already_verified_across_reboot()
    {
        using var fixture = new Fixture(readBootTime: ReadRestartBoot, readPowerContinuity: ReadRestartPower);
        var handle = await fixture.Begin(null);
        Assert.AreEqual(CommandState.Applied, (await fixture.Write(new SetStrongCoolingCommand(Guid.NewGuid(), true), handle)).State);
        var identity = (await fixture.Journal.ReadAsync(CancellationToken.None)).Identity!;
        var scope = new FanEcRecoveryScope(fixture.Runtime.SessionId, handle.HardwareEpoch, handle.SessionId, fixture.Owner.UserSid!, identity);
        await fixture.Journal.RecordFanFirmwareAsync(scope, 0, 1, null, false, CancellationToken.None);
        await fixture.Journal.RecordFanFirmwareAsync(scope, 0, 1, 1, false, CancellationToken.None);
        await fixture.Journal.RecordFanFirmwareAsync(scope, 1, 0, null, false, CancellationToken.None);
        await fixture.Journal.RecordFanFirmwareAsync(scope, 1, 0, 0, false, CancellationToken.None);
        Assert.AreEqual(CommandState.Applied, (await fixture.Write(new SetStrongCoolingCommand(Guid.NewGuid(), false), handle)).State);
        Assert.IsTrue(ControlExecutionJournal.FanFirmwareComplete((await fixture.Journal.ReadAsync(CancellationToken.None)).FanFirmwareRecovery!));
        Assert.AreEqual(CommandState.Applied, (await fixture.End(handle)).State);

        // Simulate a 1.0.117 Closing snapshot interrupted right after all exit steps verified, followed by a reboot.
        string capturePath = Path.Combine(fixture.Root, "client-control-session.json");
        string journalPath = Path.Combine(fixture.Root, "control-execution.json");
        string recoveryPath = Path.Combine(fixture.Root, "client-session-recovery.json");
        var recoveryJson = JsonNode.Parse(await File.ReadAllTextAsync(recoveryPath))!;
        Guid exitOperationId = recoveryJson["operationId"]!.GetValue<Guid>();
        var captureJson = JsonNode.Parse(await File.ReadAllTextAsync(capturePath))!;
        captureJson["phase"] = "Closing";
        await File.WriteAllTextAsync(capturePath, captureJson.ToJsonString());
        var journalJson = JsonNode.Parse(await File.ReadAllTextAsync(journalPath))!;
        journalJson["unresolved"] = new JsonArray(new JsonObject
        {
            ["operationId"] = exitOperationId,
            ["recordedAtUtc"] = DateTimeOffset.UtcNow,
            ["identity"] = JsonSerializer.SerializeToNode(identity, new JsonSerializerOptions(JsonSerializerDefaults.Web)),
            ["state"] = journalJson["current"]!.DeepClone(),
            ["ownerSid"] = fixture.Owner.UserSid,
            ["commandKind"] = "EndClientControlSession"
        });
        await File.WriteAllTextAsync(journalPath, journalJson.ToJsonString());

        int writes = fixture.Provider.WriteCount;
        var rebooted = Restarted(fixture, boot: _ => Task.FromResult<DateTimeOffset?>(RestartBoot.AddHours(1)));
        var settled = await rebooted.RecoverExitedClientSessionAsync(new ProcessProbe(fixture.Owner) { State = ClientProcessState.Exited }, CancellationToken.None);
        Assert.IsNotNull(settled);
        Assert.AreEqual(CommandState.Applied, settled.State, settled.Error?.Details.GetValueOrDefault("clientSessionRecovery"));
        Assert.AreEqual(HardwareMutation.NoMutation, settled.Mutation);
        Assert.AreEqual(writes, fixture.Provider.WriteCount);
        Assert.AreEqual(0, (await new ControlExecutionJournal(fixture.Root).ReadAsync(CancellationToken.None)).Unresolved.Length);
        Assert.AreEqual(ClientControlSessionPhase.Completed, (await new ClientControlSessionStore(fixture.Root).ReadAsync(CancellationToken.None))!.Phase);

        var nextClient = fixture.Owner with { ProcessId = 999, ProcessCreationFileTimeUtc = fixture.Owner.ProcessCreationFileTimeUtc + 10 };
        var nextBegun = await rebooted.BeginClientControlSessionAsync(Guid.NewGuid(), nextClient, CancellationToken.None);
        Assert.AreEqual(CommandState.Applied, nextBegun.State);
    }

    [TestMethod]
    public async Task Restarted_worker_settles_unedited_active_session_across_reboot_and_rejects_edited_or_exit_default_sessions()
    {
        using var fixture = new Fixture(readBootTime: ReadRestartBoot, readPowerContinuity: ReadRestartPower);
        var handle = await fixture.Begin(null);
        int writes = fixture.Provider.WriteCount;
        var rebooted = Restarted(fixture, boot: _ => Task.FromResult<DateTimeOffset?>(RestartBoot.AddHours(1)));

        var settled = await rebooted.RecoverExitedClientSessionAsync(
            new ProcessProbe(fixture.Owner) { State = ClientProcessState.Exited }, CancellationToken.None);
        Assert.IsNotNull(settled);
        Assert.AreEqual(CommandState.Applied, settled.State, settled.Error?.Details.GetValueOrDefault("clientSessionRecovery"));
        Assert.AreEqual(HardwareMutation.NoMutation, settled.Mutation);
        Assert.AreEqual(writes, fixture.Provider.WriteCount);
        Assert.AreEqual(0, (await new ControlExecutionJournal(fixture.Root).ReadAsync(CancellationToken.None)).Unresolved.Length);
        Assert.AreEqual(ClientControlSessionPhase.Completed, (await new ClientControlSessionStore(fixture.Root).ReadAsync(CancellationToken.None))!.Phase);

        var nextClient = fixture.Owner with { ProcessId = 999, ProcessCreationFileTimeUtc = fixture.Owner.ProcessCreationFileTimeUtc + 10 };
        var nextBegun = await rebooted.BeginClientControlSessionAsync(Guid.NewGuid(), nextClient, CancellationToken.None);
        Assert.AreEqual(CommandState.Applied, nextBegun.State);
        var nextDefaults = await rebooted.ConfigureClientSessionExitAsync(
            Guid.NewGuid(),
            new(nextBegun.ClientSession!.SessionId, new ExitDeviceDefaults(1, nextBegun.ClientSession.DeviceKey, -20)),
            nextClient,
            CancellationToken.None);
        Assert.AreEqual(CommandState.Applied, nextDefaults.State);

        var secondReboot = Restarted(fixture, boot: _ => Task.FromResult<DateTimeOffset?>(RestartBoot.AddHours(2)));
        AssertPriorRecovery(
            await secondReboot.RecoverExitedClientSessionAsync(new ProcessProbe(nextClient) { State = ClientProcessState.Exited }, CancellationToken.None),
            "BootEvidenceMissingOrChanged");
        Assert.AreEqual(writes, fixture.Provider.WriteCount);
    }

    [TestMethod]
    public async Task Restarted_worker_settles_shutdown_interrupted_fan_step_when_all_other_steps_verified_and_fan_complete()
    {
        using var fixture = new Fixture(readBootTime: ReadRestartBoot, readPowerContinuity: ReadRestartPower);
        var handle = await fixture.Begin(null);
        var baselineMode = fixture.Provider.Mode;
        Assert.AreEqual(CommandState.Applied, (await fixture.Write(new SetPerformanceModeCommand(Guid.NewGuid(), PerformanceMode.Balanced), handle)).State);
        var lightPlan = fixture.Provider.Light with { Red = 12 };
        var lightOpId = Guid.NewGuid();
        Assert.AreEqual(CommandState.Applied, (await fixture.Write(new SetKeyboardLightingCommand(lightOpId, lightPlan), handle)).State);
        Assert.AreEqual(CommandState.Applied, (await fixture.Write(new SetStrongCoolingCommand(Guid.NewGuid(), true), handle)).State);
        var identity = (await fixture.Journal.ReadAsync(CancellationToken.None)).Identity!;
        var scope = new FanEcRecoveryScope(fixture.Runtime.SessionId, handle.HardwareEpoch, handle.SessionId, fixture.Owner.UserSid!, identity);
        await fixture.Journal.RecordFanFirmwareAsync(scope, 0, 1, null, false, CancellationToken.None);
        await fixture.Journal.RecordFanFirmwareAsync(scope, 0, 1, 1, false, CancellationToken.None);
        await fixture.Journal.RecordFanFirmwareAsync(scope, 1, 0, null, false, CancellationToken.None);
        await fixture.Journal.RecordFanFirmwareAsync(scope, 1, 0, 0, false, CancellationToken.None);
        Assert.AreEqual(CommandState.Applied, (await fixture.Write(new SetStrongCoolingCommand(Guid.NewGuid(), false), handle)).State);

        string journalPath = Path.Combine(fixture.Root, "control-execution.json");
        var preEndJournal = JsonNode.Parse(await File.ReadAllTextAsync(journalPath))!;
        Assert.AreEqual(CommandState.Applied, (await fixture.End(handle)).State);

        preEndJournal["fanEcRecovery"] = JsonSerializer.SerializeToNode(new FanEcRecoverySnapshot(
            scope,
            new FanEcRecoveryCheckpoint(new(), new(), new(), false)
            {
                Unchanged = true,
                MappingLease = new(0, 0, [], false, true) { TargetWritesStarted = false }
            }), new JsonSerializerOptions(JsonSerializerDefaults.Web));

        string capturePath = Path.Combine(fixture.Root, "client-control-session.json");
        string recoveryPath = Path.Combine(fixture.Root, "client-session-recovery.json");
        var recoveryJson = JsonNode.Parse(await File.ReadAllTextAsync(recoveryPath))!;
        Guid exitOperationId = recoveryJson["operationId"]!.GetValue<Guid>();
        foreach (var step in recoveryJson["steps"]!.AsArray())
        {
            if (step!["key"]!.GetValue<string>() == "fan")
            {
                step["status"] = "Failed";
                step["fanFirmwareOnly"] = false;
                step["fanMappingOriginalInitialization"] = (byte)0;
                step["fanMappingTargetWritesStarted"] = false;
                step["fanMappingObservedAfterUtc"] = DateTimeOffset.UtcNow;
            }
        }
        await File.WriteAllTextAsync(recoveryPath, recoveryJson.ToJsonString());

        var captureJson = JsonNode.Parse(await File.ReadAllTextAsync(capturePath))!;
        captureJson["phase"] = "Closing";
        await File.WriteAllTextAsync(capturePath, captureJson.ToJsonString());

        var endState = preEndJournal["current"]!.DeepClone();
        endState["hardwareEpoch"] = handle.HardwareEpoch;
        endState["pages"] = new JsonArray();
        endState["pendingStep"] = JsonSerializer.SerializeToNode(
            new PendingControlStep(
                new SetKeyboardLightingCommand(lightOpId, lightPlan) { ClientSessionId = handle.SessionId },
                ["lighting.effect", "lighting.brightness", "lighting.hex", "lighting.speed"]),
            new JsonSerializerOptions(JsonSerializerDefaults.Web));
        preEndJournal["current"]!["pendingStep"] = null;
        var fanReleasePage = new JsonArray(new JsonObject
        {
            ["page"] = "fan",
            ["key"] = null,
            ["revision"] = 0,
            ["state"] = "unknown",
            ["confirmedFields"] = new JsonArray(),
            ["unverifiedFields"] = new JsonArray(),
            ["skippedFields"] = new JsonArray(),
            ["errorCode"] = "RollbackFailed"
        });
        var releaseState = preEndJournal["current"]!.DeepClone();
        releaseState["hardwareEpoch"] = handle.HardwareEpoch + 1;
        releaseState["pages"] = fanReleasePage.DeepClone();
        releaseState["pendingStep"] = null;
        preEndJournal["current"]!["hardwareEpoch"] = handle.HardwareEpoch + 1;
        preEndJournal["current"]!["pages"] = fanReleasePage;
        preEndJournal["unresolved"] = new JsonArray(
            new JsonObject
            {
                ["operationId"] = exitOperationId,
                ["recordedAtUtc"] = DateTimeOffset.UtcNow,
                ["identity"] = JsonSerializer.SerializeToNode(identity, new JsonSerializerOptions(JsonSerializerDefaults.Web)),
                ["state"] = endState,
                ["ownerSid"] = fixture.Owner.UserSid,
                ["commandKind"] = "EndClientControlSession",
                ["nativeModeAttempt"] = JsonSerializer.SerializeToNode(
                    new NativeModeRecoveryAttempt(
                        Guid.NewGuid(),
                        fixture.Runtime.SessionId,
                        handle.HardwareEpoch,
                        fixture.Owner.UserSid!,
                        handle.SessionId,
                        identity,
                        PerformanceMode.Balanced,
                        baselineMode,
                        DateTimeOffset.UtcNow)
                    {
                        Observed = baselineMode,
                        OriginalBefore = PerformanceMode.Balanced
                    },
                    new JsonSerializerOptions(JsonSerializerDefaults.Web))
            },
            new JsonObject
            {
                ["operationId"] = Guid.NewGuid(),
                ["recordedAtUtc"] = DateTimeOffset.UtcNow,
                ["identity"] = JsonSerializer.SerializeToNode(identity, new JsonSerializerOptions(JsonSerializerDefaults.Web)),
                ["state"] = releaseState,
                ["ownerSid"] = "service",
                ["commandKind"] = "ReleaseFanControlCommand"
            });
        await File.WriteAllTextAsync(journalPath, preEndJournal.ToJsonString());

        var settled = await Restarted(fixture).RecoverExitedClientSessionAsync(
            new ProcessProbe(fixture.Owner) { State = ClientProcessState.Exited }, CancellationToken.None);
        Assert.IsNotNull(settled);
        Assert.AreEqual(CommandState.Applied, settled.State, settled.Error?.Details.GetValueOrDefault("clientSessionRecovery"));
        Assert.AreEqual(0, (await new ControlExecutionJournal(fixture.Root).ReadAsync(CancellationToken.None)).Unresolved.Length);
        Assert.AreEqual(ClientControlSessionPhase.Completed, (await new ClientControlSessionStore(fixture.Root).ReadAsync(CancellationToken.None))!.Phase);

        var nextClient = fixture.Owner with { ProcessId = 999, ProcessCreationFileTimeUtc = fixture.Owner.ProcessCreationFileTimeUtc + 10 };
        Assert.AreEqual(CommandState.Applied, (await Restarted(fixture).BeginClientControlSessionAsync(Guid.NewGuid(), nextClient, CancellationToken.None)).State);
    }

    [TestMethod]
    public async Task Restarted_worker_settles_completed_fan_shutdown_release_even_after_external_mode_change()
    {
        using var fixture = new Fixture(readBootTime: ReadRestartBoot, readPowerContinuity: ReadRestartPower);
        var handle = await fixture.Begin(null);
        var baselineMode = fixture.Provider.Mode;
        var baselineLight = fixture.Provider.Light;
        Assert.AreEqual(CommandState.Applied, (await fixture.Write(new SetPerformanceModeCommand(Guid.NewGuid(), PerformanceMode.Balanced), handle)).State);
        var lightPlan = baselineLight with { Red = 12 };
        var lightOpId = Guid.NewGuid();
        Assert.AreEqual(CommandState.Applied, (await fixture.Write(new SetKeyboardLightingCommand(lightOpId, lightPlan), handle)).State);
        Assert.AreEqual(CommandState.Applied, (await fixture.Write(new SetStrongCoolingCommand(Guid.NewGuid(), true), handle)).State);
        var identity = (await fixture.Journal.ReadAsync(CancellationToken.None)).Identity!;
        var scope = new FanEcRecoveryScope(fixture.Runtime.SessionId, handle.HardwareEpoch, handle.SessionId, fixture.Owner.UserSid!, identity);
        await fixture.Journal.RecordFanFirmwareAsync(scope, 0, 1, null, false, CancellationToken.None);
        await fixture.Journal.RecordFanFirmwareAsync(scope, 0, 1, 1, false, CancellationToken.None);
        await fixture.Journal.RecordFanFirmwareAsync(scope, 1, 0, null, false, CancellationToken.None);
        await fixture.Journal.RecordFanFirmwareAsync(scope, 1, 0, 0, false, CancellationToken.None);
        Assert.AreEqual(CommandState.Applied, (await fixture.Write(new SetStrongCoolingCommand(Guid.NewGuid(), false), handle)).State);

        string journalPath = Path.Combine(fixture.Root, "control-execution.json");
        var preEndJournal = JsonNode.Parse(await File.ReadAllTextAsync(journalPath))!;
        Assert.AreEqual(CommandState.Applied, (await fixture.End(handle)).State);

        preEndJournal["fanEcRecovery"] = JsonSerializer.SerializeToNode(new FanEcRecoverySnapshot(
            scope,
            new FanEcRecoveryCheckpoint(new(), new(), new(), false)
            {
                Unchanged = true,
                MappingLease = new(0, 0, [], false, true) { TargetWritesStarted = false }
            }), new JsonSerializerOptions(JsonSerializerDefaults.Web));

        string capturePath = Path.Combine(fixture.Root, "client-control-session.json");
        string recoveryPath = Path.Combine(fixture.Root, "client-session-recovery.json");
        var recoveryJson = JsonNode.Parse(await File.ReadAllTextAsync(recoveryPath))!;
        Guid exitOperationId = recoveryJson["operationId"]!.GetValue<Guid>();
        foreach (var step in recoveryJson["steps"]!.AsArray())
        {
            if (step!["key"]!.GetValue<string>() == "fan")
            {
                step["status"] = "Failed";
                step["fanFirmwareOnly"] = false;
                step["fanMappingOriginalInitialization"] = (byte)0;
                step["fanMappingTargetWritesStarted"] = false;
                step["fanMappingObservedAfterUtc"] = DateTimeOffset.UtcNow;
            }
        }
        await File.WriteAllTextAsync(recoveryPath, recoveryJson.ToJsonString());

        var captureJson = JsonNode.Parse(await File.ReadAllTextAsync(capturePath))!;
        captureJson["phase"] = "Closing";
        await File.WriteAllTextAsync(capturePath, captureJson.ToJsonString());

        var endState = preEndJournal["current"]!.DeepClone();
        endState["hardwareEpoch"] = handle.HardwareEpoch;
        endState["pages"] = new JsonArray();
        endState["pendingStep"] = JsonSerializer.SerializeToNode(
            new PendingControlStep(
                new SetKeyboardLightingCommand(lightOpId, lightPlan) { ClientSessionId = handle.SessionId },
                ["lighting.effect", "lighting.brightness", "lighting.hex", "lighting.speed"]),
            new JsonSerializerOptions(JsonSerializerDefaults.Web));
        preEndJournal["current"]!["pendingStep"] = null;
        var fanReleasePage = new JsonArray(new JsonObject
        {
            ["page"] = "fan",
            ["key"] = null,
            ["revision"] = 0,
            ["state"] = "unknown",
            ["confirmedFields"] = new JsonArray(),
            ["unverifiedFields"] = new JsonArray(),
            ["skippedFields"] = new JsonArray(),
            ["errorCode"] = "RollbackFailed"
        });
        var releaseState = preEndJournal["current"]!.DeepClone();
        releaseState["hardwareEpoch"] = handle.HardwareEpoch + 1;
        releaseState["pages"] = fanReleasePage.DeepClone();
        releaseState["pendingStep"] = null;
        preEndJournal["current"]!["hardwareEpoch"] = handle.HardwareEpoch + 1;
        preEndJournal["current"]!["pages"] = fanReleasePage;
        preEndJournal["unresolved"] = new JsonArray(
            new JsonObject
            {
                ["operationId"] = exitOperationId,
                ["recordedAtUtc"] = DateTimeOffset.UtcNow,
                ["identity"] = JsonSerializer.SerializeToNode(identity, new JsonSerializerOptions(JsonSerializerDefaults.Web)),
                ["state"] = endState,
                ["ownerSid"] = fixture.Owner.UserSid,
                ["commandKind"] = "EndClientControlSession",
                ["nativeModeAttempt"] = JsonSerializer.SerializeToNode(
                    new NativeModeRecoveryAttempt(
                        Guid.NewGuid(),
                        fixture.Runtime.SessionId,
                        handle.HardwareEpoch,
                        fixture.Owner.UserSid!,
                        handle.SessionId,
                        identity,
                        PerformanceMode.Balanced,
                        baselineMode,
                        DateTimeOffset.UtcNow)
                    {
                        Observed = baselineMode,
                        OriginalBefore = PerformanceMode.Balanced
                    },
                    new JsonSerializerOptions(JsonSerializerDefaults.Web))
            },
            new JsonObject
            {
                ["operationId"] = Guid.NewGuid(),
                ["recordedAtUtc"] = DateTimeOffset.UtcNow,
                ["identity"] = JsonSerializer.SerializeToNode(identity, new JsonSerializerOptions(JsonSerializerDefaults.Web)),
                ["state"] = releaseState,
                ["ownerSid"] = "service",
                ["commandKind"] = "ReleaseFanControlCommand"
            });
        await File.WriteAllTextAsync(journalPath, preEndJournal.ToJsonString());

        // Simulate user changing hardware mode externally (e.g. Fn+X) after EndClientControlSession restored baseline.
        var externalMode = baselineMode == PerformanceMode.Balanced ? PerformanceMode.Quiet : PerformanceMode.Balanced;
        fixture.Provider.SetExternalMode(externalMode);
        fixture.Provider.SetExternalLight(lightPlan);
        int writesBefore = fixture.Provider.WriteCount;

        var settled = await Restarted(fixture).RecoverExitedClientSessionAsync(
            new ProcessProbe(fixture.Owner) { State = ClientProcessState.Exited }, CancellationToken.None);
        Assert.IsNotNull(settled);
        Assert.AreEqual(CommandState.Applied, settled.State, settled.Error?.Details.GetValueOrDefault("clientSessionRecovery"));
        Assert.AreEqual(HardwareMutation.NoMutation, settled.Mutation);
        Assert.AreEqual(writesBefore, fixture.Provider.WriteCount);
        Assert.AreEqual(externalMode, fixture.Provider.Mode);
        Assert.AreEqual(0, (await new ControlExecutionJournal(fixture.Root).ReadAsync(CancellationToken.None)).Unresolved.Length);
        Assert.AreEqual(ClientControlSessionPhase.Completed, (await new ClientControlSessionStore(fixture.Root).ReadAsync(CancellationToken.None))!.Phase);

        var nextClient = fixture.Owner with { ProcessId = 999, ProcessCreationFileTimeUtc = fixture.Owner.ProcessCreationFileTimeUtc + 10 };
        Assert.AreEqual(CommandState.Applied, (await Restarted(fixture).BeginClientControlSessionAsync(Guid.NewGuid(), nextClient, CancellationToken.None)).State);
    }

    [TestMethod]
    public async Task Restarted_worker_ignores_unchanged_unowned_released_fan_mapping_checkpoint_without_fan_step()
    {
        using var fixture = new Fixture(readBootTime: ReadRestartBoot, readPowerContinuity: ReadRestartPower);
        var handle = await fixture.Begin(null);
        Assert.AreEqual(CommandState.Applied, (await fixture.Write(new SetPerformanceModeCommand(Guid.NewGuid(), PerformanceMode.Balanced), handle)).State);
        var identity = (await fixture.Journal.ReadAsync(CancellationToken.None)).Identity!;
        var unownedScope = new FanEcRecoveryScope(fixture.Runtime.SessionId, handle.HardwareEpoch, Guid.NewGuid(), "service", identity);

        string journalPath = Path.Combine(fixture.Root, "control-execution.json");
        var journalJson = JsonNode.Parse(await File.ReadAllTextAsync(journalPath))!;
        journalJson["fanEcRecovery"] = JsonSerializer.SerializeToNode(new FanEcRecoverySnapshot(
            unownedScope,
            new FanEcRecoveryCheckpoint(new(), new(), new(), false)
            {
                Unchanged = true,
                MappingLease = new(0, 0, [], false, true) { TargetWritesStarted = false }
            }), new JsonSerializerOptions(JsonSerializerDefaults.Web));
        await File.WriteAllTextAsync(journalPath, journalJson.ToJsonString());

        var settled = await Restarted(fixture).RecoverExitedClientSessionAsync(
            new ProcessProbe(fixture.Owner) { State = ClientProcessState.Exited }, CancellationToken.None);
        Assert.IsNotNull(settled);
        Assert.AreEqual(CommandState.Applied, settled.State, settled.Error?.Details.GetValueOrDefault("clientSessionRecovery"));
        Assert.AreEqual(0, (await new ControlExecutionJournal(fixture.Root).ReadAsync(CancellationToken.None)).Unresolved.Length);
        Assert.AreEqual(ClientControlSessionPhase.Completed, (await new ClientControlSessionStore(fixture.Root).ReadAsync(CancellationToken.None))!.Phase);

        var nextClient = fixture.Owner with { ProcessId = 999, ProcessCreationFileTimeUtc = fixture.Owner.ProcessCreationFileTimeUtc + 10 };
        Assert.AreEqual(CommandState.Applied, (await Restarted(fixture).BeginClientControlSessionAsync(Guid.NewGuid(), nextClient, CancellationToken.None)).State);
    }

    [TestMethod]
    public async Task Lighting_command_and_exit_clear_pending_step_so_next_session_begins_immediately()
    {
        using var fixture = new Fixture(readBootTime: ReadRestartBoot, readPowerContinuity: ReadRestartPower);
        var handle = await fixture.Begin(null);
        var lightPlan = fixture.Provider.Light with { Effect = "Fixed", Brightness = 2, BrightnessLevel = 2, Red = 0, Green = 170, Blue = 255 };
        var write = await fixture.Write(new SetKeyboardLightingCommand(Guid.NewGuid(), lightPlan), handle);
        Assert.AreEqual(CommandState.Applied, write.State);
        Assert.IsNull(write.ExecutionState?.PendingStep);

        var end = await fixture.End(handle);
        Assert.AreEqual(CommandState.Applied, end.State, end.Error?.Details.GetValueOrDefault("clientSessionRecovery"));
        Assert.IsNull((await fixture.Journal.ReadAsync(CancellationToken.None)).Current?.PendingStep);

        var nextClient = fixture.Owner with { ProcessId = 999, ProcessCreationFileTimeUtc = fixture.Owner.ProcessCreationFileTimeUtc + 10 };
        var nextBegin = await fixture.Runtime.BeginClientControlSessionAsync(Guid.NewGuid(), nextClient, CancellationToken.None);
        Assert.AreEqual(CommandState.Applied, nextBegin.State, nextBegin.Error?.Details.GetValueOrDefault("clientSessionRecovery"));
    }

    [TestMethod]
    public async Task Restarted_worker_settles_volatile_active_session_with_two_entry_fan_rollback_across_forward_reboot_only()
    {
        // Forward reboot with completed fan EC + firmware leases and only volatile performance/fan fields settles cleanly.
        using var fixture = new Fixture(readBootTime: ReadRestartBoot, readPowerContinuity: ReadRestartPower);
        var handle = await fixture.Begin(null);
        Assert.AreEqual(CommandState.Applied, (await fixture.Write(new SetPerformanceModeCommand(Guid.NewGuid(), PerformanceMode.Balanced), handle)).State);
        Assert.AreEqual(CommandState.Applied, (await fixture.Write(new SetFanControlCommand(Guid.NewGuid(),
            new FanControlPlan([new(30, 30), new(100, 100)]) { Strategy = "Curve" }, true), handle)).State);

        var identity = (await fixture.Journal.ReadAsync(CancellationToken.None)).Identity!;
        var scope = new FanEcRecoveryScope(fixture.Runtime.SessionId, handle.HardwareEpoch, handle.SessionId, fixture.Owner.UserSid!, identity);
        await fixture.Journal.RecordFanFirmwareAsync(scope, 0, 1, null, false, CancellationToken.None);
        await fixture.Journal.RecordFanFirmwareAsync(scope, 0, 1, 1, false, CancellationToken.None);
        await fixture.Journal.RecordFanFirmwareAsync(scope, 1, 0, null, true, CancellationToken.None);
        await fixture.Journal.RecordFanFirmwareAsync(scope, 1, 0, 0, true, CancellationToken.None);
        await fixture.Journal.RecordFanEcCheckpointAsync(scope, new FanEcRecoveryCheckpoint(
            new() { [0x1060] = 0x80, [0x0B20] = 0, [0xC83C] = 0, [0xC83D] = 0 },
            new() { [0x1060] = 0, [0x0B20] = 0, [0xC83C] = 0, [0xC83D] = 0 },
            [], true) { MappingLease = new(0, 0, [], true, true) { TargetWritesStarted = true } }, CancellationToken.None);

        string journalPath = Path.Combine(fixture.Root, "control-execution.json");
        var journalJson = JsonNode.Parse(await File.ReadAllTextAsync(journalPath))!.AsObject();
        var current = journalJson["current"]!.AsObject();
        var fanFailedState = current.DeepClone().AsObject();
        fanFailedState["pages"] = new JsonArray(new JsonObject
        {
            ["page"] = "fan",
            ["state"] = "unknown",
            ["errorCode"] = "RollbackFailed"
        });
        var deferredState = fanFailedState.DeepClone().AsObject();
        deferredState["hardwareEpoch"] = handle.HardwareEpoch + 1;
        journalJson["current"] = deferredState.DeepClone();
        journalJson["unresolved"] = new JsonArray(
            new JsonObject
            {
                ["operationId"] = Guid.NewGuid(),
                ["recordedAtUtc"] = DateTimeOffset.UtcNow,
                ["identity"] = JsonSerializer.SerializeToNode(identity, new JsonSerializerOptions(JsonSerializerDefaults.Web)),
                ["state"] = fanFailedState,
                ["ownerSid"] = fixture.Owner.UserSid,
                ["commandKind"] = nameof(SetFanControlCommand)
            },
            new JsonObject
            {
                ["operationId"] = Guid.NewGuid(),
                ["recordedAtUtc"] = DateTimeOffset.UtcNow,
                ["identity"] = JsonSerializer.SerializeToNode(identity, new JsonSerializerOptions(JsonSerializerDefaults.Web)),
                ["state"] = deferredState,
                ["ownerSid"] = "service",
                ["commandKind"] = nameof(ReleaseFanControlCommand)
            });
        await File.WriteAllTextAsync(journalPath, journalJson.ToJsonString());

        int writes = fixture.Provider.WriteCount;
        // Backwards boot time must still be rejected.
        AssertPriorRecovery(
            await Restarted(fixture, boot: _ => Task.FromResult<DateTimeOffset?>(RestartBoot.AddMinutes(-10)))
                .RecoverExitedClientSessionAsync(new ProcessProbe(fixture.Owner) { State = ClientProcessState.Exited }, CancellationToken.None),
            "BootEvidenceMissingOrChanged");

        fixture.Provider.ReadBaselineOverride = controls => controls with
        {
            StrongCooling = true,
            KeyboardLighting = controls.KeyboardLighting! with { Red = 0, Green = 63, Blue = 255, BrightnessLevel = 3 }
        };

        var rebooted = Restarted(fixture, boot: _ => Task.FromResult<DateTimeOffset?>(RestartBoot.AddHours(1)));
        var settled = await rebooted.RecoverExitedClientSessionAsync(
            new ProcessProbe(fixture.Owner) { State = ClientProcessState.Exited }, CancellationToken.None);
        Assert.IsNotNull(settled);
        Assert.AreEqual(CommandState.Applied, settled.State, settled.Error?.Details.GetValueOrDefault("clientSessionRecovery"));
        Assert.AreEqual(HardwareMutation.NoMutation, settled.Mutation);
        Assert.AreEqual(writes, fixture.Provider.WriteCount);
        Assert.AreEqual(Fixture.OriginalLight, fixture.Provider.Light);
        Assert.AreEqual(0, (await new ControlExecutionJournal(fixture.Root).ReadAsync(CancellationToken.None)).Unresolved.Length);
        Assert.AreEqual(ClientControlSessionPhase.Completed, (await new ClientControlSessionStore(fixture.Root).ReadAsync(CancellationToken.None))!.Phase);

        var nextClient = fixture.Owner with { ProcessId = 999, ProcessCreationFileTimeUtc = fixture.Owner.ProcessCreationFileTimeUtc + 10 };
        var nextBegin = await rebooted.BeginClientControlSessionAsync(Guid.NewGuid(), nextClient, CancellationToken.None);
        Assert.AreEqual(CommandState.Applied, nextBegin.State, nextBegin.Error?.Details.GetValueOrDefault("clientSessionRecovery"));

        // Non-volatile (GPU/lighting) edit in an active session across forward reboot must still be retained.
        using var gpuFixture = new Fixture(readBootTime: ReadRestartBoot, readPowerContinuity: ReadRestartPower);
        var gpuHandle = await gpuFixture.Begin(null);
        Assert.AreEqual(CommandState.Applied, (await gpuFixture.Write(new SetGpuMemoryOffsetCommand(Guid.NewGuid(), 0, 1000, true), gpuHandle)).State);
        AssertPriorRecovery(
            await Restarted(gpuFixture, boot: _ => Task.FromResult<DateTimeOffset?>(RestartBoot.AddHours(1)))
                .RecoverExitedClientSessionAsync(new ProcessProbe(gpuFixture.Owner) { State = ClientProcessState.Exited }, CancellationToken.None),
            "BootEvidenceMissingOrChanged");
    }

    [TestMethod]
    public async Task Restarted_worker_settles_volatile_active_session_with_confirmed_firmware_strong_cooling_toggle_across_forward_boot()
    {
        using var fixture = new Fixture(readBootTime: ReadRestartBoot, readPowerContinuity: ReadRestartPower);
        fixture.Provider.FirmwareStrongCooling = true;
        var handle = await fixture.Begin(null);
        Assert.AreEqual(CommandState.Applied, (await fixture.Write(new SetStrongCoolingCommand(Guid.NewGuid(), false), handle)).State);

        var identity = (await fixture.Journal.ReadAsync(CancellationToken.None)).Identity!;
        var scope = new FanEcRecoveryScope(fixture.Runtime.SessionId, handle.HardwareEpoch, handle.SessionId, fixture.Owner.UserSid!, identity);
        await fixture.Journal.RecordFanFirmwareAsync(scope, 1, 0, null, false, CancellationToken.None);
        await fixture.Journal.RecordFanFirmwareAsync(scope, 1, 0, 0, false, CancellationToken.None);

        string journalPath = Path.Combine(fixture.Root, "control-execution.json");
        var journalJson = JsonNode.Parse(await File.ReadAllTextAsync(journalPath))!.AsObject();
        var current = journalJson["current"]!.AsObject();
        var deferredState = current.DeepClone().AsObject();
        deferredState["hardwareEpoch"] = handle.HardwareEpoch + 1;
        deferredState["pages"] = new JsonArray(new JsonObject
        {
            ["page"] = "fan",
            ["state"] = "unknown",
            ["errorCode"] = "RollbackFailed"
        });
        journalJson["current"] = deferredState.DeepClone();
        journalJson["unresolved"] = new JsonArray(new JsonObject
        {
            ["operationId"] = Guid.NewGuid(),
            ["recordedAtUtc"] = DateTimeOffset.UtcNow,
            ["identity"] = JsonSerializer.SerializeToNode(identity, new JsonSerializerOptions(JsonSerializerDefaults.Web)),
            ["state"] = deferredState,
            ["ownerSid"] = "service",
            ["commandKind"] = nameof(ReleaseFanControlCommand)
        });
        await File.WriteAllTextAsync(journalPath, journalJson.ToJsonString());

        var settled = await Restarted(fixture, boot: _ => Task.FromResult<DateTimeOffset?>(RestartBoot.AddSeconds(5)))
            .RecoverExitedClientSessionAsync(new ProcessProbe(fixture.Owner) { State = ClientProcessState.Exited }, CancellationToken.None);
        Assert.IsNotNull(settled);
        Assert.AreEqual(CommandState.Applied, settled.State, settled.Error?.Details.GetValueOrDefault("clientSessionRecovery"));
        Assert.AreEqual(HardwareMutation.NoMutation, settled.Mutation);
        var saved = await new ControlExecutionJournal(fixture.Root).ReadAsync(CancellationToken.None);
        Assert.AreEqual(0, saved.Unresolved.Length);
        Assert.IsNull(saved.FanFirmwareRecovery);
        Assert.AreEqual(ClientControlSessionPhase.Completed, (await new ClientControlSessionStore(fixture.Root).ReadAsync(CancellationToken.None))!.Phase);

        var nextClient = fixture.Owner with { ProcessId = 999, ProcessCreationFileTimeUtc = fixture.Owner.ProcessCreationFileTimeUtc + 10 };
        var nextBegin = await Restarted(fixture, boot: _ => Task.FromResult<DateTimeOffset?>(RestartBoot.AddSeconds(5)))
            .BeginClientControlSessionAsync(Guid.NewGuid(), nextClient, CancellationToken.None);
        Assert.AreEqual(CommandState.Applied, nextBegin.State, nextBegin.Error?.Details.GetValueOrDefault("clientSessionRecovery"));

        // Unconfirmed firmware write (observed == null) must remain rejected with BootEvidenceMissingOrChanged.
        using var unconfirmedFixture = new Fixture(readBootTime: ReadRestartBoot, readPowerContinuity: ReadRestartPower);
        unconfirmedFixture.Provider.FirmwareStrongCooling = true;
        var unconfirmedHandle = await unconfirmedFixture.Begin(null);
        Assert.AreEqual(CommandState.Applied, (await unconfirmedFixture.Write(new SetStrongCoolingCommand(Guid.NewGuid(), false), unconfirmedHandle)).State);
        var unconfirmedIdentity = (await unconfirmedFixture.Journal.ReadAsync(CancellationToken.None)).Identity!;
        var unconfirmedScope = new FanEcRecoveryScope(unconfirmedFixture.Runtime.SessionId, unconfirmedHandle.HardwareEpoch,
            unconfirmedHandle.SessionId, unconfirmedFixture.Owner.UserSid!, unconfirmedIdentity);
        await unconfirmedFixture.Journal.RecordFanFirmwareAsync(unconfirmedScope, 1, 0, null, false, CancellationToken.None);
        AssertPriorRecovery(
            await Restarted(unconfirmedFixture, boot: _ => Task.FromResult<DateTimeOffset?>(RestartBoot.AddSeconds(5)))
                .RecoverExitedClientSessionAsync(new ProcessProbe(unconfirmedFixture.Owner) { State = ClientProcessState.Exited }, CancellationToken.None),
            "BootEvidenceMissingOrChanged");
    }

    [TestMethod]
    public async Task Restarted_worker_settles_closing_session_with_verified_lighting_and_volatile_fan_conflict_across_forward_reboot()
    {
        using var fixture = new Fixture(readBootTime: ReadRestartBoot, readPowerContinuity: ReadRestartPower);
        var handle = await fixture.Begin(null);
        var lightPlan = fixture.Provider.Light with { Effect = "Static", Brightness = 100, BrightnessLevel = 3, Red = 0, Green = 63, Blue = 255, LogoEnabled = false };
        Assert.AreEqual(CommandState.Applied, (await fixture.Write(new SetKeyboardLightingCommand(Guid.NewGuid(), lightPlan), handle)).State);
        Assert.AreEqual(CommandState.Applied, (await fixture.Write(new SetFanControlCommand(Guid.NewGuid(),
            new FanControlPlan([new(30, 30), new(100, 100)]) { Strategy = "Curve" }, true), handle)).State);

        var identity = (await fixture.Journal.ReadAsync(CancellationToken.None)).Identity!;
        var scope = new FanEcRecoveryScope(fixture.Runtime.SessionId, handle.HardwareEpoch, handle.SessionId, fixture.Owner.UserSid!, identity);
        await fixture.Journal.RecordFanEcCheckpointAsync(scope, new FanEcRecoveryCheckpoint(
            new() { [0x1060] = 0x80, [0x0B20] = 0, [0xC83C] = 0, [0xC83D] = 0 },
            new() { [0x1060] = 0x80, [0x0B20] = 0, [0xC83C] = 0, [0xC83D] = 0 },
            [], false) { MappingLease = new(0, 0x80, [], true, false) { TargetWritesStarted = true } }, CancellationToken.None);

        var sessionPath = Path.Combine(fixture.Root, "client-control-session.json");
        var sessionJson = JsonNode.Parse(await File.ReadAllTextAsync(sessionPath))!.AsObject();
        sessionJson["phase"] = "Closing";
        await File.WriteAllTextAsync(sessionPath, sessionJson.ToJsonString());

        var planPath = Path.Combine(fixture.Root, "client-session-recovery.json");
        var plan = new JsonObject
        {
            ["schemaVersion"] = 1,
            ["sessionId"] = handle.SessionId,
            ["operationId"] = Guid.NewGuid(),
            ["steps"] = new JsonArray(
                new JsonObject
                {
                    ["key"] = "lighting",
                    ["expected"] = JsonSerializer.SerializeToNode(SettingRequest.Set(lightPlan), new JsonSerializerOptions(JsonSerializerDefaults.Web)),
                    ["target"] = JsonSerializer.SerializeToNode(SettingRequest.Set(Fixture.OriginalLight), new JsonSerializerOptions(JsonSerializerDefaults.Web)),
                    ["status"] = "Verified"
                },
                new JsonObject
                {
                    ["key"] = "fan",
                    ["expected"] = JsonSerializer.SerializeToNode(SettingRequest.Set(new { strategy = SettingRequest.Set("Curve") }), new JsonSerializerOptions(JsonSerializerDefaults.Web)),
                    ["target"] = JsonSerializer.SerializeToNode(SettingRequest.Set("Auto"), new JsonSerializerOptions(JsonSerializerDefaults.Web)),
                    ["status"] = "Conflict",
                    ["fanStrongCoolingTarget"] = fixture.Provider.FirmwareStrongCooling
                }),
            ["gpuRecoveryReady"] = true,
            ["keepChanges"] = false
        };
        await File.WriteAllTextAsync(planPath, plan.ToJsonString());

        string journalPath = Path.Combine(fixture.Root, "control-execution.json");
        var journalJson = JsonNode.Parse(await File.ReadAllTextAsync(journalPath))!.AsObject();
        var current = journalJson["current"]!.AsObject();
        var deferredState = current.DeepClone().AsObject();
        journalJson["unresolved"] = new JsonArray(new JsonObject
        {
            ["operationId"] = Guid.NewGuid(),
            ["recordedAtUtc"] = DateTimeOffset.UtcNow,
            ["identity"] = JsonSerializer.SerializeToNode(identity, new JsonSerializerOptions(JsonSerializerDefaults.Web)),
            ["state"] = deferredState,
            ["ownerSid"] = "service",
            ["commandKind"] = nameof(ReleaseFanControlCommand)
        });
        await File.WriteAllTextAsync(journalPath, journalJson.ToJsonString());

        int writes = fixture.Provider.WriteCount;
        // Backwards boot time must still be rejected.
        AssertPriorRecovery(
            await Restarted(fixture, boot: _ => Task.FromResult<DateTimeOffset?>(RestartBoot.AddMinutes(-5)))
                .RecoverExitedClientSessionAsync(new ProcessProbe(fixture.Owner) { State = ClientProcessState.Exited }, CancellationToken.None),
            "BootEvidenceMissingOrChanged");

        // Forward reboot settles cleanly and unlocks next BeginClientControlSessionAsync.
        var rebooted = Restarted(fixture, boot: _ => Task.FromResult<DateTimeOffset?>(RestartBoot.AddHours(1)));
        var settled = await rebooted.RecoverExitedClientSessionAsync(
            new ProcessProbe(fixture.Owner) { State = ClientProcessState.Exited }, CancellationToken.None);
        Assert.IsNotNull(settled);
        Assert.AreEqual(CommandState.Applied, settled.State, settled.Error?.Details.GetValueOrDefault("clientSessionRecovery"));
        Assert.AreEqual(HardwareMutation.NoMutation, settled.Mutation);
        Assert.AreEqual(writes, fixture.Provider.WriteCount);
        var savedAfter = await new ControlExecutionJournal(fixture.Root).ReadAsync(CancellationToken.None);
        Assert.AreEqual(0, savedAfter.Unresolved.Length);
        Assert.IsNull(savedAfter.FanEcRecovery);
        Assert.AreEqual(ClientControlSessionPhase.Completed, (await new ClientControlSessionStore(fixture.Root).ReadAsync(CancellationToken.None))!.Phase);

        var nextClient = fixture.Owner with { ProcessId = 999, ProcessCreationFileTimeUtc = fixture.Owner.ProcessCreationFileTimeUtc + 10 };
        var nextBegin = await rebooted.BeginClientControlSessionAsync(Guid.NewGuid(), nextClient, CancellationToken.None);
        Assert.AreEqual(CommandState.Applied, nextBegin.State, nextBegin.Error?.Details.GetValueOrDefault("clientSessionRecovery"));

        // Non-verified lighting conflict in a closing session across forward reboot must still be rejected.
        using var badLightFixture = new Fixture(readBootTime: ReadRestartBoot, readPowerContinuity: ReadRestartPower);
        var badHandle = await badLightFixture.Begin(null);
        Assert.AreEqual(CommandState.Applied, (await badLightFixture.Write(new SetKeyboardLightingCommand(Guid.NewGuid(), lightPlan), badHandle)).State);
        var badSessionPath = Path.Combine(badLightFixture.Root, "client-control-session.json");
        var badSessionJson = JsonNode.Parse(await File.ReadAllTextAsync(badSessionPath))!.AsObject();
        badSessionJson["phase"] = "Closing";
        await File.WriteAllTextAsync(badSessionPath, badSessionJson.ToJsonString());
        var badPlan = new JsonObject
        {
            ["schemaVersion"] = 1,
            ["sessionId"] = badHandle.SessionId,
            ["operationId"] = Guid.NewGuid(),
            ["steps"] = new JsonArray(new JsonObject
            {
                ["key"] = "lighting",
                ["expected"] = JsonSerializer.SerializeToNode(SettingRequest.Set(lightPlan), new JsonSerializerOptions(JsonSerializerDefaults.Web)),
                ["target"] = JsonSerializer.SerializeToNode(SettingRequest.Set(Fixture.OriginalLight), new JsonSerializerOptions(JsonSerializerDefaults.Web)),
                ["status"] = "Conflict"
            }),
            ["gpuRecoveryReady"] = true,
            ["keepChanges"] = false
        };
        await File.WriteAllTextAsync(Path.Combine(badLightFixture.Root, "client-session-recovery.json"), badPlan.ToJsonString());
        AssertPriorRecovery(
            await Restarted(badLightFixture, boot: _ => Task.FromResult<DateTimeOffset?>(RestartBoot.AddHours(1)))
                .RecoverExitedClientSessionAsync(new ProcessProbe(badLightFixture.Owner) { State = ClientProcessState.Exited }, CancellationToken.None),
            "BootEvidenceMissingOrChanged");
    }
}
