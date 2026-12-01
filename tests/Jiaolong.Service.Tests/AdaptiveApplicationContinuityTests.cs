using Jiaolong_ControlCenter.Services;

namespace Jiaolong.Service.Tests;

[TestClass]
public sealed class AdaptiveApplicationContinuityTests
{
    [TestMethod]
    [DataRow(false, false)]
    [DataRow(true, false)]
    [DataRow(false, true)]
    [DataRow(true, true)]
    public void Application_evidence_cannot_bridge_a_rule_or_activity_gap(bool powerMissing, bool activityGap)
    {
        var session = new AdaptiveFilteredSession();
        var policy = Policy(activityGap);
        AdaptiveTrialResult Tick(int second)
        {
            bool interrupted = second is >= 3 and <= 14;
            bool signalMissing = second is >= 3 and <= 12;
            var input = Sample() with
            {
                AcConnected = powerMissing && signalMissing ? null : true,
                CpuPercent = !powerMissing && signalMissing ? null : 10,
                GpuPercent = !powerMissing && signalMissing ? null : 10,
                Executable = interrupted && !activityGap ? "other.exe" : "known.exe",
                ProcessCpuPercent = interrupted && activityGap ? null : 10
            };
            return session.Evaluate(policy, input, DateTimeOffset.UnixEpoch.AddSeconds(second), second);
        }

        for (int second = 0; second < 15; second++)
            Assert.IsNull(Tick(second).Target, $"Unexpected dispatch at {second}s.");
        int confirmedAt = activityGap ? 18 : 25;
        for (int second = 15; second < confirmedAt; second++)
            Assert.IsNull(Tick(second).Target, $"Evidence before the interruption must not authorize {second}s.");
        Assert.AreEqual(AdaptiveStage.Turbo, Tick(confirmedAt).Target,
            "New continuous evidence must still enable the configured application rule.");
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void Independent_continuous_application_evidence_survives_a_load_or_power_gap(bool powerMissing)
    {
        var session = new AdaptiveFilteredSession();
        var policy = Policy(false);
        AdaptiveTrialResult result = new(null, "");
        for (int second = 0; second <= 15; second++)
        {
            bool missing = second is >= 3 and <= 12;
            result = session.Evaluate(policy, Sample() with
            {
                AcConnected = powerMissing && missing ? null : true,
                CpuPercent = !powerMissing && missing ? null : 10,
                GpuPercent = !powerMissing && missing ? null : 10
            }, DateTimeOffset.UnixEpoch.AddSeconds(second), second);
            if (second < 15) Assert.IsNull(result.Target, "Missing signals and rewarming still block dispatch.");
        }
        Assert.AreEqual(AdaptiveStage.Turbo, result.Target,
            "A proven uninterrupted rule must not restart its timer because an unrelated signal was missing.");
    }

    private static AdaptiveTriggerPolicy Policy(bool requireActivity) => new(50, 50, 1, true, 85, 85, 1, 5, 5, 1)
    {
        Advanced = new()
        {
            ApplicationSeconds = requireActivity ? 1 : 10,
            CooldownSeconds = 1, MinimumDwellSeconds = 1,
            ApplicationRules = [new("known.exe", true, AdaptiveStage.Turbo) { RequireActivity = requireActivity }]
        }
    };

    private static AdaptiveTrialInput Sample() => new()
    {
        Current = AdaptiveStage.Game, AcConnected = true, BatteryPercent = 95, BatterySaver = false,
        CpuPercent = 10, GpuPercent = 10, CpuTemperature = 60, GpuTemperature = 50,
        Executable = "known.exe", Foreground = true, ProcessCpuPercent = 10
    };
}
