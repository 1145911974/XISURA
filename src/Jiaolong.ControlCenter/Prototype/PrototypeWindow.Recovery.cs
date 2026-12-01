using Jiaolong_ControlCenter.Services;

namespace Jiaolong_ControlCenter.Prototype;

public sealed partial class PrototypeWindow
{
    private async Task InspectRecoveryOfferNoticeAsync()
    {
        if (homeSession.Status is not (HomeSessionStatus.RepairRequired or HomeSessionStatus.ReadOnly)) return;
        try
        {
            var offer = await homeSession.GetRecoveryOfferAsync(lifetimeCancellation.Token);
            if (allowClose || lifetimeCancellation.IsCancellationRequested) return;
            PreviousRestorationInfo.Title = "此前会话仍有恢复记录";
            PreviousRestorationInfo.Message = $"已找到此前会话 {offer.SessionId} 的恢复记录，尚不能确认未完成项目已恢复，动态控制是否停止尚未确认，尚未附着或继续恢复；原记录将保留。";
            PreviousRestorationInfo.IsOpen = true;
        }
        catch (OperationCanceledException) when (lifetimeCancellation.IsCancellationRequested) { }
        catch (Exception error)
        {
            AppRuntimeLog.Write($"Recovery offer inspection did not confirm an available session: {error.Message}");
        }
    }
}
