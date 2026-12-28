using System.Collections.Concurrent;
using System.IO.Pipes;
using System.Text.Json;
using Jiaolong.Contracts.Models;
using Jiaolong.Contracts.Protocol;
using Jiaolong.Diagnostics;
using Jiaolong.Service.Home;
using Microsoft.Extensions.Logging;

namespace Jiaolong.Service.Ipc;

public sealed class NamedPipeServiceHost : IAsyncDisposable
{
    public const string DefaultPipeName = "Jiaolong.ControlCenter.v1";
    private static readonly TimeSpan DefaultTelemetryInterval = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan IdleRetentionInterval = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan ModeMonitorInterval = TimeSpan.FromMilliseconds(250);
    private static readonly TimeSpan MinimumTelemetryInterval = TimeSpan.FromMilliseconds(500);
    private static readonly TimeSpan MaximumTelemetryInterval = TimeSpan.FromSeconds(5);

    private readonly string pipeName;
    private readonly IRequestDispatcher dispatcher;
    private readonly HomeServiceRuntime? homeRuntime;
    private readonly Guid serviceInstanceId = Guid.NewGuid();
    private readonly TelemetryRingBuffer? telemetryRingBuffer;
    private readonly IClientIdentityVerifier identityVerifier;
    private readonly IFrameCodec codec;
    private readonly ILogger<NamedPipeServiceHost>? logger;
    private readonly object gate = new();
    private readonly ConcurrentDictionary<Guid, TelemetrySubscriber> telemetrySubscribers = new();
    private readonly ConcurrentDictionary<Guid, ModeSubscriber> modeSubscribers = new();
    private readonly SemaphoreSlim retentionWakeSignal = new(0);
    private NamedPipeServerStream? server;

    public NamedPipeServiceHost(
        string? pipeName = null,
        IRequestDispatcher? dispatcher = null,
        HomeServiceRuntime? homeRuntime = null,
        IClientIdentityVerifier? identityVerifier = null,
        IFrameCodec? codec = null,
        ILogger<NamedPipeServiceHost>? logger = null,
        TelemetryRingBuffer? telemetryRingBuffer = null)
    {
        this.pipeName = string.IsNullOrWhiteSpace(pipeName) ? DefaultPipeName : pipeName;
        this.homeRuntime = homeRuntime;
        this.telemetryRingBuffer = telemetryRingBuffer;
        this.dispatcher = dispatcher ?? new RequestDispatcher(homeRuntime: homeRuntime);
        this.identityVerifier = identityVerifier ?? new ClientIdentityVerifier();
        this.codec = codec ?? new FrameCodec();
        this.logger = logger;
    }

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var retention = homeRuntime is not null && telemetryRingBuffer is not null
            ? RetainTelemetryAsync(cancellationToken)
            : Task.CompletedTask;
        var modeMonitor = homeRuntime is not null
            ? MonitorModeEventsAsync(cancellationToken)
            : Task.CompletedTask;
        while (!cancellationToken.IsCancellationRequested)
        {
            NamedPipeServerStream? candidate = null;
            try
            {
                candidate = CreateServer();
                lock (gate) server = candidate;
                await candidate.WaitForConnectionAsync(cancellationToken);
                logger?.LogDebug("Control service accepted a pipe client.");
                _ = HandleClientAsync(candidate, cancellationToken, keepClientConnected: true);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                if (candidate is not null) await candidate.DisposeAsync();
                break;
            }
            catch (Exception exception)
            {
                logger?.LogWarning(exception, "Control service failed while accepting a pipe client; retrying.");
                if (candidate is not null) await candidate.DisposeAsync();
                try { await Task.Delay(TimeSpan.FromMilliseconds(100), cancellationToken); }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { break; }
            }
            finally
            {
                lock (gate)
                {
                    if (candidate is not null && ReferenceEquals(server, candidate)) server = null;
                }
            }
        }
        try { await Task.WhenAll(retention, modeMonitor); }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { }
    }

    private async Task RetainTelemetryAsync(CancellationToken cancellationToken)
    {
        bool immediate = true;
        double lastReadElapsedMs = 0;
        while (!cancellationToken.IsCancellationRequested)
        {
            if (immediate)
            {
                immediate = false;
            }
            else
            {
                var delay = telemetrySubscribers.IsEmpty ? IdleRetentionInterval : DefaultTelemetryInterval;
                var waitTime = TimeSpan.FromMilliseconds(Math.Max(150, delay.TotalMilliseconds - lastReadElapsedMs));
                try { await retentionWakeSignal.WaitAsync(waitTime, cancellationToken); }
                catch (ObjectDisposedException) { return; }
            }

            HardwareSnapshot snapshot;
            var readSw = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                snapshot = await homeRuntime!.ReadTelemetryAsync(cancellationToken);
                telemetryRingBuffer!.Add(snapshot);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                logger?.LogDebug(exception, "Diagnostic telemetry retention sample failed.");
                continue;
            }
            finally
            {
                lastReadElapsedMs = readSw.Elapsed.TotalMilliseconds;
            }

            if (telemetrySubscribers.IsEmpty) continue;
            var now = DateTimeOffset.UtcNow;
            foreach (var subscriber in telemetrySubscribers.Values)
            {
                if (subscriber.Interval < TimeSpan.FromMilliseconds(950)) continue;
                if (now - subscriber.LastSentAtUtc < subscriber.Interval - TimeSpan.FromMilliseconds(120)) continue;
                subscriber.LastSentAtUtc = now;
                await subscriber.TrySendAsync(snapshot);
            }
        }
    }

    private async Task MonitorModeEventsAsync(CancellationToken cancellationToken)
    {
        PerformanceMode? lastObservedMode = null;
        while (!cancellationToken.IsCancellationRequested)
        {
            await Task.Delay(ModeMonitorInterval, cancellationToken);
            if (modeSubscribers.IsEmpty)
            {
                lastObservedMode = null;
                continue;
            }

            PerformanceMode? currentMode;
            try
            {
                currentMode = (await homeRuntime!.ReadModeEvidenceAsync(cancellationToken))?.ParsedMode
                    ?? homeRuntime.State.Controls.PerformanceMode;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch
            {
                continue;
            }

            if (currentMode is not { } mode) continue;
            if (lastObservedMode is null)
            {
                lastObservedMode = mode;
                continue;
            }
            if (lastObservedMode == mode) continue;

            lastObservedMode = mode;
            foreach (var subscriber in modeSubscribers.Values)
                await subscriber.TrySendAsync(mode);
        }
    }

    public async Task AcceptOneAsync(CancellationToken cancellationToken)
    {
        await using var candidate = CreateServer();
        lock (gate) server = candidate;
        try
        {
            await candidate.WaitForConnectionAsync(cancellationToken);
            await HandleClientAsync(candidate, cancellationToken, keepClientConnected: false);
        }
        finally
        {
            lock (gate)
            {
                if (ReferenceEquals(server, candidate)) server = null;
            }
        }
    }

    public async Task<NamedPipeClientStream> ConnectClientAsync(CancellationToken cancellationToken)
    {
        var client = new NamedPipeClientStream(".", pipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
        try
        {
            await client.ConnectAsync(10_000, cancellationToken);
            return client;
        }
        catch
        {
            await client.DisposeAsync();
            throw;
        }
    }

    public ValueTask DisposeAsync()
    {
        lock (gate) server?.Dispose();
        return ValueTask.CompletedTask;
    }

    private async Task HandleClientAsync(
        NamedPipeServerStream client,
        CancellationToken cancellationToken,
        bool keepClientConnected)
    {
        await using var ownedClient = client;
        using var writeGate = new SemaphoreSlim(1, 1);
        using var clientCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        CancellationTokenSource? telemetryCts = null;
        Task? telemetryTask = null;
        var requests = new List<Task>();
        var connectionId = Guid.NewGuid();
        try
        {
            var identity = (await identityVerifier.VerifyAsync(client.SafePipeHandle, clientCancellation.Token)) with { ConnectionId = connectionId };
            var hello = await codec.ReadAsync(client, clientCancellation.Token);
            if (hello is not HelloEnvelope { ProtocolVersion.Major: 1 } requestHello)
                throw new FrameCodecException(Jiaolong.Contracts.Errors.ErrorCode.UnsupportedProtocol);

            await WriteAsync(client, new HelloAckEnvelope(
                new ProtocolVersion(1, 1), Guid.NewGuid(), DateTimeOffset.UtcNow, requestHello.MessageId, "1.0.0")
                { ServiceInstanceId = homeRuntime?.SessionId ?? serviceInstanceId }, writeGate, clientCancellation.Token);
            if (!keepClientConnected) return;

            while (!clientCancellation.IsCancellationRequested && client.IsConnected)
            {
                if (await codec.ReadAsync(client, clientCancellation.Token) is not RequestEnvelope request) continue;
                if (request.Operation == "subscribeTelemetry")
                {
                    await WriteAsync(client, Success(request, JsonSerializer.SerializeToElement(true)), writeGate, clientCancellation.Token);
                    if (telemetryTask is null || telemetryTask.IsCompleted)
                    {
                        telemetryCts?.Dispose();
                        telemetryCts = CancellationTokenSource.CreateLinkedTokenSource(clientCancellation.Token);
                        telemetryTask = PublishTelemetryAsync(connectionId, client, writeGate, GetTelemetryInterval(request.Payload), telemetryCts.Token);
                    }
                    continue;
                }
                if (request.Operation == "unsubscribeTelemetry")
                {
                    telemetrySubscribers.TryRemove(connectionId, out _);
                    telemetryCts?.Cancel();
                    if (telemetryTask is not null)
                    {
                        try { await telemetryTask; } catch { }
                    }
                    telemetryCts?.Dispose();
                    telemetryCts = null;
                    telemetryTask = null;
                    await WriteAsync(client, Success(request, JsonSerializer.SerializeToElement(true)), writeGate, clientCancellation.Token);
                    continue;
                }
                if (request.Operation == "subscribeModeEvents")
                {
                    modeSubscribers[connectionId] = new ModeSubscriber(client, writeGate, WriteAsync, clientCancellation.Token);
                    await WriteAsync(client, Success(request, JsonSerializer.SerializeToElement(true)), writeGate, clientCancellation.Token);
                    continue;
                }

                requests.RemoveAll(task => task.IsCompleted);
                if (requests.Count >= 32)
                {
                    await WriteAsync(client, new ResponseEnvelope(request.ProtocolVersion, Guid.NewGuid(), DateTimeOffset.UtcNow,
                        request.MessageId, request.OperationId, ResponseStatus.Error, null,
                        Jiaolong.Contracts.Errors.ServiceError.Create(Jiaolong.Contracts.Errors.ErrorCode.CommandInProgress, request.OperationId, true)),
                        writeGate, clientCancellation.Token);
                    continue;
                }
                // Admit newer intents while older hardware work remains serialized by the coordinator.
                requests.Add(DispatchAndReplyAsync(request));
            }

            async Task DispatchAndReplyAsync(RequestEnvelope request)
            {
                try
                {
                    var response = await dispatcher.DispatchAsync(request, identity, clientCancellation.Token);
                    await WriteAsync(client, response, writeGate, clientCancellation.Token);
                }
                catch (OperationCanceledException) when (clientCancellation.IsCancellationRequested) { }
                catch (Exception error)
                {
                    logger?.LogWarning(error, "Control service request failed; closing client connection.");
                    clientCancellation.Cancel();
                }
            }
        }
        catch (OperationCanceledException) when (clientCancellation.IsCancellationRequested)
        {
        }
        catch (EndOfStreamException)
        {
        }
        catch (IOException)
        {
        }
        catch (FrameCodecException exception)
        {
            logger?.LogWarning("Control service rejected a malformed or unsupported pipe frame: {error}", exception.Message);
        }
        catch (UnauthorizedAccessException exception)
        {
            logger?.LogWarning("Control service rejected an unauthorized pipe client: {error}", exception.Message);
        }
        catch (Exception exception)
        {
            logger?.LogWarning(exception, "Control service pipe client ended unexpectedly.");
        }
        finally
        {
            telemetrySubscribers.TryRemove(connectionId, out _);
            modeSubscribers.TryRemove(connectionId, out _);
            clientCancellation.Cancel();
            telemetryCts?.Dispose();
            try { await Task.WhenAll(requests); } catch { }
            if (telemetryTask is not null)
            {
                try { await telemetryTask; } catch { }
            }
            if (homeRuntime is not null)
            {
                try
                {
                    var release = await homeRuntime.ReleaseClientFanAsync(connectionId);
                    if (release is not null && release.State != Jiaolong.Contracts.Commands.CommandState.Applied)
                        logger?.LogError("Disconnected client's fan release requires recovery: {state}", release.State);
                }
                catch (Exception exception) { logger?.LogError(exception, "Disconnected client's fan release failed."); }
            }
        }
    }

    private async Task PublishTelemetryAsync(
        Guid connectionId,
        NamedPipeServerStream client,
        SemaphoreSlim writeGate,
        TimeSpan interval,
        CancellationToken cancellationToken)
    {
        if (homeRuntime is null) return;
        bool useSharedRetentionFeed = telemetryRingBuffer is not null && interval >= TimeSpan.FromMilliseconds(950);
        if (useSharedRetentionFeed)
        {
            var subscriber = new TelemetrySubscriber(client, writeGate, WriteAsync, interval, cancellationToken);
            telemetrySubscribers[connectionId] = subscriber;
            try { if (retentionWakeSignal.CurrentCount == 0) retentionWakeSignal.Release(); }
            catch (ObjectDisposedException) { }
            try
            {
                await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
            }
            finally
            {
                telemetrySubscribers.TryRemove(connectionId, out _);
            }
            return;
        }

        ulong sequence = 0;
        while (!cancellationToken.IsCancellationRequested && client.IsConnected)
        {
            await Task.Delay(interval, cancellationToken);
            HardwareSnapshot snapshot;
            try
            {
                snapshot = await homeRuntime.ReadTelemetryAsync(cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch
            {
                continue;
            }

            var message = new EventEnvelope(
                new ProtocolVersion(1, 0),
                Guid.NewGuid(),
                DateTimeOffset.UtcNow,
                "telemetry.updated",
                ++sequence,
                JsonSerializer.SerializeToElement(snapshot, ProtocolJsonContext.Default.HardwareSnapshot));
            await WriteAsync(client, message, writeGate, cancellationToken);
        }
    }

    private static TimeSpan GetTelemetryInterval(JsonElement payload)
    {
        if (payload.ValueKind != JsonValueKind.Object ||
            !payload.TryGetProperty("intervalSeconds", out var value) ||
            !value.TryGetDouble(out var seconds) ||
            !double.IsFinite(seconds)) return DefaultTelemetryInterval;

        return TimeSpan.FromSeconds(Math.Clamp(seconds, MinimumTelemetryInterval.TotalSeconds, MaximumTelemetryInterval.TotalSeconds));
    }

    private async Task WriteAsync(
        NamedPipeServerStream client,
        MessageEnvelope message,
        SemaphoreSlim writeGate,
        CancellationToken cancellationToken)
    {
        await writeGate.WaitAsync(cancellationToken);
        try { await codec.WriteAsync(client, message, cancellationToken); }
        finally { writeGate.Release(); }
    }

    private static ResponseEnvelope Success(RequestEnvelope request, JsonElement payload) => new(
        request.ProtocolVersion,
        Guid.NewGuid(),
        DateTimeOffset.UtcNow,
        request.MessageId,
        request.OperationId,
        ResponseStatus.Success,
        payload,
        null);

    private NamedPipeServerStream CreateServer() => NamedPipeServerStreamAcl.Create(
        pipeName,
        PipeDirection.InOut,
        8,
        PipeTransmissionMode.Byte,
        PipeOptions.Asynchronous | PipeOptions.WriteThrough,
        FrameCodec.MaxFrameBytes,
        FrameCodec.MaxFrameBytes,
        PipeAclFactory.CreateSecurityDescriptor());

    private sealed class TelemetrySubscriber(
        NamedPipeServerStream client,
        SemaphoreSlim writeGate,
        Func<NamedPipeServerStream, MessageEnvelope, SemaphoreSlim, CancellationToken, Task> writeAsync,
        TimeSpan interval,
        CancellationToken cancellationToken)
    {
        private long sequence;
        public TimeSpan Interval { get; } = interval;
        public DateTimeOffset LastSentAtUtc { get; set; } = DateTimeOffset.MinValue;

        public async Task TrySendAsync(HardwareSnapshot snapshot)
        {
            if (cancellationToken.IsCancellationRequested || !client.IsConnected) return;
            try
            {
                var seq = (ulong)Interlocked.Increment(ref sequence);
                var message = new EventEnvelope(
                    new ProtocolVersion(1, 0),
                    Guid.NewGuid(),
                    DateTimeOffset.UtcNow,
                    "telemetry.updated",
                    seq,
                    JsonSerializer.SerializeToElement(snapshot, ProtocolJsonContext.Default.HardwareSnapshot));
                await writeAsync(client, message, writeGate, cancellationToken);
            }
            catch
            {
            }
        }
    }

    private sealed class ModeSubscriber(
        NamedPipeServerStream client,
        SemaphoreSlim writeGate,
        Func<NamedPipeServerStream, MessageEnvelope, SemaphoreSlim, CancellationToken, Task> writeAsync,
        CancellationToken cancellationToken)
    {
        private long sequence;

        public async Task TrySendAsync(PerformanceMode mode)
        {
            if (cancellationToken.IsCancellationRequested || !client.IsConnected) return;
            try
            {
                var seq = (ulong)Interlocked.Increment(ref sequence);
                var message = new EventEnvelope(
                    new ProtocolVersion(1, 1),
                    Guid.NewGuid(),
                    DateTimeOffset.UtcNow,
                    "mode.changed",
                    seq,
                    JsonSerializer.SerializeToElement(mode, ProtocolJsonContext.Default.PerformanceMode));
                await writeAsync(client, message, writeGate, cancellationToken);
            }
            catch
            {
            }
        }
    }
}
