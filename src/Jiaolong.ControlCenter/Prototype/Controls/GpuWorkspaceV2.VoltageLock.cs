using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;
using Jiaolong_ControlCenter.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Jiaolong_ControlCenter.Prototype.Controls;

public sealed partial class GpuWorkspaceV2
{
    private bool voltageLockBusy;
    private bool voltageLockPresetDirty;
    private bool voltageLockEditorBound;
    private bool voltageLockSynchronizing;
    private double lastVoltageLockPresetMillivolts = 800;

    private static int CaptureVoltageLockPresetMillivolts(double value)
    {
        if (!double.IsFinite(value) || value is < 300 or > 1300 || value != Math.Truncate(value))
            throw new ArgumentOutOfRangeException(nameof(value), "电压锁目标必须为 300–1300 的整数 mV；此边界不是安全范围。");
        return (int)value;
    }

    private void BindVoltageLockEditor()
    {
        if (voltageLockEditorBound) return;
        voltageLockEditorBound = true;
        GpuVoltageLockSlider.Configure();
        GpuVoltageLockSlider.SetValue(VoltageLockMillivoltsInput.Value);
        GpuVoltageLockSlider.ValueChanged += (_, value) =>
        {
            if (voltageLockSynchronizing) return;
            voltageLockSynchronizing = true;
            try { VoltageLockMillivoltsInput.Value = Math.Round(value); }
            finally { voltageLockSynchronizing = false; }
        };
        VoltageLockMillivoltsInput.ValueChanged += (_, value) =>
        {
            if (!voltageLockSynchronizing)
            {
                voltageLockSynchronizing = true;
                try { GpuVoltageLockSlider.SetValue(value); }
                finally { voltageLockSynchronizing = false; }
            }
            if (gpuPresetLoading || gpuEditorLoading || !PresetToolbar.IsEditingPreset) return;
            try { CaptureVoltageLockPresetMillivolts(VoltageLockMillivoltsInput.Value); }
            catch (ArgumentOutOfRangeException)
            {
                gpuPresetLoading = true;
                try { VoltageLockMillivoltsInput.Value = lastVoltageLockPresetMillivolts; }
                finally { gpuPresetLoading = false; }
                _ = PresetToolbar.ShowStatusAsync("请输入 300–1300 的整数 mV；本机未验证，此边界不是安全范围。");
                return;
            }
            lastVoltageLockPresetMillivolts = VoltageLockMillivoltsInput.Value;
            voltageLockPresetDirty = true;
            MarkPresetDirty(submitLive: false);
        };
    }

    private bool CanSubmitVoltageLock(HomeStateSnapshot? state) =>
        session is { Status: HomeSessionStatus.Connected, IsRecoveryOnly: false } &&
        state?.Capabilities is { SupportState: DeviceSupportState.Ready } capabilities &&
        capabilities.IsAvailable("gpuVoltageLock");

    private void OnVoltageLockLoaded(object sender, RoutedEventArgs e) => ApplyVoltageLockState(session?.State);

    private void ApplyVoltageLockState(HomeStateSnapshot? state)
    {
        BindVoltageLockEditor();
        bool available = CanSubmitVoltageLock(state);
        VoltageLockMillivoltsInput.IsEnabled = true;
        GpuVoltageLockSlider.IsEnabled = true;
        VoltageLockApplyButton.IsEnabled = true;
        string reason = session?.Status != HomeSessionStatus.Connected ? "服务未连接或不可写"
            : session.IsRecoveryOnly ? "当前会话仅允许恢复"
            : state?.Capabilities.Items.FirstOrDefault(item => item.Key == "gpuVoltageLock")?.Reason
                ?? "服务未提供 gpuVoltageLock 能力";
        VoltageLockAvailabilityText.Text = PresetToolbar.IsEditingPreset
            ? "仅编辑并保存本地电压锁目标；本机未验证，300–1300 mV 不是安全范围。预设执行与自动化尚未接入。"
            : available ? "服务已提供提交能力；本机实际电压与恢复仍未验证，提交前将再次读取最新状态。"
            : $"未开放：{reason}。";
    }

    private async void OnApplyVoltageLockClick(object sender, RoutedEventArgs e)
    {
        if (PresetToolbar.IsEditingPreset)
        {
            await PresetToolbar.ShowTransientStatusAsync("当前处于预设编辑模式，请先返回当前电脑后再手动确认电压锁");
            return;
        }
        if (voltageLockBusy || GpuWritePending || gpuEditorLoading)
        {
            await PresetToolbar.ShowTransientStatusAsync("正在处理当前 GPU 请求，请稍候再试");
            return;
        }
        if (session is not { Status: HomeSessionStatus.Connected, IsRecoveryOnly: false } activeSession)
        {
            var gate = InteractionGate.Evaluate(session?.Status, session?.IsRecoveryOnly == true, session?.State?.Capabilities, "gpuVoltageLock");
            await PresetToolbar.ShowTransientStatusAsync(gate.Message);
            return;
        }
        double millivolts = VoltageLockMillivoltsInput.Value;
        if (!double.IsFinite(millivolts) || millivolts is < 300 or > 1300 || millivolts != Math.Truncate(millivolts))
        {
            await PresetToolbar.ShowStatusAsync("电压锁未提交：请输入 300–1300 的整数 mV；此边界不是安全范围。");
            return;
        }
        voltageLockBusy = gpuPresetApplying = true;
        SetGpuPresetControlsEnabled(false);
        ApplyVoltageLockState(activeSession.State);
        try
        {
            var before = await activeSession.ReadFreshStateAsync(CancellationToken.None);
            if (!CanSubmitVoltageLock(before))
            {
                await PresetToolbar.ShowStatusAsync("电压锁未提交：最新服务状态未提供可写能力。");
                return;
            }
            var dialog = new ContentDialog
            {
                XamlRoot = XamlRoot, Title = "确认未验证的 GPU 电压锁",
                Content = $"将请求 {millivolts:0} mV。本机协议、实际效果与恢复尚未验证；300–1300 mV 不是安全范围，错误电压可能导致不稳定或损坏。当前实时电压不是原锁定配置。此操作仅手动提交，是否承担风险并继续？",
                PrimaryButtonText = "确认风险并提交", CloseButtonText = "取消", DefaultButton = ContentDialogButton.Close
            };
            if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;
            var fresh = await activeSession.ReadFreshStateAsync(CancellationToken.None);
            if (!ReferenceEquals(session, activeSession) || !CanSubmitVoltageLock(fresh))
            {
                await PresetToolbar.ShowStatusAsync("电压锁未提交：确认期间连接或能力已变化。");
                return;
            }
            var result = await activeSession.ExecuteAsync(new SetGpuVoltageLockCommand(Guid.NewGuid(), (int)millivolts, true), CancellationToken.None);
            await PresetToolbar.ShowStatusAsync(result is { State: CommandState.Applied, Error: null }
                ? $"服务报告已应用 {millivolts:0} mV 电压锁；本机实际效果未验证，请核查驱动读回与恢复状态。"
                : $"电压锁未确认：{result.Error?.Code.ToString() ?? result.State.ToString()}。请先检查服务恢复状态；不会自动重试。");
        }
        catch (Exception error)
        {
            AppRuntimeLog.Write($"GPU voltage lock submission: {error}");
            await PresetToolbar.ShowStatusAsync("电压锁结果未确认，请检查连接、驱动读回及服务恢复状态；不会自动重试。");
        }
        finally
        {
            voltageLockBusy = gpuPresetApplying = false;
            SetGpuPresetControlsEnabled(true);
            ApplyVoltageLockState(activeSession.State);
        }
    }
}
