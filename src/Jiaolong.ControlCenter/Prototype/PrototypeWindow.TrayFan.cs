using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;

namespace Jiaolong_ControlCenter.Prototype;

public sealed partial class PrototypeWindow
{
    private bool trayFanCommandPending;

    private void RefreshTrayFanState(HomeStateSnapshot? snapshot)
    {
        if (trayQuickConsole is null) return;
        var plan = snapshot?.Controls.ActiveFanControlPlan;
        bool connected = snapshot is not null && homeSession.Status == Services.HomeSessionStatus.Connected;
        bool Writable(string key) => snapshot?.Capabilities.Fields.Any(field =>
            field.Key == key && field.Availability == CapabilityState.Available && field.Writable) == true;
        trayQuickConsole.ApplyFanState(connected && HasCapability(snapshot!, "fanControl"),
            connected && snapshot!.Controls.FanAutomaticCeilingAvailable && Writable("maximumRpm"),
            connected && Writable("fixedRpm"),
            plan?.Strategy == "Auto" ? plan.MaximumRpm : null,
            plan?.Strategy == "Fixed" ? plan.FixedRpm : null,
            snapshot?.Controls.StrongCooling, maximumRpm: 5800, strongAvailable: connected && Writable("strongCooling"));
        trayQuickConsole.SetFanBusy(trayFanCommandPending || pendingQuickSettings.ShouldPreserve(QuickSettingKind.StrongCooling, null));
    }

    private async Task ApplyTrayFanAsync(int? automaticCeiling, int? fixedRpm = null)
    {
        if (trayFanCommandPending || allowClose || customActivationPending || isModeCommandPending)
        {
            RefreshTrayFanState(homeSession.State);
            trayQuickConsole?.ShowStatus("正在切换，请稍后调整风扇");
            ShowOsd("风扇控制 · 正在切换", "请稍后调整风扇转速");
            return;
        }
        if (automaticCeiling is not null && automaticCeiling is < 1800 or > 5800 ||
            fixedRpm is not null && fixedRpm is < 1800 or > 5800) return;
        string? requiredField = fixedRpm is not null ? "fixedRpm" : automaticCeiling is not null ? "maximumRpm" : null;
        if (requiredField is not null && homeSession.State?.Capabilities.Fields.Any(field =>
            field.Key == requiredField && field.Availability == CapabilityState.Available && field.Writable) != true) return;
        trayFanCommandPending = true;
        RefreshTrayFanState(homeSession.State);
        try
        {
            FanControlPlan? plan = automaticCeiling is null && fixedRpm is null ? null :
                new FanControlPlan([new FanPoint(40, 60), new FanPoint(95, 100)])
                { Strategy = fixedRpm.HasValue ? "Fixed" : "Auto", FixedRpm = fixedRpm, MaximumRpm = automaticCeiling };
            HardwareCommand command = plan is null
                ? new ReleaseFanControlCommand(Guid.NewGuid(), ReleaseReason.UserRequested)
                : new SetFanControlCommand(Guid.NewGuid(), plan, RiskConfirmed: true);
            var result = await homeSession.ExecuteAsync(command, lifetimeCancellation.Token);
            var actual = homeSession.State?.Controls.ActiveFanControlPlan;
            bool matches = plan is null ? actual is null : actual?.Strategy == plan.Strategy &&
                actual.FixedRpm == plan.FixedRpm && actual.MaximumRpm == plan.MaximumRpm;
            bool confirmed = result.State == CommandState.Applied && result.Error is null && matches;
            bool ecMappingRefused = result.Error?.Details.GetValueOrDefault("reason") == "bldingFanMappingNotConfirmed";
            string statusText = confirmed ? "" : ecMappingRefused
                ? "当前风扇控制接口未确认，请检查驱动或使用「强冷」开关"
                : "风扇设置未确认，已保留实际状态";
            trayQuickConsole?.ShowStatus(statusText);
            if (confirmed && !allowClose)
            {
                if (fixedRpm is int rpm)
                    ShowOsd($"风扇控制 · 固定 {rpm} RPM", "已切换至手动固定转速");
                else if (automaticCeiling is int ceiling)
                    ShowOsd($"风扇控制 · 上限 {ceiling} RPM", "EC 自动调速上限已生效");
                else
                    ShowOsd("风扇控制 · EC 自动", "已恢复主板默认风扇策略");
            }
            else if (!confirmed && !allowClose)
            {
                ShowOsd(ecMappingRefused ? "风扇控制 · 接口未确认" : "风扇控制 · 未应用", statusText);
            }
        }
        catch (OperationCanceledException) when (lifetimeCancellation.IsCancellationRequested) { }
        catch (Exception error)
        {
            Services.AppRuntimeLog.Write($"[{DateTimeOffset.Now:O}] Tray fan: {error}\n");
            trayQuickConsole?.ShowStatus("风扇设置失败，请检查服务连接");
            if (!allowClose)
                ShowOsd("风扇控制 · 设置失败", "风扇设置失败，请检查服务连接");
        }
        finally
        {
            trayFanCommandPending = false;
            RefreshTrayFanState(homeSession.State);
        }
    }
}
