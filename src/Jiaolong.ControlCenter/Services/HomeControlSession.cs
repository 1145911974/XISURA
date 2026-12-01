using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Errors;
using Jiaolong.Contracts.Models;

namespace Jiaolong_ControlCenter.Services;

public static class HomeSessionMessages
{
    public const string ReadOnlyMode = "当前为安全只读模式";
}

public enum HomeSessionStatus
{
    Disconnected,
    Connecting,
    Connected,
    ReadOnly,
    RepairRequired
}

public sealed class HomeControlSession : IAsyncDisposable
{
    public static readonly TimeSpan ControlStateRefreshInterval = TimeSpan.FromMilliseconds(250);

    private readonly ControlCenterClient client;
    private readonly ControlCenterClient modeClient;
    private readonly ClientControlSessionLifecycle? controlSession;
    private readonly SemaphoreSlim modeCommandGate = new(1, 1);
    private long modeReadbackVersion;
    private long refreshSequence;
    private long appliedRefreshSequence;
    private readonly IInteractiveRadioController radioController;
    private readonly AppliedConfigurationRestore automaticRestore;
    private readonly DeviceSchedulingBaselineStore schedulingBaselineStore;
    private DeviceSchedulingBaseline? schedulingBaseline;
    private bool baselineReadFailed;
    private readonly UserPreferencesStore preferences = new();
    private readonly CancellationTokenSource lifetime = new();
    private readonly SemaphoreSlim controlStateGate = new(1, 1);
    private readonly object gate = new();
    private Task? telemetryTask;
    private Task? controlStateTask;
    private Task? restoreTask;
    private volatile bool restoreScheduled;
    private CancellationTokenSource? restoreCancellation;
    private long manualCommandVersion;
    private long lastWakeTick;
    private HomeStateSnapshot? homeState;
    private HomeSessionStatus status = HomeSessionStatus.Disconnected;
    private HomeSessionStatus? lastNotifiedUnavailableStatus;
    private bool started;
    private bool keepChangesOnExit;
    private int recoveryOnlyRequested;
    private ClientSessionRecoveryAttachment? recoveryAttachment;
    public bool IsRecoveryOnly => Volatile.Read(ref recoveryOnlyRequested) != 0;
    private DateTimeOffset nextControlSessionAttempt;

    public HomeControlSession(
        ControlCenterClient? client = null,
        IInteractiveRadioController? radioController = null,
        AppliedConfigurationRestore? automaticRestore = null,
        DeviceSchedulingBaselineStore? schedulingBaselineStore = null,
        bool manageClientSession = false)
    {
        this.client = client ?? new ControlCenterClient();
        modeClient = this.client.CreatePeer();
        if (manageClientSession)
        {
            this.client.RequireControlServiceIdentity();
            var defaults = new ExitDeviceDefaultsStore();
            controlSession = new(this.client.BeginClientSessionAsync, this.client.ConfigureClientSessionAsync,
                (id, token) => this.client.EndClientSessionAsync(id, token, keepChangesOnExit), defaults.Load);
        }
        this.radioController = radioController ?? new WindowsInteractiveRadioController();
        this.automaticRestore = automaticRestore ?? new AppliedConfigurationRestore();
        this.schedulingBaselineStore = schedulingBaselineStore ?? new DeviceSchedulingBaselineStore();
    }

    public event Action<HomeStateSnapshot>? StateChanged;
    internal event Action<HomeStateSnapshot, long>? ModeReadbackObserved;
    internal long ConnectionGeneration => client.ConnectionGeneration;
    public event Action<HardwareSnapshot>? TelemetryUpdated;
    public event Action<string>? NotificationRequested;
    public event Action<string>? RestoreWarning;
    public event Action<string>? PreviousRestorationWarning;
    private bool previousRestorationWarningRaised;
    public event Action? ConfigurationRestorationCompleted;

    public HomeSessionStatus Status
    {
        get { lock (gate) return status; }
        private set { lock (gate) status = value; }
    }

    public HomeStateSnapshot? State
    {
        get { lock (gate) return homeState; }
        private set { lock (gate) homeState = value; }
    }

    public bool ConfigurationRestorationSettled => restoreScheduled && Volatile.Read(ref restoreTask)?.IsCompleted == true;
    public DeviceSchedulingBaseline? SchedulingBaseline => schedulingBaseline?.Identity == State?.Capabilities.Identity ? schedulingBaseline : null;
    public bool IsServiceConnected => client.IsConnected;

    public Task<HomeStateSnapshot> ReadFreshStateAsync(CancellationToken token) => client.GetHomeStateAsync(token);

    public async Task<ClientControlSessionHandle> GetRecoveryOfferAsync(CancellationToken token)
    {
        var result = await client.GetClientSessionRecoveryOfferAsync(token);
        if (result is not { State: CommandState.Applied, Error: null, SubmissionStatus: "RecoveryAvailable",
            ClientSession: { } offered } || offered.SessionId == Guid.Empty || offered.HardwareEpoch <= 0 ||
            !DeviceRecoveryKey.IsValid(offered.DeviceKey))
            throw new InvalidOperationException("没有已验证的可恢复会话；未附着或启动控制会话。");
        return offered;
    }

    public async Task AttachRecoverySessionAsync(Guid sessionId, CancellationToken token)
    {
        if (sessionId == Guid.Empty) throw new ArgumentException("恢复会话 ID 为空。", nameof(sessionId));
        if (controlSession is null) throw new InvalidOperationException("恢复附着需要受管理的控制会话。");
        Interlocked.Exchange(ref recoveryOnlyRequested, 1);
        Status = HomeSessionStatus.ReadOnly;
        SupersedeAutomaticRestore();
        await controlStateGate.WaitAsync(token);
        try
        {
            if (recoveryAttachment is { } previous && previous.OriginalSession.SessionId != sessionId)
                throw new InvalidOperationException("恢复附着不能替换为其它会话。");
            async Task<CommandResult> AttachValidatedAsync(CancellationToken cancellation)
            {
                var result = await client.AttachClientSessionRecoveryAsync(sessionId, cancellation);
                if (result is not { State: CommandState.Applied, Error: null, SubmissionStatus: "RecoveryAttachmentReadOnly",
                    RecoveryAttachment: { AttachmentId: var id, OriginalSession: { } original } attached } ||
                    id == Guid.Empty || original.SessionId != sessionId || original.HardwareEpoch <= 0 || !DeviceRecoveryKey.IsValid(original.DeviceKey))
                    throw new InvalidOperationException("恢复会话附着未确认；保持只读，未启动控制会话。");
                if (recoveryAttachment is { } prior && prior.OriginalSession != original)
                    throw new InvalidOperationException("恢复会话捕获已变化，请重新检查原记录。");
                recoveryAttachment = attached;
                return result with { ClientSession = original };
            }
            // A lifecycle attachment remains read-only; connection-bound IPC authority must be renewed explicitly.
            if (recoveryAttachment is not null) await AttachValidatedAsync(token);
            else await controlSession.AttachRecoveryAsync(AttachValidatedAsync, token);
        }
        finally
        {
            Status = HomeSessionStatus.ReadOnly;
            controlStateGate.Release();
        }
    }

    public Task<CommandResult> ContinueRecoverySessionAsync(CancellationToken token)
    {
        if (!IsRecoveryOnly || recoveryAttachment is not { } attached)
            throw new InvalidOperationException("恢复会话尚未附着。");
        return client.ContinueClientSessionRecoveryAsync(attached.AttachmentId, token);
    }

    private static CommandResult RecoveryReadOnly(HardwareCommand command) => new(command.OperationId,
        CommandState.Rejected, null, RequiredUserAction.None,
        ServiceError.Create(ErrorCode.CapabilityUnavailable, command.OperationId, false), false)
        { Mutation = HardwareMutation.NoMutation };


    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (started) return;
        started = true;
        var initialVersion = Interlocked.Read(ref manualCommandVersion);
        await ConnectAndRefreshAsync(cancellationToken, notifyFailure: false);
        telemetryTask = ConsumeTelemetryAsync(lifetime.Token);
        controlStateTask = ConsumeControlStateAsync(lifetime.Token);
        ScheduleRestore(initialVersion);
    }

    public async Task<CommandResult> SendAdaptiveContextAsync(AdaptiveAutomationClientContext context, CancellationToken cancellationToken)
    {
        await controlStateGate.WaitAsync(cancellationToken);
        try
        {
            return await SendBoundCommandAsync(client, new UpdateAdaptiveAutomationContextCommand(Guid.NewGuid(), context), cancellationToken);
        }
        finally { controlStateGate.Release(); }
    }

    public Task<CommandResult> ExecuteAsync(HardwareCommand command, CancellationToken cancellationToken) =>
        ExecuteAsync(command, cancellationToken, CancellationToken.None);

    public async Task<CommandResult> PublishPresetsAsync(PagePresetEnvelope[] items, PageSelection[] selections,
        long expectedRevision, CancellationToken token)
    {
        await client.ConnectAsync(token);
        var operationId = Guid.NewGuid();
        if (client.NegotiatedProtocol.Minor < 1)
            return new(operationId, CommandState.Rejected, null, RequiredUserAction.None,
                ServiceError.Create(ErrorCode.CapabilityUnavailable, operationId, false), false) { Mutation = HardwareMutation.NoMutation };
        return await SendBoundCommandAsync(client, new PublishPresetCatalogCommand(operationId, expectedRevision, items)
            { Selections = selections }, token);
    }

    public async Task<CommandResult> ApplyControlRequestAsync(ControlModeId logicalMode, PerformanceMode nativeMode,
        PageSelection[] pages, ControlOrigin origin, CancellationToken token)
    {
        if (origin is ControlOrigin.Adaptive or ControlOrigin.StartupRestore or ControlOrigin.TurboBranch)
            throw new ArgumentOutOfRangeException(nameof(origin));
        long version = Interlocked.Increment(ref manualCommandVersion);
        await modeClient.ConnectAsync(token);
        Guid operationId = Guid.NewGuid();
        if (modeClient.NegotiatedProtocol.Minor < 1)
            return new(operationId, CommandState.Rejected, null, RequiredUserAction.None,
                ServiceError.Create(ErrorCode.CapabilityUnavailable, operationId, false), false) { Mutation = HardwareMutation.NoMutation };
        var command = new ApplyControlRequestCommand(operationId, new(operationId, 0, origin, logicalMode, nativeMode, pages));
        var result = await SendBoundCommandAsync(modeClient, command, token);
        if (version != Interlocked.Read(ref manualCommandVersion)) return result;
        HomeStateSnapshot? submitted;
        lock (gate)
        {
            if (version != Interlocked.Read(ref manualCommandVersion)) return result;
            submitted = homeState is null ? null : homeState with { Controls = homeState.Controls with
            {
                PerformanceMode = result.VerifiedPerformanceMode == nativeMode ? nativeMode : homeState.Controls.PerformanceMode,
                ExecutionState = result.ExecutionState ?? homeState.Controls.ExecutionState,
                ModeEvidence = result.ModeEvidence ?? homeState.Controls.ModeEvidence
            } };
            homeState = submitted;
            Interlocked.Increment(ref modeReadbackVersion);
        }
        if (submitted is not null) StateChanged?.Invoke(submitted);
        if (result.VerifiedPerformanceMode == nativeMode)
        {
            try { await automaticRestore.RecordAppliedAsync(new SetPerformanceModeCommand(operationId, nativeMode), result, CancellationToken.None,
                () => version == Interlocked.Read(ref manualCommandVersion)); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException or System.Text.Json.JsonException)
            { if (version == Interlocked.Read(ref manualCommandVersion)) Notify("模式已确认，但本地恢复记录保存失败；请检查配置目录。"); }
        }
        if (result.Error is null || result.Mutation != HardwareMutation.NoMutation)
        {
            try { await RefreshStateAsync(token); }
            // Cancelling a readback cannot revoke the service's acknowledged result.
            catch (OperationCanceledException) when (token.IsCancellationRequested) { }
            catch (Exception error) when (error is IOException or TimeoutException or ControlCenterServiceException)
            { AppRuntimeLog.Write($"Control request {operationId} acknowledged; state refresh failed: {error}\n"); }
        }
        if (version == Interlocked.Read(ref manualCommandVersion) && result.Error is not null && result.Error.Code != ErrorCode.CancelledBeforeApply)
            Notify(ErrorText(result.Error));
        return result;
    }

    public async Task<CommandResult> ExecuteAsync(HardwareCommand command, CancellationToken cancellationToken,
        CancellationToken queueCancellationToken) =>
        await ExecuteAsync(command, cancellationToken, queueCancellationToken, null);

    public async Task<CommandResult> ExecuteAsync(HardwareCommand command, CancellationToken cancellationToken,
        CancellationToken queueCancellationToken, Func<CancellationToken, Task<bool>>? beforeDispatch)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (IsRecoveryOnly) return RecoveryReadOnly(command);
        if (command is not (SetAdaptiveAutomationConfigurationCommand or UpdateAdaptiveAutomationContextCommand or PublishPresetCatalogCommand))
            Interlocked.Increment(ref manualCommandVersion);
        if (command is SetQuickSettingCommand { Setting: QuickSettingKind.Wifi or QuickSettingKind.Bluetooth } radioCommand)
        {
            var radioResult = await ExecuteRadioAsync(radioCommand, cancellationToken);
            if (radioResult.Error is not null) Notify(ErrorText(radioResult.Error));
            return radioResult;
        }

        if (Status == HomeSessionStatus.Disconnected)
            await ConnectAndRefreshAsync(cancellationToken, notifyFailure: true);
        if (command is SetPerformanceModeCommand mode)
            return await ExecuteModeAsync(mode, cancellationToken);

        try
        {
            var commandClock = System.Diagnostics.Stopwatch.StartNew();
            using var queueCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, queueCancellationToken);
            await controlStateGate.WaitAsync(queueCancellation.Token);
            long queueMs = commandClock.ElapsedMilliseconds;
            try
            {
                queueCancellationToken.ThrowIfCancellationRequested();
                if (beforeDispatch is not null && !await beforeDispatch(queueCancellation.Token))
                    return new(command.OperationId, CommandState.Rejected, null, RequiredUserAction.None,
                        ServiceError.Create(ErrorCode.CancelledBeforeApply, command.OperationId, false), false)
                    { Mutation = HardwareMutation.NoMutation };
                if (command is SetAdaptiveAutomationConfigurationCommand
                    { Intent: AutomationConfigurationIntent.Update, Configuration.Enabled: false } followConfiguration)
                {
                    // A preceding manual lighting write may advance the revision while this metadata waits in the queue.
                    await RefreshStateAsync(cancellationToken);
                    if (State?.Controls.AdaptiveAutomation is not { Enabled: true })
                        command = followConfiguration with { ExpectedRevision = State?.Controls.AdaptiveAutomation?.Revision ?? 0 };
                }
                var result = await SendBoundCommandAsync(client, command, cancellationToken);
                long replyMs = commandClock.ElapsedMilliseconds;
                try
                {
                    // A late UI cancellation must not lose an already-successful hardware application.
                    await automaticRestore.RecordAppliedAsync(command, result, CancellationToken.None);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or System.Text.Json.JsonException)
                {
                    RestoreWarning?.Invoke("本次应用结果已返回，但自动恢复快照保存失败；已保留原文件，请检查存储后重试");
                }
                if (command is SubmitCpuOemLimitCommand or SubmitCpuSmuLimitCommand or AuthorizeCpuPresetFollowCommand)
                {
                    if (result.Error is not null) Notify(ErrorText(result.Error));
                    return result;
                }
                if (result.Error is not null)
                {
                    Notify(ErrorText(result.Error));
                    if (result.Mutation != HardwareMutation.NoMutation) await RefreshStateAsync(cancellationToken);
                }
                else
                {
                    await RefreshStateAsync(cancellationToken);
                }

                if (command is SetPerformanceModeCommand or SetCpuTuningBatchCommand)
                    AppRuntimeLog.Write($"[{DateTimeOffset.Now:O}] Mode command timing: {command.GetType().Name}; queueMs={queueMs}; serviceMs={replyMs - queueMs}; refreshMs={commandClock.ElapsedMilliseconds - replyMs}; state={result.State}\n");
                return result;
            }
            finally
            {
                controlStateGate.Release();
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested || queueCancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception error)
        {
            bool disconnected = !client.IsConnected;
            if (disconnected) Status = HomeSessionStatus.Disconnected;
            Notify(disconnected ? "硬件服务未连接，已保留当前页面状态" : "本次操作未完成，服务连接仍有效；已保留当前页面状态");
            AppRuntimeLog.Write($"Command preparation/result processing failed: {error.GetType().Name}: {error.Message}\n");
            return new CommandResult(
                command.OperationId,
                CommandState.Rejected,
                null,
                RequiredUserAction.None,
                ServiceError.Create(disconnected ? ErrorCode.ServiceUnavailable : ErrorCode.ValidationFailed, command.OperationId, disconnected),
                false);
        }
    }

    private async Task<CommandResult> ExecuteModeAsync(SetPerformanceModeCommand command, CancellationToken token)
    {
        await modeCommandGate.WaitAsync(token);
        try
        {
            // A separate connection keeps a slow monitoring response out of the mode request's path.
            await modeClient.ConnectAsync(token);
            var clock = System.Diagnostics.Stopwatch.StartNew();
            var result = await SendBoundCommandAsync(modeClient, command, token);
            long replyMs = clock.ElapsedMilliseconds;
            if (result is { State: CommandState.Applied, Error: null } &&
                (result.VerifiedPerformanceMode == command.Mode ||
                 result.ModeEvidence is { VerificationLevel: "InterfaceAcknowledged" } modeEvidence &&
                 modeEvidence.RequestedMode == command.Mode && modeEvidence.ParsedMode == command.Mode))
            {
                HomeStateSnapshot? confirmed;
                lock (gate)
                {
                    confirmed = homeState is null ? null : homeState with
                    { Controls = homeState.Controls with { PerformanceMode = result.VerifiedPerformanceMode == command.Mode
                        ? command.Mode : homeState.Controls.PerformanceMode, ModeEvidence = result.ModeEvidence,
                        ExecutionState = result.ExecutionState ?? homeState.Controls.ExecutionState } };
                    homeState = confirmed;
                    Interlocked.Increment(ref modeReadbackVersion);
                }
                if (confirmed is not null) StateChanged?.Invoke(confirmed);
            }
            else
            {
                if (result.Error is not null) Notify(ErrorText(result.Error));
                await RefreshStateAsync(token); // Compatibility with services lacking mode readback.
            }
            try { await automaticRestore.RecordAppliedAsync(command, result, CancellationToken.None); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException or System.Text.Json.JsonException)
            { RestoreWarning?.Invoke("模式已返回，但自动恢复快照保存失败；请检查存储后重试"); }
            AppRuntimeLog.Write($"[{DateTimeOffset.Now:O}] Mode command timing: {command.Mode}; serviceMs={replyMs}; totalMs={clock.ElapsedMilliseconds}; state={result.State}\n");
            return result;
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { throw; }
        catch
        {
            Notify("模式切换未确认，请检查硬件服务连接");
            return new(command.OperationId, CommandState.Rejected, null, RequiredUserAction.None,
                ServiceError.Create(ErrorCode.ServiceUnavailable, command.OperationId, true), false);
        }
        finally { modeCommandGate.Release(); }
    }

    private Task<CommandResult> SendBoundCommandAsync(ControlCenterClient connection, HardwareCommand command, CancellationToken token) =>
        IsRecoveryOnly ? Task.FromResult(RecoveryReadOnly(command)) :
        controlSession is null ? connection.SendCommandAsync(command, token) : controlSession.SendAsync(command, connection.SendCommandAsync, token);

    public Task<bool> PrepareControlSessionExitAsync(bool keepChanges,
        Func<RestrictedOcExitPreview, Task<bool>> confirm, CancellationToken token) =>
        controlSession is null ? Task.FromResult(true) : RestrictedOcExitConsent.PrepareAsync(keepChanges,
            command => controlSession.SendExitCommandAsync(command, client.SendCommandAsync, token), confirm);

    public Task CancelEmptyExitPreparationAsync(CancellationToken token) =>
        controlSession?.CancelEmptyExitPreparationAsync(token) ?? Task.CompletedTask;

    public async Task<CommandResult?> EndControlSessionAsync(CancellationToken token, bool keepChanges = false)
    {
        if (IsRecoveryOnly)
            throw new InvalidOperationException("恢复只读会话不能使用原进程的退出授权；原恢复记录保持不变。");
        if (controlSession is null) return null;
        keepChangesOnExit = keepChanges;
        SupersedeAutomaticRestore();
        lifetime.Cancel();
        foreach (var task in new[] { restoreTask, telemetryTask, controlStateTask })
            if (task is not null)
            {
                try { await task; }
                catch (Exception error) { AppRuntimeLog.Write($"Session exit background drain: {error.Message}\n"); }
            }
        return await controlSession.EndAsync(token);
    }

    public async ValueTask DisposeAsync()
    {
        if (!IsRecoveryOnly && ConfigurationRestorationSettled && Status == HomeSessionStatus.Connected &&
            State?.Controls.ExecutionState is { NativeModeApplyState: ApplyState.Confirmed } confirmed &&
            State.Controls.PerformanceMode is { } mode && confirmed.NativeMode == mode)
        {
            try { await automaticRestore.RecordObservedModeAsync(mode, CancellationToken.None, independentlyConfirmed: true); }
            catch (Exception error) { AppRuntimeLog.Write($"Shutdown mode persistence: {error.Message}\n"); }
        }
        lifetime.Cancel();
        if (restoreTask is not null)
        {
            try { await restoreTask; } catch { }
        }
        restoreCancellation?.Dispose();
        if (telemetryTask is not null)
        {
            try { await telemetryTask; } catch { }
        }
        if (controlStateTask is not null)
        {
            try { await controlStateTask; } catch { }
        }

        await client.DisposeAsync();
        await modeClient.DisposeAsync();
        modeCommandGate.Dispose();
        controlStateGate.Dispose();
        lifetime.Dispose();
    }

    public void SupersedeAutomaticRestore() => Interlocked.Increment(ref manualCommandVersion);

    public void HandlePowerEvent(int powerEvent)
    {
        if (!started || lifetime.IsCancellationRequested) return;
        if (powerEvent == 4) // PBT_APMSUSPEND
        {
            restoreCancellation?.Cancel();
            return;
        }
        // PBT_APMRESUMESUSPEND (7) is a second notification, not another restore.
        if (powerEvent != 18) return;
        long now = Environment.TickCount64;
        if (lastWakeTick != 0 && now - lastWakeTick < 2000) return;
        lastWakeTick = now;
        ScheduleRestore();
    }

    private void ScheduleRestore(long? requestedVersion = null)
    {
        restoreScheduled = false;
        restoreCancellation?.Cancel();
        var previousCancellation = restoreCancellation;
        var previousTask = restoreTask;
        restoreCancellation = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token);
        restoreTask = RestoreWhenReadyAsync(previousTask, previousCancellation,
            requestedVersion ?? Interlocked.Read(ref manualCommandVersion), restoreCancellation.Token);
        restoreScheduled = true;
        _ = NotifyRestorationCompletedAsync(restoreTask);
    }

    private async Task NotifyRestorationCompletedAsync(Task scheduled)
    {
        await scheduled.ConfigureAwait(false);
        if (ReferenceEquals(Volatile.Read(ref restoreTask), scheduled)) ConfigurationRestorationCompleted?.Invoke();
    }

    private async Task RestoreWhenReadyAsync(Task? previous, CancellationTokenSource? previousCancellation,
        long version, CancellationToken cancellationToken)
    {
        try
        {
            if (previous is not null) { try { await previous; } catch { } }
            previousCancellation?.Dispose();
            // A managed console captures this startup's hardware; it must not replay an older session's settings.
            if (controlSession is not null) return;
            if (!automaticRestore.HasSavedState) return;
            await Task.Delay(1000, cancellationToken);
            for (int attempt = 0; attempt < 3; attempt++)
            {
                if (version != Interlocked.Read(ref manualCommandVersion)) return;
                if (Status != HomeSessionStatus.Connected)
                    await ConnectAndRefreshAsync(cancellationToken, notifyFailure: false);
                if (Status == HomeSessionStatus.Connected) break;
                await Task.Delay(1500, cancellationToken);
            }
            if (Status != HomeSessionStatus.Connected)
            {
                RestoreWarning?.Invoke("硬件服务尚未就绪，本次未自动恢复；保存的预设不受影响");
                return;
            }
            await controlStateGate.WaitAsync(cancellationToken);
            try
            {
                await RefreshStateAsync(cancellationToken);
                if (Status != HomeSessionStatus.Connected) return;
                var report = await automaticRestore.RestoreAsync((command, token) => SendBoundCommandAsync(client, command, token),
                    () => version == Interlocked.Read(ref manualCommandVersion),
                    State?.Controls.AdaptiveAutomation?.Enabled == true, cancellationToken,
                    command => State?.Controls.AdaptiveAutomation?.Enabled != true && command is SetPerformanceModeCommand && IsRestoreAllowed(command));
                if (report.Warning is not null) RestoreWarning?.Invoke(report.Warning);
                else if (report.Skipped > 0)
                    AppRuntimeLog.Write($"Legacy restore intentionally deferred: skipped={report.Skipped}; blockedPreviously={report.BlockedPreviously}; saved state retained");
                if (report.Applied > 0) await RefreshStateAsync(cancellationToken);
            }
            finally { controlStateGate.Release(); }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { }
        catch (Exception)
        {
            RestoreWarning?.Invoke("自动恢复未完成，已停止本次恢复；保存的预设不受影响");
        }
    }

    private bool IsRestoreAllowed(HardwareCommand command)
    {
        // Manual operation must retain the mode observed on this device at startup.
        if (command is SetPerformanceModeCommand && !preferences.Load().PerformanceFollowPreset) return false;
        var snapshot = State;
        if (snapshot?.Capabilities.SupportState != DeviceSupportState.Ready) return false;
        if (snapshot.Telemetry?.AcPowerConnected != true &&
            command is SetCpuTuningCommand or SetGpuFrequencyLimitCommand or SetPerformanceModeCommand { Mode: PerformanceMode.Turbo })
            return false;
        string key = command switch
        {
            SetPerformanceModeCommand => "performanceMode",
            SetCpuTuningCommand => "cpuTuning",
            SetKeyboardLightingCommand or RestoreKeyboardLightingPreviewCommand => "keyboardLighting",
            SetLidLogoCommand or SetQuickSettingCommand { Setting: QuickSettingKind.LidLogo } => "quickSetting:lidLogo",
            _ => command.GetType().Name
        };
        return snapshot.Capabilities.IsAvailable(key);
    }

    private async Task ConnectAndRefreshAsync(CancellationToken cancellationToken, bool notifyFailure)
    {
        Status = HomeSessionStatus.Connecting;
        try
        {
            await controlStateGate.WaitAsync(cancellationToken);
            try
            {
                await client.ConnectAsync(cancellationToken);
                await RefreshStateAsync(cancellationToken);
            }
            finally
            {
                controlStateGate.Release();
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            Status = HomeSessionStatus.Disconnected;
            throw;
        }
        catch (Exception error)
        {
            Status = HomeSessionStatus.Disconnected;
            AppRuntimeLog.Write($"[{DateTimeOffset.Now:O}] Home session connect: {error}\n");
            if (notifyFailure) Notify("硬件服务未连接，请确认蛟龙服务正在运行");
        }
    }

    private async Task RefreshStateAsync(CancellationToken cancellationToken)
    {
        long sequence = Interlocked.Increment(ref refreshSequence);
        long readbackVersion = Interlocked.Read(ref modeReadbackVersion);
        var updated = await client.GetHomeStateAsync(cancellationToken);
        if (!IsRecoveryOnly && controlSession is { IsReady: false } && client.IsControlServiceCurrent &&
            updated.Capabilities.SupportState == DeviceSupportState.Ready && DateTimeOffset.UtcNow >= nextControlSessionAttempt)
        {
            nextControlSessionAttempt = DateTimeOffset.UtcNow.AddSeconds(2);
            try { await controlSession.StartAsync(cancellationToken); }
            catch (Exception error) when (error is InvalidOperationException or InvalidDataException)
            { AppRuntimeLog.Write($"Control session not ready; retaining read-only state: {error.Message}\n"); }
            if (!previousRestorationWarningRaised && controlSession.PreviousRestorationStatus is { } priorRestorationStatus)
            {
                string? warning = priorRestorationStatus switch
                {
                    "CpuOcExitDefaultSkipped" => "上次退出时，CPU OC 状态未验证且未恢复；为保留该状态，退出 CO 默认值未应用。",
                    "CpuOcUnverifiedRetained" => "上次退出时保留了未验证的 CPU OC 状态；原状态无法自动恢复。",
                    _ => null
                };
                if (warning is not null) { previousRestorationWarningRaised = true; PreviousRestorationWarning?.Invoke(warning); }
            }
        }
        bool sessionRecoveryReadOnly = IsRecoveryOnly || controlSession is not null && (!client.IsControlServiceCurrent || !controlSession.IsReady) &&
            updated.Capabilities.SupportState == DeviceSupportState.Ready;
        if (sessionRecoveryReadOnly)
        {
            const string reason = "clientSessionRecoveryRequired";
            updated = updated with
            {
                Capabilities = updated.Capabilities with
                {
                    SupportState = DeviceSupportState.ReadOnly,
                    Reason = reason,
                    Items = updated.Capabilities.Items.Select(item =>
                        item.State == CapabilityState.Available &&
                        (IsRecoveryOnly ? item.Key != "monitoring" : item.Key is not ("monitoring" or "quickSetting:wifi" or "quickSetting:bluetooth"))
                            ? item with { State = CapabilityState.ReadOnly, Reason = reason } : item).ToArray(),
                    Fields = updated.Capabilities.Fields.Select(field => field.Writable
                        ? field with { Writable = false, Availability = field.Availability == CapabilityState.Available
                            ? CapabilityState.ReadOnly : field.Availability } : field).ToArray()
                }
            };
        }
        HomeStateSnapshot? previous;
        lock (gate)
        {
            if (sequence <= appliedRefreshSequence || readbackVersion != modeReadbackVersion) return;
            appliedRefreshSequence = sequence;
            previous = homeState;
            homeState = updated;
        }
        if (!IsRecoveryOnly && SchedulingBaseline is null && !baselineReadFailed && Interlocked.Read(ref manualCommandVersion) == 0)
        {
            try { schedulingBaseline = await schedulingBaselineStore.LoadOrCaptureAsync(updated, cancellationToken, allowPartial: true); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException)
            {
                baselineReadFailed = true;
                RestoreWarning?.Invoke("本机均衡基准无法读取或保存；原文件已保留，未应用配置。");
                AppRuntimeLog.Write($"Device scheduling baseline: {error.Message}");
            }
        }
        if (!IsRecoveryOnly && ConfigurationRestorationSettled && updated.Capabilities.SupportState == DeviceSupportState.Ready &&
            updated.Controls.ExecutionState is { NativeModeApplyState: ApplyState.Confirmed } confirmed &&
            updated.Controls.PerformanceMode is { } observedMode && confirmed.NativeMode == observedMode)
        {
            try { await automaticRestore.RecordObservedModeAsync(observedMode, cancellationToken,
                () => sequence == Interlocked.Read(ref appliedRefreshSequence) &&
                    readbackVersion == Interlocked.Read(ref modeReadbackVersion) && State?.Controls.PerformanceMode == observedMode,
                independentlyConfirmed: true); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException)
            { AppRuntimeLog.Write($"Observed mode persistence: {error.Message}\n"); }
        }
        lock (gate)
        {
            if (sequence != appliedRefreshSequence || readbackVersion != modeReadbackVersion) return;
            var previousStatus = Status;
            Status = updated.Capabilities.SupportState switch
            {
                DeviceSupportState.Ready => HomeSessionStatus.Connected,
                DeviceSupportState.RepairRequired => HomeSessionStatus.RepairRequired,
                _ => HomeSessionStatus.ReadOnly
            };
            if (previous is null || previousStatus != Status || !HomeStateEquivalence.HaveSameControls(previous, updated))
                StateChanged?.Invoke(updated);
            ModeReadbackObserved?.Invoke(updated, ConnectionGeneration);
            bool shouldNotify = false;
            if (Status is HomeSessionStatus.ReadOnly or HomeSessionStatus.RepairRequired)
            {
                shouldNotify = lastNotifiedUnavailableStatus != Status;
                lastNotifiedUnavailableStatus = Status;
            }
            else
            {
                lastNotifiedUnavailableStatus = null;
            }
            if (shouldNotify && Status == HomeSessionStatus.RepairRequired && !sessionRecoveryReadOnly)
                Notify(HomeSessionMessages.ReadOnlyMode);
        }
    }

    private async Task ConsumeControlStateAsync(CancellationToken cancellationToken)
    {
        using var refreshTimer = new PeriodicTimer(ControlStateRefreshInterval);
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                if (!await refreshTimer.WaitForNextTickAsync(cancellationToken)) return;
                if (Status == HomeSessionStatus.Disconnected)
                {
                    await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken);
                    await ConnectAndRefreshAsync(cancellationToken, notifyFailure: false);
                    continue;
                }

                await controlStateGate.WaitAsync(cancellationToken);
                try { await RefreshStateAsync(cancellationToken); }
                finally { controlStateGate.Release(); }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception error)
            {
                Status = HomeSessionStatus.Disconnected;
                AppRuntimeLog.Write($"[{DateTimeOffset.Now:O}] Home control refresh: {error}\n");
            }
        }
    }

    private async Task ConsumeTelemetryAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                await foreach (var snapshot in client.SubscribeTelemetryAsync(cancellationToken))
                    TelemetryUpdated?.Invoke(snapshot);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return;
            }
            catch
            {
                Status = HomeSessionStatus.Disconnected;
                try { await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken); } catch (OperationCanceledException) { return; }
                await ConnectAndRefreshAsync(cancellationToken, notifyFailure: false);
            }
        }
    }

    private void Notify(string text) => NotificationRequested?.Invoke(text);

    public void ReportOperationFailure(string message) => Notify(message);

    private async Task<CommandResult> ExecuteRadioAsync(
        SetQuickSettingCommand command,
        CancellationToken cancellationToken)
    {
        await controlStateGate.WaitAsync(cancellationToken);
        bool? previousEnabled = null;
        var writeAttempted = false;
        try
        {
            if (IsRecoveryOnly) return RecoveryReadOnly(command);
            try
            {
                var before = await radioController.ReadAsync(cancellationToken);
                previousEnabled = command.Setting == QuickSettingKind.Wifi
                    ? before.WifiEnabled
                    : before.BluetoothEnabled;
                if (previousEnabled is not bool previous)
                    return RadioRejected(command, ErrorCode.CapabilityUnavailable);

                if (IsRecoveryOnly) return RecoveryReadOnly(command);
                writeAttempted = true;
                var accepted = await radioController.SetAsync(command.Setting, command.Enabled, cancellationToken);

                var after = await radioController.ReadAsync(cancellationToken);
                var afterEnabled = command.Setting == QuickSettingKind.Wifi
                    ? after.WifiEnabled
                    : after.BluetoothEnabled;
                if (afterEnabled != command.Enabled)
                {
                    return await RestoreRadioAsync(
                        command,
                        previous,
                        accepted ? ErrorCode.ReadBackMismatch : ErrorCode.HardwareWriteFailed);
                }

                ApplyRadioState(after);
                return new CommandResult(command.OperationId, CommandState.Applied, State?.Telemetry,
                    RequiredUserAction.None, null, false);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                if (writeAttempted && previousEnabled is bool previous)
                    _ = await RestoreRadioAsync(command, previous, ErrorCode.HardwareWriteFailed);
                throw;
            }
            catch
            {
                return writeAttempted && previousEnabled is bool previous
                    ? await RestoreRadioAsync(command, previous, ErrorCode.HardwareWriteFailed)
                    : RadioRejected(command, ErrorCode.ServiceUnavailable);
            }
        }
        finally
        {
            controlStateGate.Release();
        }
    }

    private async Task<CommandResult> RestoreRadioAsync(
        SetQuickSettingCommand command,
        bool previousEnabled,
        ErrorCode cause)
    {
        try
        {
            using var recoveryDeadline = new CancellationTokenSource(TimeSpan.FromSeconds(2));
            _ = await radioController.SetAsync(command.Setting, previousEnabled, recoveryDeadline.Token);
            var restored = await radioController.ReadAsync(recoveryDeadline.Token);
            var restoredEnabled = command.Setting == QuickSettingKind.Wifi
                ? restored.WifiEnabled
                : restored.BluetoothEnabled;
            var verified = restoredEnabled == previousEnabled;
            ApplyRadioState(restored);
            return new CommandResult(
                command.OperationId,
                verified ? CommandState.RolledBack : CommandState.RecoveryRequired,
                State?.Telemetry,
                RequiredUserAction.None,
                ServiceError.Create(verified ? cause : ErrorCode.RollbackFailed, command.OperationId, false),
                false);
        }
        catch
        {
            ApplyRadioState(HomeRadioSnapshot.Unknown);
            return new CommandResult(
                command.OperationId,
                CommandState.RecoveryRequired,
                State?.Telemetry,
                RequiredUserAction.None,
                ServiceError.Create(ErrorCode.RollbackFailed, command.OperationId, false),
                false);
        }
    }

    private void ApplyRadioState(HomeRadioSnapshot snapshot)
    {
        var current = State;
        if (current is null) return;

        var quickSettings = current.Controls.QuickSettings
            .Select(status => status.Setting switch
            {
                QuickSettingKind.Wifi => status with { Enabled = snapshot.WifiEnabled, Reason = snapshot.Reason },
                QuickSettingKind.Bluetooth => status with { Enabled = snapshot.BluetoothEnabled, Reason = snapshot.Reason },
                _ => status
            })
            .ToArray();
        var updated = current with { Controls = current.Controls with { QuickSettings = quickSettings } };
        State = updated;
        StateChanged?.Invoke(updated);
    }

    private static CommandResult RadioRejected(SetQuickSettingCommand command, ErrorCode code) =>
        new(command.OperationId, CommandState.Rejected, null, RequiredUserAction.None,
            ServiceError.Create(code, command.OperationId, false), false);

    private static string ErrorText(ErrorCode code) => code switch
    {
        ErrorCode.ReadOnlySafeMode or ErrorCode.BiosUnsupported or ErrorCode.DeviceMismatch or ErrorCode.CapabilityUnavailable => "当前设备未提供此功能所需的控制接口，本次设置未应用。其他功能仍可使用。",
        ErrorCode.DependencyMissing => "此功能所需的硬件驱动未就绪，本次设置未应用。可导出日志反馈。",
        ErrorCode.HardwareReadFailed => "无法读取此功能的当前设置，本次未写入。请重试或导出日志反馈。",
        ErrorCode.HardwareWriteFailed => "硬件未接受本次设置，请重试或导出日志反馈。",
        ErrorCode.ReadBackMismatch => "硬件读回值与目标不一致，已尝试恢复原设置。",
        ErrorCode.RollbackFailed => "硬件设置恢复未成功，请重启电脑并导出日志反馈。",
        ErrorCode.ValidationFailed => "此设置超出当前接口允许范围或未满足电源、温度条件，未应用。",
        ErrorCode.ConflictDetected => "检测到另一程序正在控制同一功能，本次未应用。请关闭冲突程序后重试。",
        ErrorCode.ServiceUnavailable => "硬件服务暂不可用",
        _ => "本次设置未完成，请重试或导出日志反馈。"
    };

    private static string ErrorText(ServiceError error)
    {
        if (error.Details.GetValueOrDefault("reason") is { } reason)
        {
            if (reason == "bldingFanMappingNotConfirmed")
                return "风扇控制接口未能确认映射，风扇设置未完成；请导出诊断反馈。";
            if (reason == "smuSubmissionRecoveryOwnershipConflict")
                return "本次未写入：该 CPU 字段与当前会话的恢复设置共用接口。请正常退出并重开后再操作。";
            if (reason == "gpuPersistedRecoveryRequired")
                return "GPU 存在尚未验证恢复的设置，本次未写入。请导出诊断，完成恢复验证后再重试。";
            if (reason is "gpuRecoveryJournalUnavailable" or "gpuRecoveryAdmissionMissing" or "gpuRecoveryAdmissionMismatch" or
                "gpuRecoveryAdmissionRevoked" or "gpuRecoveryBaselineInvalid" or "gpuRecoveryIdentityChanged" or "gpuAdapterIdentityUnavailable")
                return "GPU 恢复记录或设备身份未能核实，本次未写入。请导出诊断反馈。";
            if (reason == "controlJournalUnreadable")
                return "控制记录暂不可读取，本次未写入。请导出诊断反馈。";
            if (reason == "gpuRecoveryPersistenceFailed" || reason.StartsWith("Control journal exceeds its size limit", StringComparison.Ordinal))
                return "GPU 写入前的恢复记录未能保存，本次未写入。请导出诊断反馈。";
        }
        if (error.Details.GetValueOrDefault("stage") != "Preflight" ||
            error.Details.GetValueOrDefault("cause") is not { } cause) return ErrorText(error.Code);
        var parts = cause.Split(':', 2);
        string field = parts.ElementAtOrDefault(1) switch
        {
            "temperatureLimitC" => "CPU 温度上限", "splWatts" => "CPU 持续功耗", "spptWatts" => "CPU 短时功耗",
            "acMaxFrequencyMhz" => "CPU 接电频率上限", "dcMaxFrequencyMhz" => "CPU 电池频率上限",
            "negativeCurveOptimizer" => "CPU 曲线优化", "pboScalar" => "PBO",
            "coreFrequencyLimitMhz" => "GPU 频率上限", "coreOffsetKhz" => "GPU 核心偏移",
            "memoryOffsetKhz" => "GPU 显存偏移", "vfOffsetsKhz" => "GPU 电压频率曲线",
            "strategy" => "风扇策略", "fixedRpm" => "风扇固定转速", _ => "预设字段"
        };
        return parts[0] switch
        {
            "conflictingAdvancedField" => $"此预设的{field}包含冲突目标，模式与预设均未应用。请在管理预设中检查该项。",
            "fieldNotWritable" or "nativeModeSideEffectUnverified" => $"此预设要求的{field}尚无可靠写入验证，模式与预设均未应用。可关闭对应页“随模式应用”后单独切换模式。",
            "fieldOutOfRange" => $"此预设的{field}超出当前接口范围，模式与预设均未应用。请检查该项。",
            "cpuExactBaselineUnreadable" or "curveOptimizerBaselineUnreadable" => $"无法读取{field}的可靠恢复原值，模式与预设均未应用。",
            _ => ErrorText(error.Code)
        };
    }
}
