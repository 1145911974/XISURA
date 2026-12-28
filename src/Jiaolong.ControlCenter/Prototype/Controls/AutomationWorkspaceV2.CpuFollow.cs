using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;
using Jiaolong_ControlCenter.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Jiaolong_ControlCenter.Prototype.Controls;

public sealed partial class AutomationWorkspaceV2
{
    private static PresetSubmissionReference[] CpuFollowBindings(AdaptiveAutomationConfiguration configuration) =>
        configuration.Enabled ? configuration.Presets.SelectMany(preset => preset.Selections
            .Where(selection => selection.Page == ControlPageId.Performance && selection.Follow)
            .SelectMany(selection => preset.Pages.Where(page => page.Page == ControlPageId.Performance &&
                page.Key == selection.Key && page.Revision == selection.Revision)
                .SelectMany(page => (page.CpuUnverifiedSubmissions ?? []).Select(item =>
                    new PresetSubmissionReference(page.Key, page.Revision, item.Field, item.Value)))))
            .Distinct().ToArray() : [];

    private async Task<bool> ConfirmCpuFollowRiskAsync(PresetSubmissionReference[] bindings)
    {
        if (bindings.Length > 24) throw new InvalidOperationException("CPU 自动提交项目超过服务授权上限，请减少目标或字段");
        string Describe(PresetSubmissionReference item)
        {
            string field = item.Field switch
            {
                CpuUnverifiedSubmissionField.OemTemperatureLimitC => $"OEM 温限：{item.Value} °C",
                CpuUnverifiedSubmissionField.OemSplWatts => $"OEM SPL：{item.Value} W",
                CpuUnverifiedSubmissionField.OemSpptWatts => $"OEM SPPT：{item.Value} W",
                CpuUnverifiedSubmissionField.SmuStapmMilliwatts => $"SMU STAPM：{item.Value} mW",
                CpuUnverifiedSubmissionField.SmuFastPptMilliwatts => $"SMU Fast PPT：{item.Value} mW",
                CpuUnverifiedSubmissionField.SmuSlowPptMilliwatts => $"SMU Slow PPT：{item.Value} mW",
                CpuUnverifiedSubmissionField.SmuVrmMilliamps => $"SMU VRM：{item.Value} mA",
                CpuUnverifiedSubmissionField.SmuRsmuTemperatureC => $"SMU RSMU 温限：{item.Value} °C",
                _ => throw new InvalidOperationException("CPU 自动提交包含未知字段")
            };
            return $"{TargetName(item.Key, preferences.Load().PresetNames)} · r{item.Revision} · {field}";
        }
        var dialog = new ContentDialog
        {
            XamlRoot = XamlRoot, Title = "授权 CPU 预设自动提交？",
            Content = new ScrollViewer { MaxHeight = 420, Content = new TextBlock
            {
                Text = string.Join("\n", bindings.Select(Describe)) +
                    "\n\n自动调度选中引用以上性能预设的目标时，允许逐项提交这些已保存数值。原值不可读，实际生效无法验证，不能自动恢复；可能增加温度、噪声或导致不稳定。已发送项不会自动撤销。授权只绑定本次配置版本和当前连接，配置更新后必须重新授权。授权成功不代表字段已提交或生效。",
                TextWrapping = TextWrapping.Wrap
            } },
            PrimaryButtonText = "授权以上数值自动提交", CloseButtonText = "取消", DefaultButton = ContentDialogButton.Close
        };
        return await ContentDialogCoordinator.ShowAsync(dialog) == ContentDialogResult.Primary;
    }

    private async Task AuthorizeCpuFollowAsync(PresetSubmissionReference[] bindings, long connection, CancellationToken token)
    {
        var state = automationService!.State?.Controls.AdaptiveAutomation;
        if (connection != automationService.ConnectionGeneration || state?.Enabled != true ||
            serviceAutomationStatus?.Revision != state.Revision)
            throw new InvalidOperationException("CPU 自动提交授权前连接或配置已变化");
        long revision = state.Revision;
        var result = await automationService.ExecuteAsync(new AuthorizeCpuPresetFollowCommand(Guid.NewGuid(), revision, bindings, true), token);
        if (result.State != CommandState.Applied || result.Error is not null ||
            connection != automationService.ConnectionGeneration || automationService.State?.Controls.AdaptiveAutomation?.Revision != revision)
            throw new InvalidOperationException($"CPU 自动提交未获授权：{result.Error?.Code.ToString() ?? "连接或配置已变化"}");
    }

    private async void OnAuthorizeCpuFollow(object sender, RoutedEventArgs e)
    {
        await Jiaolong_ControlCenter.Services.AsyncUiGuard.RunAsync(async () =>
        {
            if (servicePublishBusy || !autoEnabled) return;
            await ConfirmAutomationEnabledAsync(true);
        }, "AutomationWorkspaceV2.OnAuthorizeCpuFollow", "更新自动 CPU 跟随设置失败，请重试。");
    }
}
