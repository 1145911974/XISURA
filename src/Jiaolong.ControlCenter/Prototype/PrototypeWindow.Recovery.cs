using Jiaolong_ControlCenter.Services;

namespace Jiaolong_ControlCenter.Prototype;

public sealed partial class PrototypeWindow
{
    private async Task InspectRecoveryOfferNoticeAsync()
    {
        if (homeSession.Status is HomeSessionStatus.Connected) return;
        if (homeSession.Status is not (HomeSessionStatus.RepairRequired or HomeSessionStatus.ReadOnly)) return;
        try
        {
            if (allowClose || lifetimeCancellation.IsCancellationRequested) return;
            StatusIslandHub.Show(
                "控制会话正在恢复，可点击一键修复",
                StatusIslandTone.Warning,
                autoHide: true,
                duration: TimeSpan.FromSeconds(7),
                actionLabel: "一键修复",
                action: () => _ = RunManualConnectionRepairFromIslandAsync());
        }
        catch (OperationCanceledException) when (lifetimeCancellation.IsCancellationRequested) { }
        catch (Exception error)
        {
            AppRuntimeLog.Write($"Recovery offer inspection did not confirm an available session: {error.Message}");
        }
    }

    private async Task RunManualConnectionRepairFromIslandAsync()
    {
        try
        {
            StatusIslandHub.Show("正在自检并重连硬件服务…", StatusIslandTone.Progress, autoHide: false);
            var (_, ready, message) = await homeSession.DiagnoseAndRepairConnectionAsync(lifetimeCancellation.Token);
            if (allowClose || lifetimeCancellation.IsCancellationRequested) return;
            StatusIslandHub.Show(message, ready ? StatusIslandTone.Info : StatusIslandTone.Warning, autoHide: true);
        }
        catch (OperationCanceledException) when (lifetimeCancellation.IsCancellationRequested) { }
        catch (Exception error)
        {
            AppRuntimeLog.Write($"Manual connection repair failed: {error.Message}\n");
            if (!allowClose) StatusIslandHub.Show("一键修复未完成，请稍后重试或导出诊断包。", StatusIslandTone.Error, autoHide: true);
        }
    }
}
