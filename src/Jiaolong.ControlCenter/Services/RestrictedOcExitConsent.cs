using Jiaolong.Contracts.Commands;

namespace Jiaolong_ControlCenter.Services;

public static class RestrictedOcExitConsent
{
    public static async Task<bool> PrepareAsync(bool keepChanges,
        Func<HardwareCommand, Task<CommandResult>> send,
        Func<RestrictedOcExitPreview, Task<bool>> confirm)
    {
        var inspection = await send(new InspectRestrictedOcExitCommand(Guid.NewGuid(), keepChanges));
        if (inspection is not { State: CommandState.Applied, Error: null })
            throw new InvalidOperationException("CPU OC 退出检查未完成，已取消退出；动态控制继续运行。");
        if (inspection.RestrictedOcExitPreview is null && inspection.SubmissionStatus == "RestrictedExitNotRequired")
            return true;
        if (inspection.RestrictedOcExitPreview is not { ChallengeId: var challenge, Status: "Unknown" } preview ||
            challenge == Guid.Empty || preview.KeepChanges != keepChanges)
            throw new InvalidOperationException("CPU OC 退出检查结果无效，已取消退出。");
        if (!await confirm(preview)) return false;
        var decision = await send(new ConfirmRestrictedOcExitCommand(Guid.NewGuid(), challenge, keepChanges, true));
        if (decision is not { State: CommandState.Applied, Error: null, SubmissionStatus: "RestrictedExitDecisionRecorded" })
            throw new InvalidOperationException("CPU OC 退出确认未完成，已取消退出；请重新检查后确认。");
        return true;
    }
}
