using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;
using Jiaolong_ControlCenter.Prototype.Controls;

namespace Jiaolong.ControlCenter.Tests;

[TestClass]
public sealed class SmuLimitSubmissionTests
{
    [TestMethod]
    public void Explicit_targets_convert_units_and_reject_invalid_values()
    {
        foreach (var (key, value, field, raw) in new[] {
            ("stapmWatts", 45.001, CpuSmuLimitField.StapmMilliwatts, 45001),
            ("fastPptWatts", 120d, CpuSmuLimitField.FastPptMilliwatts, 120000),
            ("slowPptWatts", 55d, CpuSmuLimitField.SlowPptMilliwatts, 55000),
            ("vrmCurrentMilliamps", 90000d, CpuSmuLimitField.VrmMilliamps, 90000),
            ("rsmuTemperatureC", 85d, CpuSmuLimitField.RsmuTemperatureC, 85) })
        {
            var command = SmuLimitSubmission.Create(key, value);
            Assert.IsNotNull(command);
            Assert.AreEqual(field, command.Field);
            Assert.AreEqual(raw, command.Value);
            Assert.IsTrue(command.RiskConfirmed);
        }
        foreach (double? value in new double?[] { null, double.NaN, double.PositiveInfinity, 44.999, 120.001, 55.0001 })
            Assert.IsNull(SmuLimitSubmission.Create("stapmWatts", value));
        Assert.IsNull(SmuLimitSubmission.Create("pptWatts", 55));
        Assert.IsNull(SmuLimitSubmission.Create("vrmCurrentMilliamps", 90000.5));
        Assert.IsNull(SmuLimitSubmission.Create("rsmuTemperatureC", 85.5));
    }

    [TestMethod]
    public void Only_explicit_submission_capability_on_ac_grants_permission()
    {
        var field = new FieldCapability("stapmWattsSubmission", CapabilityState.Available,
            false, true, 45, 75, 0.001, "W", "smuSubmissionUnverified", "Unknown", null, 0);
        var caps = new CapabilitySnapshot([]) { IsOnAcPower = true, Fields = [field] };
        Assert.IsTrue(SmuLimitSubmission.CanSubmit(caps, "stapmWatts"));
        Assert.IsFalse(SmuLimitSubmission.CanSubmit(caps with { IsOnAcPower = false }, "stapmWatts"));
        Assert.IsFalse(SmuLimitSubmission.CanSubmit(caps with { Fields = [field with { Writable = false }] }, "stapmWatts"));
        Assert.IsFalse(SmuLimitSubmission.CanSubmit(caps, "fastPptWatts"));
        Assert.IsFalse(SmuLimitSubmission.CanSubmit(caps, "pptWatts"));
        foreach (string key in new[] { "ocEnabled", "ocVoltageMillivolts" })
        {
            var submission = field with { Key = key + "Submission", Minimum = 0, Maximum = 1200 };
            var independent = caps with { Items = [new("cpuTuning", CapabilityState.Unavailable, "cpuTuningReadFailed")], Fields = [submission] };
            Assert.IsTrue(SmuLimitSubmission.CanSubmit(independent, key));
            Assert.IsFalse(SmuLimitSubmission.CanSubmit(independent with { IsOnAcPower = false }, key));
            Assert.IsFalse(SmuLimitSubmission.CanSubmit(independent with { Fields = [submission with { Writable = false }] }, key));
        }
    }

    [TestMethod]
    public void Oc_manual_commands_keep_units_and_require_explicit_capability()
    {
        foreach (var (key, value, field) in new[]
        {
            ("ocEnabled", 1d, CpuSmuLimitField.OcEnabled),
            ("ocClockMhz", 3800d, CpuSmuLimitField.OcClockMhz),
            ("ocVoltageMillivolts", 1000d, CpuSmuLimitField.OcVoltageMillivolts)
        })
        {
            var command = SmuLimitSubmission.Create(key, value);
            Assert.IsNotNull(command);
            Assert.AreEqual(field, command.Field);
            Assert.AreEqual((int)value, command.Value);
            Assert.IsTrue(command.RiskConfirmed);
            Assert.IsFalse(SmuLimitSubmission.CanSubmit(new CapabilitySnapshot([]) { IsOnAcPower = true }, key));
        }
        Assert.IsNull(SmuLimitSubmission.Create("ocEnabled", 2));
        Assert.IsNull(SmuLimitSubmission.Create("ocClockMhz", 3800.5));
        Assert.IsNull(SmuLimitSubmission.Create("ocVoltageMillivolts", 1001));
        var clock = new FieldCapability("ocClockMhzSubmission", CapabilityState.Unavailable,
            false, false, null, null, null, "", "ocClockFieldSemanticsUncertain", "Unknown", null, 0);
        var caps = new CapabilitySnapshot([]) { IsOnAcPower = true, Fields = [clock] };
        string? reason = SmuLimitSubmission.OcClockUnavailableReason(caps);
        Assert.IsNotNull(reason);
        StringAssert.Contains(reason, "当前平台暂未开放全核定频写入");
        StringAssert.Contains(reason, "当前不发送");
        Assert.IsFalse(SmuLimitSubmission.CanSubmit(caps, "ocClockMhz"));
        Assert.IsNull(SmuLimitSubmission.OcClockUnavailableReason(null));
        Assert.IsNull(SmuLimitSubmission.OcClockUnavailableReason(caps with { Fields = [clock with { Source = "other" }] }));
        Assert.IsNull(SmuLimitSubmission.OcClockUnavailableReason(caps with { Fields = [clock with { Key = "ocVoltageMillivoltsSubmission" }] }));
        foreach (string key in new[] { "ocEnabled", "ocVoltageMillivolts" })
        {
            var allowed = clock with { Key = key + "Submission", Availability = CapabilityState.Available,
                Writable = true, Minimum = 0, Maximum = 1200 };
            Assert.IsTrue(SmuLimitSubmission.CanSubmit(caps with { Fields = [clock, allowed] }, key));
        }
    }
}
