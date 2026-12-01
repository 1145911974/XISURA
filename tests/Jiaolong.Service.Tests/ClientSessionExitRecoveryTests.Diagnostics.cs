using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;
using Jiaolong.Diagnostics;

namespace Jiaolong.Service.Tests;

public sealed partial class ClientSessionExitRecoveryTests
{
    private sealed class ExitEventWriter : IDiagnosticEventWriter
    {
        public System.Collections.Concurrent.ConcurrentQueue<DiagnosticEvent> Events { get; } = new();
        public string EventName { get; set; } = "control.exitStep";
        public Exception? Failure { get; set; }
        public Task? PendingWrite { get; set; }
        public ManualResetEventSlim? SynchronousGate { get; set; }
        public ValueTask WriteAsync(DiagnosticEvent value, CancellationToken token)
        {
            if (value.EventName != EventName) return ValueTask.CompletedTask;
            Events.Enqueue(value);
            SynchronousGate?.Wait();
            if (Failure is { } error) throw error;
            return PendingWrite is { } pending ? new ValueTask(pending) : ValueTask.CompletedTask;
        }

        public async Task WaitForStageAsync(string stage, string? step = null)
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            while (!Events.Any(value => value.Fields["stage"] == stage && (step is null || value.Fields["step"] == step)))
                await Task.Delay(10, timeout.Token);
        }
    }

    [TestMethod]
    public async Task Exit_diagnostics_distinguish_observed_PPT_and_satisfied_targets_without_dispatch()
    {
        var writer = new ExitEventWriter();
        using var fixture = new Fixture(diagnostics: writer);
        fixture.Provider.SetExternalVfOffset(60, 0);
        double ppt = 65;
        fixture.Provider.ReadBaselineOverride = controls => controls with
        { CpuTuning = controls.CpuTuning! with { AdvancedLimits = new(PptWatts: ppt) } };
        var handle = await fixture.Begin(configureCurve: OriginalCurve);
        int writes = fixture.Provider.WriteCount;
        ppt = 120;
        Assert.AreEqual(CommandState.Applied, (await fixture.End(handle)).State);
        Assert.AreEqual(writes, fixture.Provider.WriteCount);
        await writer.WaitForStageAsync("planFinished");
        var stages = writer.Events.Select(value => value.Fields["stage"]).ToArray();
        CollectionAssert.Contains(stages, "readStarted");
        CollectionAssert.Contains(stages, "observed");
        CollectionAssert.Contains(stages, "targetSatisfied");
        CollectionAssert.DoesNotContain(stages, "dispatchAttempt");
        CollectionAssert.DoesNotContain(stages, "providerEntered");
        var observation = writer.Events.First(value => value.Fields["stage"] == "observed");
        Assert.AreEqual("120", observation.Fields["pptWatts"]);
        Assert.AreEqual("providerControlSnapshot", observation.Fields["source"]);
        Assert.AreEqual(handle.SessionId.ToString("N"), observation.Fields["clientSessionId"]);
        Assert.AreNotEqual(Guid.Empty, observation.OperationId);
        Assert.AreEqual(fixture.Runtime.SessionId, observation.CorrelationId);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task Exit_diagnostics_record_dispatch_and_provider_result_before_verification(bool failRestore)
    {
        var writer = new ExitEventWriter();
        using var fixture = new Fixture(diagnostics: writer);
        fixture.Provider.SetExternalVfOffset(60, 0);
        var handle = await fixture.Begin(configureCurve: OriginalCurve);
        await fixture.Write(new SetGpuMemoryOffsetCommand(Guid.NewGuid(), 0, 1000, true), handle);
        fixture.Provider.FailMemoryRestore = failRestore;
        long providerTimestamp = 0;
        fixture.Provider.BeforeWrite = _ =>
        {
            providerTimestamp = System.Diagnostics.Stopwatch.GetTimestamp();
            return Task.CompletedTask;
        };
        var ended = await fixture.End(handle);
        Assert.AreEqual(failRestore ? CommandState.RecoveryRequired : CommandState.Applied, ended.State);
        Assert.AreEqual(failRestore ? 1000 : 0, fixture.Provider.Gpu.MemoryOffsetKhz);
        await writer.WaitForStageAsync("planFinished");
        var events = writer.Events.Where(value => value.Fields["step"] == "gpu.memoryOffsetKhz").ToArray();
        CollectionAssert.AreEqual(new[] { "readStarted", "observed", "dispatchAttempt", "providerEntered", "dispatchReturned", "readback", "stepFinished" },
            events.Select(value => value.Fields["stage"]).ToArray());
        if (failRestore) Assert.AreEqual(0L, providerTimestamp, "Provider refuses before the write hook.");
        else
        {
            Assert.IsTrue(providerTimestamp > 0);
            Assert.IsTrue(long.Parse(events[3].Fields["monotonicTimestamp"]) <= providerTimestamp);
            Assert.IsTrue(long.Parse(events[4].Fields["monotonicTimestamp"]) >= providerTimestamp);
        }
        Assert.AreEqual(failRestore ? "NoMutation" : "Changed", events[4].Fields["mutation"]);
        Assert.AreEqual(failRestore ? "Failed" : "Verified", events[^1].Fields["status"]);
    }

    [TestMethod]
    public async Task Exit_diagnostics_stalled_writer_cannot_prevent_exit()
    {
        foreach (bool synchronous in new[] { false, true })
        {
            var pending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            using var gate = new ManualResetEventSlim();
            var writer = new ExitEventWriter { PendingWrite = synchronous ? null : pending.Task,
                SynchronousGate = synchronous ? gate : null };
            using var fixture = new Fixture(diagnostics: writer);
            Task<CommandResult>? exit = null;
            try
            {
                fixture.Provider.SetExternalVfOffset(60, 0);
                var handle = await fixture.Begin(configureCurve: OriginalCurve);
                await fixture.Write(new SetGpuMemoryOffsetCommand(Guid.NewGuid(), 0, 1000, true), handle);
                exit = Task.Run(() => fixture.End(handle));
                Assert.AreEqual(CommandState.Applied, (await exit.WaitAsync(TimeSpan.FromSeconds(5))).State,
                    synchronous ? "Synchronous sink blocked exit." : "Pending sink blocked exit.");
                Assert.AreEqual(0, fixture.Provider.Gpu.MemoryOffsetKhz);
                await writer.WaitForStageAsync("planStarted");
                Assert.IsTrue(writer.Events.Count > 0);
            }
            finally
            {
                gate.Set();
                pending.TrySetResult();
                if (exit is not null) await exit.WaitAsync(TimeSpan.FromSeconds(5));
            }
        }
    }

    [TestMethod]
    public async Task Exit_diagnostics_provider_exception_is_traced_without_claiming_restore_success()
    {
        var writer = new ExitEventWriter();
        using var fixture = new Fixture(diagnostics: writer);
        fixture.Provider.SetExternalVfOffset(60, 0);
        var handle = await fixture.Begin(configureCurve: OriginalCurve);
        await fixture.Write(new SetGpuMemoryOffsetCommand(Guid.NewGuid(), 0, 1000, true), handle);
        fixture.Provider.BeforeWrite = _ => throw new IOException("restore provider failed");
        var ended = await fixture.End(handle);
        Assert.AreEqual(CommandState.RecoveryRequired, ended.State);
        Assert.AreEqual(HardwareMutation.Unknown, ended.Mutation);
        await writer.WaitForStageAsync("stepFinished", "gpu.memoryOffsetKhz");
        var events = writer.Events.Where(value => value.Fields["step"] == "gpu.memoryOffsetKhz").ToArray();
        CollectionAssert.AreEqual(new[] { "readStarted", "observed", "dispatchAttempt", "providerEntered", "dispatchThrew", "stepFinished" },
            events.Select(value => value.Fields["stage"]).ToArray());
        Assert.AreEqual("Applying", events[^1].Fields["status"]);
        Assert.AreEqual(1000, fixture.Provider.Gpu.MemoryOffsetKhz);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task Exit_diagnostics_failure_cannot_cancel_restoration_or_exit(bool cancellationError)
    {
        var writer = new ExitEventWriter();
        using var fixture = new Fixture(diagnostics: writer);
        fixture.Provider.SetExternalVfOffset(60, 0);
        var handle = await fixture.Begin(configureCurve: OriginalCurve);
        await fixture.Write(new SetGpuMemoryOffsetCommand(Guid.NewGuid(), 0, 1000, true), handle);
        writer.Failure = cancellationError ? new OperationCanceledException("diagnostic writer") : new IOException("disk full");
        Assert.AreEqual(CommandState.Applied, (await fixture.End(handle)).State);
        Assert.AreEqual(0, fixture.Provider.Gpu.MemoryOffsetKhz);
        await writer.WaitForStageAsync("planStarted");
        Assert.IsTrue(writer.Events.Count > 0, "Exercise diagnostic failures, not an absent writer.");
        using var session = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(fixture.Root, "client-control-session.json")));
        Assert.AreEqual("Completed", session.RootElement.GetProperty("phase").GetString());
    }

    [TestMethod]
    public async Task Exit_diagnostics_event_is_retained_by_real_sink()
    {
        var root = Path.Combine(Path.GetTempPath(), "XisuraExitDiagnostics", Guid.NewGuid().ToString("N"));
        try
        {
            await using var sink = new LocalJsonLogSink(root);
            await sink.WriteAsync(new DiagnosticEvent
            {
                TimestampUtc = DateTimeOffset.UtcNow, EventName = "control.exitStep",
                OperationId = Guid.NewGuid(), CorrelationId = Guid.NewGuid(),
                Fields = new Dictionary<string, string> { ["stage"] = "observed", ["pptWatts"] = "120", ["source"] = "providerControlSnapshot" }
            }, CancellationToken.None);
            var saved = await sink.ReadRecentAsync(10, CancellationToken.None);
            StringAssert.Contains(saved, "control.exitStep");
            StringAssert.Contains(saved, "providerControlSnapshot");
            StringAssert.Contains(saved, "120");
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, recursive: true); }
    }
}
