using System.Reflection;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;
using Jiaolong.Service.Home;
using Microsoft.Extensions.Logging.Abstractions;

namespace Jiaolong.Service.Tests;

public sealed partial class ClientSessionExitRecoveryTests
{
    [TestMethod]
    public async Task Cpu_follow_tick_late_authorization_and_stop_do_not_reapply_mode()
    {
        foreach (var stop in new[] { "none", "disabled", "exit" })
        {
            using var fixture = new Fixture();
            fixture.Provider.CapabilitySupportState = DeviceSupportState.Ready;
            var setup = await CreateCpuDispatchSetup(fixture);
            fixture.Provider.SetExternalMode(PerformanceMode.Quiet);
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var store = (AdaptiveAutomationStateStore)typeof(AdaptiveAutomationHardwareProvider)
                .GetFields(flags).Single(field => field.FieldType == typeof(AdaptiveAutomationStateStore)).GetValue(setup.Bridge)!;
            var clock = new IdleWorkerClock(DateTimeOffset.UtcNow);
            using var worker = new AdaptiveAutomationWorker(store, setup.Runtime, setup.Bridge,
                NullLogger<AdaptiveAutomationWorker>.Instance, clock);
            var tick = typeof(AdaptiveAutomationWorker).GetMethod("TickAsync", flags)!;
            async Task Tick()
            {
                clock.Now = clock.Now.AddSeconds(1);
                fixture.Provider.TelemetryOverride = new(clock.Now, "fake", 60, 50, 8, 0)
                {
                    CpuUsagePercent = 3, GpuUsagePercent = 0, AcPowerConnected = true,
                    BatteryPercent = 95, BatterySaver = false
                };
                await setup.Bridge.RunAutomationCycleAsync(ct => (Task)tick.Invoke(worker, [ct])!, CancellationToken.None);
            }
            for (int i = 0; i < 3; i++) await Tick();
            var before = await store.ReadAsync(CancellationToken.None);
            Assert.AreEqual(setup.Binding.Key, before.Status?.SubmittedTarget, before.Status?.Reason);
            Assert.AreEqual(0, setup.Provider.Writes);
            await AuthorizeCpuDispatch(setup, fixture);
            if (stop == "disabled")
                await store.SetConfigurationAsync(before.Configuration!, CancellationToken.None,
                    intent: AutomationConfigurationIntent.Disable, ownerSid: fixture.Owner.UserSid);
            if (stop == "exit")
                Assert.AreEqual(CommandState.Applied, (await setup.Runtime.EndClientControlSessionAsync(Guid.NewGuid(),
                    setup.Handle.SessionId, fixture.Owner, CancellationToken.None)).State);
            int modeWrites = fixture.Provider.WriteCount;
            await Tick();
            await Tick();
            Assert.AreEqual(stop == "none" ? 1 : 0, setup.Provider.Writes, stop);
            Assert.AreEqual(modeWrites, fixture.Provider.WriteCount, "A late authorization must not reapply the mode.");
        }
    }

    [TestMethod]
    public async Task Cpu_follow_worker_delayed_authorization_sends_once_without_resubmitting_mode()
    {
        using var fixture = new Fixture();
        var setup = await CreateCpuDispatchSetup(fixture);
        await PublishCpuDispatchPage(setup, HomeServiceRuntime.AutomaticCatalogOwner(fixture.Owner.UserSid));
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var store = (AdaptiveAutomationStateStore)typeof(AdaptiveAutomationHardwareProvider)
            .GetFields(flags).Single(field => field.FieldType == typeof(AdaptiveAutomationStateStore)).GetValue(setup.Bridge)!;
        using var worker = new AdaptiveAutomationWorker(store, setup.Runtime, setup.Bridge,
            NullLogger<AdaptiveAutomationWorker>.Instance);
        var apply = typeof(AdaptiveAutomationWorker).GetMethod("ApplyCpuFollowAsync", flags)!;
        var saved = await store.ReadAsync(CancellationToken.None);
        async Task<string?> Run() => await (Task<string?>)apply.Invoke(worker, [saved, setup.Binding.Key, CancellationToken.None])!;
        int modeWrites = fixture.Provider.WriteCount;
        StringAssert.Contains((await Run())!, "等待本次会话授权");
        Assert.AreEqual(0, setup.Provider.Writes);
        await AuthorizeCpuDispatch(setup, fixture);
        StringAssert.Contains((await Run())!, "尚未验证");
        Assert.AreEqual(1, setup.Provider.Writes);
        StringAssert.Contains((await Run())!, "尚未验证");
        Assert.AreEqual(1, setup.Provider.Writes);
        Assert.AreEqual(modeWrites, fixture.Provider.WriteCount);
    }
}
