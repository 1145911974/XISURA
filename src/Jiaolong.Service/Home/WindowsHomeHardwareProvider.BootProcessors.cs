using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Errors;
using Jiaolong.Hardware.Abstractions.Compatibility;

namespace Jiaolong.Service.Home;

public sealed partial class WindowsHomeHardwareProvider
{
    private readonly WindowsBootProcessorController bootProcessorController = new();
    private (int? BootLimit, int InstalledLogical, DateTimeOffset ExpiresUtc)? bootProcessorCache;

    private (int? BootLimit, int InstalledLogical) ReadBootProcessorState()
    {
        var now = DateTimeOffset.UtcNow;
        if (bootProcessorCache is { } cached && cached.ExpiresUtc > now)
            return (cached.BootLimit, cached.InstalledLogical);
        int installed = bootProcessorController.InstalledLogicalProcessors;
        int? limit = null;
        try { limit = bootProcessorController.ReadConfiguredLimit(); }
        catch { }
        bootProcessorCache = (limit, installed, now.AddSeconds(30));
        return (limit, installed);
    }

    private CommandResult ExecuteBootProcessorLimitLocked(SetBootProcessorLimitCommand command, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (compatibilityDecision?.Mode != CompatibilityMode.Writable || !command.RiskConfirmed)
            return Rejected(command.OperationId, ErrorCode.ReadOnlySafeMode) with { Mutation = HardwareMutation.NoMutation };
        int maxLogical = bootProcessorController.InstalledLogicalProcessors;
        if (command.LogicalProcessors is int requested && (requested < 1 || requested > maxLogical))
            return Rejected(command.OperationId, ErrorCode.ValidationFailed) with { Mutation = HardwareMutation.NoMutation };
        try
        {
            var (changed, applied) = bootProcessorController.ApplyLimit(command.LogicalProcessors);
            bootProcessorCache = (applied, maxLogical, DateTimeOffset.UtcNow.AddSeconds(30));
            return new CommandResult(
                command.OperationId,
                CommandState.Applied,
                null,
                changed ? RequiredUserAction.Restart : RequiredUserAction.None,
                null,
                IsReplay: false)
            {
                Mutation = changed ? HardwareMutation.Changed : HardwareMutation.NoMutation
            };
        }
        catch (ArgumentOutOfRangeException)
        {
            return Rejected(command.OperationId, ErrorCode.ValidationFailed) with { Mutation = HardwareMutation.NoMutation };
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            bootProcessorCache = null;
            return Rejected(command.OperationId, ErrorCode.HardwareWriteFailed) with { Mutation = HardwareMutation.Unknown };
        }
    }
}
