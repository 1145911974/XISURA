using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;
using Jiaolong.Service.Home;
using Jiaolong.Hardware.Abstractions.Compatibility;
using Jiaolong.Hardware.Mechrevo.Controls;
using System.Reflection;

namespace Jiaolong.Service.Tests;

[TestClass]
public sealed class SmuProviderSubmissionTests
{
    [TestMethod]
    public void Submission_capabilities_require_matching_device_and_transport_without_claiming_readback()
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        using var provider = new WindowsHomeHardwareProvider(() => { }, () => { }, () => []);
        var type = typeof(WindowsHomeHardwareProvider);
        var capability = new CapabilityDescriptor("cpuTuning:smu", CapabilityState.Available, null);
        type.GetField("compatibilityDecision", flags)!.SetValue(provider, new CompatibilityDecision(CompatibilityMode.Writable, new([capability]), null, []));
        type.GetField("identity", flags)!.SetValue(provider, new HardwareIdentity("MRID6-23", "MRID6_23_P_V35", "AMD Ryzen 7 7745HX with Radeon Graphics", "gpu"));
        var method = type.GetMethod("CreateFieldCapabilities", flags)!;
        FieldCapability[] Read() => (FieldCapability[])method.Invoke(provider, [new[] { capability }, null, null])!;
        Assert.IsFalse(Read().Single(f => f.Key == "stapmWattsSubmission").Writable);
        type.GetField("cpuTuningTransport", flags)!.SetValue(provider, new WindowsCpuTuningTransport(null!, null!, null!, smuLimits: new FakeSmu()));
        foreach (string key in new[] { "stapmWattsSubmission", "fastPptWattsSubmission", "slowPptWattsSubmission", "vrmCurrentMilliampsSubmission", "rsmuTemperatureCSubmission" })
        {
            var field = Read().Single(f => f.Key == key);
            Assert.IsTrue(field.Writable, key);
            Assert.IsFalse(field.Readable, key);
            Assert.IsNull(field.VerifiedAtUtc, key);
            Assert.AreEqual("Unknown", field.NativeModeSideEffect, key);
        }
        type.GetField("identity", flags)!.SetValue(provider, new HardwareIdentity("other", "MRID6_23_P_V35", "AMD Ryzen 7 7745HX with Radeon Graphics", "gpu"));
        Assert.IsFalse(Read().Single(f => f.Key == "stapmWattsSubmission").Writable);
    }

    private sealed class FakeSmu : ISmuCpuLimitTransport
    {
        public int Calls { get; private set; }
        public CpuSmuLimitSnapshot ReadLimitSnapshot(CancellationToken token) { Calls++; throw new NotSupportedException(); }
        public void WriteAdvancedLimit(RyzenSmuLimitWrite write, CancellationToken token) { Calls++; throw new NotSupportedException(); }
    }

    private sealed class RecordingSmu : ISmuCpuLimitTransport
    {
        public List<RyzenSmuLimitWrite> Writes { get; } = [];
        public CpuSmuLimitSnapshot ReadLimitSnapshot(CancellationToken token) => throw new AssertFailedException("Unexpected SMU read");
        public void WriteAdvancedLimit(RyzenSmuLimitWrite write, CancellationToken token) => Writes.Add(write);
    }

    [TestMethod]
    public async Task Actual_provider_dispatches_oc_from_derived_capability_without_manifest_oc_entry()
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        using var provider = new WindowsHomeHardwareProvider(() => { }, () => { }, () => [],
            smuSubmissionAcPower: () => true,
            smuSubmissionTelemetry: () => new HardwareSnapshot(DateTimeOffset.UtcNow, "fake", 45, null, null, null)
            { CpuTemperatureObservedAtUtc = DateTimeOffset.UtcNow });
        var type = typeof(WindowsHomeHardwareProvider);
        var smu = new RecordingSmu();
        type.GetField("compatibilityDecision", flags)!.SetValue(provider, new CompatibilityDecision(CompatibilityMode.Writable,
            new([new CapabilityDescriptor("cpuTuning:smu", CapabilityState.Available, null)]), null, []));
        type.GetField("identity", flags)!.SetValue(provider, new HardwareIdentity("MRID6-23", "MRID6_23_P_V35", "AMD Ryzen 7 7745HX with Radeon Graphics", "gpu"));
        type.GetField("cpuTuningTransport", flags)!.SetValue(provider, new WindowsCpuTuningTransport(null!, null!, null!, smuLimits: smu));
        var published = (FieldCapability[])type.GetMethod("CreateFieldCapabilities", flags)!
            .Invoke(provider, [new[] { new CapabilityDescriptor("cpuTuning:oc", CapabilityState.Available, null) }, null, null])!;
        Assert.IsFalse(published.Single(item => item.Key == "ocClockOffsetMhzSubmission").Writable);
        Assert.IsFalse(published.Single(item => item.Key == "ocVoltageMillivoltsSubmission").Writable);
        foreach (var (field, value) in new[] { (CpuSmuLimitField.OcEnabled, 1), (CpuSmuLimitField.OcEnabled, 0),
            (CpuSmuLimitField.OcClockMhz, 3800), (CpuSmuLimitField.OcClockOffsetMhz, -100), (CpuSmuLimitField.OcVoltageMillivolts, 1000) })
        {
            var result = await provider.ExecuteAsync(new SubmitCpuSmuLimitCommand(Guid.NewGuid(), field, value, true), CancellationToken.None);
            if (field is CpuSmuLimitField.OcClockMhz or CpuSmuLimitField.OcClockOffsetMhz or CpuSmuLimitField.OcVoltageMillivolts)
            {
                Assert.AreEqual(CommandState.Rejected, result.State);
                Assert.AreEqual(field == CpuSmuLimitField.OcVoltageMillivolts ? "ocVoltageFieldSemanticsUncertain" : "ocClockFieldSemanticsUncertain", result.Error?.Details.GetValueOrDefault("reason"));
                Assert.AreEqual(HardwareMutation.NoMutation, result.Mutation);
                Assert.AreEqual("NoMutation", result.SubmissionStatus);
                Assert.AreEqual(2, smu.Writes.Count, "Ambiguous frequency cannot reach SMU.");
                continue;
            }
            Assert.AreEqual(CommandState.Applied, result.State, field.ToString());
            Assert.AreEqual(HardwareMutation.Changed, result.Mutation, field.ToString());
            Assert.AreEqual("SubmittedUnverified", result.SubmissionStatus, field.ToString());
            Assert.AreEqual("Unavailable", result.RestorationStatus);
            Assert.IsNull(result.VerifiedState);
        }
        CollectionAssert.AreEqual(new[] { new RyzenSmuLimitWrite(false, 0x5D, 0), new RyzenSmuLimitWrite(false, 0x5E, 0) }, smu.Writes);
    }

    [TestMethod]
    public async Task Actual_provider_refuses_oc_when_any_submission_guard_fails()
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        foreach (string scenario in new[] { "board", "bios", "cpu", "transport", "smu", "readOnly", "ac", "thermal", "stale", "risk", "paused" })
        {
            using var provider = new WindowsHomeHardwareProvider(() => { }, () => { }, () => [],
                smuSubmissionAcPower: () => scenario != "ac",
                smuSubmissionTelemetry: () => new HardwareSnapshot(DateTimeOffset.UtcNow, "fake", scenario == "thermal" ? 80 : 45, null, null, null)
                { CpuTemperatureObservedAtUtc = DateTimeOffset.UtcNow.AddSeconds(scenario == "stale" ? -10 : 0) });
            var type = typeof(WindowsHomeHardwareProvider);
            var smu = new RecordingSmu();
            type.GetField("compatibilityDecision", flags)!.SetValue(provider, new CompatibilityDecision(
                scenario == "readOnly" ? CompatibilityMode.ReadOnlySafeMode : CompatibilityMode.Writable,
                new([new CapabilityDescriptor("cpuTuning:smu", scenario == "smu" ? CapabilityState.Unavailable : CapabilityState.Available, null)]), null, []));
            type.GetField("identity", flags)!.SetValue(provider, new HardwareIdentity(scenario == "board" ? "other" : "MRID6-23",
                scenario == "bios" ? "other" : "MRID6_23_P_V35", scenario == "cpu" ? "other" : "AMD Ryzen 7 7745HX with Radeon Graphics", "gpu"));
            if (scenario != "transport")
                type.GetField("cpuTuningTransport", flags)!.SetValue(provider, new WindowsCpuTuningTransport(null!, null!, null!, smuLimits: smu));
            if (scenario == "paused") provider.SetBackgroundWorkPaused(true);
            var result = await provider.ExecuteAsync(new SubmitCpuSmuLimitCommand(Guid.NewGuid(), CpuSmuLimitField.OcEnabled, 1, scenario != "risk"), CancellationToken.None);
            Assert.AreEqual(CommandState.Rejected, result.State, scenario);
            Assert.AreEqual(HardwareMutation.NoMutation, result.Mutation, scenario);
            Assert.AreEqual("NoMutation", result.SubmissionStatus, scenario);
            Assert.AreEqual(0, smu.Writes.Count, scenario);
        }
    }

    [TestMethod]
    public void Dispatch_is_once_and_only_a_returned_response_is_unverified_submission()
    {
        var command = new SubmitCpuSmuLimitCommand(Guid.NewGuid(), CpuSmuLimitField.StapmMilliwatts, 55000, true);
        int calls = 0;
        var result = WindowsHomeHardwareProvider.SubmitCpuSmuCore(command, () => { calls++; return Task.CompletedTask; }, CancellationToken.None);
        Assert.AreEqual("SubmittedUnverified", result.SubmissionStatus);
        Assert.AreEqual("Unavailable", result.RestorationStatus);
        Assert.IsNull(result.VerifiedState);
        result = WindowsHomeHardwareProvider.SubmitCpuSmuCore(command, () => { calls++; throw new IOException("response lost"); }, CancellationToken.None);
        Assert.AreEqual(HardwareMutation.Unknown, result.Mutation);
        Assert.AreEqual("Unknown", result.SubmissionStatus);
        result = WindowsHomeHardwareProvider.SubmitCpuSmuCore(command, () => { calls++; return Task.CompletedTask; }, new CancellationToken(true));
        Assert.AreEqual(HardwareMutation.NoMutation, result.Mutation);
        Assert.AreEqual(2, calls);
    }
}
