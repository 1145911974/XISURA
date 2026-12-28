using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Errors;
using Jiaolong.Contracts.Models;
using Jiaolong.Service.Home;

namespace Jiaolong.Service.Tests;

public sealed partial class MiProviderLifecycleTests
{
    [TestMethod]
    public async Task Fan_stop_refuses_unacknowledged_nonmapping_checkpoint()
    {
        var ports = new BldingLifecycleTests.PortBus();
        ports.Registers[0x1060] = 0x80;
        bool failPending = false;
        using var fixture = await FirmwareFixture.Create(0, (allowed, readAllowed, writer) => ports.Create(record =>
        {
            writer!(record);
            if (failPending && record.Pending.Count > 0) throw new IOException("fakeCheckpointAckLost");
        }, allowed, readAllowed));
        var transport = (BldingFanEcTransport)InvokeMappingProvider(fixture.Provider, "CreateFanTransport")!;
        typeof(WindowsHomeHardwareProvider).GetField("fanTransport", Private)!.SetValue(fixture.Provider, transport);
        transport.Open();
        failPending = true;
        Assert.AreEqual("fakeCheckpointAckLost", Assert.ThrowsExactly<IOException>(() => transport.SetTargets(40, 41)).Message);
        Assert.IsFalse(transport.HasWritten);
        Assert.IsFalse(await fixture.Provider.StopClientFanDynamicsAsync(CancellationToken.None),
            "A persisted but unacknowledged EC checkpoint must not be reported as safely stopped.");
    }

    [TestMethod]
    public async Task Failed_ec_release_defers_firmware_restore_until_release_succeeds()
    {
        var ports = new BldingLifecycleTests.PortBus { MappingGatesTargets = true };
        ports.Registers[0x1060] = 0;
        ports.IgnoreValueWrite = (address, _) => address == 0x1060;
        bool rejectCompletion = false;
        using var fixture = await FirmwareFixture.Create(1, (allowed, readAllowed, writer) => ports.Create(record =>
        {
            if (rejectCompletion && record.MappingLease?.Restored == true) throw new IOException("fakeFinalCheckpointUnavailable");
            writer!(record);
        }, allowed, readAllowed));
        fixture.Prepare();
        var transport = (BldingFanEcTransport)InvokeMappingProvider(fixture.Provider, "CreateFanTransport")!;
        typeof(WindowsHomeHardwareProvider).GetField("fanTransport", Private)!.SetValue(fixture.Provider, transport);
        Assert.AreEqual("bldingFanMappingNotConfirmed", Assert.ThrowsExactly<IOException>(transport.Open).Message);
        int firmwareWrites = fixture.Bus.Writes;
        rejectCompletion = true;
        Assert.ThrowsExactly<IOException>(() => InvokeMappingProvider(fixture.Provider, "ReleaseFanLocked"));
        Assert.AreEqual(firmwareWrites, fixture.Bus.Writes, "Failed EC release must not restore the firmware flag.");
        Assert.AreEqual((byte)0, fixture.Bus.Value);
        rejectCompletion = false;
        InvokeMappingProvider(fixture.Provider, "ReleaseFanLocked");
        Assert.AreEqual((byte)1, fixture.Bus.Value);
        Assert.AreEqual(firmwareWrites + 1, fixture.Bus.Writes);
    }

    [TestMethod]
    public async Task Fan_apply_failure_reports_only_confirmed_mapping_reason_after_successful_cleanup()
    {
        foreach (var error in new Exception[]
        {
            new IOException("bldingFanMappingNotConfirmed"),
            new IOException("unknownFanFailure"),
            new InvalidOperationException("bldingFanMappingNotConfirmed")
        })
        {
            var ports = new BldingLifecycleTests.PortBus { MappingGatesTargets = true, ThrowOnUnmappedTargetRead = true };
            ports.Registers[0x1060] = 0;
            ports.IgnoreValueWrite = (address, _) => address == 0x1060;
            using var fixture = await FirmwareFixture.Create(0, (allowed, readAllowed, writer) => ports.Create(writer, allowed, readAllowed));
            var transport = (BldingFanEcTransport)InvokeMappingProvider(fixture.Provider, "CreateFanTransport")!;
            typeof(WindowsHomeHardwareProvider).GetField("fanTransport", Private)!.SetValue(fixture.Provider, transport);
            var mappingError = Assert.ThrowsExactly<IOException>(transport.Open);
            Assert.AreEqual("bldingFanMappingNotConfirmed", mappingError.Message);
            var operation = Guid.NewGuid();
            var originalError = error is IOException && error.Message == mappingError.Message ? mappingError : error;
            var result = (CommandResult)typeof(WindowsHomeHardwareProvider)
                .GetMethod("HandleFanApplyFailureLocked", Private)!.Invoke(fixture.Provider, [operation, originalError])!;
            Assert.AreEqual(CommandState.Rejected, result.State);
            Assert.AreEqual(ErrorCode.HardwareWriteFailed, result.Error!.Code);
            Assert.AreEqual(operation, result.Error.CorrelationId);
            Assert.AreEqual(error is IOException && error.Message == "bldingFanMappingNotConfirmed",
                result.Error.Details.TryGetValue("reason", out var reason));
            if (reason is not null) Assert.AreEqual("bldingFanMappingNotConfirmed", reason);
            if (error is IOException && error.Message == "bldingFanMappingNotConfirmed")
                Assert.AreEqual(HardwareMutation.NoMutation, result.Mutation);
            Assert.IsTrue(transport.LeaseCompleted);
            Assert.IsNull(typeof(WindowsHomeHardwareProvider).GetField("fanTransport", Private)!.GetValue(fixture.Provider),
                "A settled mapping lease must not retain a writer bound to an earlier session.");
            int writes = ports.ValueWrites;
            var released = (CommandResult)typeof(WindowsHomeHardwareProvider).GetMethod("ExecuteFanLocked", Private)!
                .Invoke(fixture.Provider, [new ReleaseFanControlCommand(Guid.NewGuid(), ReleaseReason.UserRequested), CancellationToken.None])!;
            Assert.AreEqual(CommandState.Applied, released.State);
            Assert.AreEqual(HardwareMutation.NoMutation, released.Mutation);
            Assert.AreEqual(writes, ports.ValueWrites, "Releasing an already settled lease must not write EC values.");
            Assert.AreEqual(0, ports.UnmappedTargetReads);
        }
    }

    [TestMethod]
    public async Task Fan_mapping_apply_failure_retains_recovery_required_when_cleanup_fails()
    {
        var ports = new BldingLifecycleTests.PortBus { MappingGatesTargets = true };
        ports.Registers[0x1060] = 0;
        ports.IgnoreValueWrite = (address, _) => address == 0x1060;
        bool rejectCompletion = false;
        using var fixture = await FirmwareFixture.Create(0, (allowed, readAllowed, writer) => ports.Create(record =>
        {
            if (rejectCompletion && record.MappingLease?.Restored == true)
                throw new IOException("fakeFinalCheckpointUnavailable");
            writer!(record);
        }, allowed, readAllowed));
        var transport = (BldingFanEcTransport)InvokeMappingProvider(fixture.Provider, "CreateFanTransport")!;
        typeof(WindowsHomeHardwareProvider).GetField("fanTransport", Private)!.SetValue(fixture.Provider, transport);
        var error = Assert.ThrowsExactly<IOException>(transport.Open);
        Assert.AreEqual("bldingFanMappingNotConfirmed", error.Message);
        rejectCompletion = true;
        var result = (CommandResult)typeof(WindowsHomeHardwareProvider)
            .GetMethod("HandleFanApplyFailureLocked", Private)!.Invoke(fixture.Provider, [Guid.NewGuid(), error])!;
        Assert.AreEqual(CommandState.RecoveryRequired, result.State);
        Assert.AreEqual(ErrorCode.RollbackFailed, result.Error!.Code);
        Assert.IsFalse(result.Error.Details.ContainsKey("reason"));
        Assert.IsFalse(transport.LeaseCompleted);
        Assert.IsFalse(await fixture.Provider.StopClientFanDynamicsAsync(CancellationToken.None),
            "An unsettled EC mapping must not be reported as safely stopped.");
        rejectCompletion = false;
        InvokeMappingProvider(fixture.Provider, "ReleaseFanLocked");
        Assert.IsTrue(await fixture.Provider.StopClientFanDynamicsAsync(CancellationToken.None));
    }
}
