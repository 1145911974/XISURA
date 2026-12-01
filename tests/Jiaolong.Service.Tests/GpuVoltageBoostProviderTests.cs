using System.Reflection;
using System.Text.Json;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;
using Jiaolong.Hardware.Abstractions.Compatibility;
using Jiaolong.Service.Home;

namespace Jiaolong.Service.Tests;

[TestClass]
public sealed class GpuVoltageBoostProviderTests
{
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly HardwareIdentity Identity = new("board", "bios", "cpu", "gpu");

    [TestMethod]
    public async Task Voltage_boost_provider_persists_bound_original_before_setter_and_restores_after_failed_dispatch()
    {
        foreach (bool fail in new[] { false, true })
        {
            string root = Path.Combine(Path.GetTempPath(), "xisura-boost-" + Guid.NewGuid().ToString("N"));
            try
            {
                var journal = new ControlExecutionJournal(root);
                var id = Guid.NewGuid(); var session = Guid.NewGuid();
                await journal.SaveAsync(new(1, 17, 1, ControlModeId.Office, PerformanceMode.Quiet, [], [])
                    { NativeModeApplyState = ApplyState.Unknown }, Identity, id, true, CancellationToken.None, "owner", nameof(SetGpuVoltageBoostCommand));
                using var binding = journal.BindGpuOperation(new(id, session, 17, "owner"));
                byte[] original = new byte[40];
                BitConverter.GetBytes(40 | 1 << 16).CopyTo(original, 0);
                BitConverter.GetBytes(17u).CopyTo(original, 4); original[12] = 91;
                byte[] hardware = original.ToArray(); int writes = 0, readsUntilLifecycleChange = 0;
                Action? changeLifecycle = null;
                GpuAdapterIdentity adapter = new(0x28E010DE, 1, 1, 1, 1, 1);
                using var provider = new WindowsHomeHardwareProvider(() => new NvapiVfInterop(fn => (_, bytes) =>
                {
                    if (fn == 0x9DF23CA1)
                    {
                        hardware.CopyTo(bytes, 0);
                        if (readsUntilLifecycleChange > 0 && --readsUntilLifecycleChange == 0) changeLifecycle!();
                    }
                    else if (fn == 0xB9306D9B)
                    {
                        using var disk = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(root, "control-execution.json")));
                        var wal = disk.RootElement.GetProperty("unresolved")[0].GetProperty("gpuVoltageBoost");
                        Assert.AreEqual(session, wal.GetProperty("sessionId").GetGuid());
                        Assert.AreEqual(17L, wal.GetProperty("hardwareEpoch").GetInt64());
                        CollectionAssert.AreEqual(original, wal.GetProperty("original").GetBytesFromBase64());
                        hardware = bytes.ToArray(); writes++;
                        if (fail && writes == 1) return -1;
                    }
                    else if (fn != 1350257497u) Assert.Fail($"Unexpected API {fn:X8}");
                    return 0;
                }, () => [(nint)1], adapterIdentityReader: _ => adapter), () => true, _ => 45, journal);
                typeof(WindowsHomeHardwareProvider).GetField("identity", Private)!.SetValue(provider, Identity);
                typeof(WindowsHomeHardwareProvider).GetField("compatibilityDecision", Private)!.SetValue(provider,
                    new CompatibilityDecision(CompatibilityMode.Writable, new([new("gpuVfCurve", CapabilityState.Available, null)]), null, []));
                var result = (CommandResult)typeof(WindowsHomeHardwareProvider).GetMethod("ExecuteGpuVoltageBoostLocked", Private)!
                    .Invoke(provider, [new SetGpuVoltageBoostCommand(id, 17, 23, true), CancellationToken.None])!;
                Assert.AreEqual(fail ? CommandState.RolledBack : CommandState.Applied, result.State);
                Assert.AreEqual(fail ? 2 : 1, writes);
                if (fail) CollectionAssert.AreEqual(original, hardware);
                adapter = adapter with { BusId = 2 };
                Assert.AreEqual(CommandState.RecoveryRequired,
                    (await provider.RecoverPendingGpuVoltageBoostAsync(id, CancellationToken.None)).State);
                Assert.AreEqual(fail ? 2 : 1, writes, "Cross-adapter recovery cannot write.");
                adapter = adapter with { BusId = 1 };
                using (journal.BindGpuOperation(new(id, session, 18, "owner")))
                    Assert.AreEqual(CommandState.RecoveryRequired,
                        (await provider.RecoverPendingGpuVoltageBoostAsync(id, CancellationToken.None)).State);
                Assert.AreEqual(fail ? 2 : 1, writes, "Cross-epoch recovery cannot write.");
                Assert.AreEqual(CommandState.Applied,
                    (await provider.RecoverPendingGpuVoltageBoostAsync(id, CancellationToken.None)).State);
                CollectionAssert.AreEqual(original, hardware);
                readsUntilLifecycleChange = 2;
                changeLifecycle = () => { provider.SetBackgroundWorkPaused(true); provider.SetBackgroundWorkPaused(false); };
                Assert.AreEqual(CommandState.RecoveryRequired,
                    (await provider.RecoverPendingGpuVoltageBoostAsync(id, CancellationToken.None)).State,
                    "A pause/resume during the final physical read invalidates the restoration proof.");
            }
            finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
        }
    }

    [TestMethod]
    public async Task Unverified_voltage_boost_wal_cannot_be_cleared_by_generic_completion_or_no_mutation()
    {
        string root = Path.Combine(Path.GetTempPath(), "xisura-boost-clear-" + Guid.NewGuid().ToString("N"));
        try
        {
            var journal = new ControlExecutionJournal(root);
            var id = Guid.NewGuid(); var session = Guid.NewGuid();
            var pending = new ControlExecutionState(1, 17, 1, ControlModeId.Office, PerformanceMode.Quiet, [], [])
                { NativeModeApplyState = ApplyState.Unknown };
            await journal.SaveAsync(pending, Identity, id, true, CancellationToken.None, "owner", nameof(SetGpuVoltageBoostCommand));
            byte[] original = new byte[40]; BitConverter.GetBytes(40 | 1 << 16).CopyTo(original, 0);
            var scope = new ControlExecutionJournal.GpuOperation(id, session, 17, "owner");
            await journal.RecordGpuVoltageBoostAsync(scope, new(session, 17, "owner", id, Identity,
                new(0x28E010DE, 1, 1, 1, 1, 1), original, original.ToArray()), CancellationToken.None);
            var completed = pending with { NativeModeApplyState = ApplyState.Confirmed };
            await Assert.ThrowsExactlyAsync<InvalidDataException>(() => journal.SaveAsync(completed, Identity, id,
                false, CancellationToken.None, "owner", nameof(SetGpuVoltageBoostCommand)));
            await Assert.ThrowsExactlyAsync<InvalidDataException>(() => journal.ResolveNoMutationAsync(id, completed, CancellationToken.None));
            Assert.IsNotNull((await new ControlExecutionJournal(root).ReadAsync(CancellationToken.None)).Unresolved.Single().GpuVoltageBoost);
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }
}
