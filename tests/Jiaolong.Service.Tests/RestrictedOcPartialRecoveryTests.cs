using System.Text.Json;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;
using Jiaolong.Service.Home;

namespace Jiaolong.Service.Tests;

public sealed partial class ClientSessionExitRecoveryTests
{
    [TestMethod]
    public async Task Restricted_oc_partial_exit_is_durable_preserves_ownership_and_never_dispatches_curve_recovery()
    {
        foreach (string scenario in new[] { "retry", "restart", "changedEvidence", "lostLightingAck", "fanStopUnconfirmed", "gradient", "evidenceChangesDuringStop" })
        {
            using var fixture = new Fixture(readBootTime: ReadRestartBoot, readPowerContinuity: ReadRestartPower);
            if (scenario == "gradient") fixture.Provider.SetExternalLight(Fixture.OriginalLight with { Effect = "Gradient" });
            var handle = await fixture.Begin(null);
            var baselineLight = fixture.Provider.Light;
            Assert.AreEqual(CommandState.Applied, (await fixture.Write(new SetKeyboardLightingCommand(Guid.NewGuid(),
                baselineLight with { Red = 1 }), handle)).State);
            Assert.AreEqual(CommandState.Applied, (await fixture.Write(new SetCpuTuningCommand(Guid.NewGuid(), CpuPlan(null, -5), true), handle)).State);
            var session = (await new ClientControlSessionStore(fixture.Root).ReadAsync(CancellationToken.None))!;
            await SeedOcEvidence(fixture, session);
            string record = Directory.GetFiles(Path.Combine(fixture.Root, CpuOcOwnershipGuard.DirectoryName), "*.json").Single();
            await File.WriteAllTextAsync(record, (await File.ReadAllTextAsync(record)).Replace("SubmittedUnverified", "Unknown", StringComparison.Ordinal));
            var preview = (await fixture.Write(new InspectRestrictedOcExitCommand(Guid.NewGuid(), false), handle)).RestrictedOcExitPreview!;
            Assert.AreEqual(CommandState.Applied, (await fixture.Write(new ConfirmRestrictedOcExitCommand(Guid.NewGuid(),
                preview.ChallengeId, false, true), handle)).State);
            var before = await fixture.Journal.ReadAsync(CancellationToken.None);
            var writes = new List<HardwareCommand>();
            fixture.Provider.BeforeWrite = command => { writes.Add(command); return Task.CompletedTask; };
            fixture.Provider.FailNextLightingWrite = scenario == "lostLightingAck";
            fixture.Provider.RefuseFanDynamicsStop = scenario == "fanStopUnconfirmed";
            if (scenario == "evidenceChangesDuringStop") fixture.Provider.BeforeStopLightingDynamics =
                _ => File.AppendAllTextAsync(record, " ");
            var first = await fixture.End(handle);
            Assert.AreEqual(CommandState.RecoveryRequired, first.State, scenario);
            Assert.AreEqual(baselineLight, fixture.Provider.Light, scenario + ": independent lighting must restore first; " + JsonSerializer.Serialize(first.Error));
            Assert.AreEqual(1, writes.OfType<SetKeyboardLightingCommand>().Count(), scenario);
            Assert.AreEqual(scenario is "lostLightingAck" or "fanStopUnconfirmed" or "gradient" or "evidenceChangesDuringStop" ? null : "RestrictedOcPartialExitRetained", first.RestorationStatus,
                "Only fully verified independent steps may allow the GUI to detach");
            await AssertRetained();
            string recovery = Path.Combine(fixture.Root, "client-session-recovery.json");
            Assert.IsTrue(File.Exists(recovery), "Partial recovery must have a durable plan before dispatch");
            var plan = await File.ReadAllTextAsync(recovery);
            if (scenario == "changedEvidence") await File.AppendAllTextAsync(record, " ");
            var retry = scenario == "retry" ? await fixture.End(handle) :
                await RestartForPartialCpuEnd(fixture).RestorePriorClientSessionAsync(
                    new ProcessProbe(fixture.Owner) { State = ClientProcessState.Exited }, CancellationToken.None);
            Assert.IsNotNull(retry);
            Assert.AreEqual(CommandState.RecoveryRequired, retry.State, scenario);
            Assert.AreEqual(scenario is "changedEvidence" or "fanStopUnconfirmed" or "gradient" or "evidenceChangesDuringStop" ? null : "RestrictedOcPartialExitRetained", retry.RestorationStatus,
                "Changed evidence must never authorize closing the GUI");
            if (scenario != "gradient") Assert.IsTrue(fixture.Provider.FanDynamicsStopAttempts > 0, "Partial detach must actively stop provider fan dynamics");
            if (first.RestorationStatus is not null) Assert.AreEqual(handle, first.ClientSession);
            if (retry.RestorationStatus is not null) Assert.AreEqual(handle, retry.ClientSession);
            Assert.AreEqual(1, writes.OfType<SetKeyboardLightingCommand>().Count(), scenario + ": acknowledged or observed lighting must not replay");
            Assert.IsFalse(writes.Any(command => command is SetCpuTuningCommand or SetCpuTuningBatchCommand or SetPerformanceModeCommand), scenario);
            Assert.AreEqual(baselineLight, fixture.Provider.Light, scenario);
            await AssertRetained();
            if (scenario == "changedEvidence") Assert.AreEqual(plan, await File.ReadAllTextAsync(recovery), "Changed evidence must not rewrite the recovery plan");

            async Task AssertRetained()
            {
                var saved = await new ControlExecutionJournal(fixture.Root).ReadAsync(CancellationToken.None);
                foreach (var pair in before.Current!.Fields)
                {
                    Assert.IsTrue(saved.Current!.Fields.ContainsKey(pair.Key), scenario + ": lost " + pair.Key);
                    Assert.AreEqual(pair.Value.ClientSessionId, saved.Current.Fields[pair.Key].ClientSessionId);
                    Assert.AreEqual(pair.Value.OwnerOperationId, saved.Current.Fields[pair.Key].OwnerOperationId);
                }
                Assert.IsTrue(fixture.Provider.Cpu.PerCoreCurveOptimizer!.Values.All(value => value == -5));
                Assert.AreNotEqual(ClientControlSessionPhase.Completed,
                    (await new ClientControlSessionStore(fixture.Root).ReadAsync(CancellationToken.None))!.Phase);
            }
        }
    }
}
