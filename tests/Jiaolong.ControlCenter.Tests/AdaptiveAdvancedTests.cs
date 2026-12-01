using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;
using Jiaolong_ControlCenter.Services;
using System.Text.Json;

namespace Jiaolong.ControlCenter.Tests;

[TestClass]
public sealed class AdaptiveAdvancedTests
{
    [TestMethod]
    public void G6_filtered_candidates_missing_signals_and_bounded_game_exit()
    {
        var policy = new AdaptiveTriggerPolicy(45, 35, 3, true, 90, 92, 25, 20, 15, 20)
        { Advanced = new() { CooldownSeconds = 4, MinimumDwellSeconds = 8, CpuTemperatureCeiling = 93, GpuTemperatureCeiling = 82 } };
        var input = new AdaptiveTrialInput { Current = AdaptiveStage.Office, AcConnected = true, BatterySaver = false,
            CpuPercent = 5, GpuPercent = 0, CpuTemperature = 60, GpuTemperature = 50 };
        var start = DateTimeOffset.UnixEpoch;
        var session = new AdaptiveRuleSession();
        for (int second = 0; second <= 2; second++) Assert.IsNull(session.Evaluate(policy, input, start.AddSeconds(second)).Target);
        var fastPolicy = policy with { GameSeconds = 1, Advanced = policy.Advanced with { CooldownSeconds = 1, MinimumDwellSeconds = 1 } };
        session.Reset();
        for (int second = 0; second <= 2; second++) session.Evaluate(fastPolicy, input, start.AddSeconds(second));
        Assert.IsNull(session.Evaluate(fastPolicy, input with { CpuPercent = 75 }, start.AddSeconds(3)).Target);
        Assert.IsNull(session.Evaluate(fastPolicy, input with { CpuPercent = 75 }, start.AddSeconds(4)).Target,
            "A raw spike must not satisfy a fast EMA candidate for a full second.");
        Assert.IsNull(session.Evaluate(fastPolicy, input, start.AddSeconds(5)).Target);
        session.Reset();
        AdaptiveTrialResult result = new(null, "");
        for (int second = 0; second <= 8; second++)
            result = session.Evaluate(policy, input with { CpuPercent = 95, GpuPercent = double.NaN }, start.AddSeconds(second));
        Assert.AreEqual(AdaptiveStage.Game, result.Target, "One credible high-load sensor may request Game, never Turbo.");
        session.Reset();
        var current = AdaptiveStage.Turbo;
        for (int second = 0; second <= 40; second++) session.Evaluate(policy, input with { Current = current, CpuPercent = 99, GpuPercent = 99 }, start.AddSeconds(second));
        int? returnedAt = null;
        for (int second = 41; second <= 70; second++)
        {
            result = session.Evaluate(policy, input with { Current = current }, start.AddSeconds(second));
            if (result.Target is { } target) current = target;
            if (current == AdaptiveStage.Office) { returnedAt = second; break; }
        }
        Assert.IsNotNull(returnedAt, "Default low load must return from Turbo to Office within30seconds.");
        session.Reset();
        for (int second = 0; second <= 3; second++)
            result = session.Evaluate(policy, input with { Current = AdaptiveStage.Turbo, AcConnected = false, BatteryPercent = null }, start.AddSeconds(second));
        Assert.AreEqual(AdaptiveStage.Game, result.Target, "Known DC caps Turbo even when battery percent is unavailable.");
        session.Reset();
        Assert.AreEqual(AdaptiveStage.Office, session.Evaluate(policy, input with { Current = AdaptiveStage.Turbo,
            AcConnected = false, BatteryPercent = 12, CpuPercent = null, GpuPercent = null }, start).Target);
        session.Reset();
        var busy = input with { CpuPercent = 99, GpuPercent = 99 };
        session.Evaluate(policy, busy, start);
        for (int repeat = 0; repeat < 30; repeat++) Assert.IsNull(session.Evaluate(policy, busy, start).Target);
        Assert.IsNull(session.Evaluate(policy, busy, start.AddSeconds(10)).Target, "A gap restarts warmup rather than accumulating sleep time.");
        session.Reset();
        var cached = busy with { CpuObservedAtUtc = start, GpuObservedAtUtc = start };
        for (int second = 0; second <= 8; second++)
            Assert.IsNull(session.Evaluate(fastPolicy, cached, start.AddSeconds(second)).Target,
                "Outer refresh timestamps cannot turn one sensor observation into warmup or sustained load.");
        session.Reset();
        for (int second = 0; second < 2; second++)
            session.Evaluate(fastPolicy, input with { CpuPercent = null, GpuPercent = null }, start.AddSeconds(second));
        Assert.IsNull(session.Evaluate(fastPolicy, busy, start.AddSeconds(2)).Target);
        Assert.IsNull(session.Evaluate(fastPolicy, busy, start.AddSeconds(3)).Target, "Invalid observations never count toward the three-sample warmup.");
        var rules = fastPolicy with { Advanced = fastPolicy.Advanced with { ApplicationSeconds = 3,
            ApplicationRules = [new("active.exe", true, AdaptiveStage.Turbo), new("idle.exe", true, AdaptiveStage.Game)] } };
        session.Reset();
        for (int second = 0; second <= 5; second++)
            result = session.Evaluate(rules, input with { Executable = "active.exe", Foreground = true, ProcessCpuPercent = 20 }, start.AddSeconds(second));
        Assert.AreEqual(AdaptiveStage.Turbo, result.Target);
        Assert.IsNull(session.Evaluate(rules, input with { Executable = "idle.exe", Foreground = true, ProcessCpuPercent = 0 }, start.AddSeconds(6)).Target,
            "A replacement inactive rule cannot inherit the previous rule's forced Turbo target.");
    }

    [TestMethod]
    public void Low_load_downshift_survives_hot_sensors_and_foreground_changes()
    {
        var policy = AdaptiveTriggerPolicy.Recommended(AdaptiveStrategyId.BalancedAdaptive) with
        { OfficeSeconds = 4, TurboMinimumDwellSeconds = 1, Advanced = new() { CooldownSeconds = 1, MinimumDwellSeconds = 1 } };
        var sample = new AdaptiveTrialInput { Current = AdaptiveStage.Turbo, AcConnected = true,
            CpuPercent = 3, GpuPercent = 0, CpuTemperature = 92, GpuTemperature = null };
        var session = new AdaptiveRuleSession();
        var start = DateTimeOffset.UnixEpoch;
        for (int second = 0; second < 4; second++)
            Assert.IsNull(session.Evaluate(policy, sample with { Executable = $"window{second}.exe", Foreground = second % 2 == 0 }, start.AddSeconds(second)).Target);
        Assert.AreEqual(AdaptiveStage.Office, session.Evaluate(policy, sample with { Executable = "desktop.exe" }, start.AddSeconds(4)).Target);
        Assert.IsNull(AdaptiveRuleTrial.Evaluate(policy, sample with { Current = AdaptiveStage.Office,
            CpuPercent = 95, GpuPercent = 99, ConditionSeconds = 100, SinceSwitchSeconds = 100 }).Target);
    }

    [TestMethod]
    public void Turbo_exits_to_game_in_moderate_load_and_still_honors_dwell()
    {
        var policy = AdaptiveTriggerPolicy.Recommended(AdaptiveStrategyId.BalancedAdaptive);
        var sample = new AdaptiveTrialInput { Current = AdaptiveStage.Turbo, AcConnected = true,
            CpuPercent = 25, GpuPercent = 20, CpuTemperature = 70, GpuTemperature = 65,
            ConditionSeconds = 100, SinceSwitchSeconds = 100 };
        Assert.AreEqual(AdaptiveStage.Game, AdaptiveRuleTrial.Evaluate(policy, sample).Target);
        Assert.IsNull(AdaptiveRuleTrial.Evaluate(policy, sample with { SinceSwitchSeconds = 0 }).Target);
        Assert.IsNull(AdaptiveRuleTrial.Evaluate(policy, sample with { Current = AdaptiveStage.Game }).Target);
        Assert.IsNull(AdaptiveRuleTrial.Evaluate(policy, sample with { CpuPercent = 82, GpuPercent = 88 }).Target);
        var session = new AdaptiveRuleSession();
        var start = DateTimeOffset.UnixEpoch;
        for (int second = 0; second <= policy.TurboMinimumDwellSeconds; second++)
        {
            var result = session.Evaluate(policy, sample with { CpuPercent = second % 2 == 0 ? 25 : 45 }, start.AddSeconds(second));
            if (second == policy.TurboMinimumDwellSeconds) Assert.AreEqual(AdaptiveStage.Game, result.Target);
            else Assert.IsNull(result.Target);
        }
        foreach (var strategy in Enum.GetValues<AdaptiveStrategyId>())
        {
            var recommended = AdaptiveTriggerPolicy.Recommended(strategy);
            Assert.IsTrue(recommended.OfficeSeconds <= 30);
            Assert.IsTrue(recommended.Advanced.MinimumDwellSeconds <= 30);
        }
    }

    [TestMethod]
    public void Legacy_default_waits_upgrade_without_overwriting_custom_thresholds_or_timing()
    {
        foreach (var strategy in Enum.GetValues<AdaptiveStrategyId>())
        {
            var recommended = AdaptiveTriggerPolicy.Recommended(strategy);
            var old = recommended with { OfficeSeconds = strategy == AdaptiveStrategyId.QuietFirst ? 90 :
                strategy == AdaptiveStrategyId.BalancedAdaptive ? 120 : 180,
                Advanced = new() { CooldownSeconds = 30, MinimumDwellSeconds = 90 } };
            var upgraded = AdaptiveTriggerPolicy.UpgradeRecommended(strategy, old);
            Assert.AreEqual(recommended.OfficeSeconds, upgraded.OfficeSeconds);
            Assert.AreEqual(recommended.Advanced.MinimumDwellSeconds, upgraded.Advanced.MinimumDwellSeconds);
            Assert.AreEqual(recommended.Advanced.CooldownSeconds, upgraded.Advanced.CooldownSeconds);
            var custom = old with { GameSeconds = old.GameSeconds + 1 };
            var customUpgraded = AdaptiveTriggerPolicy.UpgradeRecommended(strategy, custom);
            Assert.AreEqual(custom.GameSeconds, customUpgraded.GameSeconds);
            Assert.AreEqual(recommended.Advanced.MinimumDwellSeconds, customUpgraded.Advanced.MinimumDwellSeconds);
            var customTiming = custom with { OfficeSeconds = 35, Advanced = old.Advanced with { CooldownSeconds = 13, MinimumDwellSeconds = 45 } };
            Assert.AreSame(customTiming, AdaptiveTriggerPolicy.UpgradeRecommended(strategy, customTiming));
        }
    }
    [TestMethod]
    public void Target_map_resolves_each_supported_power_and_stage_pair()
    {
        var map = new AdaptiveTargetMap(
            PresetKey.Create(ControlModeId.Office, 1),
            PresetKey.Create(ControlModeId.Gaming, 2),
            PresetKey.Create(ControlModeId.Turbo, 3),
            PresetKey.Create(ControlModeId.Office, 1),
            PresetKey.Create(ControlModeId.Gaming, 2));

        Assert.AreEqual(map.AcOffice, map.GetTarget(AdaptivePowerSource.Ac, AdaptiveStage.Office));
        Assert.AreEqual(map.AcGame, map.GetTarget(AdaptivePowerSource.Ac, AdaptiveStage.Game));
        Assert.AreEqual(map.AcTurbo, map.GetTarget(AdaptivePowerSource.Ac, AdaptiveStage.Turbo));
        Assert.AreEqual(map.DcOffice, map.GetTarget(AdaptivePowerSource.Dc, AdaptiveStage.Office));
        Assert.AreEqual(map.DcGame, map.GetTarget(AdaptivePowerSource.Dc, AdaptiveStage.Game));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => map.GetTarget(AdaptivePowerSource.Dc, AdaptiveStage.Turbo));
        Assert.AreEqual(PerformanceMode.Quiet, AdaptiveTargetMap.PerformanceModeFor(map.AcOffice));
        Assert.AreEqual(PerformanceMode.Balanced, AdaptiveTargetMap.PerformanceModeFor(map.AcGame));
        Assert.AreEqual(PerformanceMode.Turbo, AdaptiveTargetMap.PerformanceModeFor(map.AcTurbo));
        Assert.AreEqual(PerformanceMode.Quiet, AdaptiveTargetMap.HardwareModeFor(map.DcOffice));
        Assert.AreEqual(PerformanceMode.Balanced, AdaptiveTargetMap.HardwareModeFor(map.DcGame));
        foreach (var mode in new[] { ControlModeId.Custom1, ControlModeId.Custom2, ControlModeId.Custom3 })
        {
            var key = PresetKey.Create(mode, 3);
            Assert.AreEqual(PerformanceMode.Custom, AdaptiveTargetMap.PerformanceModeFor(key));
            Assert.AreEqual(mode switch { ControlModeId.Custom1 => PerformanceMode.Quiet,
                ControlModeId.Custom2 => PerformanceMode.Balanced, _ => PerformanceMode.Turbo }, AdaptiveTargetMap.HardwareModeFor(key));
            Assert.AreEqual(PerformanceMode.Balanced, AdaptiveTargetMap.HardwareModeFor(key,
                new Dictionary<string,string> { [mode.ToString()] = "gaming" }));
            Assert.AreEqual(AdaptiveTargetMap.HardwareModeFor(key), AdaptiveTargetMap.HardwareModeFor(key,
                new Dictionary<string,string> { [mode.ToString()] = "unknown-future-mode", ["futureCustom"] = "turbo" }));
            Assert.AreEqual(key, map.WithTarget(AdaptivePowerSource.Ac, AdaptiveStage.Game, key).AcGame);
            if (mode == ControlModeId.Custom3)
                Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => map.WithTarget(AdaptivePowerSource.Dc, AdaptiveStage.Game, key));
            else Assert.AreEqual(key, map.WithTarget(AdaptivePowerSource.Dc, AdaptiveStage.Game, key).DcGame);
        }
    }

    [TestMethod]
    public async Task Adaptive_preset_executor_does_not_duplicate_inflight_or_completed_targets()
    {
        var target = PresetKey.Create(ControlModeId.Gaming, 2);
        var calls = 0;
        var completion = new TaskCompletionSource<AdaptivePresetApplyResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        var executor = new AdaptivePresetExecutor((_, _) =>
        {
            calls++;
            return completion.Task;
        });

        Assert.IsTrue(executor.TryStartApply(target, CancellationToken.None, out var first));
        Assert.IsFalse(executor.TryStartApply(target, CancellationToken.None, out _));
        Assert.AreEqual(1, calls);
        completion.SetResult(new(new CommandResult(Guid.NewGuid(), CommandState.Applied, null, RequiredUserAction.None, null, false)));
        Assert.IsNotNull(await first);
        Assert.IsFalse(executor.TryStartApply(target, CancellationToken.None, out _));
        Assert.AreEqual(1, calls);

        executor.Reset();
        completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Assert.IsTrue(executor.TryStartApply(target, CancellationToken.None, out var retry));
        Assert.AreEqual(2, calls);
        completion.SetResult(new(new CommandResult(Guid.NewGuid(), CommandState.Applied, null, RequiredUserAction.None, null, false)));
        Assert.IsNotNull(await retry);
    }

    [TestMethod]
    public void Windows_runtime_signals_are_read_only_and_return_safe_unknowns()
    {
        var signals = AdaptiveRuntimeSignals.Read();

        Assert.IsTrue(signals.IdleSeconds is null or >= 0);
        Assert.IsTrue(signals.Executable.Length == 0 || signals.Executable.EndsWith(".exe", StringComparison.OrdinalIgnoreCase));
    }

    [TestMethod]
    public void Background_application_context_excludes_system_session_processes_but_keeps_own_process()
    {
        using var current = System.Diagnostics.Process.GetCurrentProcess();
        Assert.IsTrue(current.SessionId > 0, "Run this Windows integration check in an interactive user session.");
        var services = System.Diagnostics.Process.GetProcessesByName("services");
        try
        {
            Assert.IsTrue(services.Any(process => process.SessionId == 0), "The Windows services process must exist for this check.");
            string ownExecutable = current.ProcessName + ".exe";
            var running = AdaptiveRuntimeSignals.ReadRunningExecutables(["services.exe", ownExecutable, ownExecutable.ToUpperInvariant()]);
            Assert.IsNotNull(running);
            CollectionAssert.AreEquivalent(new[] { ownExecutable }, running);
            CollectionAssert.AreEqual(Array.Empty<string>(), AdaptiveRuntimeSignals.ReadRunningExecutables([])!);
        }
        finally { foreach (var process in services) process.Dispose(); }
    }

    [TestMethod]
    [Timeout(20000)]
    public void Background_application_context_observes_owned_process_start_and_exit_without_cached_presence()
    {
        string executable = "xisura-scope-" + Guid.NewGuid().ToString("N") + ".exe";
        string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Temp", executable);
        File.Copy(Path.Combine(Environment.SystemDirectory, "cmd.exe"), path);
        System.Diagnostics.Process? child = null;
        try
        {
            CollectionAssert.AreEqual(Array.Empty<string>(), AdaptiveRuntimeSignals.ReadRunningExecutables([executable])!);
            child = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path, "/d /q /c set /p xisuraScope=")
            { UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true })!;
            Assert.IsFalse(child.WaitForExit(250), "The child must wait for stdin, without a workload or visible window.");
            CollectionAssert.AreEqual(new[] { executable }, AdaptiveRuntimeSignals.ReadRunningExecutables([executable])!);
            child.StandardInput.WriteLine();
            child.StandardInput.Close();
            Assert.IsTrue(child.WaitForExit(5000));
            CollectionAssert.AreEqual(Array.Empty<string>(), AdaptiveRuntimeSignals.ReadRunningExecutables([executable])!);
        }
        finally
        {
            if (child is not null)
            {
                if (!child.HasExited) { child.StandardInput.Close(); child.WaitForExit(5000); }
                child.Dispose();
            }
            File.Delete(path);
        }
    }

    [TestMethod]
    public void Background_process_identity_requires_both_sid_and_session_and_preserves_unknown()
    {
        using var current = System.Diagnostics.Process.GetCurrentProcess();
        using var identity = System.Security.Principal.WindowsIdentity.GetCurrent();
        string sid = identity.User!.Value;
        Assert.AreEqual(true, AdaptiveRuntimeSignals.IsOwnedProcess(current.SafeHandle, sid, current.SessionId));
        Assert.AreEqual(false, AdaptiveRuntimeSignals.IsOwnedProcess(current.SafeHandle, "S-1-0-0", current.SessionId));
        Assert.AreEqual(false, AdaptiveRuntimeSignals.IsOwnedProcess(current.SafeHandle, sid, current.SessionId + 1));
        using var invalid = new Microsoft.Win32.SafeHandles.SafeProcessHandle(IntPtr.Zero, ownsHandle: false);
        Assert.IsNull(AdaptiveRuntimeSignals.IsOwnedProcess(invalid, sid, current.SessionId));
    }

    [TestMethod]
    public void Presentation_and_advanced_settings_roundtrip_and_reject_invalid_values()
    {
        var policy = AdaptiveTriggerPolicy.Recommended(AdaptiveStrategyId.BalancedAdaptive) with
        { Advanced = new() { LowBatteryPercent = 25, ApplicationRules = [new("ffmpeg.exe", false, AdaptiveStage.Game)] } };
        var copy = JsonSerializer.Deserialize<AdaptiveTriggerPolicy>(JsonSerializer.Serialize(policy))!;
        Assert.AreEqual(25, copy.Advanced.LowBatteryPercent);
        Assert.AreEqual("ffmpeg.exe", copy.Advanced.ApplicationRules[0].Executable);
        var preferences = new UserPreferences(false, "system", false)
        { AdaptiveStrategyAppearances = new() { ["BalancedAdaptive"] = new("日常主力", "视频压缩与办公", "DecisionCpu") } };
        var restored = JsonSerializer.Deserialize<UserPreferences>(JsonSerializer.Serialize(preferences))!;
        Assert.AreEqual("日常主力", restored.AdaptiveStrategyAppearances["BalancedAdaptive"].Name);
        Assert.AreEqual("DecisionCpu", restored.AdaptiveStrategyAppearances["BalancedAdaptive"].Icon);
        Assert.ThrowsExactly<ArgumentException>(() => (policy.Advanced with { BatteryRecoveryPercent = 20 }).Validate());
        Assert.ThrowsExactly<ArgumentException>(() => new AdaptiveStrategyAppearance("", "备注", "StrategyQuiet").Validate());
        Assert.ThrowsExactly<ArgumentException>(() => new AdaptiveStrategyAppearance("名称", "备注", "../file").Validate());
        Assert.ThrowsExactly<ArgumentException>(() => new AdaptiveApplicationRule("*.exe", false, AdaptiveStage.Turbo).Validate());
    }

    [TestMethod]
    public void Safety_and_unknown_inputs_override_application_requests()
    {
        var policy = AdaptiveTriggerPolicy.Recommended(AdaptiveStrategyId.BalancedAdaptive) with
        { Advanced = new() { ApplicationRules = [new("game.exe", true, AdaptiveStage.Turbo)] } };
        var sample = new AdaptiveTrialInput { Executable = "game.exe", Foreground = true, CpuPercent = 95, GpuPercent = 98, CpuTemperature = 70, GpuTemperature = 65, BatteryPercent = 15, AcConnected = false, ConditionSeconds = 60, SinceSwitchSeconds = 200 };
        Assert.AreEqual(AdaptiveStage.Office, AdaptiveRuleTrial.Evaluate(policy, sample with { Current = AdaptiveStage.Game }).Target);
        Assert.IsNull(AdaptiveRuleTrial.Evaluate(policy, sample with { Current = AdaptiveStage.Office }).Target);
        Assert.IsNull(AdaptiveRuleTrial.Evaluate(policy, sample with { AcConnected = true, CpuTemperature = null }).Target);
        Assert.IsNull(AdaptiveRuleTrial.Evaluate(policy, sample with { AcConnected = true, CpuTemperature = 96 }).Target);
    }

    [TestMethod]
    public void Background_encoding_matches_without_foreground_and_timing_is_respected()
    {
        var policy = AdaptiveTriggerPolicy.Recommended(AdaptiveStrategyId.BalancedAdaptive) with
        { Advanced = new() { ApplicationRules = [new("ffmpeg.exe", false, AdaptiveStage.Game)] } };
        var sample = new AdaptiveTrialInput { Executable = "FFMPEG.EXE", Foreground = false, CpuPercent = 60, GpuPercent = 5, CpuTemperature = 70, GpuTemperature = 50, AcConnected = true, BatterySaver = false, BatteryPercent = 90, ConditionSeconds = 60, SinceSwitchSeconds = 200, IdleSeconds = 1000 };
        Assert.AreEqual(AdaptiveStage.Game, AdaptiveRuleTrial.Evaluate(policy, sample).Target);
        Assert.IsNull(AdaptiveRuleTrial.Evaluate(policy, sample with { SinceSwitchSeconds = 0 }).Target);
        Assert.IsNull(AdaptiveRuleTrial.Evaluate(policy, sample with { ConditionSeconds = 0 }).Target);
    }

    [TestMethod]
    public void Continuous_session_requires_consecutive_fresh_samples()
    {
        var policy = AdaptiveTriggerPolicy.Recommended(AdaptiveStrategyId.ResponseFirst) with
        {
            GameCpuPercent = 50,
            GameGpuPercent = 80,
            GameSeconds = 4,
            TurboEnabled = false,
            Advanced = new() { CooldownSeconds = 1, MinimumDwellSeconds = 1 }
        };
        var sample = new AdaptiveTrialInput
        {
            CpuPercent = 60, GpuPercent = 5, CpuTemperature = 60, GpuTemperature = 60,
            AcConnected = true, BatteryPercent = 90, BatterySaver = false, Current = AdaptiveStage.Office
        };
        var session = new AdaptiveRuleSession();
        var start = DateTimeOffset.FromUnixTimeSeconds(1_000);

        Assert.IsNull(session.Evaluate(policy, sample, start).Target);
        Assert.IsNull(session.Evaluate(policy, sample, start).Target);
        Assert.IsNull(session.Evaluate(policy, sample, start.AddSeconds(2)).Target);
        Assert.IsNull(session.Evaluate(policy, sample with { CpuPercent = null }, start.AddSeconds(3)).Target);
        Assert.IsNull(session.Evaluate(policy, sample, start.AddSeconds(4)).Target);
        Assert.IsNull(session.Evaluate(policy, sample, start.AddSeconds(7)).Target);
        Assert.AreEqual(AdaptiveStage.Game, session.Evaluate(policy, sample, start.AddSeconds(8)).Target);
    }

    [TestMethod]
    public void Changed_current_mode_rechecks_same_telemetry_without_reusing_old_candidate()
    {
        var policy = AdaptiveTriggerPolicy.Recommended(AdaptiveStrategyId.ResponseFirst) with
        {
            GameCpuPercent = 50,
            GameGpuPercent = 80,
            GameSeconds = 1,
            TurboEnabled = false,
            Advanced = new() { CooldownSeconds = 1, MinimumDwellSeconds = 1 }
        };
        var sample = new AdaptiveTrialInput
        {
            CpuPercent = 60, GpuPercent = 5, CpuTemperature = 60, GpuTemperature = 60,
            AcConnected = true, BatteryPercent = 90, BatterySaver = false, Current = AdaptiveStage.Office
        };
        var session = new AdaptiveRuleSession();
        var timestamp = DateTimeOffset.FromUnixTimeSeconds(1_000);

        Assert.IsNull(session.Evaluate(policy, sample, timestamp).Target);
        Assert.IsNull(session.Evaluate(policy, sample, timestamp.AddSeconds(1)).Target);
        var candidate = session.Evaluate(policy, sample, timestamp.AddSeconds(2));
        Assert.AreEqual(AdaptiveStage.Game, candidate.Target);
        Assert.IsNull(session.Evaluate(policy, sample with { Current = AdaptiveStage.Game }, timestamp.AddSeconds(2)).Target);
    }

    [TestMethod]
    public void Unknown_battery_saver_blocks_battery_upshift_but_low_battery_still_downshifts()
    {
        var policy = AdaptiveTriggerPolicy.Recommended(AdaptiveStrategyId.BalancedAdaptive);
        var sample = new AdaptiveTrialInput
        {
            AcConnected = false, BatteryPercent = 85, BatterySaver = null,
            CpuPercent = 90, GpuPercent = 95, CpuTemperature = 60, GpuTemperature = 60,
            Current = AdaptiveStage.Office, ConditionSeconds = 60, SinceSwitchSeconds = 200
        };

        Assert.IsNull(AdaptiveRuleTrial.Evaluate(policy, sample).Target);
        Assert.AreEqual(AdaptiveStage.Office,
            AdaptiveRuleTrial.Evaluate(policy, sample with { BatteryPercent = 10, Current = AdaptiveStage.Game }).Target);
    }

    [TestMethod]
    public async Task Failed_automatic_apply_retries_after_backoff_but_success_stays_deduplicated()
    {
        var clock = new MutableTimeProvider(DateTimeOffset.FromUnixTimeSeconds(2_000));
        var calls = 0;
        var target = PresetKey.Create(ControlModeId.Gaming, 2);
        var executor = new AdaptivePresetExecutor((_, _) =>
        {
            calls++;
            var state = calls == 1 ? CommandState.Rejected : CommandState.Applied;
            return Task.FromResult(new AdaptivePresetApplyResult(
                new CommandResult(Guid.NewGuid(), state, null, RequiredUserAction.None, null, false),
                PartialReason: calls > 1 ? "CPU 调校缺少硬件读回" : null));
        }, clock);

        Assert.IsTrue(executor.TryStartApply(target, CancellationToken.None, out var first));
        Assert.AreEqual(CommandState.Rejected, (await first)?.Command.State);
        Assert.IsFalse(executor.TryStartApply(target, CancellationToken.None, out _));

        clock.Advance(TimeSpan.FromSeconds(10));
        Assert.IsTrue(executor.TryStartApply(target, CancellationToken.None, out var retry));
        AdaptivePresetApplyResult? result = await retry;
        Assert.AreEqual(CommandState.Applied, result?.Command.State);
        Assert.IsTrue(result?.IsPartial);
        Assert.IsFalse(executor.TryStartApply(target, CancellationToken.None, out _));
        Assert.AreEqual(2, calls);
    }

    private sealed class MutableTimeProvider(DateTimeOffset initial) : TimeProvider
    {
        private DateTimeOffset current = initial;

        public override DateTimeOffset GetUtcNow() => current;

        public void Advance(TimeSpan duration) => current += duration;
    }
}
