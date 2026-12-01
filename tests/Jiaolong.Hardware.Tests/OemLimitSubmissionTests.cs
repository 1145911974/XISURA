using Jiaolong.Hardware.Mechrevo.Controls;
using Jiaolong.Hardware.Mechrevo.Wmi;

namespace Jiaolong.Hardware.Tests;

[TestClass]
public sealed class OemLimitSubmissionTests
{
    [TestMethod]
    [DataRow(CpuTuningField.TemperatureLimitC, 85, 4)]
    [DataRow(CpuTuningField.SplWatts, 55, 2)]
    [DataRow(CpuTuningField.SpptWatts, 65, 3)]
    public async Task Manual_submission_sends_only_the_requested_oem_field(CpuTuningField field, int value, int selector)
    {
        var bus = new Bus();
        var result = await Submit(Transport(bus), field, value, CancellationToken.None);
        Assert.AreEqual(DataQuality.Good, result.Quality);
        Assert.AreEqual(1, bus.Requests.Count);
        var packet = bus.Requests.Single();
        Assert.AreEqual(32, packet.Length);
        Assert.AreEqual((byte)251, packet[1]);
        Assert.AreEqual((byte)23, packet[3]);
        Assert.AreEqual((byte)selector, packet[4]);
        Assert.AreEqual((byte)value, packet[5]);
        Assert.IsTrue(packet.Skip(6).All(value => value == 0));
        Assert.AreEqual(0, bus.Reads);
    }

    [TestMethod]
    public async Task Invalid_input_and_pre_cancel_are_rejected_before_dispatch()
    {
        var bus = new Bus();
        var transport = Transport(bus);
        await Assert.ThrowsExactlyAsync<ArgumentOutOfRangeException>(() => Submit(transport, CpuTuningField.TemperatureLimitC, 101, CancellationToken.None));
        await Assert.ThrowsExactlyAsync<ArgumentOutOfRangeException>(() => Submit(transport, CpuTuningField.SplWatts, 44, CancellationToken.None));
        await Assert.ThrowsExactlyAsync<ArgumentOutOfRangeException>(() => Submit(transport, CpuTuningField.SpptWatts, 76, CancellationToken.None));
        await Assert.ThrowsExactlyAsync<ArgumentOutOfRangeException>(() => Submit(transport, CpuTuningField.BoostEnabled, 1, CancellationToken.None));
        await Assert.ThrowsExactlyAsync<OperationCanceledException>(() => Submit(transport, CpuTuningField.SplWatts, 55, new CancellationToken(true)));
        Assert.AreEqual(0, bus.Requests.Count);
        Assert.AreEqual(0, bus.Reads);
    }

    [TestMethod]
    public async Task Missing_response_and_post_dispatch_cancellation_never_claim_readback_or_retry()
    {
        var bus = new Bus { Response = null };
        var transport = Transport(bus);
        var result = await Submit(transport, CpuTuningField.SplWatts, 55, CancellationToken.None);
        Assert.AreEqual(DataQuality.Unknown, result.Quality);
        Assert.AreEqual("emptyWriteResponse", result.Reason);
        Assert.AreEqual(1, bus.Requests.Count);
        bus.Failure = new OperationCanceledException("write interrupted");
        var error = await Assert.ThrowsExactlyAsync<OperationCanceledException>(() => Submit(transport, CpuTuningField.SpptWatts, 65, CancellationToken.None));
        Assert.AreEqual(true, error.Data["miWriteAttempted"]);
        Assert.AreEqual(2, bus.Requests.Count);
        Assert.AreEqual(0, bus.Reads);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task Hardware_pause_after_dispatch_preserves_attempted_write(bool transportFails)
    {
        bool allowed = true;
        var bus = new Bus { OnWrite = () => allowed = false, Failure = transportFails ? new IOException("WMI interrupted") : null };
        var transport = Transport(bus, () => allowed);
        var error = await Assert.ThrowsAsync<Exception>(() => Submit(transport, CpuTuningField.SplWatts, 55, CancellationToken.None));
        Assert.AreEqual(true, error.Data["miWriteAttempted"]);
        Assert.AreEqual(1, bus.Requests.Count);
        Assert.AreEqual(0, bus.Reads);
    }

    private static WindowsCpuTuningTransport Transport(Bus bus, Func<bool>? allowed = null) => new(new MiCommonInterfaceClient(bus, bus),
        new VerifiedWmiBinding("root\\WMI", "MICommonInterface", "fixture", 250, 251, 23, "fixture"), null!, hardwareAccessAllowed: allowed);

    private static async Task<MiReadResult> Submit(WindowsCpuTuningTransport transport, CpuTuningField field, int value, CancellationToken token)
    {
        return await transport.SubmitOemLimitUnverifiedAsync(field, value, token);
    }

    private sealed class Bus : IMiReadTransport, IMiWriteTransport
    {
        public List<byte[]> Requests { get; } = [];
        public int Reads { get; private set; }
        public byte[]? Response { get; set; } = [];
        public Exception? Failure { get; set; }
        public Action? OnWrite { get; set; }
        public Task<byte[]?> ReadAsync(MiReadBinding binding, CancellationToken token) { Reads++; return Task.FromResult<byte[]?>(null); }
        public Task<byte[]?> WriteAsync(VerifiedWmiBinding binding, ReadOnlyMemory<byte> request, CancellationToken token)
        {
            Requests.Add(request.ToArray());
            OnWrite?.Invoke();
            if (Failure is { } error) throw error;
            return Task.FromResult(Response);
        }
    }
}
