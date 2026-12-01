using System.Reflection;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;
using Jiaolong.Hardware.Abstractions.Compatibility;
using Jiaolong.Hardware.Mechrevo.Controls;
using Jiaolong.Hardware.Mechrevo.Wmi;
using Jiaolong.Service.Home;

namespace Jiaolong.Service.Tests;

[TestClass]
public sealed class OemProviderSubmissionTests
{
    [TestMethod]
    public void A_returned_wmi_response_is_a_submission_not_a_verified_readback()
    {
        int calls = 0;
        var result = Invoke(() => { calls++; return Task.FromResult(new MiReadResult([], DataQuality.Good, null)); });
        Assert.AreEqual(1, calls);
        Assert.AreEqual(CommandState.Applied, result.State);
        Assert.AreEqual("SubmittedUnverified", result.SubmissionStatus);
        Assert.AreEqual("Unavailable", result.RestorationStatus);
        Assert.IsNull(result.VerifiedState);
    }

    [TestMethod]
    public void Empty_response_after_attempt_is_unknown_without_retry()
    {
        int calls = 0;
        var result = Invoke(() => { calls++; return Task.FromResult(new MiReadResult(null, DataQuality.Unknown, "emptyWriteResponse")); });
        Assert.AreEqual(1, calls);
        Assert.AreEqual(CommandState.RecoveryRequired, result.State);
        Assert.AreEqual(HardwareMutation.Unknown, result.Mutation);
        Assert.AreEqual("Unknown", result.SubmissionStatus);
        Assert.AreEqual("Unavailable", result.RestorationStatus);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void Dispatch_exception_preserves_before_or_after_attempt(bool attempted)
    {
        var error = new IOException("write interrupted");
        error.Data["miWriteAttempted"] = attempted;
        var result = Invoke(() => Task.FromException<MiReadResult>(error));
        Assert.AreEqual(attempted ? CommandState.RecoveryRequired : CommandState.Rejected, result.State);
        Assert.AreEqual(attempted ? HardwareMutation.Unknown : HardwareMutation.NoMutation, result.Mutation);
    }

    [TestMethod]
    public void Cancellation_before_dispatch_is_known_no_mutation()
    {
        int calls = 0;
        var result = Invoke(() => { calls++; throw new AssertFailedException("Must not dispatch."); }, new CancellationToken(true));
        Assert.AreEqual(0, calls);
        Assert.AreEqual(CommandState.Rejected, result.State);
        Assert.AreEqual(HardwareMutation.NoMutation, result.Mutation);
    }

    [TestMethod]
    public void Missing_attempt_evidence_after_dispatch_is_unknown()
    {
        var result = Invoke(() => Task.FromException<MiReadResult>(new IOException("lost attempt evidence")));
        Assert.AreEqual(CommandState.RecoveryRequired, result.State);
        Assert.AreEqual(HardwareMutation.Unknown, result.Mutation);
        Assert.AreEqual("Unknown", result.SubmissionStatus);
    }

    [TestMethod]
    public void Missing_write_transport_is_known_no_mutation()
    {
        var result = Invoke(() => Task.FromResult(new MiReadResult(null, DataQuality.Unknown, "writeTransportUnavailable")));
        Assert.AreEqual(CommandState.Rejected, result.State);
        Assert.AreEqual(HardwareMutation.NoMutation, result.Mutation);
    }

    [TestMethod]
    public void Oem_submission_capabilities_never_claim_readback_or_mode_preservation()
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        using var provider = new WindowsHomeHardwareProvider(() => { }, () => { }, () => []);
        var capability = new CapabilityDescriptor("cpuTuning", CapabilityState.Available, null);
        var type = typeof(WindowsHomeHardwareProvider);
        type.GetField("compatibilityDecision", flags)!.SetValue(provider,
            new CompatibilityDecision(CompatibilityMode.Writable, new([capability]), null, []));
        type.GetField("cpuTuningTransport", flags)!.SetValue(provider, new WindowsCpuTuningTransport(null!, null!, null!));
        var fields = (FieldCapability[])type.GetMethod("CreateFieldCapabilities", flags)!.Invoke(provider, [new[] { capability }, null, null])!;
        foreach (string key in new[] { "temperatureLimitCSubmission", "splWattsSubmission", "spptWattsSubmission" })
        {
            var item = fields.Single(item => item.Key == key);
            Assert.IsTrue(item.Writable, key);
            Assert.IsFalse(item.Readable, key);
            Assert.IsNull(item.VerifiedAtUtc, key);
            Assert.AreEqual("Unknown", item.NativeModeSideEffect, key);
            Assert.AreEqual("oemSubmissionUnverified", item.Source, key);
        }
        foreach (string key in new[] { "temperatureLimitC", "splWatts", "spptWatts" })
            Assert.IsFalse(fields.Single(item => item.Key == key).Writable, key);
    }

    private static CommandResult Invoke(Func<Task<MiReadResult>> dispatch, CancellationToken token = default)
    {
        var method = typeof(WindowsHomeHardwareProvider).GetMethod("SubmitCpuOemCore", BindingFlags.Static | BindingFlags.NonPublic);
        Assert.IsNotNull(method, "Provider submission route missing.");
        return (CommandResult)method.Invoke(null, [new SubmitCpuOemLimitCommand(Guid.NewGuid(), CpuOemLimitField.SplWatts, 55, true), dispatch, token])!;
    }
}
