using System.Reflection;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;
using Jiaolong.Hardware.Abstractions.Compatibility;
using Jiaolong.Service.Home;

namespace Jiaolong.Service.Tests;

[TestClass]
public sealed class GpuVoltageLockLifecycleTests
{
    [TestMethod]
    [DataRow(false, false)]
    [DataRow(true, false)]
    [DataRow(true, true)]
    public async Task Failed_voltage_lock_write_restores_trial_baseline_without_discarding_prior_ownership(bool priorApplied, bool externalChange)
    {
        string root = Path.Combine(Path.GetTempPath(), "xisura-voltage-lock-failure-" + Guid.NewGuid().ToString("N"));
        var service = Guid.NewGuid(); var client = Guid.NewGuid();
        var identity = new HardwareIdentity("board", "bios", "cpu", "gpu");
        var adapter = new GpuAdapterIdentity(0x28E010DE, 1, 1, 1, 1, 1);
        byte[] hardware = new byte[780];
        BitConverter.GetBytes(780u | 1u << 16).CopyTo(hardware, 0);
        BitConverter.GetBytes(1u).CopyTo(hardware, 8);
        BitConverter.GetBytes(6u).CopyTo(hardware, 12);
        bool failNextWrite = false;
        int writes = 0;
        try
        {
            var journal = new ControlExecutionJournal(root);
            var state = new ControlExecutionState(1, 17, 1, ControlModeId.Office, PerformanceMode.Quiet, [], [])
                { NativeModeApplyState = ApplyState.Confirmed };
            using var provider = new WindowsHomeHardwareProvider(() => new NvapiVfInterop(fn => (_, bytes) =>
            {
                if (fn == 0xE440B867) hardware.CopyTo(bytes, 0);
                else if (fn == 0x39442CFB)
                {
                    bytes.CopyTo(hardware, 0);
                    writes++;
                    if (failNextWrite)
                    {
                        failNextWrite = false;
                        if (externalChange) hardware[100] ^= 1;
                        return -1;
                    }
                }
                else Assert.Fail($"Unexpected NVAPI {fn:X8}");
                return 0;
            }, () => [(nint)1], adapterIdentityReader: _ => adapter), () => true, _ => 45, journal);
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            typeof(WindowsHomeHardwareProvider).GetField("identity", flags)!.SetValue(provider, identity);
            typeof(WindowsHomeHardwareProvider).GetField("compatibilityDecision", flags)!.SetValue(provider,
                new CompatibilityDecision(CompatibilityMode.Writable, new([new("gpuVfCurve", CapabilityState.Available, null)]), null, []));
            var apply = typeof(WindowsHomeHardwareProvider).GetMethod("ExecuteGpuVoltageLockLocked", flags)!;
            if (priorApplied)
            {
                var first = Guid.NewGuid();
                await journal.SaveAsync(state, identity, first, true, CancellationToken.None, "owner", nameof(SetGpuVoltageLockCommand));
                using (journal.BindGpuOperation(new(first, service, 17, "owner")))
                {
                    var result = (CommandResult)apply.Invoke(provider, [new SetGpuVoltageLockCommand(first, 850, true) { ClientSessionId = client }, CancellationToken.None])!;
                    Assert.AreEqual(CommandState.Applied, result.State);
                    Assert.AreEqual(CommandState.Applied, (await provider.PromotePendingGpuVoltageLockAsync(first, client, CancellationToken.None)).State);
                }
            }
            byte[] beforeTrial = hardware.ToArray();
            var prior = (await new ControlExecutionJournal(root).ReadAsync(CancellationToken.None)).AppliedGpuVoltageLock;
            var attempt = Guid.NewGuid();
            await journal.SaveAsync(state, identity, attempt, true, CancellationToken.None, "owner", nameof(SetGpuVoltageLockCommand));
            failNextWrite = true;
            using (journal.BindGpuOperation(new(attempt, service, 17, "owner")))
            {
                var result = (CommandResult)apply.Invoke(provider, [new SetGpuVoltageLockCommand(attempt, 875, true) { ClientSessionId = client }, CancellationToken.None])!;
                Assert.AreNotEqual(CommandState.Applied, result.State);
            }
            var after = await new ControlExecutionJournal(root).ReadAsync(CancellationToken.None);
            if (externalChange)
            {
                Assert.AreEqual(2, writes, "The conflicting table must not be overwritten.");
                Assert.AreEqual((byte)(beforeTrial[100] ^ 1), hardware[100]);
                Assert.AreEqual(1, after.Unresolved.Length);
            }
            else
            {
                CollectionAssert.AreEqual(beforeTrial, hardware, "Restore the immediate trial baseline, not the first session baseline.");
                Assert.AreEqual(0, after.Unresolved.Length);
            }
            if (priorApplied)
            {
                Assert.IsNotNull(after.AppliedGpuVoltageLock);
                Assert.AreEqual(prior!.OperationId, after.AppliedGpuVoltageLock.OperationId);
                CollectionAssert.AreEqual(prior.GpuVoltageLock!.Target, after.AppliedGpuVoltageLock.GpuVoltageLock!.Target);
            }
            else Assert.IsNull(after.AppliedGpuVoltageLock);
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }

    [TestMethod]
    public void Lock_write_refuses_external_table_changes_without_writing()
    {
        byte[] hardware = new byte[780];
        BitConverter.GetBytes(780u | 1u << 16).CopyTo(hardware, 0);
        BitConverter.GetBytes(1u).CopyTo(hardware, 8);
        BitConverter.GetBytes(6u).CopyTo(hardware, 12);
        int writes = 0;
        using var api = new NvapiVfInterop(fn => (_, bytes) =>
        {
            if (fn == 0xE440B867) hardware.CopyTo(bytes, 0);
            else if (fn == 0x39442CFB) writes++;
            else Assert.Fail($"Unexpected NVAPI {fn:X8}");
            return 0;
        }, () => [(nint)1]);
        var original = api.ReadVoltageLockV1((nint)1);
        var target = NvapiVfInterop.CreateVoltageLockV1Target(original, 975000);
        hardware[100] ^= 1;
        Assert.ThrowsExactly<InvalidDataException>(() => api.WriteVoltageLockV1((nint)1, original, target));
        Assert.AreEqual(0, writes);
    }

    [TestMethod]
    public void Capability_requires_a_compatible_lock_table()
    {
        string root = Path.Combine(Path.GetTempPath(), "xisura-voltage-capability-" + Guid.NewGuid().ToString("N"));
        byte[] table = new byte[780];
        BitConverter.GetBytes(780u | 1u << 16).CopyTo(table, 0);
        BitConverter.GetBytes(1u).CopyTo(table, 8);
        BitConverter.GetBytes(6u).CopyTo(table, 12);
        try
        {
            var journal = new ControlExecutionJournal(root);
            using var provider = new WindowsHomeHardwareProvider(() => new NvapiVfInterop(fn => (_, bytes) =>
            {
                if (fn == 0xE440B867) table.CopyTo(bytes, 0); else Assert.Fail($"Unexpected NVAPI {fn:X8}");
                return 0;
            }, () => [(nint)1], adapterIdentityReader: _ => new(0x28E010DE, 1, 1, 1, 1, 1)), () => true, _ => 45, journal);
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            typeof(WindowsHomeHardwareProvider).GetField("compatibilityDecision", flags)!.SetValue(provider,
                new CompatibilityDecision(CompatibilityMode.Writable, new([new("gpuVfCurve", CapabilityState.Available, null)]), null, []));
            var capability = typeof(WindowsHomeHardwareProvider).GetMethod("ReadGpuVoltageLockCapability", flags)!;
            CapabilityDescriptor Read() => (CapabilityDescriptor)capability.Invoke(provider, [CancellationToken.None])!;
            Assert.AreEqual(CapabilityState.Available, Read().State);
            BitConverter.GetBytes(7u).CopyTo(table, 12);
            Assert.AreEqual(CapabilityState.Unavailable, Read().State);
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }

    [TestMethod]
    public async Task Provider_writes_promotes_and_restores_recorded_lock_table()
    {
        string root = Path.Combine(Path.GetTempPath(), "xisura-voltage-lock-" + Guid.NewGuid().ToString("N"));
        var id = Guid.NewGuid(); var service = Guid.NewGuid(); var client = Guid.NewGuid();
        var identity = new HardwareIdentity("board", "bios", "cpu", "gpu");
        var adapter = new GpuAdapterIdentity(0x28E010DE, 1, 1, 1, 1, 1);
        byte[] hardware = new byte[780];
        BitConverter.GetBytes(780u | 1u << 16).CopyTo(hardware, 0);
        BitConverter.GetBytes(1u).CopyTo(hardware, 8);
        BitConverter.GetBytes(6u).CopyTo(hardware, 12);
        byte[] original = hardware.ToArray();
        int writes = 0;
        try
        {
            var journal = new ControlExecutionJournal(root);
            var state = new ControlExecutionState(1, 17, 1, ControlModeId.Office, PerformanceMode.Quiet, [], [])
                { NativeModeApplyState = ApplyState.Confirmed };
            await journal.SaveAsync(state, identity, id, true, CancellationToken.None, "owner", nameof(SetGpuVoltageLockCommand));
            using var provider = new WindowsHomeHardwareProvider(() => new NvapiVfInterop(fn => (_, bytes) =>
            {
                if (fn == 0xE440B867) hardware.CopyTo(bytes, 0);
                else if (fn == 0x39442CFB) { bytes.CopyTo(hardware, 0); writes++; }
                else Assert.Fail($"Unexpected NVAPI {fn:X8}");
                return 0;
            }, () => [(nint)1], adapterIdentityReader: _ => adapter), () => true, _ => 45, journal);
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            typeof(WindowsHomeHardwareProvider).GetField("identity", flags)!.SetValue(provider, identity);
            typeof(WindowsHomeHardwareProvider).GetField("compatibilityDecision", flags)!.SetValue(provider,
                new CompatibilityDecision(CompatibilityMode.Writable, new([new("gpuVfCurve", CapabilityState.Available, null)]), null, []));
            var command = new SetGpuVoltageLockCommand(id, 975, true) { ClientSessionId = client };
            using (journal.BindGpuOperation(new(id, service, 17, "owner")))
            {
                var apply = typeof(WindowsHomeHardwareProvider).GetMethod("ExecuteGpuVoltageLockLocked", flags)!;
                var result = (CommandResult)apply.Invoke(provider, [command, CancellationToken.None])!;
                Assert.AreEqual(CommandState.Applied, result.State);
                Assert.AreEqual(1, writes);
                Assert.AreEqual(975000u, BitConverter.ToUInt32(hardware, 28));
                Assert.AreEqual(CommandState.Applied, (await provider.PromotePendingGpuVoltageLockAsync(id, client, CancellationToken.None)).State);
                var applied = (await new ControlExecutionJournal(root).ReadAsync(CancellationToken.None)).AppliedGpuVoltageLock;
                Assert.IsNotNull(applied);
                Assert.IsTrue(await provider.VerifyAppliedGpuVoltageLockTargetAsync(applied, CancellationToken.None));
                var session = new ClientControlSessionSnapshot(1, service, new(client, 17, "device", DateTimeOffset.UtcNow),
                    "owner", 1, 42, 1, identity, new(null, null, null, null, false, null));
                await journal.PrepareAppliedGpuVoltageLockRestoreAsync(session, CancellationToken.None);
                Assert.AreEqual(CommandState.Applied, (await provider.RecoverPendingGpuVoltageLockAsync(id, CancellationToken.None)).State);
                CollectionAssert.AreEqual(original, hardware);
                Assert.AreEqual(CommandState.Applied, (await provider.SettlePendingGpuVoltageLockAsync(id, client, CancellationToken.None)).State);
                var finished = await new ControlExecutionJournal(root).ReadAsync(CancellationToken.None);
                Assert.IsNull(finished.AppliedGpuVoltageLock);
                Assert.AreEqual(0, finished.Unresolved.Length);
                Assert.AreEqual(1, finished.GpuVoltageLockSettlements.Length);
                Assert.AreEqual(2, writes);
            }
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }
}
