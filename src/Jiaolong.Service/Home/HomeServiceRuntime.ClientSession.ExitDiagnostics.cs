using System.Diagnostics;
using System.Globalization;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Errors;
using Jiaolong.Contracts.Models;
using Jiaolong.Diagnostics;

namespace Jiaolong.Service.Home;

public sealed partial class HomeServiceRuntime
{
    private readonly object exitDiagnosticGate = new();
    private readonly Queue<DiagnosticEvent> exitDiagnosticQueue = new();
    private bool exitDiagnosticDraining, exitDiagnosticsStopped;
    private long exitDiagnosticSequence, exitDiagnosticDropped;

    private void TraceExitStep(ExitPlan plan, ExitStep? step, string stage, HomeControlState? controls,
        CommandResult? result = null, string? scope = null)
    {
        if (diagnostics is null) return;
        QueueSessionDiagnostic(DiagnosticEventNames.ClientExitStep, plan.OperationId, "ClientSessionExit",
            new Dictionary<string, string>
            {
                ["clientSessionId"] = plan.SessionId.ToString("N"), ["step"] = step?.Key ?? scope ?? "session",
                ["stage"] = stage, ["status"] = step?.Status ?? "notApplicable",
                ["source"] = "providerControlSnapshot",
                ["pptWatts"] = controls?.CpuTuning?.AdvancedLimits?.PptWatts?.ToString(CultureInfo.InvariantCulture) ?? "unreadable",
                ["resultState"] = result?.State.ToString() ?? "notReported",
                ["mutation"] = result?.Mutation.ToString() ?? "notReported"
            }, result?.Error?.Code.ToWireValue());
    }

    private void TraceSessionRead(Guid? operationId, string stage, string source, HomeControlState? controls = null,
        OemCpuConfigurationSnapshot? oem = null, Exception? error = null)
    {
        if (diagnostics is null || operationId is null) return;
        QueueSessionDiagnostic(DiagnosticEventNames.ClientSessionRead, operationId.Value, "ClientSessionCapture",
            new Dictionary<string, string>
            {
                ["stage"] = stage, ["source"] = source,
                ["pptWatts"] = controls?.CpuTuning?.AdvancedLimits?.PptWatts?.ToString(CultureInfo.InvariantCulture) ?? "unreadable",
                ["performanceMode"] = controls?.PerformanceMode?.ToString() ?? "unreadable",
                ["oemCapturedAtUtc"] = oem?.CapturedAtUtc.ToString("O", CultureInfo.InvariantCulture) ?? "unreadable",
                ["oemCustomModeByte"] = oem?.CustomModeByte.ToString(CultureInfo.InvariantCulture) ?? "unreadable",
                ["oemSplWatts"] = oem?.SplWatts.ToString(CultureInfo.InvariantCulture) ?? "unreadable",
                ["oemFpptWatts"] = oem?.FpptWatts.ToString(CultureInfo.InvariantCulture) ?? "unreadable",
                ["exceptionType"] = error?.GetType().Name ?? "none"
            });
    }

    private void QueueSessionDiagnostic(string eventName, Guid operationId, string operation,
        Dictionary<string, string> fields, string? errorCode = null)
    {
        if (diagnostics is null) return;
        lock (exitDiagnosticGate)
        {
            long sequence = ++exitDiagnosticSequence;
            if (exitDiagnosticsStopped || exitDiagnosticQueue.Count >= 256) { exitDiagnosticDropped++; return; }
            fields["sequence"] = sequence.ToString(CultureInfo.InvariantCulture);
            fields["droppedEvents"] = exitDiagnosticDropped.ToString(CultureInfo.InvariantCulture);
            fields["monotonicTimestamp"] = Stopwatch.GetTimestamp().ToString(CultureInfo.InvariantCulture);
            fields["monotonicFrequency"] = Stopwatch.Frequency.ToString(CultureInfo.InvariantCulture);
            exitDiagnosticQueue.Enqueue(new DiagnosticEvent
            {
                TimestampUtc = DateTimeOffset.UtcNow, EventName = eventName,
                CorrelationId = SessionId, OperationId = operationId, Operation = operation,
                ErrorCode = errorCode, Fields = fields
            });
            if (exitDiagnosticDraining) return;
            exitDiagnosticDraining = true;
            // Never flow recovery authorization into the logging worker.
            if (ExecutionContext.IsFlowSuppressed()) _ = Task.Run(DrainExitDiagnosticsAsync);
            else using (ExecutionContext.SuppressFlow()) _ = Task.Run(DrainExitDiagnosticsAsync);
        }
    }

    private async Task DrainExitDiagnosticsAsync()
    {
        while (true)
        {
            DiagnosticEvent value;
            lock (exitDiagnosticGate)
            {
                if (!exitDiagnosticQueue.TryDequeue(out value!)) { exitDiagnosticDraining = false; return; }
            }
            // One worker and a bounded queue also bound a sink that blocks before returning its Task.
            using var timeout = new CancellationTokenSource(TimeSpan.FromMilliseconds(250));
            try { await diagnostics!.WriteAsync(value, timeout.Token).AsTask().WaitAsync(timeout.Token); }
            catch (Exception error) when (error is not OutOfMemoryException)
            {
                lock (exitDiagnosticGate)
                {
                    exitDiagnosticsStopped = true;
                    exitDiagnosticDropped += exitDiagnosticQueue.Count + 1;
                    exitDiagnosticQueue.Clear();
                    exitDiagnosticDraining = false;
                }
                return;
            }
        }
    }

    private Task<CommandResult> EnterExitProviderAsync(ExitPlan plan, ExitStep? step,
        Func<Task<CommandResult>> dispatch, string? scope = null)
    {
        TraceExitStep(plan, step, "providerEntered", null, scope: scope);
        return dispatch();
    }

    private async Task<CommandResult> DispatchExitStepAsync(ExitPlan plan, ExitStep? step,
        HomeControlState? controls, Func<Task<CommandResult>> dispatch, string? scope = null)
    {
        TraceExitStep(plan, step, "dispatchAttempt", controls, scope: scope);
        try
        {
            var result = await dispatch();
            TraceExitStep(plan, step, "dispatchReturned", null, result, scope);
            return result;
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            TraceExitStep(plan, step, "dispatchThrew", null, scope: scope);
            throw;
        }
    }
}
