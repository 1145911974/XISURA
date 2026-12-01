using System.Reflection;
using System.Text.Json;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;
using Jiaolong.Hardware.Abstractions.Compatibility;
using Jiaolong.Service.Home;

namespace Jiaolong.Service.Tests;

public sealed partial class ClientSessionExitRecoveryTests
{
    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task Manual_voltage_lock_uses_provider_journal_and_exit_restores_or_retains_full_table(bool keep)
    {
        using var fixture = new Fixture();
        fixture.Provider.CapabilitySupportState = DeviceSupportState.Ready;
        byte[] original = new byte[780];
        BitConverter.GetBytes(780u | 1u << 16).CopyTo(original, 0);
        BitConverter.GetBytes(1u).CopyTo(original, 8);
        BitConverter.GetBytes(6u).CopyTo(original, 12);
        BitConverter.GetBytes(3u).CopyTo(original, 20);
        BitConverter.GetBytes(825_000u).CopyTo(original, 28);
        original[4] = 71;
        original[16] = 92;
        original[779] = 113;
        byte[] hardware = original.ToArray();
        int setters = 0;
        var adapter = new GpuAdapterIdentity(0x28E010DE, 1, 1, 1, 1, 1);
        using var physical = new WindowsHomeHardwareProvider(() => new NvapiVfInterop(fn => (_, bytes) =>
        {
            if (fn == 0xE440B867) hardware.CopyTo(bytes, 0);
            else if (fn == 0x39442CFB) { setters++; bytes.CopyTo(hardware, 0); }
            else Assert.Fail($"Unexpected NVAPI function {fn:X8}; voltage lock must not depend on V/F reads.");
            return 0;
        }, () => [(nint)1], adapterIdentityReader: _ => adapter), () => true, _ => 45, fixture.Journal);
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        typeof(WindowsHomeHardwareProvider).GetField("identity", flags)!.SetValue(physical, fixture.Provider.Identity);
        typeof(WindowsHomeHardwareProvider).GetField("compatibilityDecision", flags)!.SetValue(physical,
            new CompatibilityDecision(CompatibilityMode.Writable,
                new([new("gpuVfCurve", CapabilityState.Available, null)]), null, []));
        fixture.Provider.VoltageLockExecute = physical.ExecuteAsync;
        fixture.Provider.VoltageLockRecover = physical.RecoverPendingGpuVoltageLockAsync;
        fixture.Provider.VoltageLockPromotion = physical.PromotePendingGpuVoltageLockAsync;
        fixture.Provider.VoltageLockSettlement = physical.SettlePendingGpuVoltageLockAsync;
        fixture.Provider.VoltageLockVerifyTarget = physical.VerifyAppliedGpuVoltageLockTargetAsync;
        var handle = await fixture.Begin(null);
        var command = new SetGpuVoltageLockCommand(Guid.NewGuid(), 850, true);
        var written = await fixture.Write(command, handle);
        Assert.AreEqual(CommandState.Applied, written.State, JsonSerializer.Serialize(written.Error));
        Assert.AreEqual(1, setters);
        var applied = await new ControlExecutionJournal(fixture.Root).ReadAsync(CancellationToken.None);
        Assert.AreEqual(0, applied.Unresolved.Length);
        Assert.IsNotNull(applied.AppliedGpuVoltageLock);
        Assert.AreEqual(handle.SessionId, applied.AppliedGpuVoltageLock.GpuVoltageLock!.ClientSessionId);
        CollectionAssert.AreEqual(original, applied.AppliedGpuVoltageLock.GpuVoltageLock.Original);
        byte[] target = original.ToArray();
        BitConverter.GetBytes(850_000u).CopyTo(target, 28);
        CollectionAssert.AreEqual(target, hardware);
        CollectionAssert.AreEqual(target, applied.AppliedGpuVoltageLock.GpuVoltageLock.Target);
        var second = new SetGpuVoltageLockCommand(Guid.NewGuid(), 860, true);
        var rewritten = await fixture.Write(second, handle);
        Assert.AreEqual(CommandState.Applied, rewritten.State, JsonSerializer.Serialize(rewritten.Error));
        Assert.AreEqual(2, setters);
        BitConverter.GetBytes(860_000u).CopyTo(target, 28);
        CollectionAssert.AreEqual(target, hardware);
        var updated = (await new ControlExecutionJournal(fixture.Root).ReadAsync(CancellationToken.None)).AppliedGpuVoltageLock!.GpuVoltageLock!;
        CollectionAssert.AreEqual(original, updated.Original, "Repeated adjustments retain the first physical baseline.");
        var ended = await fixture.Runtime.EndClientControlSessionAsync(Guid.NewGuid(), handle.SessionId,
            fixture.Owner, CancellationToken.None, keepChanges: keep);
        Assert.AreEqual(CommandState.Applied, ended.State, JsonSerializer.Serialize(ended.Error));
        Assert.AreEqual(keep ? 2 : 3, setters);
        CollectionAssert.AreEqual(keep ? target : original, hardware);
        var completed = await new ControlExecutionJournal(fixture.Root).ReadAsync(CancellationToken.None);
        Assert.IsNull(completed.AppliedGpuVoltageLock);
        Assert.AreEqual(0, completed.Unresolved.Length);
        if (keep)
        {
            using var plan = JsonDocument.Parse(File.ReadAllText(Path.Combine(fixture.Root, "client-session-recovery.json")));
            Assert.IsTrue(plan.RootElement.GetProperty("keepChanges").GetBoolean());
            var retained = plan.RootElement.GetProperty("retainedJournal").GetProperty("appliedGpuVoltageLock")
                .Deserialize<UnresolvedControlOperation>(new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
            CollectionAssert.AreEqual(original, retained.GpuVoltageLock!.Original);
            CollectionAssert.AreEqual(target, retained.GpuVoltageLock.Target);
        }
        else
        {
            var receipt = completed.GpuVoltageLockSettlements.Single(item => item.OriginalOperation.OperationId == second.OperationId);
            CollectionAssert.AreEqual(original, receipt.OriginalOperation.GpuVoltageLock!.Original);
        }
        var retry = await fixture.Runtime.EndClientControlSessionAsync(Guid.NewGuid(), handle.SessionId,
            fixture.Owner, CancellationToken.None, keepChanges: keep);
        Assert.AreEqual(CommandState.Applied, retry.State, JsonSerializer.Serialize(retry.Error));
        Assert.AreEqual(keep ? 2 : 3, setters, "Completed exit retry must not repeat the NVAPI setter.");
        var reopened = await fixture.Begin(null);
        Assert.AreNotEqual(handle.SessionId, reopened.SessionId);
        Assert.AreEqual(0, (await new ControlExecutionJournal(fixture.Root).ReadAsync(CancellationToken.None)).GpuVoltageLockSettlements.Length);
        using var archive = JsonDocument.Parse(File.ReadAllText(Path.Combine(fixture.Root, "completed-client-sessions", handle.SessionId.ToString("N") + ".json")));
        if (!keep) Assert.AreEqual(1, archive.RootElement.GetProperty("gpuVoltageLockSettlements").GetArrayLength());
        else Assert.AreEqual(JsonValueKind.Object, archive.RootElement.GetProperty("gpuVoltageLockRetained").ValueKind);
        Assert.AreEqual(keep ? 2 : 3, setters, "Reopening must not modify the prior GPU lock.");
    }
}
