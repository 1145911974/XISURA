using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;

namespace Jiaolong_ControlCenter.Services;

// One process-wide lease is shared by the main and fast mode connections.
public sealed class ClientControlSessionLifecycle(
    Func<CancellationToken, Task<CommandResult>> begin,
    Func<ClientSessionExitConfiguration, CancellationToken, Task<CommandResult>> configure,
    Func<Guid, CancellationToken, Task<CommandResult>> end,
    Func<string, ExitDeviceDefaults?> loadDefaults)
{
    private readonly SemaphoreSlim gate = new(1, 1);
    private ClientControlSessionHandle? handle;
    private bool configured;
    private bool recoveryOnly;
    private int closing;
    private bool emptyExitPreparation;
    private int endStarted;
    private CommandResult? completed;
    internal string? PreviousRestorationStatus { get; private set; }

    internal bool IsReady => Volatile.Read(ref configured) && Volatile.Read(ref closing) == 0;

    public async Task AttachRecoveryAsync(Func<CancellationToken, Task<CommandResult>> attach, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(attach);
        await gate.WaitAsync(token);
        try
        {
            if (Volatile.Read(ref closing) != 0)
                throw new InvalidOperationException("控制会话正在退出恢复。");
            if (recoveryOnly) return;
            if (handle is not null || configured)
                throw new InvalidOperationException("已建立的控制会话不能替换为恢复会话。");
            var result = await attach(token);
            if (result is not { State: CommandState.Applied, Error: null, ClientSession: { } attached })
                throw new InvalidOperationException("无法附着恢复会话，未应用设置。");
            if (attached.SessionId == Guid.Empty || attached.HardwareEpoch <= 0 || !DeviceRecoveryKey.IsValid(attached.DeviceKey))
                throw new InvalidDataException("服务返回的恢复会话无效。");
            handle = attached;
            recoveryOnly = true;
            PreviousRestorationStatus = result.RestorationStatus;
        }
        finally { gate.Release(); }
    }

    public async Task ResetForSelfHealAsync(Func<CancellationToken, Task<CommandResult>> resetBegin, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(resetBegin);
        await gate.WaitAsync(token);
        try
        {
            handle = null;
            configured = false;
            recoveryOnly = false;
            emptyExitPreparation = false;
            completed = null;
            Interlocked.Exchange(ref closing, 0);
            Interlocked.Exchange(ref endStarted, 0);
            var result = await resetBegin(token);
            if (result is not { State: CommandState.Applied, Error: null, ClientSession: { } next })
                throw new InvalidOperationException("自愈重建控制会话失败，未应用设置。");
            if (next.SessionId == Guid.Empty || next.HardwareEpoch <= 0 || !DeviceRecoveryKey.IsValid(next.DeviceKey))
                throw new InvalidDataException("服务返回的自愈控制会话无效。");
            handle = next;
            PreviousRestorationStatus = result.RestorationStatus;
            var configuredResult = await configure(new(handle.SessionId, loadDefaults(handle.DeviceKey)), token);
            if (configuredResult is not { State: CommandState.Applied, Error: null })
                throw new InvalidOperationException("自愈会话退出恢复目标未确认，未应用设置。");
            configured = true;
        }
        finally { gate.Release(); }
    }

    public async Task StartAsync(CancellationToken token)
    {
        await gate.WaitAsync(token);
        try
        {
            if (Volatile.Read(ref closing) != 0) throw new InvalidOperationException("控制会话正在退出恢复。");
            if (recoveryOnly) throw new InvalidOperationException("恢复会话仅允许检查、确认和退出，不能启用控制。");
            if (configured) return;
            if (handle is null)
            {
                var result = await begin(token);
                if (result is not { State: CommandState.Applied, Error: null, ClientSession: not null })
                    throw new InvalidOperationException("无法建立可恢复的控制会话，未应用设置。");
                handle = result.ClientSession;
                if (handle.SessionId == Guid.Empty || handle.HardwareEpoch <= 0 || !DeviceRecoveryKey.IsValid(handle.DeviceKey))
                { handle = null; throw new InvalidDataException("服务返回的控制会话无效。"); }
                PreviousRestorationStatus = result.RestorationStatus;
            }
            var configuredResult = await configure(new(handle.SessionId, loadDefaults(handle.DeviceKey)), token);
            if (configuredResult is not { State: CommandState.Applied, Error: null })
                throw new InvalidOperationException("退出恢复目标未确认，未应用设置。");
            configured = true;
        }
        finally { gate.Release(); }
    }

    public async Task<CommandResult> SendAsync(HardwareCommand command,
        Func<HardwareCommand, CancellationToken, Task<CommandResult>> send, CancellationToken token)
    {
        if (Volatile.Read(ref closing) != 0) throw new InvalidOperationException("控制会话正在退出恢复。");
        await gate.WaitAsync(token);
        try
        {
            if (!configured || handle is null || Volatile.Read(ref closing) != 0)
                throw new InvalidOperationException("控制会话未就绪，未应用设置。");
            if (command.ClientSessionId is { } supplied && supplied != handle.SessionId)
                throw new InvalidOperationException("控制命令的会话不匹配。");
            return await send(command with { ClientSessionId = handle.SessionId }, token);
        }
        finally { gate.Release(); }
    }

    public async Task<CommandResult> SendExitCommandAsync(HardwareCommand command,
        Func<HardwareCommand, CancellationToken, Task<CommandResult>> send, CancellationToken token)
    {
        if (command is not (InspectRestrictedOcExitCommand or ConfirmRestrictedOcExitCommand))
            throw new InvalidOperationException("退出检查通道不允许硬件控制命令。");
        await gate.WaitAsync(token);
        try
        {
            if (handle is null || completed is not null)
            {
                if (command is not InspectRestrictedOcExitCommand)
                    throw new InvalidOperationException("没有待确认的控制会话。");
                // Seal an empty session while holding the same gate as StartAsync.
                // A background reconnect must not capture hardware after this safe skip.
                if (handle is null && completed is null && Volatile.Read(ref closing) == 0)
                    emptyExitPreparation = true;
                Interlocked.Exchange(ref closing, 1);
                return new(command.OperationId, CommandState.Applied, null, RequiredUserAction.None, null, false)
                {
                    SubmissionStatus = "RestrictedExitNotRequired", Mutation = HardwareMutation.NoMutation
                };
            }
            if (command.ClientSessionId is { } supplied && supplied != handle.SessionId)
                throw new InvalidOperationException("控制命令的会话不匹配。");
            return await send(command with { ClientSessionId = handle.SessionId }, token);
        }
        finally { gate.Release(); }
    }

    public async Task CancelEmptyExitPreparationAsync(CancellationToken token)
    {
        await gate.WaitAsync(token);
        try
        {
            if (!emptyExitPreparation || handle is not null || completed is not null || Volatile.Read(ref endStarted) != 0) return;
            emptyExitPreparation = false;
            Interlocked.Exchange(ref closing, 0);
            // End can publish its intention without this gate; never undo its write barrier.
            if (Volatile.Read(ref endStarted) != 0) Interlocked.Exchange(ref closing, 1);
        }
        finally { gate.Release(); }
    }

    public async Task<CommandResult?> EndAsync(CancellationToken token)
    {
        // Stop new submissions before draining an already submitted operation.
        Interlocked.Exchange(ref endStarted, 1);
        Interlocked.Exchange(ref closing, 1);
        await gate.WaitAsync(token);
        try
        {
            if (completed is not null) return completed;
            if (handle is null) return null;
            var result = await end(handle.SessionId, token);
            if (result.RestorationStatus == "RestrictedOcPartialExitRetained" && result.ClientSession != handle)
                result = result with { RestorationStatus = null };
            if (result is { State: CommandState.Applied, Error: null }) completed = result;
            return result;
        }
        finally { gate.Release(); }
    }
}
