using Jiaolong.Hardware.Mechrevo.Controls;

namespace Jiaolong.Hardware.Tests;

[TestClass]
public sealed class SmuLimitSubmissionTests
{
    [TestMethod]
    public async Task Submission_writes_only_requested_route_without_reading_or_fallback()
    {
        var smu = new Smu();
        var transport = Transport(smu);
        (CpuTuningField Field, object Value, bool Mp1, uint Command, uint Argument)[] cases = [
            (CpuTuningField.StapmWatts, 55d, true, 79, 55_000),
            (CpuTuningField.FastPptWatts, 65d, true, 62, 65_000),
            (CpuTuningField.SlowPptWatts, 60d, true, 95, 60_000),
            (CpuTuningField.VrmCurrentMilliamps, 120_000, true, 60, 120_000),
            (CpuTuningField.RsmuTemperatureC, 85, false, 89, 85)];
        foreach (var item in cases)
        {
            await transport.SubmitSmuLimitUnverifiedAsync(item.Field, item.Value, CancellationToken.None);
            Assert.AreEqual(new RyzenSmuLimitWrite(item.Mp1, item.Command, item.Argument), smu.Writes.Last());
        }
        Assert.AreEqual(cases.Length, smu.Writes.Count);
        Assert.AreEqual(0, smu.Reads);
    }

    [TestMethod]
    public async Task Invalid_field_type_range_and_precancellation_never_dispatch()
    {
        var smu = new Smu();
        var transport = Transport(smu);
        CpuTuningField[] ocFields = [
            CpuTuningField.OverclockEnabled, CpuTuningField.OcClockMhz,
            CpuTuningField.OcClockOffsetMhz, CpuTuningField.OcVoltageMillivolts];
        foreach (var field in Enum.GetValues<CpuTuningField>().Except([
            CpuTuningField.StapmWatts, CpuTuningField.FastPptWatts, CpuTuningField.SlowPptWatts,
            CpuTuningField.VrmCurrentMilliamps, CpuTuningField.RsmuTemperatureC, .. ocFields]))
            await Assert.ThrowsExactlyAsync<ArgumentOutOfRangeException>(() => transport.SubmitSmuLimitUnverifiedAsync(field, 55d, CancellationToken.None));
        foreach (var field in ocFields)
            await Assert.ThrowsExactlyAsync<ArgumentException>(() => transport.SubmitSmuLimitUnverifiedAsync(field, 55d, CancellationToken.None));
        foreach (var value in new[] { 44d, 76d, double.NaN, double.PositiveInfinity })
            await Assert.ThrowsExactlyAsync<ArgumentOutOfRangeException>(() => transport.SubmitSmuLimitUnverifiedAsync(CpuTuningField.SlowPptWatts, value, CancellationToken.None));
        await Assert.ThrowsExactlyAsync<ArgumentException>(() => transport.SubmitSmuLimitUnverifiedAsync(CpuTuningField.StapmWatts, 55, CancellationToken.None));
        await Assert.ThrowsExactlyAsync<ArgumentOutOfRangeException>(() => transport.SubmitSmuLimitUnverifiedAsync(CpuTuningField.VrmCurrentMilliamps, 200_001, CancellationToken.None));
        await Assert.ThrowsExactlyAsync<ArgumentOutOfRangeException>(() => transport.SubmitSmuLimitUnverifiedAsync(CpuTuningField.RsmuTemperatureC, 101, CancellationToken.None));
        await Assert.ThrowsExactlyAsync<OperationCanceledException>(() => transport.SubmitSmuLimitUnverifiedAsync(CpuTuningField.StapmWatts, 55d, new(true)));
        Assert.AreEqual(0, smu.Writes.Count);
        Assert.AreEqual(0, smu.Reads);
    }

    [TestMethod]
    public async Task Failure_cancellation_and_lifecycle_interruption_do_not_retry_or_restore()
    {
        bool allowed = false;
        var smu = new Smu();
        var transport = Transport(smu, () => allowed);
        await Assert.ThrowsExactlyAsync<HardwareLifecycleInterruptedException>(() => transport.SubmitSmuLimitUnverifiedAsync(CpuTuningField.SlowPptWatts, 55d, CancellationToken.None));
        Assert.AreEqual(0, smu.Writes.Count);
        allowed = true;
        var failure = new IOException("SMU interrupted");
        smu.Failure = failure;
        smu.OnWrite = () => allowed = false;
        var actual = await Assert.ThrowsExactlyAsync<IOException>(() => transport.SubmitSmuLimitUnverifiedAsync(CpuTuningField.SlowPptWatts, 55d, CancellationToken.None));
        Assert.AreSame(failure, actual);
        allowed = true;
        smu.Failure = null;
        using var cancellation = new CancellationTokenSource();
        smu.OnWrite = cancellation.Cancel;
        await Assert.ThrowsExactlyAsync<OperationCanceledException>(() => transport.SubmitSmuLimitUnverifiedAsync(CpuTuningField.SlowPptWatts, 55d, cancellation.Token));
        smu.OnWrite = () => allowed = false;
        await Assert.ThrowsExactlyAsync<HardwareLifecycleInterruptedException>(() => transport.SubmitSmuLimitUnverifiedAsync(CpuTuningField.SlowPptWatts, 55d, CancellationToken.None));
        Assert.AreEqual(3, smu.Writes.Count);
        Assert.AreEqual(0, smu.Reads);
    }

    private static WindowsCpuTuningTransport Transport(Smu smu, Func<bool>? allowed = null) =>
        new(null!, null!, null!, smuLimits: smu, hardwareAccessAllowed: allowed);

    private sealed class Smu : ISmuCpuLimitTransport
    {
        public int Reads { get; private set; }
        public List<RyzenSmuLimitWrite> Writes { get; } = [];
        public Action? OnWrite { get; set; }
        public Exception? Failure { get; set; }
        public CpuSmuLimitSnapshot ReadLimitSnapshot(CancellationToken token)
        {
            Reads++;
            throw new InvalidOperationException("Submission must not read a baseline.");
        }
        public void WriteAdvancedLimit(RyzenSmuLimitWrite write, CancellationToken token)
        {
            Writes.Add(write);
            OnWrite?.Invoke();
            if (Failure is { } error) throw error;
        }
    }
}
