using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;
using Jiaolong_ControlCenter.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Jiaolong_ControlCenter.Prototype.Controls;

public sealed partial class GpuWorkspaceV2
{
    private bool voltageBoostBusy;
    private bool voltageBoostInitialized;
    private bool voltageBoostPresetDirty;
    private bool voltageBoostSliderBound;
    private bool voltageBoostSynchronizing;
    private double lastVoltageBoostPresetPercent;

    private static uint CaptureVoltageBoostPresetPercent(double percent)
    {
        if (!double.IsFinite(percent) || percent is < 0 or > 100 || percent != Math.Truncate(percent))
            throw new ArgumentOutOfRangeException(nameof(percent), "Voltage Boost 必须为 0–100 的整数百分比");
        return (uint)percent;
    }

    internal static SetGpuVoltageBoostCommand? CreateVoltageBoostCommand(CapabilitySnapshot? capabilities,
        GpuVfState? readback, double percent, bool riskConfirmed)
    {
        if (!riskConfirmed || !double.IsFinite(percent) || percent < 0 || percent > 100 || percent != Math.Truncate(percent) ||
            capabilities is not { SupportState: DeviceSupportState.Ready } || !capabilities.IsAvailable("gpuVoltageBoost") ||
            !capabilities.Fields.Any(field => field.Key == "voltageBoost" && field.Availability == CapabilityState.Available && field.Writable) ||
            readback is not { Error: null or "gpuVfReadFailed", VoltageBoostError: null, VoltageBoostPercent: <= 100 } ||
            readback.Source?.StartsWith("suspended", StringComparison.Ordinal) == true)
            return null;
        return new(Guid.NewGuid(), readback.VoltageBoostPercent!.Value, (uint)percent, true);
    }

    private static (bool Input, bool Apply) ResolveVoltageBoostControls(bool editing, bool writable, bool busy) =>
        (!busy && (editing || writable), !busy && !editing && writable);

    private void BindVoltageBoostSlider()
    {
        if (voltageBoostSliderBound) return;
        voltageBoostSliderBound = true;
        GpuVoltageBoostSlider.Configure();
        GpuVoltageBoostSlider.SetValue(VoltageBoostPercentInput.Value);
        GpuVoltageBoostSlider.ValueChanged += (_, value) =>
        {
            if (voltageBoostSynchronizing) return;
            voltageBoostSynchronizing = true;
            try { VoltageBoostPercentInput.Value = Math.Round(value); }
            finally { voltageBoostSynchronizing = false; }
        };
        VoltageBoostPercentInput.ValueChanged += (_, value) =>
        {
            if (voltageBoostSynchronizing) return;
            voltageBoostSynchronizing = true;
            try { GpuVoltageBoostSlider.SetValue(value); }
            finally { voltageBoostSynchronizing = false; }
        };
    }

    private void ApplyVoltageBoostState(HomeStateSnapshot? snapshot)
    {
        BindVoltageBoostSlider();
        bool allowed = snapshot is not null && session?.Status == HomeSessionStatus.Connected && session.IsRecoveryOnly == false &&
            CreateVoltageBoostCommand(snapshot.Capabilities, snapshot.Controls.GpuVf, 0, true) is not null;
        _ = ResolveVoltageBoostControls(PresetToolbar.IsEditingPreset, allowed,
            voltageBoostBusy || GpuWritePending || gpuEditorLoading);
        VoltageBoostPercentInput.IsEnabled = true;
        GpuVoltageBoostSlider.IsEnabled = true;
        VoltageBoostApplyButton.IsEnabled = true;
        if (!PresetToolbar.IsEditingPreset && !voltageBoostInitialized && allowed && !VoltageBoostPercentInput.IsInputPending)
        {
            VoltageBoostPercentInput.Value = snapshot!.Controls.GpuVf!.VoltageBoostPercent!.Value;
            GpuVoltageBoostSlider.SetValue(VoltageBoostPercentInput.Value);
            voltageBoostInitialized = true;
        }
        VoltageBoostAvailabilityText.Text = PresetToolbar.IsEditingPreset
            ? "编辑仅保存本地百分比目标；使用需服务可写能力和真实读回，手动使用须确认；自动跟随按已发布的预设目标执行。"
            : allowed
            ? "0–100% 驱动提升比例，非 mV 电压；可保存到预设，手动使用须确认；自动跟随需要活动会话与已发布预设。退出可恢复首次原值或保留经读回核验的目标；失败未决时须先恢复。"
            : "当前只读：服务未提供可写能力或有效驱动读回。百分比不是 mV 电压。";
    }

    private async void OnApplyVoltageBoostClick(object sender, RoutedEventArgs e)
    {
        if (PresetToolbar.IsEditingPreset)
        {
            await PresetToolbar.ShowTransientStatusAsync("当前处于预设编辑模式，请点击“保存并应用”下发整页预设，或返回当前电脑后单独应用");
            return;
        }
        if (voltageBoostBusy || GpuWritePending || gpuEditorLoading)
        {
            await PresetToolbar.ShowTransientStatusAsync("正在处理当前 GPU 请求，请稍候再试");
            return;
        }
        if (session is not { Status: HomeSessionStatus.Connected, IsRecoveryOnly: false } activeSession)
        {
            var gate = InteractionGate.Evaluate(session?.Status, session?.IsRecoveryOnly == true, session?.State?.Capabilities, "gpuVoltageBoost");
            await PresetToolbar.ShowTransientStatusAsync(gate.Message);
            return;
        }
        double percent = VoltageBoostPercentInput.Value;
        voltageBoostBusy = true;
        gpuPresetApplying = true;
        SetGpuPresetControlsEnabled(false);
        try
        {
            var before = await activeSession.ReadFreshStateAsync(CancellationToken.None);
            var command = CreateVoltageBoostCommand(before.Capabilities, before.Controls.GpuVf, percent, true);
            if (command is null)
            {
                await PresetToolbar.ShowStatusAsync("Voltage Boost 未提交：服务缺少可写能力或真实读回。");
                return;
            }
            var dialog = new ContentDialog
            {
                XamlRoot = XamlRoot, Title = "确认 GPU Voltage Boost 百分比",
                Content = $"当前驱动读回 {command.ExpectedPercent}%，将设为 {command.Percent}%。本会话可再次调节；退出可恢复首次试前原值或保留经读回核验的目标。发生未决失败时需先恢复。这是驱动提升比例，不是任意 mV 电压。可能增加功耗、温度或导致不稳定；不写入预设。提交后须核查实际读回，失败不会自动重试。",
                PrimaryButtonText = "理解风险并应用", CloseButtonText = "取消", DefaultButton = ContentDialogButton.Close
            };
            if (await ContentDialogCoordinator.ShowAsync(dialog) != ContentDialogResult.Primary) return;
            var fresh = await activeSession.ReadFreshStateAsync(CancellationToken.None);
            var confirmed = CreateVoltageBoostCommand(fresh.Capabilities, fresh.Controls.GpuVf, percent, true);
            if (confirmed is null || confirmed.ExpectedPercent != command.ExpectedPercent ||
                activeSession.Status != HomeSessionStatus.Connected || activeSession.IsRecoveryOnly)
            {
                await PresetToolbar.ShowStatusAsync("Voltage Boost 未提交：确认期间驱动状态或能力已变化，请重新检查。");
                return;
            }
            var result = await activeSession.ExecuteAsync(confirmed, CancellationToken.None);
            await PresetToolbar.ShowStatusAsync(result is { State: CommandState.Applied, Error: null }
                ? $"驱动已接受 Voltage Boost {confirmed.Percent}%；可再次调节，退出可恢复首次原值或保留经读回核验的目标。"
                : $"Voltage Boost 未确认：{result.Error?.Code.ToString() ?? result.State.ToString()}。请检查实际读回后重试。");
        }
        catch (Exception error)
        {
            AppRuntimeLog.Write($"Voltage Boost submission: {error}");
            await PresetToolbar.ShowStatusAsync("Voltage Boost 结果未确认，请检查服务连接和实际读回；没有自动重试。");
        }
        finally
        {
            gpuPresetApplying = false;
            voltageBoostBusy = false;
            SetGpuPresetControlsEnabled(true);
            if (activeSession.State is { } state) ApplyVoltageBoostState(state);
        }
    }
}
