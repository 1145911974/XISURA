using System.Text.Json;
using Jiaolong.Contracts.Models;
using Jiaolong_ControlCenter.Services;
using Jiaolong_ControlCenter.ViewModels;
using Microsoft.UI.Xaml;

namespace Jiaolong_ControlCenter.Prototype;

public sealed partial class PrototypeWindow
{
    private ControlModeId? confirmedControlMode;
    private ControlModeId? requestedDisplayMode;
    private (ControlModeId Mode, DateTimeOffset ExpiresUtc)? confirmedModeHold;
    private PresetKey? confirmedPerformancePreset;
    private DateTimeOffset? confirmedAutomaticApply;
    private string? confirmedCpuSignature;
    private PerformanceMode? confirmedFirmwareMode;
    private (string Style, ControlModeId? Mode)? displayedBranding;
    private static string? CpuSignature(CpuTuningState? cpu) => cpu is null ? null : JsonSerializer.Serialize(cpu with { WindowsPowerSchemeName = null });
    private string? trayIconPath;
    private string? taskbarIconPath;
    private readonly RuntimeWindowIcon runtimeWindowIcon = new();
    private int presetCatalogRevision;
    private bool strategyActivationPending;
    private readonly Dictionary<PresetKey, (string Name, bool Available, string? Reason)> trayPresetCatalog = [];
    private readonly Dictionary<PresetKey, PerformanceDraft> savedPerformanceDrafts = [];

    private void OnTrayThemeChanged(string theme)
    {
        try
        {
            userPreferences = preferences.Update(current => current with { TrayTheme = theme });
            PageWorkspace.SyncTrayTheme(userPreferences.TrayTheme);
        }
        catch (Exception error)
        {
            Services.AppRuntimeLog.Write($"[{DateTimeOffset.Now:O}] Tray theme save: {error}\n");
            userPreferences = preferences.Load();
            trayQuickConsole?.ApplyTheme(userPreferences.TrayTheme, animate: true);
            PageWorkspace.SyncTrayTheme(userPreferences.TrayTheme);
            trayQuickConsole?.ShowStatus("主题未保存，已恢复原样式");
        }
    }

    private void OnSettingsTrayThemeChanged(string theme)
    {
        userPreferences = preferences.Load();
        trayQuickConsole?.ApplyTheme(userPreferences.TrayTheme, animate: true);
        StatusIslandHub.Show(
            $"快捷控制台主题 · {(userPreferences.TrayTheme == "light" ? "浅色" : "深色")}",
            StatusIslandTone.Info,
            autoHide: true);
    }

    private void ApplyLogoStyle(string style)
    {
        userPreferences = preferences.Load();
        RefreshReadbackBranding(animate: false);
        trayQuickConsole?.ApplyLogoStyle(userPreferences.LogoStyle);
    }

    private void PublishConfirmedMode(ControlModeId? mode, PresetKey? preset, bool animate)
    {
        if (preset is { } key && key.Mode != mode) preset = null;
        bool targetChanged = confirmedControlMode != mode || preset is not null && confirmedPerformancePreset != preset;
        confirmedControlMode = mode;
        confirmedPerformancePreset = preset;
        confirmedModeHold = mode is { } confirmed ? (confirmed, DateTimeOffset.UtcNow.AddSeconds(2.0)) : null;
        PerformanceWorkspaceV2Preview.SetConfirmedActivePreset(preset);
        trayQuickConsole?.SetConfirmedSelection(mode, preset, animate);
        RefreshReadbackBranding(animate);
        if (targetChanged && mode is { } targetMode && turboBranch?.ActiveTier is null)
        {
            var target = preset ?? RememberedPerformancePreset(targetMode);
            if (target is { } keyToFollow)
            {
                GpuWorkspaceV2.SetFollowPresetTarget(keyToFollow);
                PageWorkspace.SetFanPresetTarget(keyToFollow);
                PageWorkspace.SetLightingPresetTarget(keyToFollow);
            }
        }
    }

    private void PublishSystemIcons()
    {
        var mode = displayedBranding?.Mode;
        string path = TrayIconAssetCatalog.ResolveAbsolute(AppContext.BaseDirectory, userPreferences.LogoStyle, mode);
        if (trayIconPath == path && taskbarIconPath == path) return;
        if (!File.Exists(path))
        {
            AppRuntimeLog.Write($"[{DateTimeOffset.Now:O}] Branding icon missing: {path}\n");
            return;
        }
        if (trayIconPath != path && tray.UpdateIcon(path)) trayIconPath = path;
        if (taskbarIconPath == path) return;
        try
        {
            var window = WinRT.Interop.WindowNative.GetWindowHandle(this);
            TaskbarGroupIcon.Apply(window);
            runtimeWindowIcon.Apply(window, path);
            taskbarIconPath = path;
        }
        catch (Exception error)
        {
            AppRuntimeLog.Write($"[{DateTimeOffset.Now:O}] Taskbar icon update: {error}\n");
        }
    }

    private void RefreshReadbackBranding(bool animate = false)
    {
        var controls = homeSession.State?.Controls;
        bool connected = homeSession.Status is HomeSessionStatus.Connected or HomeSessionStatus.ReadOnly or HomeSessionStatus.RepairRequired;
        var nowUtc = DateTimeOffset.UtcNow;
        if (confirmedModeHold is { } hold)
        {
            if (nowUtc >= hold.ExpiresUtc ||
                (controls?.ModeEvidence?.ParsedMode == AdaptiveTargetMap.HardwareModeFor(PresetKey.Create(hold.Mode, 2)) &&
                 (controls.ExecutionState is not { NativeModeApplyState: Jiaolong.Contracts.Models.ApplyState.Confirmed } exec || exec.LogicalMode == hold.Mode)))
            {
                confirmedModeHold = null;
            }
        }
        var mode = TrayIconAssetCatalog.DisplayMode(controls, connected, nowUtc,
            displayedBranding?.Mode ?? confirmedControlMode, requestedDisplayMode ?? confirmedModeHold?.Mode);
        var target = (userPreferences.LogoStyle, mode);
        HomeModeBar.SetModeSelectionKnown(mode is not null);
        if (mode is { } readback)
        {
            var visualMode = PrototypeModeCommandCoordinator.Map(AdaptiveTargetMap.PerformanceModeFor(PresetKey.Create(readback, 2)));
            var profile = readback is ControlModeId.Custom1 or ControlModeId.Custom2 or ControlModeId.Custom3
                ? $"Profile{(int)readback - (int)ControlModeId.Custom1 + 1}" : customProfile;
            if (readback is ControlModeId.Custom1 or ControlModeId.Custom2 or ControlModeId.Custom3)
                HomeModeBar.SetConfirmedCustomProfile(profile);
            if (activeScene?.Mode != visualMode || visualMode == PrototypePerformanceMode.Custom && activeScene?.CustomProfile != profile)
                RequestModeVisuals(visualMode, animate, profile);
        }
        if (displayedBranding != target)
        {
            displayedBranding = target;
            Hero.SetBrandingState(target.LogoStyle, mode, animate);
        }
        PublishSystemIcons();
    }

    private void ReconcileConfirmedBranding(HomeStateSnapshot snapshot, bool animate)
    {
        RefreshReadbackBranding(animate);
        if (snapshot.Controls.ExecutionState?.NativeModeApplyState is not (Jiaolong.Contracts.Models.ApplyState.Confirmed or Jiaolong.Contracts.Models.ApplyState.SubmittedUnverified) &&
            snapshot.Controls.ModeEvidence?.VerificationLevel != "EffectiveStateConfirmed") return;
        if (snapshot.Controls.PerformanceMode is not { } hardwareMode || customActivationPending || isModeCommandPending ||
            queuedModeRequest is not null || modeReconciliation.Current is not null) return;
        var automation = snapshot.Controls.AdaptiveAutomation;
        if (automation is { Enabled: true, Running: true, LastError: null, CurrentTarget: { } target, LastApplyUtc: { } appliedAt } &&
            (confirmedAutomaticApply is null || appliedAt > confirmedAutomaticApply) && AdaptiveTargetMap.HardwareModeFor(target) == hardwareMode)
        {
            confirmedAutomaticApply = appliedAt;
            if (savedPerformanceDrafts.TryGetValue(target, out var saved) && PerformanceWorkspaceV2Preview.PresetMatchesReadback(saved))
            {
                ConfirmPerformancePreset(target, animate);
                return;
            }
        }
        if (snapshot.Controls.ExecutionState is { NativeModeApplyState: Jiaolong.Contracts.Models.ApplyState.Confirmed or Jiaolong.Contracts.Models.ApplyState.SubmittedUnverified } execution &&
            (snapshot.Controls.ModeEvidence?.ParsedMode is null || snapshot.Controls.ModeEvidence.ParsedMode == execution.NativeMode))
        {
            var cpu = execution.Pages.FirstOrDefault(page => page.Page == ControlPageId.Performance);
            var preset = cpu?.State == Jiaolong.Contracts.Models.ApplyState.Confirmed ? cpu.Key : null;
            if (confirmedControlMode != execution.LogicalMode || confirmedPerformancePreset != preset)
                PublishConfirmedMode(execution.LogicalMode, preset, animate);
            return;
        }
        if (HasConfirmedPerformanceIdentity(snapshot)) return;
        ControlModeId? observed = hardwareMode switch
        {
            PerformanceMode.Quiet => ControlModeId.Office,
            PerformanceMode.Balanced => ControlModeId.Gaming,
            PerformanceMode.Turbo => ControlModeId.Turbo,
            PerformanceMode.Custom when confirmedControlMode is ControlModeId.Custom1 or ControlModeId.Custom2 or ControlModeId.Custom3 => confirmedControlMode,
            _ => null
        };
        if (observed != confirmedControlMode)
            PublishConfirmedMode(observed, null, animate && confirmedControlMode is not null);
        else if (confirmedPerformancePreset is not null && confirmedCpuSignature != CpuSignature(snapshot.Controls.CpuTuning))
            PublishConfirmedMode(hardwareMode == PerformanceMode.Custom ? null : observed, null, animate: false);
    }

    private void ConfirmPerformancePreset(PresetKey key, bool animate)
    {
        if (homeSession.State?.Controls.PerformanceMode is not { } firmwareMode) return;
        confirmedFirmwareMode = firmwareMode;
        if (key.Mode is ControlModeId.Custom1 or ControlModeId.Custom2 or ControlModeId.Custom3)
        {
            customProfile = $"Profile{(int)key.Mode - (int)ControlModeId.Custom1 + 1}";
        }
        state.Mode = PrototypeModeCommandCoordinator.Map(AdaptiveTargetMap.PerformanceModeFor(key));
        confirmedAutomaticApply = homeSession.State?.Controls.AdaptiveAutomation?.LastApplyUtc;
        confirmedCpuSignature = CpuSignature(homeSession.State?.Controls.CpuTuning);
        appliedMode.Confirm(state.Mode);
        bool presetConfirmed = PerformanceWorkspaceV2Preview.SubmittedPresetMatchesReadback(key) ||
            savedPerformanceDrafts.TryGetValue(key, out var draft) && PerformanceWorkspaceV2Preview.PresetMatchesReadback(draft);
        PublishConfirmedMode(key.Mode, presetConfirmed ? key : null, animate);
        if (!presetConfirmed) PerformanceWorkspaceV2Preview.SetSubmittedPreset(key);
        RequestModeVisuals(state.Mode, animate);

    }

    private bool HasConfirmedPerformanceIdentity(HomeStateSnapshot snapshot) => confirmedPerformancePreset is not null &&
        snapshot.Controls.PerformanceMode == confirmedFirmwareMode && confirmedCpuSignature == CpuSignature(snapshot.Controls.CpuTuning);

    private PresetKey? RememberedPerformancePreset(ControlModeId mode)
    {
        var saved = preferences.Load();
        if (saved.PerformancePresetSlots?.TryGetValue(mode.ToString(), out int slot) != true || slot is < 1 or > 3)
            slot = PresetCatalogController.DefaultSlotForMode(mode);
        var key = PresetKey.Create(mode, slot);
        return TrayPresetInfo(key).Available ? key : null;
    }

    private void InvalidateSavedPerformancePreset(PresetKey key)
    {
        savedPerformanceDrafts.Remove(key);
        if (confirmedPerformancePreset == key) PublishConfirmedMode(confirmedControlMode, null, animate: false);
        _ = RefreshTrayPresetCatalogAsync();
    }

    private (string Name, bool Available, string? Reason) TrayPresetInfo(PresetKey key) =>
        trayPresetCatalog.TryGetValue(key, out var info) ? info : ($"预设 {key.Slot}", false, "预设尚未读取");

    private static string? PresetUnavailableReason(PerformanceDraft draft, HomeStateSnapshot? snapshot)
    {
        bool Available(string key) => snapshot?.Capabilities.IsAvailable(key) == true;
        if (draft.SettingRequests is { } settings)
        {
            if (snapshot?.Controls.CpuTuning is null || !Available("cpuTuning")) return "CPU 调校能力不可用";
            long epoch = snapshot.Controls.ExecutionState?.HardwareEpoch ?? snapshot.Capabilities.Fields.FirstOrDefault()?.HardwareEpoch ?? 0;
            foreach (var (field, setting) in settings)
            {
                if (setting.Intent != SettingIntent.Set || PresetValidation.IsOptionalField(field)) continue;
                var capability = snapshot.Capabilities.Fields.FirstOrDefault(item => item.Key.Equals(field, StringComparison.OrdinalIgnoreCase));
                if (!PresetValidation.IsVerifiedWritable(capability, epoch)) return "预设所需的设置尚无可靠写入验证";
                if (setting.Value?.ValueKind == System.Text.Json.JsonValueKind.Number &&
                    (!setting.Value.Value.TryGetDouble(out double number) || !PresetValidation.WithinRange(number, capability!)))
                    return "预设数值超出当前设备范围";
                if (field is "temperatureLimitC" or "splWatts" or "spptWatts" &&
                    (capability!.NativeModeSideEffect != "PreservesSelectedMode" || snapshot.Capabilities.IsOnAcPower != true ||
                     capability.Minimum is null || capability.Maximum is null)) return "CPU 限值尚无可靠的模式保持验证";
            }
            // Optional fields are reported by the execution result; they do not disable the whole preset.
            return null;
        }
        var plan = PerformanceCommandFactory.CreatePresetCommands(draft, snapshot?.Controls.CpuTuning,
            Available("cpuTuning"), Available("cpuTuning:smu"), Available("cpuTuning:pbo"), Available("cpuTuning:curveOptimizer"),
            capabilities: snapshot?.Capabilities, hardwareEpoch: snapshot?.Controls.ExecutionState?.HardwareEpoch);
        return plan.Error ?? (plan.Skipped.Count > 0 ? $"未提供完整读回：{string.Join("、", plan.Skipped)}" : null);
    }

    private void RefreshTrayPresetAvailability(HomeStateSnapshot snapshot)
    {
        bool changed = false;
        foreach (var (key, draft) in savedPerformanceDrafts)
        {
            if (!trayPresetCatalog.TryGetValue(key, out var old)) continue;
            string? reason = PresetUnavailableReason(draft, snapshot);
            var updated = (old.Name, reason is null, reason);
            if (old == updated) continue;
            trayPresetCatalog[key] = updated;
            changed = true;
        }
        if (changed) trayQuickConsole?.SetConfirmedSelection(confirmedControlMode, confirmedPerformancePreset, animate: false);
    }

    private async Task RefreshTrayPresetCatalogAsync()
    {
        int revision = ++presetCatalogRevision;
        var catalog = new Dictionary<PresetKey, (string Name, bool Available, string? Reason)>();
        var drafts = new Dictionary<PresetKey, PerformanceDraft>();
        var store = new ControlPresetStore(capabilities: () => homeSession.State?.Capabilities, baseline: () => homeSession.SchedulingBaseline);
        var names = preferences.Load().PresetNames ?? [];
        foreach (var mode in Enum.GetValues<ControlModeId>())
        for (int slot = 1; slot <= 3; slot++)
        {
            var key = PresetKey.Create(mode, slot);
            string name = PresetNameCatalog.GetName(names, key);
            try
            {
                var envelope = await store.LoadAsync(ControlPageId.Performance, key, lifetimeCancellation.Token);
                var draft = envelope is null ? null : SavedPerformancePreset.ReadDraft(envelope, key);
                string? reason = draft is null ? "尚未保存" :
                    !PerformanceDraftValidator.Validate(draft).IsValid ? "预设参数无效" :
                    !PerformanceCommandFactory.HasPresetTargets(draft) ? "没有可应用参数" :
                    PresetUnavailableReason(draft, homeSession.State);
                catalog[key] = (name, reason is null, reason);
                if (draft is not null && PerformanceDraftValidator.Validate(draft).IsValid &&
                    PerformanceCommandFactory.HasPresetTargets(draft)) drafts[key] = draft;
            }
            catch (OperationCanceledException) when (lifetimeCancellation.IsCancellationRequested) { return; }
            catch (Exception error)
            {
                AppRuntimeLog.Write($"[{DateTimeOffset.Now:O}] Tray preset {key}: {error.Message}\n");
                catalog[key] = (name, false, "预设读取失败");
            }
        }
        if (revision != presetCatalogRevision || allowClose) return;
        trayPresetCatalog.Clear();
        foreach (var item in catalog) trayPresetCatalog[item.Key] = item.Value;
        savedPerformanceDrafts.Clear();
        foreach (var item in drafts) savedPerformanceDrafts[item.Key] = item.Value;
        if (homeSession.State is { } snapshot) RefreshTrayPresetAvailability(snapshot);
        trayQuickConsole?.SetConfirmedSelection(confirmedControlMode, confirmedPerformancePreset, animate: false);
    }

    private void ShowMainPage(string page)
    {
        if (allowClose) return;
        // Leave popup input before hiding it and transferring focus to the main island.
        DispatcherQueue.TryEnqueue(() =>
        {
            if (allowClose) return;
            trayQuickConsole?.HideImmediately();
            trayContextMenu?.HideImmediately();
            ShowPage(page.ToLowerInvariant() switch { "cpu" => "Performance", "gpu" => "Gpu", "fan" => "Fan", "settings" => "Settings", _ => page });
            // Attach/show the XAML host before moving or resizing a previously hidden WinUI 3 window (avoids 0x80070578).
            AppWindow.Show();
            RestoreMainWindowIfMinimized();
            if (page == "Home") CenterCurrentWindowOnPrimary();
            Activate();
            UpdateForegroundVisibility(true);
        });
    }

    private void ManagePerformancePresets(ControlModeId mode)
    {
        ShowMainPage("Performance");
        DispatcherQueue.TryEnqueue(() => { if (!allowClose) PerformanceWorkspaceV2Preview.SelectModeForManagement(mode); });
    }

    private async void OnTrayStrategyRequested(AdaptiveStrategyId strategy)
    {
        if (allowClose || customActivationPending || isModeCommandPending || strategyActivationPending || adaptiveActivationPending) return;
        strategyActivationPending = true;
        var popup = trayQuickConsole;
        popup?.SetStrategyBusy(true);
        if (popup is not null) popup.IsModalActionPending = true;
        try
        {
            bool applied = await PageWorkspace.SelectAdaptiveStrategyAsync(strategy);
            if (applied)
            {
                userPreferences = preferences.Load();
                popup?.ApplyAdaptiveStrategy(userPreferences.ActiveAdaptiveStrategy);
            }
            popup?.ShowStatus(applied ? "调度策略已确认" : "策略未应用；保留原方案");
        }
        catch (Exception error)
        {
            AppRuntimeLog.Write($"[{DateTimeOffset.Now:O}] Tray strategy: {error}\n");
            popup?.ShowStatus("策略切换失败；保留原方案");
        }
        finally
        {
            strategyActivationPending = false;
            if (popup is not null) { popup.IsModalActionPending = false; popup.SetStrategyBusy(false); }
        }
    }
}
