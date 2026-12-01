using System.Reflection;
using System.Text.Json;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;
using Jiaolong.Service.Home;

namespace Jiaolong.Service.Tests;

public sealed partial class ClientSessionExitRecoveryTests
{
    [TestMethod]
    public void Applied_boost_without_session_capture_is_prior_recovery_not_an_empty_journal()
    {
        var identity = new HardwareIdentity("board", "bios", "cpu", "gpu");
        var boost = new GpuVoltageBoostRecovery(Guid.NewGuid(), 1, "owner", Guid.NewGuid(), identity,
            new GpuAdapterIdentity(1, 1, 1, 1, 1, 1), new byte[40], new byte[40]);
        var snapshot = new ControlJournalSnapshot(1, identity, null, null, []) { AppliedGpuVoltageBoost = boost };
        var check = typeof(HomeServiceRuntime).GetMethod("HasPriorRecovery", BindingFlags.Static | BindingFlags.NonPublic)!;
        Assert.IsTrue((bool)check.Invoke(null, [snapshot])!);
        Assert.IsFalse((bool)check.Invoke(null, [snapshot with { AppliedGpuVoltageBoost = null }])!);
    }
    [TestMethod]
    public async Task Session_boost_recovery_dispatches_original_scope_but_retains_wal_without_dedicated_resolution()
    {
        using var fixture = new Fixture();
        var handle = await fixture.Begin(null);
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var session = (ClientControlSessionSnapshot)typeof(HomeServiceRuntime).GetField("activeClientSession", flags)!.GetValue(fixture.Runtime)!;
        var id = Guid.NewGuid();
        await fixture.Journal.SaveAsync(new(1, handle.HardwareEpoch, 1, ControlModeId.Office, PerformanceMode.Quiet, [], []),
            session.Identity, id, true, CancellationToken.None, session.OwnerSid, nameof(SetGpuVoltageBoostCommand));
        byte[] original = new byte[40];
        BitConverter.GetBytes(40u | 1u << 16).CopyTo(original, 0);
        BitConverter.GetBytes(17u).CopyTo(original, 4);
        byte[] target = original.ToArray();
        BitConverter.GetBytes(23u).CopyTo(target, 4);
        await fixture.Journal.RecordGpuVoltageBoostAsync(new(id, session.ServiceSessionId, handle.HardwareEpoch, session.OwnerSid),
            new(session.ServiceSessionId, handle.HardwareEpoch, session.OwnerSid, id, session.Identity,
                new(0x28E010DE, 1, 1, 1, 1, 1), original, target) { ClientSessionId = handle.SessionId }, CancellationToken.None);
        var saved = await fixture.Journal.ReadAsync(CancellationToken.None);
        fixture.Provider.ReadRecoveryScope = () =>
        {
            var scope = fixture.Journal.CurrentGpuOperation!;
            Assert.AreEqual(id, scope.OperationId);
            Assert.AreEqual(session.ServiceSessionId, scope.SessionId);
            Assert.AreEqual(handle.HardwareEpoch, scope.HardwareEpoch);
            Assert.AreEqual(session.OwnerSid, scope.OwnerSid);
            return scope.OperationId;
        };
        fixture.Provider.RecoverOnRequest = true;
        var method = typeof(HomeServiceRuntime).GetMethod("RecoverPriorManualGpuAsync", flags)!;
        Assert.IsFalse(await (Task<bool>)method.Invoke(fixture.Runtime, [session, saved, CancellationToken.None])!,
            "An Applied provider response cannot authorize generic journal completion.");
        Assert.AreEqual(1, fixture.Provider.GpuRecoveries);
        Assert.IsTrue(JsonElement.DeepEquals(JsonSerializer.SerializeToElement(saved),
            JsonSerializer.SerializeToElement(await new ControlExecutionJournal(fixture.Root).ReadAsync(CancellationToken.None))));
        Assert.IsNotNull((await fixture.Journal.ReadAsync(CancellationToken.None)).Unresolved.Single().GpuVoltageBoost);
    }
    [TestMethod]
    [DataRow("retry")]
    [DataRow("missingCurrent")]
    [DataRow("wrongClient")]
    [DataRow("missingBinding")]
    public async Task Public_end_retries_durable_boost_receipt_after_postcommit_verification_failure(string scenario)
    {
        using var fixture = new Fixture();
        var handle = await fixture.Begin(null);
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var session = (ClientControlSessionSnapshot)typeof(HomeServiceRuntime).GetField("activeClientSession", flags)!.GetValue(fixture.Runtime)!;
        Guid operation = Guid.NewGuid();
        await fixture.Journal.SaveAsync(new(1, handle.HardwareEpoch, 1, ControlModeId.Office, fixture.Provider.Mode, [], []),
            session.Identity, operation, true, CancellationToken.None, session.OwnerSid, nameof(SetGpuVoltageBoostCommand));
        byte[] original = new byte[40];
        BitConverter.GetBytes(40u | 1u << 16).CopyTo(original, 0);
        BitConverter.GetBytes(17u).CopyTo(original, 4);
        byte[] target = original.ToArray(); BitConverter.GetBytes(23u).CopyTo(target, 4);
        await fixture.Journal.RecordGpuVoltageBoostAsync(new(operation, session.ServiceSessionId, handle.HardwareEpoch, session.OwnerSid),
            new(session.ServiceSessionId, handle.HardwareEpoch, session.OwnerSid, operation, session.Identity,
                new(0x28E010DE, 1, 1, 1, 1, 1), original, target) { ClientSessionId = handle.SessionId }, CancellationToken.None);
        var pending = await fixture.Journal.ReadAsync(CancellationToken.None);
        var committed = pending with { Unresolved = [], GpuVoltageBoostSettlements = [new(pending.Unresolved.Single(), DateTimeOffset.UtcNow)] };
        if (scenario == "missingCurrent") committed = committed with { Current = null };
        if (scenario is "wrongClient" or "missingBinding")
        {
            var receipt = committed.GpuVoltageBoostSettlements.Single();
            committed = committed with { GpuVoltageBoostSettlements = [receipt with
            { OriginalOperation = receipt.OriginalOperation with { GpuVoltageBoost = receipt.OriginalOperation.GpuVoltageBoost! with
                { ClientSessionId = scenario == "wrongClient" ? Guid.NewGuid() : null } } }] };
        }
        await File.WriteAllTextAsync(Path.Combine(fixture.Root, "control-execution.json"),
            JsonSerializer.Serialize(committed, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
        typeof(ControlExecutionJournal).GetField("snapshot", flags)!.SetValue(fixture.Journal, null);
        // Models the provider flag retained when verification failed after receipt commit.
        fixture.Provider.GpuRecoveryReady = false;
        int settlements = 0;
        fixture.Provider.BoostSettlement = (id, client, token) =>
        {
            Assert.AreEqual(operation, id); Assert.AreEqual(handle.SessionId, client);
            settlements++; fixture.Provider.GpuRecoveryReady = true;
            return Task.FromResult(new CommandResult(id, CommandState.Applied, null, RequiredUserAction.None, null, false)
                { Mutation = HardwareMutation.NoMutation });
        };
        var result = await fixture.End(handle);
        if (scenario != "retry")
        {
            Assert.AreEqual(0, settlements, scenario + ": missing or mismatched capture cannot reach provider settlement.");
            Assert.AreEqual(CommandState.RecoveryRequired, result.State, scenario);
            return;
        }
        Assert.AreEqual(1, settlements, "Public End must retry the original receipt, not a new exit-plan operation.");
        Assert.AreEqual(CommandState.Applied, result.State);
        Assert.AreEqual(0, fixture.Provider.GpuRecoveries, "An already settled receipt must not repeat native restoration.");
    }

}
