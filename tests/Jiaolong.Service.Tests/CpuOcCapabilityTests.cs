using System.Reflection;
using Jiaolong.Contracts.Models;
using Jiaolong.Hardware.Abstractions.Compatibility;
using Jiaolong.Hardware.Mechrevo.Controls;
using Jiaolong.Service.Home;

namespace Jiaolong.Service.Tests;

[TestClass]
public sealed class CpuOcCapabilityTests
{
    private static readonly HardwareIdentity Device = new("MRID6-23", "MRID6_23_P_V35", "AMD Ryzen 7 7745HX with Radeon Graphics", "gpu");
    private static readonly CompatibilityDecision Writable = new(CompatibilityMode.Writable,
        new([new("cpuTuning:smu", CapabilityState.Available, null)]), null, []);

    [TestMethod]
    public void Oc_submission_capability_requires_exact_device_raw_smu_and_transport()
    {
        Assert.AreEqual(CapabilityState.Unavailable, WindowsHomeHardwareProvider.OcSubmissionCapability(Writable, Device, true).State);
        Assert.AreEqual(CapabilityState.Available, WindowsHomeHardwareProvider.OcSubmissionCapability(Writable, Device, true, manualUnverifiedCandidateEnabled: true).State);
        Assert.AreEqual(CapabilityState.Available, WindowsHomeHardwareProvider.OcSubmissionCapability(Writable, Device with { BiosVersion = "MRID6_23_P_V39" }, true, manualUnverifiedCandidateEnabled: true).State);
        foreach (var device in new[] { Device with { BoardProduct = "other" }, Device with { BiosVersion = "MRID6_23_P_V99" }, Device with { CpuModel = "other" } })
            Assert.AreEqual(CapabilityState.Unavailable, WindowsHomeHardwareProvider.OcSubmissionCapability(Writable, device, true, manualUnverifiedCandidateEnabled: true).State);
        Assert.AreEqual(CapabilityState.Unavailable, WindowsHomeHardwareProvider.OcSubmissionCapability(Writable, Device, false, manualUnverifiedCandidateEnabled: true).State);
        Assert.AreEqual(CapabilityState.Unavailable, WindowsHomeHardwareProvider.OcSubmissionCapability(Writable with { Mode = CompatibilityMode.ReadOnlySafeMode }, Device, true, manualUnverifiedCandidateEnabled: true).State);
        Assert.AreEqual(CapabilityState.Unavailable, WindowsHomeHardwareProvider.OcSubmissionCapability(Writable with { Capabilities = new([]) }, Device, true, manualUnverifiedCandidateEnabled: true).State);
    }

    [TestMethod]
    public void Oc_fields_advertise_submission_ranges_without_readback_or_verification()
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        using var provider = new WindowsHomeHardwareProvider(() => { }, () => { }, () => []);
        var type = typeof(WindowsHomeHardwareProvider);
        type.GetField("compatibilityDecision", flags)!.SetValue(provider, Writable);
        type.GetField("identity", flags)!.SetValue(provider, Device);
        type.GetField("cpuTuningTransport", flags)!.SetValue(provider, new WindowsCpuTuningTransport(null!, null!, null!, smuLimits: new FakeSmu()));
        var descriptor = WindowsHomeHardwareProvider.OcSubmissionCapability(Writable, Device, true, manualUnverifiedCandidateEnabled: true);
        var fields = (FieldCapability[])type.GetMethod("CreateFieldCapabilities", flags)!.Invoke(provider, [new[] { descriptor }, null, null])!;
        foreach (var (key, min, max, step, unit) in new[] { ("ocEnabledSubmission", 0d, 1d, 1d, "") })
        {
            var field = fields.Single(item => item.Key == key);
            Assert.IsTrue(field.Writable); Assert.IsFalse(field.Readable); Assert.IsNull(field.VerifiedAtUtc);
            Assert.AreEqual(min, field.Minimum); Assert.AreEqual(max, field.Maximum); Assert.AreEqual(step, field.Step);
            Assert.AreEqual(unit, field.Unit); Assert.AreEqual("ocSubmissionUnverified", field.Source);
            Assert.AreEqual("Unknown", field.NativeModeSideEffect);
        }
        var clock = fields.Single(item => item.Key == "ocClockMhzSubmission");
        Assert.IsFalse(clock.Writable); Assert.IsFalse(clock.Readable);
        Assert.IsNull(clock.Minimum); Assert.IsNull(clock.Maximum); Assert.IsNull(clock.Step);
        Assert.AreEqual("", clock.Unit);
        Assert.AreEqual("ocClockFieldSemanticsUncertain", clock.Source);
        foreach (var (key, reason) in new[] { ("ocClockOffsetMhzSubmission", "ocClockFieldSemanticsUncertain"),
            ("ocVoltageMillivoltsSubmission", "ocVoltageFieldSemanticsUncertain") })
        {
            var field = fields.Single(item => item.Key == key);
            Assert.IsFalse(field.Writable); Assert.IsFalse(field.Readable);
            Assert.IsNull(field.Minimum); Assert.IsNull(field.Maximum); Assert.IsNull(field.Step);
            Assert.AreEqual("", field.Unit); Assert.AreEqual(reason, field.Source);
        }
    }

    [TestMethod]
    public void Oc_temperature_requires_valid_fresh_independent_sample()
    {
        var now = DateTimeOffset.UtcNow;
        var sample = new HardwareSnapshot(now, "normal", 55, null, null, null) { CpuTemperatureObservedAtUtc = now };
        Assert.IsTrue(WindowsHomeHardwareProvider.IsSafeOcTelemetry(sample, now));
        Assert.IsFalse(WindowsHomeHardwareProvider.IsSafeOcTelemetry(sample with { CpuTemperatureC = -1 }, now));
        Assert.IsFalse(WindowsHomeHardwareProvider.IsSafeOcTelemetry(sample with { CpuTemperatureC = 80 }, now));
        Assert.IsFalse(WindowsHomeHardwareProvider.IsSafeOcTelemetry(sample with { CpuTemperatureC = double.NaN }, now));
        Assert.IsFalse(WindowsHomeHardwareProvider.IsSafeOcTelemetry(sample with { CpuTemperatureObservedAtUtc = now.AddSeconds(-4) }, now));
        Assert.IsFalse(WindowsHomeHardwareProvider.IsSafeOcTelemetry(sample with { CpuTemperatureObservedAtUtc = null }, now));
    }

    private sealed class FakeSmu : ISmuCpuLimitTransport
    {
        public CpuSmuLimitSnapshot ReadLimitSnapshot(CancellationToken token) => throw new NotSupportedException();
        public void WriteAdvancedLimit(RyzenSmuLimitWrite write, CancellationToken token) => throw new NotSupportedException();
    }
}
