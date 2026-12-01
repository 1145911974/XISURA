using System.Text.Json;
using Jiaolong.Contracts.Commands;
using Jiaolong.Service.Home;

namespace Jiaolong.Service.Tests;

public sealed partial class ClientSessionExitRecoveryTests
{
    [TestMethod]
    public async Task Keep_exit_binds_oc_evidence_and_reports_unverified_status_on_replay()
    {
        using var fixture = new Fixture();
        var handle = await fixture.Begin(null);
        var session = (await new ClientControlSessionStore(fixture.Root).ReadAsync(CancellationToken.None))!;
        await SeedOcEvidence(fixture, session);
        int writes = fixture.Provider.WriteCount;
        var result = await fixture.Runtime.EndClientControlSessionAsync(Guid.NewGuid(), handle.SessionId,
            fixture.Owner, CancellationToken.None, keepChanges: true);
        Assert.AreEqual(CommandState.Applied, result.State);
        Assert.AreEqual("CpuOcUnverifiedRetained", result.RestorationStatus);
        Assert.AreEqual(writes, fixture.Provider.WriteCount);
        using var plan = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(fixture.Root, "client-session-recovery.json")));
        Assert.IsTrue(plan.RootElement.GetProperty("cpuOcEvidenceCaptured").GetBoolean());
        Assert.AreEqual(64, plan.RootElement.GetProperty("cpuOcRetainedEvidenceSha256").GetString()!.Length);
        var replay = await fixture.End(handle);
        Assert.AreEqual("CpuOcUnverifiedRetained", replay.RestorationStatus);
        Assert.AreEqual(writes, fixture.Provider.WriteCount);
    }

    [TestMethod]
    public async Task Restarted_keep_exit_refuses_missing_or_changed_oc_evidence_and_resumes_when_restored()
    {
        foreach (bool missing in new[] { true, false })
        {
            using var fixture = new Fixture(readBootTime: ReadRestartBoot, readPowerContinuity: ReadRestartPower);
            var handle = await fixture.Begin(null);
            var session = (await new ClientControlSessionStore(fixture.Root).ReadAsync(CancellationToken.None))!;
            await SeedOcEvidence(fixture, session);
            fixture.Provider.BeforeStopLightingDynamics = _ => throw new InvalidDataException("simulated interruption");
            var interrupted = await fixture.Runtime.EndClientControlSessionAsync(Guid.NewGuid(), handle.SessionId,
                fixture.Owner, CancellationToken.None, keepChanges: true);
            Assert.AreEqual(CommandState.RecoveryRequired, interrupted.State);
            fixture.Provider.BeforeStopLightingDynamics = null;
            var path = Directory.GetFiles(Path.Combine(fixture.Root, CpuOcOwnershipGuard.DirectoryName), "*.json").Single();
            byte[] original = await File.ReadAllBytesAsync(path);
            if (missing) File.Delete(path); else await File.WriteAllTextAsync(path, "{}");
            int writes = fixture.Provider.WriteCount;
            var refused = await Restarted(fixture).RecoverExitedClientSessionAsync(
                new ProcessProbe(fixture.Owner) { State = ClientProcessState.Exited }, CancellationToken.None);
            Assert.AreEqual(CommandState.RecoveryRequired, refused!.State);
            Assert.AreEqual(writes, fixture.Provider.WriteCount);
            if (!missing) Assert.AreEqual("{}", await File.ReadAllTextAsync(path));
            await File.WriteAllBytesAsync(path, original);
            var result = await Restarted(fixture).RecoverExitedClientSessionAsync(
                new ProcessProbe(fixture.Owner) { State = ClientProcessState.Exited }, CancellationToken.None);
            Assert.AreEqual(CommandState.Applied, result!.State);
            Assert.AreEqual("CpuOcUnverifiedRetained", result.RestorationStatus);
            Assert.AreEqual(writes, fixture.Provider.WriteCount);
        }
    }
}
