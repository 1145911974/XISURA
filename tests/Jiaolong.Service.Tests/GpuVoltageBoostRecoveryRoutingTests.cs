using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;
using Jiaolong.Hardware.Abstractions.Compatibility;
using Jiaolong.Service.Home;

namespace Jiaolong.Service.Tests;

[TestClass]
public sealed class GpuVoltageBoostRecoveryRoutingTests
{
    [TestMethod]
    public async Task Production_gpu_recovery_entry_restores_boost_wal_after_provider_restart()
    {
        using var fixture = new Fixture();
        await fixture.Seed();
        using var scope = fixture.Bind();
        using var provider = fixture.Provider();
        var result = await provider.RecoverPendingGpuAsync(fixture.Id, CancellationToken.None);
        Assert.AreEqual(CommandState.Applied, result.State, result.Error?.Details.GetValueOrDefault("reason"));
        CollectionAssert.AreEqual(fixture.Original, fixture.Hardware);
        Assert.AreEqual(1, fixture.Writes);
        Assert.IsNotNull((await new ControlExecutionJournal(fixture.Root).ReadAsync(CancellationToken.None))
            .Unresolved.Single().GpuVoltageBoost, "Restoration does not authorize generic evidence deletion.");
    }

    [TestMethod]
    public async Task Reconcile_checks_durable_boost_target_before_recovery_and_external_change_after_recovery()
    {
        using var fixture = new Fixture();
        await fixture.Seed();
        using var scope = fixture.Bind();
        using var provider = fixture.Provider();
        Assert.IsFalse(await provider.ReconcileGpuRecoveryAsync(CancellationToken.None),
            "A new provider has no in-memory flag, but its WAL still requires restoration.");
        Assert.AreEqual(0, fixture.Writes, "Reconciliation is read-only.");
        Assert.AreEqual(CommandState.Applied,
            (await provider.RecoverPendingGpuAsync(fixture.Id, CancellationToken.None)).State);
        Assert.IsTrue(await provider.ReconcileGpuRecoveryAsync(CancellationToken.None));
        fixture.Hardware[12] ^= 1;
        Assert.IsFalse(await provider.ReconcileGpuRecoveryAsync(CancellationToken.None),
            "A prior successful restore cannot prove the current physical buffer after an external change.");
        Assert.AreEqual(1, fixture.Writes);
    }

    [TestMethod]
    public async Task Mixed_boost_and_vf_recovery_wal_is_rejected_on_disk_load_before_any_hardware_access()
    {
        using var fixture = new Fixture();
        await fixture.Seed();
        string path = Path.Combine(fixture.Root, "control-execution.json");
        var document = JsonNode.Parse(await File.ReadAllTextAsync(path))!;
        var baseline = new GpuRecoveryBaseline(DateTimeOffset.UtcNow, fixture.Session, 17, "owner", Fixture.Identity,
            Fixture.Adapter, new int[127], new(0, -2_000_000, 2_000_000, 0, 0, 1, 2));
        document["unresolved"]![0]!["gpuRecovery"] = JsonSerializer.SerializeToNode(baseline,
            new JsonSerializerOptions(JsonSerializerDefaults.Web));
        await File.WriteAllTextAsync(path, document.ToJsonString());
        await Assert.ThrowsExactlyAsync<InvalidDataException>(() => new ControlExecutionJournal(fixture.Root).ReadAsync(CancellationToken.None));
        Assert.AreEqual(0, fixture.Writes);
    }

    [TestMethod]
    public async Task Session_boost_recovery_admission_requires_original_capture_and_exact_wal_scope()
    {
        using var fixture = new Fixture();
        await fixture.Seed();
        var saved = await fixture.Journal.ReadAsync(CancellationToken.None);
        var session = new ClientControlSessionSnapshot(1, fixture.Session,
            new(fixture.ClientSession, 17, "device", DateTimeOffset.UtcNow), "owner", 1, 42, 1, Fixture.Identity,
            new(null, null, null, null, false, null));
        var method = typeof(HomeServiceRuntime).GetMethod("PriorPendingGpuBoost", BindingFlags.Static | BindingFlags.NonPublic)!;
        bool Admitted(ClientControlSessionSnapshot capture, ControlJournalSnapshot journal) => method.Invoke(null, [capture, journal]) is not null;
        Assert.IsTrue(Admitted(session, saved));
        foreach (var changed in new[] { session with { ServiceSessionId = Guid.NewGuid() }, session with { OwnerSid = "other" },
            session with { Handle = session.Handle with { HardwareEpoch = 18 } }, session with { Identity = Fixture.Identity with { BiosVersion = "other" } } })
            Assert.IsFalse(Admitted(changed, saved));
        var pending = saved.Unresolved.Single();
        foreach (var changed in new[] { pending with { CommandKind = nameof(SetGpuCoreOffsetCommand) },
            pending with { GpuVoltageBoost = pending.GpuVoltageBoost! with { StepId = Guid.NewGuid() } },
            pending with { GpuVoltageBoost = pending.GpuVoltageBoost! with { Original = new byte[40] } },
            pending with { GpuVoltageBoost = pending.GpuVoltageBoost! with { ClientSessionId = null } },
            pending with { GpuVoltageBoost = pending.GpuVoltageBoost! with { ClientSessionId = Guid.Empty } } })
            Assert.IsFalse(Admitted(session, saved with { Unresolved = [changed] }));
        Assert.AreEqual(0, fixture.Writes);
    }

    [TestMethod]
    public async Task Boost_admission_rejects_replacement_client_capture_even_with_same_service_owner_epoch_and_device()
    {
        using var fixture = new Fixture();
        await fixture.Seed();
        var saved = await fixture.Journal.ReadAsync(CancellationToken.None);
        var original = new ClientControlSessionSnapshot(1, fixture.Session,
            new(fixture.ClientSession, 17, "device", DateTimeOffset.UtcNow), "owner", 1, 42, 1, Fixture.Identity,
            new(null, null, null, null, false, null));
        var replacement = original with { Handle = original.Handle with { SessionId = Guid.NewGuid() } };
        var method = typeof(HomeServiceRuntime).GetMethod("PriorPendingGpuBoost", BindingFlags.Static | BindingFlags.NonPublic)!;
        Assert.IsNull(method.Invoke(null, [replacement, saved]),
            "A service-session WAL without the original client capture binding cannot authorize a replacement capture.");
        Assert.AreEqual(0, fixture.Writes);
    }

    [TestMethod]
    public async Task Boost_restore_rejects_full_journal_change_during_dispatch_even_when_boost_subrecord_is_unchanged()
    {
        foreach (string section in new[] { "current", "pendingState" })
        {
            using var fixture = new Fixture();
            await fixture.Seed();
            using var scope = fixture.Bind();
            fixture.AfterWrite = () =>
            {
                string path = Path.Combine(fixture.Root, "control-execution.json");
                var document = JsonNode.Parse(File.ReadAllText(path))!;
                var changed = section == "current" ? document["current"]! : document["unresolved"]![0]!["state"]!;
                changed["generation"] = changed["generation"]!.GetValue<long>() + 1;
                File.WriteAllText(path, document.ToJsonString());
            };
            using var provider = fixture.Provider();
            var result = await provider.RecoverPendingGpuAsync(fixture.Id, CancellationToken.None);
            Assert.AreEqual(CommandState.RecoveryRequired, result.State,
                section + ": matching Boost bytes cannot prove the original full journal after dispatch.");
            Assert.AreEqual(1, fixture.Writes);
            var disk = JsonNode.Parse(await File.ReadAllTextAsync(Path.Combine(fixture.Root, "control-execution.json")))!;
            Assert.IsNotNull(disk["unresolved"]![0]!["gpuVoltageBoost"], "Recovery evidence must remain durable.");
        }
    }

    private static Task<CommandResult> SettleBoost(WindowsHomeHardwareProvider provider, Guid operationId, Guid clientSessionId)
    {
        var method = typeof(WindowsHomeHardwareProvider).GetMethod("SettlePendingGpuVoltageBoostAsync", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(method, "Boost requires a dedicated raw-verified durable settlement; Save(false) is forbidden.");
        return (Task<CommandResult>)method.Invoke(provider, [operationId, clientSessionId, CancellationToken.None])!;
    }

    [TestMethod]
    public async Task Boost_dedicated_settlement_verifies_original_raw_and_is_idempotent_after_restart_without_native_writes()
    {
        using var fixture = new Fixture();
        await fixture.Seed(knownNativeMode: true);
        using var scope = fixture.Bind();
        using (var provider = fixture.Provider())
        {
            Assert.AreEqual(CommandState.Applied, (await provider.RecoverPendingGpuAsync(fixture.Id, CancellationToken.None)).State);
            Assert.AreEqual(CommandState.Applied, (await SettleBoost(provider, fixture.Id, fixture.ClientSession)).State);
        }
        var settled = await new ControlExecutionJournal(fixture.Root).ReadAsync(CancellationToken.None);
        Assert.AreEqual(0, settled.Unresolved.Length);
        CollectionAssert.AreEqual(fixture.Original, fixture.Hardware);
        Assert.AreEqual(1, fixture.Writes);
        using var restarted = fixture.Provider();
        Assert.AreEqual(CommandState.Applied, (await SettleBoost(restarted, fixture.Id, fixture.ClientSession)).State,
            "A durable exact settlement receipt must survive provider restart.");
        Assert.AreEqual(1, fixture.Writes, "Settlement and its retry cannot send a setter.");
    }

    [TestMethod]
    public async Task Boost_dedicated_settlement_rejects_unrestored_external_or_unbound_state_and_preserves_wal()
    {
        foreach (string scenario in new[] { "notRestored", "externalRaw", "wrongClient", "wrongScope", "duringRead" })
        {
            using var fixture = new Fixture();
            await fixture.Seed(knownNativeMode: true);
            using var scope = fixture.Bind();
            using var provider = fixture.Provider();
            if (scenario != "notRestored")
                Assert.AreEqual(CommandState.Applied, (await provider.RecoverPendingGpuAsync(fixture.Id, CancellationToken.None)).State);
            if (scenario == "externalRaw") fixture.Hardware[12] ^= 1;
            if (scenario == "duringRead") fixture.AfterRead = () =>
            {
                string path = Path.Combine(fixture.Root, "control-execution.json");
                var document = JsonNode.Parse(File.ReadAllText(path))!;
                document["current"]!["generation"] = document["current"]!["generation"]!.GetValue<long>() + 1;
                File.WriteAllText(path, document.ToJsonString());
            };
            using var changedScope = scenario == "wrongScope"
                ? fixture.Journal.BindGpuOperation(new(fixture.Id, Guid.NewGuid(), 17, "owner")) : null;
            var result = await SettleBoost(provider, fixture.Id, scenario == "wrongClient" ? Guid.NewGuid() : fixture.ClientSession);
            Assert.AreEqual(CommandState.RecoveryRequired, result.State, scenario);
            var retained = JsonNode.Parse(await File.ReadAllTextAsync(Path.Combine(fixture.Root, "control-execution.json")))!;
            Assert.IsNotNull(retained["unresolved"]![0]!["gpuVoltageBoost"], scenario);
            Assert.AreEqual(scenario == "notRestored" ? 0 : 1, fixture.Writes, scenario);
        }
    }

    [TestMethod]
    public async Task Boost_settlement_disk_failure_retains_wal_and_retry_settles_without_repeating_restore()
    {
        using var fixture = new Fixture();
        await fixture.Seed(knownNativeMode: true);
        using var scope = fixture.Bind();
        using var provider = fixture.Provider();
        Assert.AreEqual(CommandState.Applied, (await provider.RecoverPendingGpuAsync(fixture.Id, CancellationToken.None)).State);
        string path = Path.Combine(fixture.Root, "control-execution.json");
        using (var locked = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            Assert.AreEqual(CommandState.RecoveryRequired, (await SettleBoost(provider, fixture.Id, fixture.ClientSession)).State);
            Assert.IsNotNull((await new ControlExecutionJournal(fixture.Root).ReadAsync(CancellationToken.None)).Unresolved.Single().GpuVoltageBoost);
        }
        Assert.AreEqual(CommandState.Applied, (await SettleBoost(provider, fixture.Id, fixture.ClientSession)).State);
        Assert.AreEqual(0, (await new ControlExecutionJournal(fixture.Root).ReadAsync(CancellationToken.None)).Unresolved.Length);
        Assert.AreEqual(1, fixture.Writes);
    }

    private sealed class Fixture : IDisposable
    {
        public static readonly HardwareIdentity Identity = new("board", "bios", "cpu", "gpu");
        public static readonly GpuAdapterIdentity Adapter = new(0x28E010DE, 1, 1, 1, 1, 1);
        public string Root { get; } = Path.Combine(Path.GetTempPath(), "xisura-boost-route-" + Guid.NewGuid().ToString("N"));
        public Guid Id { get; } = Guid.NewGuid();
        public Guid Session { get; } = Guid.NewGuid();
        public Guid ClientSession { get; } = Guid.NewGuid();
        public ControlExecutionJournal Journal { get; }
        public byte[] Original { get; } = Raw(17);
        public byte[] Hardware { get; } = Raw(23);
        public int Writes;
        public Action? AfterWrite;
        public Action? AfterRead;
        public Fixture() => Journal = new(Root);
        private static byte[] Raw(uint percent)
        {
            byte[] bytes = new byte[40];
            BitConverter.GetBytes(40 | 1 << 16).CopyTo(bytes, 0);
            BitConverter.GetBytes(percent).CopyTo(bytes, 4); bytes[12] = 91;
            return bytes;
        }
        public async Task Seed(bool knownNativeMode = false)
        {
            await Journal.SaveAsync(new(1, 17, 1, ControlModeId.Office, PerformanceMode.Quiet, [], [])
                { NativeModeApplyState = knownNativeMode ? ApplyState.Confirmed : ApplyState.Unknown }, Identity, Id, true, CancellationToken.None, "owner", nameof(SetGpuVoltageBoostCommand));
            await Journal.RecordGpuVoltageBoostAsync(new(Id, Session, 17, "owner"),
                new(Session, 17, "owner", Id, Identity, Adapter, Original, Hardware) { ClientSessionId = ClientSession }, CancellationToken.None);
        }
        public IDisposable Bind() => Journal.BindGpuOperation(new(Id, Session, 17, "owner"));
        public WindowsHomeHardwareProvider Provider()
        {
            // Same injected NVAPI transport used by the Boost provider tests; never loads a DLL or opens hardware.
            var provider = new WindowsHomeHardwareProvider(() => new NvapiVfInterop(fn => (_, bytes) =>
            {
                if (fn == 0x9DF23CA1) { Hardware.CopyTo(bytes, 0); AfterRead?.Invoke(); }
                else if (fn == 0xB9306D9B) { bytes.CopyTo(Hardware, 0); Writes++; AfterWrite?.Invoke(); }
                else if (fn != 1350257497u) Assert.Fail($"Unexpected API {fn:X8}");
                return 0;
            }, () => [(nint)1], adapterIdentityReader: _ => Adapter), () => true, _ => 45, Journal);
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            typeof(WindowsHomeHardwareProvider).GetField("identity", flags)!.SetValue(provider, Identity);
            typeof(WindowsHomeHardwareProvider).GetField("compatibilityDecision", flags)!.SetValue(provider,
                new CompatibilityDecision(CompatibilityMode.Writable, new([new("gpuVfCurve", CapabilityState.Available, null)]), null, []));
            return provider;
        }
        public void Dispose() { if (Directory.Exists(Root)) Directory.Delete(Root, true); }
    }
}
