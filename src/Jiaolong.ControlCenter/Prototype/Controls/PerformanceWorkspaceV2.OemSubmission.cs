using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;
using Jiaolong_ControlCenter.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Jiaolong_ControlCenter.Prototype.Controls;

public static class OemLimitSubmission
{
    public static string DescribeResult(CommandResult result) => result switch
    {
        { SubmissionStatus: "Unknown", Mutation: HardwareMutation.NoMutation } => "本次未提交；此前提交结果未知，请检查后再操作",
        { SubmissionStatus: "SubmittedUnverified" } => "已提交，实际生效未验证；此项不能自动恢复",
        { Mutation: HardwareMutation.NoMutation, Error.Details: { } details } when details.GetValueOrDefault("reason") is "smuSubmissionRecoveryOwnershipConflict" or "ocOwnershipUnresolved"
            => "未提交：存在尚未解决的 CPU 恢复或超频归属记录，请检查诊断信息",
        { Mutation: HardwareMutation.NoMutation, Error.Details: { } details } when details.GetValueOrDefault("reason") == "ocCandidateRequiresStaticIdleBaseline"
            => "未提交：本次会话开始前及当前都必须使用静态灯光，停止风扇接管并关闭强冷。若会话开始前未满足，请先完成这些设置，再退出并重新打开应用。",
        { Mutation: HardwareMutation.NoMutation, Error.Details: { } details } when details.GetValueOrDefault("reason") == "smuSubmissionUnavailable"
            => "未提交：当前设备或服务未提供此调节能力",
        { Mutation: HardwareMutation.NoMutation, Error.Details: { } details } when details.GetValueOrDefault("reason") == "acPowerRequired"
            => "未提交：请连接交流电源",
        { Mutation: HardwareMutation.NoMutation, Error.Details: { } details } when details.GetValueOrDefault("reason") == "cpuThermalHeadroomRequired"
            => "未提交：CPU 温度不可用或不满足调节条件",
        { Mutation: HardwareMutation.NoMutation } => "未提交；请检查服务提示",
        _ => "提交结果未知；未自动重试，此项不能自动恢复"
    };

    public static SubmitCpuOemLimitCommand? Create(string key, double? value)
    {
        CpuOemLimitField? field = key switch
        {
            "temperatureLimitC" => CpuOemLimitField.TemperatureLimitC,
            "splWatts" => CpuOemLimitField.SplWatts,
            "spptWatts" => CpuOemLimitField.SpptWatts,
            _ => null
        };
        if (field is null || value is not double number || !double.IsFinite(number) ||
            number != Math.Truncate(number) || number < 45 || number > (field == CpuOemLimitField.TemperatureLimitC ? 100 : 75))
            return null;
        return new(Guid.NewGuid(), field.Value, (int)number, true);
    }

    public static bool CanSubmit(CapabilitySnapshot? capabilities, string key) =>
        capabilities?.IsOnAcPower is true && capabilities.Fields.Any(field =>
            field.Key.Equals(key + "Submission", StringComparison.OrdinalIgnoreCase) &&
            field.Availability == CapabilityState.Available && field.Writable && field.Minimum is not null && field.Maximum is not null);
}

public sealed partial class PerformanceWorkspaceV2
{
    private long oemEditVersion;
    private DispatcherTimer? oemEditTimer;
    private (string Key, double? Value, long Version, long? Epoch)? pendingOemEdit;

    private Task SubmitOemLimitAsync(string key, double? value)
    {
        long version = ++oemEditVersion;
        if (oemEditTimer is null)
        {
            oemEditTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) };
            oemEditTimer.Tick += OnOemEditTimerTick;
            Unloaded += (_, _) =>
            {
                oemEditTimer.Stop();
                pendingOemEdit = null;
                ++oemEditVersion;
            };
        }
        pendingOemEdit = (key, value, version, currentHardwareEpoch);
        oemEditTimer.Stop();
        oemEditTimer.Start();
        return Task.CompletedTask;
    }

    private void OnOemEditTimerTick(object? sender, object e)
    {
        oemEditTimer!.Stop();
        if (pendingOemEdit is not { } edit) return;
        if (edit.Version != oemEditVersion || edit.Epoch != currentHardwareEpoch || !IsLoaded ||
            applyInProgress || liveEditApplying || liveEditPending || presetEditorLoading ||
            PresetToolbar.IsEditingPreset)
        {
            pendingOemEdit = null;
            return;
        }
        if (session?.Status != HomeSessionStatus.Connected || acPowerConnected is not true ||
            !cpuTuningCapabilityAvailable || !OemLimitSubmission.CanSubmit(currentCapabilities, edit.Key))
        {
            pendingOemEdit = null;
            var gate = InteractionGate.Evaluate(session?.Status, session?.IsRecoveryOnly == true, currentCapabilities,
                requiredCapability: "cpuTuning", requireAcPower: true, acPowerConnected: acPowerConnected);
            string reason = gate.CanWrite ? "当前设备未开放该 OEM 功耗/温限提交接口，修改仅作本地预览。" : gate.Message;
            _ = PresetToolbar.ShowTransientStatusAsync(reason);
            return;
        }
        var row = edit.Key switch
        {
            "temperatureLimitC" => TemperatureRow,
            "splWatts" => SustainedPowerRow,
            "spptWatts" => BurstPowerRow,
            _ => null
        };
        if (row is null || row.Value != edit.Value)
        {
            pendingOemEdit = null;
            return;
        }
        // A pause while typing or dragging is not a committed edit.
        if (row.IsInputPending || (GetAsyncKeyState(1) & 0x8000) != 0)
        {
            oemEditTimer.Start();
            return;
        }
        pendingOemEdit = null;
        _ = ConfirmOemLimitAsync(edit.Key, edit.Value, edit.Version);
    }

    private async Task ConfirmOemLimitAsync(string key, double? value, long version)
    {
        double? currentValue = key switch
        {
            "temperatureLimitC" => TemperatureRow.Value,
            "splWatts" => SustainedPowerRow.Value,
            "spptWatts" => BurstPowerRow.Value,
            _ => null
        };
        if (version != oemEditVersion || currentValue != value) return;
        if (applyInProgress || liveEditApplying || liveEditPending || presetEditorLoading ||
            PresetToolbar.IsEditingPreset || !cpuTuningCapabilityAvailable ||
            session?.Status != HomeSessionStatus.Connected || acPowerConnected is not true ||
            !OemLimitSubmission.CanSubmit(currentCapabilities, key)) return;
        var command = OemLimitSubmission.Create(key, value);
        if (command is null) return;
        var submittingSession = session;
        long? epoch = currentHardwareEpoch;
        applyInProgress = true;
        SetInteractionAvailability(currentState is not null);
        bool dispatched = false;
        try
        {
            string label = command.Field switch
            {
                CpuOemLimitField.TemperatureLimitC => "温度墙",
                CpuOemLimitField.SplWatts => "持续功耗 SPL",
                _ => "短时功耗 SPPT"
            };
            var dialog = new ContentDialog
            {
                XamlRoot = XamlRoot,
                Title = $"提交{label} {command.Value} {(command.Field == CpuOemLimitField.TemperatureLimitC ? "°C" : "W")}？",
                Content = "仅提交这一项。实际生效无法验证；此项不能自动恢复。取消不会提交。",
                PrimaryButtonText = "确认提交",
                CloseButtonText = "取消",
                DefaultButton = ContentDialogButton.Close
            };
            if (await ContentDialogCoordinator.ShowAsync(dialog) != ContentDialogResult.Primary) return;
            if (version != oemEditVersion || session != submittingSession || currentHardwareEpoch != epoch || PresetToolbar.IsEditingPreset ||
                session.Status != HomeSessionStatus.Connected || !cpuTuningCapabilityAvailable || acPowerConnected is not true ||
                !OemLimitSubmission.CanSubmit(currentCapabilities, key))
            {
                await PresetToolbar.ShowStatusAsync("连接或供电状态已变化；未提交");
                return;
            }
            dispatched = true;
            var result = await submittingSession.ExecuteAsync(command, CancellationToken.None);
            string message = OemLimitSubmission.DescribeResult(result);
            await PresetToolbar.ShowStatusAsync(message);
            if (result.Error is not null) session?.ReportOperationFailure(message);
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
}
