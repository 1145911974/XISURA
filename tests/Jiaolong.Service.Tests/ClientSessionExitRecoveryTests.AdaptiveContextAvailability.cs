using System.Reflection;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;
using Jiaolong.Service.Home;
using Jiaolong_ControlCenter.Services;
using Microsoft.Extensions.Logging.Abstractions;

namespace Jiaolong.Service.Tests;

public sealed partial class ClientSessionExitRecoveryTests
{
    [TestMethod]
    [DataRow(0)] // Idle unavailable; the foreground rule is independently known.
    [DataRow(1)] // Foreground unavailable; a running-process rule is independently known.
    [DataRow(2)] // Running list unavailable; a foreground rule is independently known.
    [DataRow(3)] // A foreground rule cannot borrow the running-process list.
    [DataRow(4)] // A background rule cannot borrow the foreground executable.
    [DataRow(5)] // Expired client context.
    [DataRow(6)] // Client context too far in the future.
    [DataRow(7)] // Known context, no matching rule.
    public async Task Adaptive_context_availability_is_scoped_to_the_matching_rule(int scenario)
    {
        using var fixture = new Fixture();
        fixture.Provider.CapabilitySupportState = DeviceSupportState.Ready;
        var setup = await SameModeRuntime(fixture, PerformanceMode.Balanced);
        var saved = await setup.Store.ReadAsync(CancellationToken.None);
        AdaptiveAutomationApplicationRule Rule(string name, bool foreground) =>
            new(name, foreground, AdaptiveAutomationStageId.Turbo) { RequireActivity = false };
        AdaptiveAutomationApplicationRule[] rules = scenario switch
        {
            1 => [Rule("unrelated.exe", true), Rule("known.exe", false)],
            2 => [Rule("unrelated.exe", false), Rule("known.exe", true)],
            4 => [Rule("known.exe", false)],
            _ => [Rule("known.exe", true)]
        };
        var configuration = saved.Configuration! with
        {
            Policy = saved.Configuration.Policy with
            {
                ApplicationRules = rules, ApplicationSeconds = 2, CooldownSeconds = 1,
                MinimumDwellSeconds = 1, IdleReturnEnabled = scenario == 0
            }
        };
        await setup.Store.SetConfigurationAsync(configuration, CancellationToken.None,
            intent: AutomationConfigurationIntent.Enable, ownerSid: fixture.Owner.UserSid);
        var clock = new IdleWorkerClock(DateTimeOffset.UtcNow);
        using var worker = new AdaptiveAutomationWorker(setup.Store, setup.Runtime, setup.Bridge,
            NullLogger<AdaptiveAutomationWorker>.Instance, clock);
        var tick = typeof(AdaptiveAutomationWorker).GetMethod("TickAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;
        int writes = fixture.Provider.WriteCount;
        for (int second = 0; second < 8; second++)
        {
            clock.Now = clock.Now.AddSeconds(1);
            fixture.Provider.TelemetryOverride = new(clock.Now, "fake", 60, 50, 8, 0)
            {
                CpuUsagePercent = 3, GpuUsagePercent = 0, AcPowerConnected = true, BatteryPercent = 95, BatterySaver = false,
                CpuUsageObservedAtUtc = clock.Now, GpuUsageObservedAtUtc = clock.Now,
                CpuTemperatureObservedAtUtc = clock.Now, GpuTemperatureObservedAtUtc = clock.Now
            };
            var captured = clock.Now.AddSeconds(scenario == 5 ? -6 : scenario == 6 ? 2 : 0);
            var context = new AdaptiveAutomationClientContext(captured,
                scenario is 1 or 3 ? null : scenario == 7 ? "unmatched.exe" : "known.exe",
                scenario == 0 ? null : 600, false)
            {
                RunningExecutables = scenario is 2 or 4 ? null : scenario == 7 ? ["unmatched.exe"] : ["known.exe"]
            };
            await setup.Store.SetClientContextAsync(context, CancellationToken.None);
            await setup.Bridge.RunAutomationCycleAsync(ct => (Task)tick.Invoke(worker, [ct])!, CancellationToken.None);
        }
        var status = (await setup.Store.ReadAsync(CancellationToken.None)).Status;
        if (scenario <= 2)
        {
            Assert.AreEqual(PresetKey.Create(ControlModeId.Turbo, 2), status?.SubmittedTarget, status?.Reason);
            Assert.AreEqual(PerformanceMode.Turbo, fixture.Provider.Mode);
            Assert.IsTrue(fixture.Provider.WriteCount > writes);
        }
        else
        {
            Assert.AreNotEqual(PresetKey.Create(ControlModeId.Turbo, 2), status?.SubmittedTarget, status?.Reason);
            Assert.AreEqual(PerformanceMode.Balanced, fixture.Provider.Mode);
            Assert.AreEqual(writes, fixture.Provider.WriteCount, "Unknown or mismatched source must not authorize an application rule.");
        }
        await setup.Store.SetConfigurationAsync(configuration with { Enabled = false }, CancellationToken.None,
            intent: AutomationConfigurationIntent.Disable, ownerSid: fixture.Owner.UserSid);
        Assert.AreEqual(CommandState.Applied, (await setup.Runtime.EndClientControlSessionAsync(Guid.NewGuid(),
            setup.Handle.SessionId, fixture.Owner, CancellationToken.None)).State);
        Assert.AreEqual(PerformanceMode.Balanced, fixture.Provider.Mode);
        var final = await fixture.Journal.ReadAsync(CancellationToken.None);
        Assert.AreEqual(0, final.Current!.Fields.Count);
        Assert.AreEqual(0, final.Unresolved.Length);
    }

    [TestMethod]
    public void Adaptive_missing_idle_context_preserves_fresh_load_downshift_contract()
    {
        var policy = AdaptiveTriggerPolicy.Recommended(AdaptiveStrategyId.BalancedAdaptive) with
        {
            OfficeSeconds = 2, TurboMinimumDwellSeconds = 1,
            Advanced = new() { IdleReturnEnabled = true, IdleSeconds = 300, CooldownSeconds = 1, MinimumDwellSeconds = 1 }
        };
        foreach (bool available in new[] { false, true })
        {
            var session = new AdaptiveRuleSession();
            var input = new AdaptiveTrialInput { Current = AdaptiveStage.Turbo, AcConnected = true, BatterySaver = false,
                CpuPercent = 3, GpuPercent = 0, CpuTemperature = 60, GpuTemperature = 50,
                IdleContextAvailable = available, IdleSeconds = 0 };
            AdaptiveTrialResult result = new(null, "");
            for (int second = 0; second < 6; second++)
                result = session.Evaluate(policy, input, DateTimeOffset.UnixEpoch.AddSeconds(second));
            if (available) Assert.IsNull(result.Target, "Known recent input still enforces the idle timer.");
            else Assert.AreEqual(AdaptiveStage.Office, result.Target, "Missing idle context retains the established fresh-load fallback.");
        }
    }
}
