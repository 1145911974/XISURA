using Jiaolong.Contracts.Commands;
using Jiaolong_ControlCenter.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Jiaolong_ControlCenter.Prototype.Controls;

public sealed partial class PerformanceWorkspaceV2
{
    internal static string? FormatCpuOcAdoptionItems(CpuOcAdoptionPreview? preview)
    {
        if (preview is not { ChallengeId: var id, Items.Length: > 0 and <= 256 } || id == Guid.Empty) return null;
        var lines = new List<string>(preview.Items.Length);
        foreach (var item in preview.Items)
        {
            if (item is null || item.Status != "SubmittedUnverified") return null;
            string? value = item.Field switch
            {
                "Enabled" when item.Value == 0 => "超频模式：关闭",
                "Enabled" when item.Value == 1 => "超频模式：启用",
                "ClockMhz" when item.Value is >= 1800 and <= 5100 => $"全核频率：{item.Value} MHz",
                "ClockOffsetMhz" when item.Value is >= -500 and <= 1000 => $"全核频率偏移：{item.Value} MHz",
                "VoltageMillivolts" when item.Value is >= 800 and <= 1200 && item.Value % 25 == 0 => $"全核电压：{item.Value} mV",
                _ => null
            };
            if (value is null) return null;
            lines.Add(value + "（已提交，实际效果未验证）");
        }
        return string.Join("\n", lines);
    }

    private async Task ConfirmOcAdoptionAsync()
    {
        if (PresetToolbar.IsEditingPreset)
        {
            await PresetToolbar.ShowTransientStatusAsync("请先退出预设编辑模式，返回当前电脑后再检查超频记录");
            return;
        }
        if (applyInProgress || liveEditApplying || liveEditPending || presetEditorLoading)
        {
            await PresetToolbar.ShowTransientStatusAsync("正在处理当前操作，请稍候再试");
            return;
        }
        if (currentHardwareEpoch is null || session?.Status != HomeSessionStatus.Connected)
        {
            var gate = InteractionGate.Evaluate(session?.Status, session?.IsRecoveryOnly == true, currentCapabilities);
            await PresetToolbar.ShowTransientStatusAsync(gate.CanWrite ? "当前会话尚未完成纪元同步，请稍候重试" : gate.Message);
            return;
        }
        var adoptingSession = session;
        var epoch = currentHardwareEpoch;
        var connection = adoptingSession.ConnectionGeneration;
        bool adopting = false;
        bool Current() => IsLoaded && session == adoptingSession && adoptingSession.Status == HomeSessionStatus.Connected &&
            adoptingSession.ConnectionGeneration == connection && currentHardwareEpoch == epoch &&
            ResolveHardwareEpoch(adoptingSession.State) == epoch && !PresetToolbar.IsEditingPreset &&
            !presetEditorLoading;
        applyInProgress = true;
        SetInteractionAvailability(currentState is not null);
        try
        {
            var inspected = await adoptingSession.ExecuteAsync(new InspectCpuOcOwnershipCommand(Guid.NewGuid()), CancellationToken.None);
            if (inspected is not { State: CommandState.Applied, Error: null, Mutation: HardwareMutation.NoMutation } || !Current())
            {
                await PresetToolbar.ShowStatusAsync("无法检查此前超频记录；未接管，请检查连接和控制会话");
                return;
            }
            var preview = inspected.CpuOcAdoptionPreview;
            var items = FormatCpuOcAdoptionItems(preview);
            if (items is null)
            {
                await PresetToolbar.ShowStatusAsync("此前超频记录不可确认；未接管");
                return;
            }
            var dialog = new ContentDialog
            {
                XamlRoot = XamlRoot,
                Title = "接管此前超频记录？",
                Content = new ScrollViewer { MaxHeight = 420, Content = new TextBlock
                {
                    Text = items + "\n\n这些记录只表示曾提交，不能证明当前硬件值或实际生效。接管仅允许本会话继续管理这些记录，不会读取或恢复原状态，也不会撤销此前提交。原状态无法自动恢复。",
                    TextWrapping = TextWrapping.Wrap
                } },
                PrimaryButtonText = "确认接管记录", CloseButtonText = "取消", DefaultButton = ContentDialogButton.Close
            };
            if (await ContentDialogCoordinator.ShowAsync(dialog) != ContentDialogResult.Primary) return;
            if (!Current())
            {
                await PresetToolbar.ShowStatusAsync("连接或控制会话已变化；未接管，请重新检查记录");
                return;
            }
            adopting = true;
            var result = await adoptingSession.ExecuteAsync(new AdoptCpuOcOwnershipCommand(Guid.NewGuid(), preview!.ChallengeId, true), CancellationToken.None);
            if (result is { State: CommandState.Applied, Error: null, Mutation: HardwareMutation.NoMutation,
                RestorationStatus: "CpuOcOwnershipAdoptedUnverified" })
                await PresetToolbar.ShowStatusAsync("已接管记录；实际效果未验证，原状态无法自动恢复");
            else
                await PresetToolbar.ShowStatusAsync("未能确认接管；请重新检查记录后再试");
        }
        catch
        {
            await ShowOperationFailureAsync(adopting
                ? "接管结果未知；未自动重试，请重新检查记录"
                : "无法检查此前超频记录；未接管");
        }
        finally
        {
            applyInProgress = false;
            SetInteractionAvailability(currentState is not null);
        }
    }
}
