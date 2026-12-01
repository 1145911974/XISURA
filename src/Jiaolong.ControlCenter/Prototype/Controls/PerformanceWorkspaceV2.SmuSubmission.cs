using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;
using Jiaolong_ControlCenter.Services;
using Microsoft.UI.Xaml.Controls;

namespace Jiaolong_ControlCenter.Prototype.Controls;

public static class SmuLimitSubmission
{
    public static string? OcClockUnavailableReason(CapabilitySnapshot? capabilities) =>
        capabilities?.Fields.Any(field => field.Key.Equals("ocClockMhzSubmission", StringComparison.OrdinalIgnoreCase) &&
            field.Source == "ocClockFieldSemanticsUncertain") is true
            ? "全核频率协议语义待确认，当前不发送频率指令。"
            : null;

    public static SubmitCpuSmuLimitCommand? Create(string key, double? value)
    {
        CpuSmuLimitField? field = key switch
        {
            "stapmWatts" => CpuSmuLimitField.StapmMilliwatts,
            "fastPptWatts" => CpuSmuLimitField.FastPptMilliwatts,
            "slowPptWatts" => CpuSmuLimitField.SlowPptMilliwatts,
            "vrmCurrentMilliamps" => CpuSmuLimitField.VrmMilliamps,
            "rsmuTemperatureC" => CpuSmuLimitField.RsmuTemperatureC,
            "ocEnabled" => CpuSmuLimitField.OcEnabled,
            "ocClockMhz" => CpuSmuLimitField.OcClockMhz,
            "ocClockOffsetMhz" => CpuSmuLimitField.OcClockOffsetMhz,
            "ocVoltageMillivolts" => CpuSmuLimitField.OcVoltageMillivolts,
            _ => null
        };
        if (field is null || value is not double number || !double.IsFinite(number)) return null;
        double raw = key.EndsWith("Watts", StringComparison.Ordinal) ? number * 1000 : number;
        if (raw < int.MinValue || raw > int.MaxValue || Math.Abs(raw - Math.Round(raw)) > 0.000001) return null;
        var command = new SubmitCpuSmuLimitCommand(Guid.NewGuid(), field.Value, (int)Math.Round(raw), true);
        return CommandValidation.Validate(command) is null ? command : null;
    }

    public static bool CanSubmit(CapabilitySnapshot? capabilities, string key) =>
        Create(key, key switch { "rsmuTemperatureC" => 85, "vrmCurrentMilliamps" => 90000,
            "ocEnabled" => 1, "ocClockMhz" => 3800, "ocClockOffsetMhz" => 0, "ocVoltageMillivolts" => 1000, _ => 55 }) is not null &&
        OemLimitSubmission.CanSubmit(capabilities, key);
}

public sealed partial class PerformanceWorkspaceV2
{
    private async Task ConfirmSmuLimitAsync(string key)
    {
        var row = AdvancedWorkspace.SmuSubmissionRow(key);
        var value = AdvancedWorkspace.SmuSubmissionValue(key);
        var command = SmuLimitSubmission.Create(key, value);
        if (PresetToolbar.IsEditingPreset)
        {
            await PresetToolbar.ShowTransientStatusAsync("当前处于预设编辑模式，请保存并应用预设或返回当前电脑后单项提交");
            return;
        }
        if (command is null)
        {
            await PresetToolbar.ShowTransientStatusAsync("请先在滑轨或输入框中填写有效的目标数值后再提交");
            return;
        }
        if (applyInProgress || liveEditApplying || liveEditPending || presetEditorLoading)
        {
            await PresetToolbar.ShowTransientStatusAsync("正在处理上一项 CPU 调校请求，请稍候再试");
            return;
        }
        if (session?.Status != HomeSessionStatus.Connected || acPowerConnected is not true || !SmuLimitSubmission.CanSubmit(currentCapabilities, key))
        {
            var gate = InteractionGate.Evaluate(session?.Status, session?.IsRecoveryOnly == true, currentCapabilities,
                requiredCapability: null, requireAcPower: true, acPowerConnected: acPowerConnected);
            string specific = key == "ocClockMhz" ? SmuLimitSubmission.OcClockUnavailableReason(currentCapabilities) ?? "当前设备暂未开放全核定频提交。"
                : !gate.CanWrite ? gate.Message
                : "当前设备或 BIOS 尚未开放此 SMU/OC 单项提交接口。";
            await PresetToolbar.ShowTransientStatusAsync(specific);
            return;
        }
        var submittingSession = session;
        var epoch = currentHardwareEpoch;
        long version = AdvancedWorkspace.SmuEditVersion;
        applyInProgress = true;
        SetInteractionAvailability(currentState is not null);
        bool dispatched = false;
        try
        {
            var dialog = new ContentDialog
            {
                XamlRoot = XamlRoot,
                Title = key switch
                {
                    "ocEnabled" => command.Value == 1 ? "启用全核超频模式？" : "关闭全核超频模式？",
                    "ocClockMhz" => $"提交全核频率 {command.Value} MHz？",
                    "ocClockOffsetMhz" => $"提交全核频率偏移 {command.Value} MHz？",
                    "ocVoltageMillivolts" => $"提交全核电压 {command.Value} mV？",
                    _ => $"提交 {row!.Label} {command.Value} {(key.EndsWith("Watts", StringComparison.Ordinal) ? "mW" : key == "vrmCurrentMilliamps" ? "mA" : "°C")}？"
                },
                Content = key.StartsWith("oc", StringComparison.Ordinal)
                    ? "仅提交这一项。本机实际效果和兼容性未验证，原超频状态不可读、不能自动恢复；可能引起不稳定。关闭模式也不等于恢复原状态。取消不会提交。"
                    : "仅提交这一项。原值不可读，实际生效无法验证；此项不能自动恢复。取消不会提交。",
                PrimaryButtonText = "确认提交",
                CloseButtonText = "取消",
                DefaultButton = ContentDialogButton.Close
            };
            if (await ContentDialogCoordinator.ShowAsync(dialog) != ContentDialogResult.Primary) return;
            if (!IsLoaded || version != AdvancedWorkspace.SmuEditVersion || AdvancedWorkspace.SmuSubmissionValue(key) != value || session != submittingSession ||
                currentHardwareEpoch != epoch || PresetToolbar.IsEditingPreset || presetEditorLoading ||
                submittingSession.Status != HomeSessionStatus.Connected ||
                acPowerConnected is not true || !SmuLimitSubmission.CanSubmit(currentCapabilities, key))
            {
                await PresetToolbar.ShowStatusAsync("连接、目标或供电状态已变化；未提交");
                return;
            }
            dispatched = true;
            var result = await submittingSession.ExecuteAsync(command, CancellationToken.None);
            await PresetToolbar.ShowStatusAsync(OemLimitSubmission.DescribeResult(result));
        }
        catch
        {
            await ShowOperationFailureAsync(dispatched
                ? "提交结果未知；未自动重试，此项不能自动恢复"
                : "确认未完成；未提交");
        }
        finally
        {
            applyInProgress = false;
            SetInteractionAvailability(currentState is not null);
        }
    }

    private async Task ConfirmBootProcessorLimitAsync(int? requestedLimit)
    {
        if (applyInProgress || liveEditApplying || presetEditorLoading)
        {
            await PresetToolbar.ShowTransientStatusAsync("正在处理当前操作，请稍候再试");
            return;
        }
        var gate = InteractionGate.Evaluate(session?.Status, session?.IsRecoveryOnly == true, currentCapabilities, requiredCapability: "cpuTuning");
        if (!gate.CanWrite && session?.Status != HomeSessionStatus.Disconnected || session is null)
        {
            await PresetToolbar.ShowTransientStatusAsync(gate.Message);
            return;
        }
        int maxLogical = currentState?.InstalledLogicalProcessors is > 0 and <= 64 ? currentState.InstalledLogicalProcessors.Value : 16;
        if (requestedLimit is int target && (target < 1 || target > maxLogical))
        {
            await PresetToolbar.ShowTransientStatusAsync($"请输入 1–{maxLogical} 之间的整数逻辑处理器数量");
            return;
        }
        int? effectiveTarget = requestedLimit == maxLogical && currentState?.BootProcessorLimit is null ? null : requestedLimit;
        var dialog = new ContentDialog
        {
            XamlRoot = XamlRoot,
            Title = effectiveTarget is int count ? $"设置下次启动上限为 {count} 个逻辑处理器？" : "恢复启动时启用全部核心？",
            Content = effectiveTarget is int c
                ? $"将通过 Windows 启动配置（bcdedit numproc）把下次开机的逻辑处理器上限设为 {c}（共 {maxLogical} 个逻辑处理器）。此设置需您手动重启电脑后生效，随时可点击“恢复全部核心”撤销。"
                : $"将清除 Windows 启动配置中的处理器数量限制（bcdedit /deletevalue numproc），下次重启电脑后恢复全部 {maxLogical} 个逻辑处理器。",
            PrimaryButtonText = "确认写入启动配置",
            CloseButtonText = "取消",
            DefaultButton = ContentDialogButton.Close
        };
        if (await ContentDialogCoordinator.ShowAsync(dialog) != ContentDialogResult.Primary) return;
        applyInProgress = true;
        try
        {
            var result = await session.ExecuteAsync(new SetBootProcessorLimitCommand(Guid.NewGuid(), effectiveTarget, RiskConfirmed: true), CancellationToken.None);
            if (result is { State: CommandState.Applied, Error: null })
            {
                AdvancedWorkspace.SetBootProcessorHardware(effectiveTarget, maxLogical);
                await PresetToolbar.ShowTransientStatusAsync(result.RequiredAction == RequiredUserAction.Restart
                    ? (effectiveTarget is int applied ? $"已写入下次启动上限：{applied} 个逻辑处理器（重启后生效）" : "已恢复全部核心配置（重启后生效）")
                    : "当前启动处理器配置已与目标一致");
            }
            else
            {
                await PresetToolbar.ShowStatusAsync("启动处理器上限配置未成功，请确认服务具有管理员权限后重试");
            }
        }
        catch
        {
            await PresetToolbar.ShowStatusAsync("写入启动处理器配置时通信中断，请检查服务状态");
        }
        finally
        {
            applyInProgress = false;
            SetInteractionAvailability(currentState is not null);
        }
    }
}
