using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Errors;

namespace Jiaolong_ControlCenter.Services;

public static class ClientSessionExitRecovery
{
    public static bool CanCloseGui(CommandResult? result) =>
        result is null or { State: CommandState.Applied, Error: null } ||
        result is
        {
            State: CommandState.RecoveryRequired,
            Error.Code: ErrorCode.RollbackFailed,
            RestorationStatus: "RestrictedOcPartialExitRetained",
            ClientSession: { SessionId: var sessionId, DeviceKey.Length: 64 }
        } && sessionId != Guid.Empty;

    public static async Task<CommandResult?> RunAsync(Func<Task>? releaseBranch,
        Func<Task<CommandResult?>> endSession, Action<Exception> logReleaseFailure)
    {
        bool releaseFailed = false;
        try { if (releaseBranch is not null) await releaseBranch(); }
        catch (Exception error) { releaseFailed = true; logReleaseFailure(error); }
        // End owns durable restoration even when an unresolved submission blocks branch release.
        var result = await endSession();
        if (releaseFailed && result?.RestorationStatus == "RestrictedOcPartialExitRetained")
            result = result with { RestorationStatus = null };
        return result;
    }
}
