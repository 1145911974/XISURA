using Jiaolong_ControlCenter.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Jiaolong_ControlCenter.Prototype.Controls;

public sealed partial class PrototypePageWorkspace
{
    private bool synchronizingRefreshRateControls;
    private bool synchronizingPowerModeControl;
    private DateTimeOffset batteryHealthUpdatedAt;
    private BatteryHealthSnapshot? cachedBatteryHealth;
    private int batteryHealthLoading;

    public void RefreshDisplayRefreshRateSettings()
    {
        synchronizingRefreshRateControls = true;
        try
        {
            SettingsAutoRefreshRateToggle.IsOn = preferences.Load().AutoSwitchRefreshRateOnPowerChange;
            var rates = DisplayRefreshRateService.ReadSupportedRefreshRates();
            int? currentRate = DisplayRefreshRateService.ReadCurrentRefreshRate();

            SettingsRefreshRateSelector.Items.Clear();
            foreach (int rate in rates)
                SettingsRefreshRateSelector.Items.Add(new ComboBoxItem { Content = $"{rate} Hz", Tag = rate });

            var selected = currentRate is int current
                ? SettingsRefreshRateSelector.Items.OfType<ComboBoxItem>().FirstOrDefault(item => item.Tag is int hz && hz == current)
                : null;
            SettingsRefreshRateSelector.SelectedItem = selected;
            SettingsRefreshRateSelector.PlaceholderText = rates.Count == 0
                ? "未检测到支持档位"
                : currentRate is int hzFallback ? $"{hzFallback} Hz" : "选择刷新率";
        }
        catch (Exception ex)
        {
            AppRuntimeLog.Write($"Refresh display rate settings failed: {ex.Message}");
        }
        finally
        {
            synchronizingRefreshRateControls = false;
        }
        RefreshPowerModeSettings();
        _ = RefreshBatteryHealthAsync();
    }

    public void RefreshPowerModeSettings()
    {
        if (SettingsPowerModeSelector is null) return;
        synchronizingPowerModeControl = true;
        try
        {
            var current = WindowsPowerModeService.ReadCurrentMode();
            if (current is WindowsPowerMode mode)
            {
                string tag = mode.ToString();
                SettingsPowerModeSelector.SelectedItem = SettingsPowerModeSelector.Items
                    .OfType<ComboBoxItem>()
                    .FirstOrDefault(item => string.Equals(item.Tag as string, tag, StringComparison.Ordinal));
                SettingsPowerModeSelector.IsEnabled = true;
                SettingsPowerModeSelector.PlaceholderText = WindowsPowerModeService.DisplayName(mode);
            }
            else
            {
                SettingsPowerModeSelector.SelectedItem = null;
                SettingsPowerModeSelector.IsEnabled = false;
                SettingsPowerModeSelector.PlaceholderText = "系统不支持覆盖模式";
            }
        }
        catch (Exception ex)
        {
            AppRuntimeLog.Write($"Refresh Windows power mode failed: {ex.Message}");
        }
        finally
        {
            synchronizingPowerModeControl = false;
        }
    }

    private void OnSettingsPowerModeChanged(object sender, SelectionChangedEventArgs args)
    {
        if (synchronizingPowerModeControl ||
            SettingsPowerModeSelector?.SelectedItem is not ComboBoxItem { Tag: string tag } ||
            !Enum.TryParse<WindowsPowerMode>(tag, out var targetMode))
            return;

        if (WindowsPowerModeService.ReadCurrentMode() == targetMode || SettingsStatusText is null)
            return;

        SettingsStatusText.Visibility = Visibility.Visible;
        if (WindowsPowerModeService.TrySetMode(targetMode, out string? error))
        {
            string label = WindowsPowerModeService.DisplayName(targetMode);
            SettingsStatusText.Text = $"已切换 Windows 电源模式为：{label}";
            StatusIslandHub.Show($"Windows 电源模式 · {label}", StatusIslandTone.Info, autoHide: true);
            PowerModeChanged?.Invoke(targetMode);
        }
        else
        {
            string message = error ?? "未能切换 Windows 电源模式";
            SettingsStatusText.Text = message;
            StatusIslandHub.Show(message, StatusIslandTone.Warning, autoHide: true);
            RefreshPowerModeSettings();
        }
    }

    public async Task RefreshBatteryHealthAsync(bool force = false)
    {
        if (SettingsBatteryHealthText is null || SettingsBatteryCycleText is null) return;
        if (!force && cachedBatteryHealth is { } cached && DateTimeOffset.UtcNow - batteryHealthUpdatedAt < TimeSpan.FromSeconds(60))
        {
            ApplyBatteryHealth(cached);
            return;
        }
        if (Interlocked.CompareExchange(ref batteryHealthLoading, 1, 0) != 0) return;
        try
        {
            var snapshot = await Task.Run(WindowsBatteryHealthReader.Read);
            cachedBatteryHealth = snapshot;
            batteryHealthUpdatedAt = DateTimeOffset.UtcNow;
            if (DispatcherQueue.HasThreadAccess)
                ApplyBatteryHealth(snapshot);
            else
                DispatcherQueue.TryEnqueue(() => ApplyBatteryHealth(snapshot));
        }
        catch (Exception ex)
        {
            AppRuntimeLog.Write($"Refresh battery health failed: {ex.Message}");
        }
        finally
        {
            Volatile.Write(ref batteryHealthLoading, 0);
        }
    }

    private void ApplyBatteryHealth(BatteryHealthSnapshot snapshot)
    {
        if (SettingsBatteryHealthText is null || SettingsBatteryCycleText is null) return;
        SettingsBatteryHealthText.Text = snapshot.FormatHealthSummary();
        SettingsBatteryCycleText.Text = snapshot.FormatCycleSummary();
        ToolTipService.SetToolTip(SettingsBatteryHealthText,
            $"{snapshot.FormatHealthSummary()}\n直读系统 ACPI 电池芯片（与 powercfg /batteryreport 同源）。日常约 ±1%~2% 浮动，长期插电未完整充放电校准时芯片估算可能浮动 ±3%~6%。");
        ToolTipService.SetToolTip(SettingsBatteryCycleText, SettingsBatteryCycleText.Text);
        if (SettingsBatteryHealthBar is not null)
        {
            int barValue = snapshot.HealthPercent ?? (snapshot.Present ? 100 : 0);
            SettingsBatteryHealthBar.Value = barValue;
            var barColor = !snapshot.Present
                ? Windows.UI.Color.FromArgb(140, 148, 163, 184)
                : barValue >= 80
                    ? Windows.UI.Color.FromArgb(255, 34, 197, 94)
                    : barValue >= 55
                        ? Windows.UI.Color.FromArgb(255, 245, 158, 11)
                        : Windows.UI.Color.FromArgb(255, 239, 68, 68);
            SettingsBatteryHealthBar.Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(barColor);
        }
    }

    private void OnSettingsRefreshRateChanged(object sender, SelectionChangedEventArgs args)
    {
        if (synchronizingRefreshRateControls || SettingsRefreshRateSelector.SelectedItem is not ComboBoxItem { Tag: int targetHz })
            return;

        if (DisplayRefreshRateService.ReadCurrentRefreshRate() == targetHz || SettingsStatusText is null)
            return;

        SettingsStatusText.Visibility = Visibility.Visible;
        if (DisplayRefreshRateService.TrySetRefreshRate(targetHz, out string? error))
        {
            SettingsStatusText.Text = $"已切换屏幕刷新率为 {targetHz} Hz";
        }
        else
        {
            SettingsStatusText.Text = error ?? $"未能切换至 {targetHz} Hz";
            RefreshDisplayRefreshRateSettings();
        }
    }

    private void OnSettingsAutoRefreshRateToggled(object sender, RoutedEventArgs e)
    {
        if (synchronizingRefreshRateControls || SettingsStatusText is null)
            return;

        bool enabled = SettingsAutoRefreshRateToggle.IsOn;
        SettingsStatusText.Visibility = Visibility.Visible;
        try
        {
            preferences.Update(current => current with { AutoSwitchRefreshRateOnPowerChange = enabled });
            SettingsStatusText.Text = enabled
                ? "已开启：接通电源切至最高刷新率，使用电池切至节能低刷"
                : "已关闭：保持手动选择的屏幕刷新率";
            if (enabled && (session?.State?.Telemetry?.AcPowerConnected ?? session?.State?.Capabilities.IsOnAcPower) is bool onAc)
            {
                var rates = DisplayRefreshRateService.ReadSupportedRefreshRates();
                if (DisplayRefreshRateService.SelectPowerRefreshRate(rates, onAc) is int target &&
                    DisplayRefreshRateService.TrySetRefreshRate(target, out _))
                {
                    RefreshDisplayRefreshRateSettings();
                }
            }
        }
        catch (Exception ex)
        {
            synchronizingRefreshRateControls = true;
            SettingsAutoRefreshRateToggle.IsOn = preferences.Load().AutoSwitchRefreshRateOnPowerChange;
            synchronizingRefreshRateControls = false;
            SettingsStatusText.Text = $"保存刷新率联动设置失败：{ex.Message}";
        }
    }
}
