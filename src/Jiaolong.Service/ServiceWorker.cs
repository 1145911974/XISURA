using Jiaolong.Service.Hosting;
using Jiaolong.Service.Home;
using Jiaolong.Service.Ipc;
using Jiaolong.Diagnostics;

namespace Jiaolong.Service;

public sealed class ServiceWorker(
    ServiceLifetimeCoordinator lifetimeCoordinator,
    ILogger<ServiceWorker> logger,
    NamedPipeServiceHost pipeHost,
    HomeServiceRuntime homeRuntime,
    IDiagnosticEventWriter diagnosticEvents) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Jiaolong control service started in console or SCM mode.");
        await TryWriteEventAsync(DiagnosticEventNames.ServiceStarted, stoppingToken);
        SystemPowerNotifications? power = null;
        try
        {
            // Accept the IPC handshake before slow firmware/driver discovery starts.
            var pipeTask = pipeHost.RunAsync(stoppingToken);
            try
            {
                power = new SystemPowerNotifications((resume, version, token) => homeRuntime.HandlePowerNotificationWithRetryAsync(resume, version, token),
                    logger, stoppingToken, prepare: homeRuntime.PreparePowerTransition);
            }
            catch (Exception error) { logger.LogWarning(error, "Service suspend/resume notification registration failed."); }
            try
            {
                var state = await Task.Run(() => homeRuntime.InitializeAsync(stoppingToken), stoppingToken);
                logger.LogInformation("Homepage hardware state: {state}, reason: {reason}", state.SupportState, state.Reason);
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "Homepage hardware initialization failed; IPC will expose the failure.");
            }

            await Task.WhenAll(
                lifetimeCoordinator.RunAsync(stoppingToken),
                MaintainHardwareReadinessAsync(stoppingToken),
                pipeTask);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
        finally
        {
            await TryWriteEventAsync(DiagnosticEventNames.ServiceStopping, CancellationToken.None);
            if (power is not null) await power.DisposeAsync();
            using var releaseDeadline = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            try { await homeRuntime.HandleShutdownAsync(releaseDeadline.Token); }
            catch (Exception error) { TryLogShutdown(() => logger.LogWarning(error, "Service fan release failed; pending state retained."), $"Service fan release failed; pending state retained: {error}"); }
            await pipeHost.DisposeAsync();
            TryLogShutdown(() => logger.LogInformation("Jiaolong control service stopping."), "Jiaolong control service stopping.");
        }
    }

    private async Task MaintainHardwareReadinessAsync(CancellationToken stoppingToken)
    {
        var startedAt = DateTimeOffset.UtcNow;
        DateTimeOffset? pausedObservedAt = null;
        while (!stoppingToken.IsCancellationRequested)
        {
            var delay = !homeRuntime.IsSuspended &&
                        homeRuntime.State.SupportState != Jiaolong.Contracts.Models.DeviceSupportState.Ready &&
                        (DateTimeOffset.UtcNow - startedAt) < TimeSpan.FromSeconds(60)
                ? TimeSpan.FromSeconds(3)
                : TimeSpan.FromSeconds(15);
            try { await Task.Delay(delay, stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }

            if (homeRuntime.IsSuspended)
            {
                pausedObservedAt ??= DateTimeOffset.UtcNow;
                if (DateTimeOffset.UtcNow - pausedObservedAt.Value >= TimeSpan.FromSeconds(35))
                {
                    pausedObservedAt = DateTimeOffset.UtcNow;
                    try
                    {
                        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
                        deadline.CancelAfter(TimeSpan.FromSeconds(25));
                        await homeRuntime.TryRecoverFromStuckSuspendAsync(deadline.Token);
                    }
                    catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
                    catch (Exception error) { logger.LogDebug(error, "Deferred suspend recovery probe failed."); }
                }
                continue;
            }

            pausedObservedAt = null;
            if (homeRuntime.State.SupportState == Jiaolong.Contracts.Models.DeviceSupportState.Ready) continue;

            try
            {
                using var deadline = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
                deadline.CancelAfter(TimeSpan.FromSeconds(20));
                var refreshed = await homeRuntime.ReinitializeAsync(deadline.Token);
                if (refreshed.SupportState == Jiaolong.Contracts.Models.DeviceSupportState.Ready)
                    logger.LogInformation("Hardware readiness recovered automatically.");
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception error) { logger.LogDebug(error, "Background hardware readiness retry failed."); }
        }
    }

    private async Task TryWriteEventAsync(string eventName, CancellationToken cancellationToken)
    {
        try
        {
            await diagnosticEvents.WriteAsync(new DiagnosticEvent
            {
                TimestampUtc = DateTimeOffset.UtcNow,
                EventName = eventName,
                ServiceVersion = typeof(ServiceWorker).Assembly.GetName().Version?.ToString(),
                CorrelationId = homeRuntime.SessionId,
                Fields = new Dictionary<string, string> { ["sessionId"] = homeRuntime.SessionId.ToString("N") }
            }, cancellationToken);
        }
        catch (Exception exception)
        {
            TryLogShutdown(() => logger.LogWarning(exception, "Could not write diagnostic event {eventName}.", eventName),
                $"Could not write diagnostic event {eventName}: {exception}");
        }
    }

    private static void TryLogShutdown(Action log, string fallback)
    {
        try { log(); }
        catch (Exception error)
        {
            try { System.Diagnostics.Trace.WriteLine($"{fallback}; logger failed: {error}"); }
            catch { }
        }
    }
}
