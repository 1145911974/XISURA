using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Errors;
using Jiaolong.Contracts.Models;
using Jiaolong_ControlCenter.Prototype.Controls;

namespace Jiaolong.ControlCenter.Tests;

[TestClass]
public sealed class OemLimitSubmissionTests
{
    [TestMethod]
    public void Only_explicit_valid_single_field_values_produce_submissions()
    {
        foreach (var (key, value, field) in new[] {
            ("temperatureLimitC", 85d, CpuOemLimitField.TemperatureLimitC),
            ("splWatts", 55d, CpuOemLimitField.SplWatts),
            ("spptWatts", 65d, CpuOemLimitField.SpptWatts) })
        {
            var command = OemLimitSubmission.Create(key, value);
            Assert.IsNotNull(command);
            Assert.AreEqual(field, command.Field);
            Assert.AreEqual((int)value, command.Value);
            Assert.IsTrue(command.RiskConfirmed);
            Assert.AreNotEqual(Guid.Empty, command.OperationId);
        }
        foreach (double? value in new double?[] { null, double.NaN, double.PositiveInfinity, 44, 76, 55.5 })
            Assert.IsNull(OemLimitSubmission.Create("splWatts", value));
        Assert.IsNull(OemLimitSubmission.Create("advancedCpuTuning", 55));
    }

    [TestMethod]
    public void Submission_permission_does_not_require_or_grant_verified_readback()
    {
        var field = new FieldCapability("splWattsSubmission", CapabilityState.Available,
            false, true, 45, 75, 1, "W", "oemSubmission", "Unknown", null, 3);
        var caps = new CapabilitySnapshot([]) { IsOnAcPower = true, Fields = [field] };
        Assert.IsTrue(OemLimitSubmission.CanSubmit(caps, "splWatts"));
        Assert.IsFalse(OemLimitSubmission.CanSubmit(caps with { IsOnAcPower = false }, "splWatts"));
        Assert.IsFalse(OemLimitSubmission.CanSubmit(caps with { Fields = [field with { Writable = false }] }, "splWatts"));
        Assert.IsFalse(OemLimitSubmission.CanSubmit(caps, "spptWatts"));
    }

    [TestMethod]
    public void Rejected_and_unresolved_submissions_are_described_separately()
    {
        var result = new CommandResult(Guid.NewGuid(), CommandState.Rejected, null, RequiredUserAction.None, null, false)
            { Mutation = HardwareMutation.NoMutation };
        StringAssert.Contains(OemLimitSubmission.DescribeResult(result), "未提交");
        StringAssert.Contains(OemLimitSubmission.DescribeResult(result with { SubmissionStatus = "Unknown" }), "此前提交结果未知");
        StringAssert.Contains(OemLimitSubmission.DescribeResult(result with { Mutation = HardwareMutation.Unknown, SubmissionStatus = "Unknown" }), "提交结果未知");
        StringAssert.Contains(OemLimitSubmission.DescribeResult(result with { Mutation = HardwareMutation.Changed, SubmissionStatus = "SubmittedUnverified" }), "生效未验证");
        foreach (var (reason, expected) in new[] {
            ("smuSubmissionRecoveryOwnershipConflict", "归属"), ("ocOwnershipUnresolved", "归属"),
            ("smuSubmissionUnavailable", "能力"), ("acPowerRequired", "交流电源"), ("cpuThermalHeadroomRequired", "温度") })
        {
            var error = ServiceError.Create(ErrorCode.ValidationFailed, result.OperationId, false) with { Details = new() { ["reason"] = reason } };
            StringAssert.Contains(OemLimitSubmission.DescribeResult(result with { Error = error }), expected);
        }
        const string baselineReason = "ocCandidateRequiresStaticIdleBaseline";
        var baselineError = ServiceError.Create(ErrorCode.CapabilityUnavailable, result.OperationId, false)
            with { Details = new() { ["reason"] = baselineReason } };
        var rejected = result with { Error = baselineError };
        string message = OemLimitSubmission.DescribeResult(rejected);
        foreach (string requirement in new[] { "未提交", "会话开始前", "当前", "静态灯光", "风扇接管", "强冷", "重新打开" })
            StringAssert.Contains(message, requirement);
        Assert.AreEqual(baselineReason, rejected.Error!.Details["reason"]);
    }
}
