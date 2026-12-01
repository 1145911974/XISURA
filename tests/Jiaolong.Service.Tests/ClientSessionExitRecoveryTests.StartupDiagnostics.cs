using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;

namespace Jiaolong.Service.Tests;

public sealed partial class ClientSessionExitRecoveryTests
{
    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task Startup_diagnostics_distinguish_actual_cached_state_from_diagnosis_and_baseline(bool cached)
    {
        var writer = new ExitEventWriter { EventName = "control.sessionRead" };
        using var fixture = new Fixture(diagnostics: writer);
        if (cached) await fixture.Runtime.GetStateAsync(CancellationToken.None);
        int baselineReads = 0;
        long providerTimestamp = 0;
        fixture.Provider.ReadBaselineOverride = controls =>
        {
            baselineReads++;
            providerTimestamp = System.Diagnostics.Stopwatch.GetTimestamp();
            return controls with { CpuTuning = controls.CpuTuning! with { AdvancedLimits = new(PptWatts: 120) } };
        };
        var operation = Guid.NewGuid();
        var result = await fixture.Runtime.BeginClientControlSessionAsync(operation, fixture.Owner, CancellationToken.None);
        Assert.AreEqual(CommandState.Applied, result.State);
        await writer.WaitForStageAsync("oemReadReturned");
        var events = writer.Events.ToArray();
        CollectionAssert.AreEqual(new[] { "stateReadStarted", "stateReadReturned", "baselineReadStarted", "baselineReadReturned", "oemReadStarted", "oemReadReturned" },
            events.Select(value => value.Fields["stage"]).ToArray());
        Assert.AreEqual(cached ? "cachedState" : "diagnosedState", events[1].Fields["source"]);
        Assert.AreEqual("unreadable", events[1].Fields["pptWatts"], "Missing diagnosis PPT must not borrow the later baseline.");
        Assert.AreEqual("120", events[3].Fields["pptWatts"]);
        Assert.AreEqual("providerControlBaseline", events[3].Fields["source"]);
        Assert.AreEqual("unreadable", events[5].Fields["oemCustomModeByte"]);
        Assert.IsTrue(long.Parse(events[2].Fields["monotonicTimestamp"]) <= providerTimestamp);
        Assert.IsTrue(long.Parse(events[3].Fields["monotonicTimestamp"]) >= providerTimestamp);
        Assert.IsTrue(events.All(value => value.OperationId == operation && value.CorrelationId == fixture.Runtime.SessionId));
        var sequence = events.Select(value => long.Parse(value.Fields["sequence"])).ToArray();
        Assert.IsTrue(sequence.Zip(sequence.Skip(1)).All(pair => pair.First < pair.Second));
        Assert.AreEqual(1, fixture.Provider.DiagnoseReads);
        Assert.AreEqual(1, baselineReads);
        Assert.AreEqual(0, fixture.Provider.WriteCount);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task Startup_diagnostics_trace_baseline_failure_without_claiming_a_return(bool cancelled)
    {
        var writer = new ExitEventWriter { EventName = "control.sessionRead" };
        using var fixture = new Fixture(diagnostics: writer);
        fixture.Provider.ReadBaselineOverride = _ => throw (cancelled
            ? new OperationCanceledException("baseline cancelled") : new IOException("baseline unavailable"));
        var begin = fixture.Runtime.BeginClientControlSessionAsync(Guid.NewGuid(), fixture.Owner, CancellationToken.None);
        if (cancelled) await Assert.ThrowsAsync<OperationCanceledException>(() => begin);
        else Assert.AreEqual(CommandState.RecoveryRequired, (await begin).State);
        await writer.WaitForStageAsync("baselineReadThrew");
        var stages = writer.Events.Select(value => value.Fields["stage"]).ToArray();
        CollectionAssert.DoesNotContain(stages, "baselineReadReturned");
        CollectionAssert.DoesNotContain(stages, "oemReadStarted");
        Assert.AreEqual(0, fixture.Provider.WriteCount);
    }

    [TestMethod]
    public async Task Startup_diagnostics_stalled_or_failed_sink_cannot_block_capture()
    {
        foreach (string failure in new[] { "sync", "async", "io", "cancel" })
        {
            var pending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            using var gate = new ManualResetEventSlim();
            var writer = new ExitEventWriter { EventName = "control.sessionRead",
                SynchronousGate = failure == "sync" ? gate : null,
                PendingWrite = failure == "async" ? pending.Task : null,
                Failure = failure == "io" ? new IOException("log unavailable") : failure == "cancel" ? new OperationCanceledException("log cancelled") : null };
            using var fixture = new Fixture(diagnostics: writer);
            Task<CommandResult>? begin = null;
            try
            {
                begin = Task.Run(() => fixture.Runtime.BeginClientControlSessionAsync(Guid.NewGuid(), fixture.Owner, CancellationToken.None));
                Assert.AreEqual(CommandState.Applied, (await begin.WaitAsync(TimeSpan.FromSeconds(5))).State, failure);
                await writer.WaitForStageAsync("stateReadStarted");
                Assert.AreEqual(1, fixture.Provider.DiagnoseReads);
                Assert.AreEqual(0, fixture.Provider.WriteCount);
            }
            finally
            {
                gate.Set();
                pending.TrySetResult();
                if (begin is not null) await begin.WaitAsync(TimeSpan.FromSeconds(5));
            }
        }
    }
}
